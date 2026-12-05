using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(20)]
    public sealed class ChestMimic : MonoBehaviour
    {
        [SerializeField] private AssassinCombat player;
        [SerializeField] private Material wood;
        [SerializeField] private Material metal;
        [SerializeField] private Material teethMaterial;
        private const float BiteReach = 1.6f;
        private const float TurnSpeed = 145f;
        private const float OpenTurnSpeed = 540f;
        private const int MaxHealth = 88;

        private CharacterController motor;
        private AssassinSurvival survival;
        private Transform model;
        private Transform lid;
        private Transform teeth;
        private Vector3 home;
        private Quaternion homeRotation;
        private float strikeAt;
        private float readyAt;

        public int Health { get; private set; } = MaxHealth;
        public bool AwakeMimic { get; private set; }
        public bool WindingUp => AwakeMimic && strikeAt > 0f;
        public bool Nearby => (player.transform.position - transform.position).sqrMagnitude < 25f;
        private Vector3 Center => transform.position + Vector3.up * .54f;
        public bool CanOpen => !AwakeMimic && Health > 0 && Cursor.lockState == CursorLockMode.Locked
            && InReach(new Ray(player.Aim.position, player.Aim.forward), 2.1f, .68f);

        public void Configure(AssassinCombat combat, Material timber, Material hardware, Material bone)
        {
            player = combat;
            wood = timber;
            metal = hardware;
            teethMaterial = bone;
        }

        private void Start()
        {
            survival = player.GetComponent<AssassinSurvival>();
            home = transform.position;
            homeRotation = transform.rotation;
            gameObject.layer = 2;
            motor = gameObject.AddComponent<CharacterController>();
            motor.radius = .39f;
            motor.height = .91f;
            motor.center = Vector3.up * .45f;
            motor.stepOffset = .2f;
            motor.minMoveDistance = 0f;
            BuildChest();
            player.RegisterMimic(this);
            ResetEncounter();
        }

        private void Update()
        {
            if (player.IsPulling(transform)) return;
            if (Health == 0 || survival?.ResolvingDeath == true || Time.timeScale <= 0f)
                return;

            if (!AwakeMimic)
            {
                if (Nearby && Cursor.lockState == CursorLockMode.Locked)
                    TurnToward(Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up));
                if (CanOpen && Keyboard.current?.tKey.wasPressedThisFrame == true)
                {survival?.MarkInteraction();Reveal();}
                return;
            }

            Vector3 target = player.transform.position;
            Vector3 offset = Vector3.ProjectOnPlane(target - transform.position, Vector3.up);
            bool clear = Cursor.lockState == CursorLockMode.Locked
                && (target - home).sqrMagnitude < 53f && ClearLine(target + Vector3.up * .68f);
            bool close = offset.sqrMagnitude <= BiteReach * BiteReach && Mathf.Abs(target.y - transform.position.y) < 1f;

            // The lock, teeth and free edge of the lid are all local +Z.
            // Keep the mouth pointed toward the player while the chest opens,
            // including the reveal and bite windup (not only between attacks).
            if (clear) TurnToward(offset, OpenTurnSpeed);

            if (WindingUp && Time.time >= strikeAt)
            {
                strikeAt = 0f;
                readyAt = Time.time + 1.15f;
                if (clear && close && Vector3.Dot(transform.forward, offset.normalized) > .48f && player.CanReceiveProjectile)
                    player.ReceiveMimicHit(transform.position);
            }
            else if (!WindingUp && clear && Time.time >= readyAt)
            {
                if (close && Vector3.Dot(transform.forward, offset.normalized) > .72f)
                    strikeAt = Time.time + .59f;
                else if (!close)
                {
                    var goal = new Vector3(Mathf.Clamp(target.x, -9.4f, -2.7f), home.y, Mathf.Clamp(target.z, 42f, 49.3f));
                    var step = Vector3.ProjectOnPlane(goal - transform.position, Vector3.up);
                    motor.Move(Vector3.ClampMagnitude(step, 2.85f * Time.deltaTime) + Vector3.down * (2f * Time.deltaTime));
                }
            }

            float opening = WindingUp ? 82f : Time.time < readyAt - .8f ? 8f : 32f;
            lid.localRotation = Quaternion.RotateTowards(lid.localRotation, Quaternion.Euler(-opening, 0f, 0f), 620f * Time.deltaTime);
        }

        private void TurnToward(Vector3 offset, float speed = TurnSpeed)
        {
            if (offset.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation, Quaternion.LookRotation(offset, Vector3.up), speed * Time.deltaTime);
        }

        private void Reveal()
        {
            // Orient the opening before starting the animation so the player
            // never sees the chest reveal with its hinge facing them.
            Vector3 toward = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
            if (toward.sqrMagnitude > .001f)
                transform.rotation = Quaternion.LookRotation(toward, Vector3.up);
            AwakeMimic = true;
            teeth.gameObject.SetActive(true);
            strikeAt = Time.time + .72f;
        }

        private void LateUpdate()
        {
            if(!AwakeMimic || Health<=0 || !model || !player)return;
            // Face the actual camera with the open mouth, even when the
            // movement collider is turning or the player circles mid-bite.
            Vector3 toward=Vector3.ProjectOnPlane(player.Aim.position-model.position,Vector3.up);
            if(toward.sqrMagnitude>.001f)model.rotation=Quaternion.LookRotation(toward,Vector3.up);
        }

        public bool TryHit(Ray ray, float reach, int damage, out int applied)
        {
            applied = 0;
            if (Health == 0 || !InReach(ray, reach, .62f))
                return false;
            if (!AwakeMimic)
                Reveal();

            applied = Mathf.Min(damage, Health);
            Health -= applied;
            if (Health > 0) EnemyHitReaction.Play(transform, applied);
            if (Health == 0)
            {
                strikeAt = 0f;
                model.gameObject.SetActive(false);
                motor.enabled = false;
            }

            return true;
        }

        private bool InReach(Ray ray, float reach, float radius)
        {
            Vector3 offset = Center - ray.origin;
            float along = Vector3.Dot(offset, ray.direction);
            float side = offset.sqrMagnitude - along * along;
            if (along <= 0f || side >= radius * radius)
                return false;

            float distance = Mathf.Max(0f, along - Mathf.Sqrt(radius * radius - side));
            return distance <= reach && !Physics.Raycast(ray, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private bool ClearLine(Vector3 target)
        {
            Vector3 delta = target - Center;
            return !Physics.Raycast(Center, delta.normalized, out RaycastHit hit, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform);
        }

        public void ResetEncounter()
        {
            motor.enabled = false;
            transform.SetPositionAndRotation(home, homeRotation);
            motor.enabled = true;
            model.gameObject.SetActive(true);
            model.localRotation=Quaternion.identity;
            teeth.gameObject.SetActive(false);
            lid.localRotation = Quaternion.identity;
            Health = MaxHealth;
            strikeAt = readyAt = 0f;
            AwakeMimic = false;
        }

        private void BuildChest()
        {
            model = new GameObject("Chest model").transform;
            model.SetParent(transform, false);
            Part(model, "Chest body", new Vector3(0, .24f, 0), new Vector3(1.04f, .46f, .68f), wood);
            lid = new GameObject("Lid hinge").transform;
            lid.SetParent(model, false);
            lid.localPosition = new Vector3(0, .47f, -.34f);
            Part(lid, "Lid", new Vector3(0, .09f, .34f), new Vector3(1.08f, .18f, .71f), wood);
            Part(lid, "Lock", new Vector3(0, .02f, .72f), new Vector3(.17f, .19f, .043f), metal);
            foreach (int side in new[] { -1, 1 })
            {
                Part(model, "Iron strap", new Vector3(side * .38f, .25f, .35f), new Vector3(.09f, .46f, .035f), metal);
                Part(lid, "Iron band", new Vector3(side * .38f, .19f, .34f), new Vector3(.09f, .027f, .71f), metal);
            }
            teeth = new GameObject("Teeth").transform;
            teeth.SetParent(model, false);
            Part(teeth, "Mouth", new Vector3(0, .477f, .01f), new Vector3(.91f, .046f, .58f), metal);
            for (int index = -3; index <= 3; index++)
                GoblinArcher.Part(teeth, PrimitiveType.Sphere, "Fang", new Vector3(index * .124f, .53f, .29f),
                    new Vector3(.075f, .14f, .062f), teethMaterial);
        }

        private static void Part(Transform parent, string label, Vector3 position, Vector3 scale, Material material) =>
            GoblinArcher.Part(parent, PrimitiveType.Cube, label, position, scale, material);
    }
}
