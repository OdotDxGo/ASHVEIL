using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace ForgottenKhan
{
    [RequireComponent(typeof(TrainingDummy), typeof(CharacterController))]
    public sealed class GoblinSwordsman : MonoBehaviour
    {
        [SerializeField] private AssassinCombat opponent;
        [SerializeField] private Transform appearance;
        [SerializeField] private Transform weaponArm;
        private TrainingDummy body;
        private GoblinSpriteView spriteView;
        private CharacterController motor;
        private Vector3 home;
        private Quaternion homeRotation;
        private Quaternion armRest;
        private float staggerUntil;
        private float poiseResetAt;
        private float swingUntil;
        private int poiseDamage;
        private bool alerted;
        private NavMeshData campMesh;
        private NavMeshDataInstance campMeshInstance;
        private NavMeshPath path;
        private Vector3[] corners = System.Array.Empty<Vector3>();
        private int nextCorner;
        private float refreshPathAt;
        private const int PoiseCapacity = 60;

        public bool IsStaggered => Time.time < staggerUntil;
        public bool CanAttack => alerted && !IsStaggered;
        public float PoiseFraction => IsStaggered ? 0f : 1f - (float)poiseDamage / PoiseCapacity;

        public void Configure(AssassinCombat player, Transform model, Transform arm)
        {
            opponent = player;
            appearance = model;
            weaponArm = arm;
        }

        private void Awake()
        {
            body = GetComponent<TrainingDummy>();
            motor = GetComponent<CharacterController>();
            home = transform.position;
            homeRotation = transform.rotation;
            armRest = weaponArm.localRotation;
            spriteView = GoblinSpriteView.Create(appearance, opponent.Aim);
        }

        private void Start()
        {
            if (transform.parent == null || NavMesh.GetSettingsCount() == 0)
                return;

            var sources = new List<NavMeshBuildSource>();
            foreach (var box in transform.parent.GetComponentsInChildren<BoxCollider>())
            {
                if (!box.enabled || box.isTrigger)
                    continue;
                sources.Add(new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Box,
                    transform = Matrix4x4.TRS(box.transform.TransformPoint(box.center), box.transform.rotation, Vector3.one),
                    size = Vector3.Scale(box.size, box.transform.lossyScale),
                    area = 0
                });
            }

            var bounds = new Bounds(new Vector3(10.1f, 0.5f, -5.35f), new Vector3(13f, 5f, 15.4f));
            NavMeshBuildSettings settings = NavMesh.GetSettingsByIndex(0);
            settings.agentRadius = 0.39f;
            settings.agentHeight = motor.height;
            settings.agentClimb = 0.25f;
            campMesh = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            if (campMesh == null)
            {
                Debug.LogWarning("Could not build the goblin camp NavMesh.", this);
                return;
            }
            campMeshInstance = NavMesh.AddNavMeshData(campMesh);
            path = new NavMeshPath();
        }

        private void OnDestroy()
        {
            if (campMeshInstance.valid)
                campMeshInstance.Remove();
            if (campMesh != null)
                Destroy(campMesh);
        }

        private void Update()
        {
            if (opponent.IsPulling(transform)) return;
            if (body.Health <= 0 || Time.timeScale <= 0f)
                return;

            if (Time.time >= poiseResetAt)
                poiseDamage = 0;

            Vector3 player = opponent.transform.position;
            Vector3 toPlayer = Vector3.ProjectOnPlane(player - transform.position, Vector3.up);
            bool inLeash = Mathf.Abs(player.y - home.y) < 1.8f && (player - home).sqrMagnitude < 81f;
            float detection = alerted ? 8f : 5.25f;
            Vector3 sight = player + Vector3.up * 1.1f - (transform.position + Vector3.up * 1.1f);
            bool clear = sight.sqrMagnitude < 0.02f || !Physics.Raycast(
                transform.position + Vector3.up * 1.1f, sight.normalized,
                Mathf.Max(0, sight.magnitude - 0.45f), Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            bool previouslyAlerted = alerted;
            alerted = inLeash && (alerted || (toPlayer.sqrMagnitude <= detection * detection && clear));
            if (previouslyAlerted != alerted)
                refreshPathAt = 0f;

            float pose = opponent.DummyWindingUp ? -75f * opponent.DummyWindupProgress
                : Time.time < swingUntil ? 65f : 0f;
            weaponArm.localRotation = Quaternion.RotateTowards(
                weaponArm.localRotation, armRest * Quaternion.Euler(pose, 0f, 0f), 650f * Time.deltaTime);

            if (IsStaggered || opponent.DummyWindingUp || Time.time < swingUntil)
            {
                spriteView?.Show(IsStaggered ? GoblinSpriteView.Pose.Stagger : opponent.DummyWindingUp
                    ? GoblinSpriteView.Pose.Windup : GoblinSpriteView.Pose.Swing);
                return;
            }

            Vector3 goal = alerted ? player : home + new Vector3(0f, 0f, Mathf.Sin(Time.time * 0.7f) * 1.4f);
            goal.x = Mathf.Clamp(goal.x, 3.95f, 16f);
            goal.z = Mathf.Clamp(goal.z, -11f, 1f);
            Vector3 offset = PathOffset(goal);
            bool shouldMove = offset.sqrMagnitude > 0.01f
                && (!alerted || !clear || toPlayer.sqrMagnitude > 1.65f * 1.65f);
            Vector3 facing = shouldMove ? offset : alerted ? toPlayer : Vector3.zero;
            if (facing.sqrMagnitude > 0.015f)
            {
                Quaternion desired = Quaternion.LookRotation(-facing.normalized);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, desired, 145f * Time.deltaTime);
            }

            Vector3 step = shouldMove ? Vector3.ClampMagnitude(offset, (alerted ? 3.2f : 1.35f) * Time.deltaTime) : Vector3.zero;
            CollisionFlags collision = motor.Move(step + Vector3.down * (2f * Time.deltaTime));
            bool walking = shouldMove && (collision & CollisionFlags.Sides) == 0;
            spriteView?.Show(walking ? GoblinSpriteView.Pose.Run : GoblinSpriteView.Pose.Guard);
        }

        private Vector3 PathOffset(Vector3 goal)
        {
            if (path == null || !campMeshInstance.valid)
                return Vector3.zero;

            if (Time.time >= refreshPathAt)
            {
                refreshPathAt = Time.time + 0.16f;
                corners = System.Array.Empty<Vector3>();
                nextCorner = 1;
                if (NavMesh.SamplePosition(transform.position, out var start, 0.7f, NavMesh.AllAreas)
                    && NavMesh.SamplePosition(goal, out var end, 1.0f, NavMesh.AllAreas)
                    && NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path)
                    && path.status == NavMeshPathStatus.PathComplete)
                    corners = path.corners;
            }

            while (nextCorner < corners.Length)
            {
                Vector3 offset = Vector3.ProjectOnPlane(corners[nextCorner] - transform.position, Vector3.up);
                if (offset.sqrMagnitude > 0.01f)
                    return offset;
                nextCorner++;
            }
            return Vector3.zero;
        }

        public void ResolveSwing() => swingUntil = Time.time + 0.22f;

        public void ReceiveHit(int damage)
        {
            if (body.Health <= 0)
            {
                appearance.gameObject.SetActive(false);
                motor.enabled = false;
                return;
            }

            poiseDamage += damage;
            poiseResetAt = Time.time + 2.4f;
            if (poiseDamage >= PoiseCapacity)
            {
                staggerUntil = Time.time + 1.25f;
                poiseDamage = 0;
            }
        }

        public void ResetEncounter()
        {
            motor.enabled = false;
            transform.SetPositionAndRotation(home, homeRotation);
            appearance.gameObject.SetActive(true);
            motor.enabled = true;
            staggerUntil = swingUntil = poiseResetAt = 0f;
            poiseDamage = 0;
            alerted = false;
            refreshPathAt = 0f;
            corners = System.Array.Empty<Vector3>();
            weaponArm.localRotation = armRest;
            spriteView?.Show(GoblinSpriteView.Pose.Guard);
        }
    }
}
