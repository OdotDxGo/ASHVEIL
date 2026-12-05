using UnityEngine;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(20)]
    [RequireComponent(typeof(TrainingDummy), typeof(CharacterController))]
    public sealed class SkeletonWarrior : MonoBehaviour
    {
        [SerializeField] private AssassinCombat player;
        [SerializeField] private Material bone;
        [SerializeField] private Material iron;
        [SerializeField] private bool summonedGuard;
        private const float MaxPoise = 110f;
        private const float Reach = 2.35f;

        private CharacterController motor;
        private AssassinSurvival survival;
        private Transform model;
        private Transform shield;
        private Transform sword;
        private Vector3 home;
        private Quaternion homeRotation;
        private float poise;
        private float recoverAt;
        private float staggerUntil;
        private float swingAt;
        private float readyAt;

        public TrainingDummy Body { get; private set; }
        public int Health => Body.Health;
        public float PoiseFraction => poise / MaxPoise;
        public bool Staggered => Time.time < staggerUntil;
        public bool WindingUp => swingAt > 0f;
        public bool StrikeImminent => WindingUp && swingAt - Time.time <= 0.22f;

        public void Configure(AssassinCombat combat, Material boneMaterial, Material ironMaterial, bool isSummon = false)
        {
            player = combat;
            bone = boneMaterial;
            iron = ironMaterial;
            summonedGuard = isSummon;
        }

        private void Start()
        {
            Body = GetComponent<TrainingDummy>();
            motor = GetComponent<CharacterController>();
            motor.height = 1.76f;
            motor.center = Vector3.up * 0.88f;
            motor.radius = 0.34f;
            gameObject.layer = 2;
            survival = player.GetComponent<AssassinSurvival>();
            home = transform.position;
            homeRotation = transform.rotation;
            BuildModel();
            if (!summonedGuard)
                player.RegisterSkeleton(this);
            ResetEncounter();
        }

        private void Update()
        {
            if (player.IsPulling(transform)) return;
            if (Health == 0 || Time.timeScale <= 0f || survival?.ResolvingDeath == true)
                return;

            if (!Staggered && poise == 0f)
                poise = MaxPoise * 0.5f;
            if (!Staggered && Time.time >= recoverAt)
                poise = Mathf.MoveTowards(poise, MaxPoise, 24f * Time.deltaTime);

            bool active = Cursor.lockState == CursorLockMode.Locked
                && Mathf.Abs(player.transform.position.y - home.y) < 1.5f
                && (player.transform.position - home).sqrMagnitude <= 64f;
            Vector3 toward = FlatDirection(player.transform.position);
            bool clear = active && ClearLine();
            if (clear && !WindingUp && !Staggered && Time.time >= readyAt && toward.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 120f * Time.deltaTime);

            if (WindingUp && Time.time >= swingAt)
            {
                swingAt = 0f;
                readyAt = Time.time + 0.95f;
                if (clear && CanStrike(toward) && player.CanReceiveProjectile)
                {
                    Vector3 threat = (transform.position + Vector3.up * 1.25f - player.Aim.position).normalized;
                    if (player.TryParrySkeleton(threat))
                        ReducePoise(50f);
                    else
                        player.ReceiveSkeletonHit(transform.position);
                }
            }
            else if (clear && !WindingUp && !Staggered && Time.time >= readyAt)
            {
                if (CanStrike(toward))
                    swingAt = Time.time + 0.76f;
                else
                {
                    Vector3 goal = player.transform.position;
                    goal.x = summonedGuard ? Mathf.Clamp(goal.x, -9f, 9f) : Mathf.Clamp(goal.x, -1.35f, 1.35f);
                    goal.z = summonedGuard ? Mathf.Clamp(goal.z, 57.2f, 73.6f) : Mathf.Clamp(goal.z, 26.15f, 34f);
                    motor.Move(Vector3.ClampMagnitude(FlatDirection(goal), Time.deltaTime * 1.45f)
                        + Vector3.down * (2f * Time.deltaTime));
                }
            }

            shield.localRotation = Quaternion.Euler(Staggered ? 55f : WindingUp ? 32f : 0f, 0f, 0f);
            sword.localRotation = Quaternion.Euler(WindingUp ? -100f : Time.time < readyAt - 0.65f ? 60f : 0f, 0f, 0f);
        }

        private Vector3 FlatDirection(Vector3 point) => Vector3.ProjectOnPlane(point - transform.position, Vector3.up);

        private bool CanStrike(Vector3 toward) => toward.sqrMagnitude <= Reach * Reach
            && Vector3.Dot(transform.forward, toward.normalized) >= 0.65f;

        private bool ClearLine()
        {
            Vector3 origin = transform.position + Vector3.up * 1.2f;
            Vector3 end = player.Aim.position;
            Vector3 toward = end - origin;
            return !Physics.Raycast(origin, toward.normalized, out RaycastHit hit, toward.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform);
        }

        public int TakeHit(int damage, bool heavy, Vector3 attacker, out bool blocked)
        {
            blocked = !Staggered && !WindingUp && Time.time >= readyAt
                && Vector3.Dot(transform.forward, FlatDirection(attacker).normalized) >= 0.55f;
            int applied = blocked ? 0 : Body.TakeHit(damage);
            ReducePoise(heavy ? 45f : 14f);
            if (Health == 0)
            {
                swingAt = 0f;
                model.gameObject.SetActive(false);
                motor.enabled = false;
            }
            return applied;
        }

        private void ReducePoise(float damage)
        {
            if (Staggered)
                return;

            recoverAt = Time.time + 3f;
            poise = Mathf.Max(0f, poise - damage);
            if (poise <= 0f)
            {
                staggerUntil = Time.time + 1.8f;
                recoverAt = staggerUntil;
                swingAt = 0f;
            }
        }

        public void ResetEncounter()
        {
            if (motor == null)
                return;
            motor.enabled = false;
            transform.SetPositionAndRotation(home, homeRotation);
            motor.enabled = true;
            Body.Rebuild();
            model.gameObject.SetActive(true);
            poise = MaxPoise;
            recoverAt = staggerUntil = swingAt = 0f;
            readyAt = Time.time + 0.5f;
        }

        private void BuildModel()
        {
            model = new GameObject("Skeleton bones").transform;
            model.SetParent(transform, false);
            Add("Skull", new Vector3(0, 1.60f, .03f), new Vector3(.35f, .33f, .31f), bone, PrimitiveType.Sphere);
            Add("Spine", new Vector3(0, 1.02f, 0), new Vector3(.1f, .63f, .13f), bone);
            Add("Pelvis", new Vector3(0, .72f, 0), new Vector3(.38f, .17f, .21f), bone);
            for (int row = 0; row < 3; row++)
                Add("Rib", new Vector3(0, 1f + row * .12f, .04f), new Vector3(.52f - row * .05f, .06f, .24f), bone);
            foreach (int side in new[] { -1, 1 })
            {
                Add("Leg bone", new Vector3(side * .16f, .36f, 0), new Vector3(.10f, .71f, .12f), bone);
                Add("Arm bone", new Vector3(side * .31f, 1.11f, .04f), new Vector3(.10f, .48f, .11f), bone);
                Add("Eye socket", new Vector3(side * .07f, 1.63f, .17f), new Vector3(.068f, .065f, .037f), iron);
            }

            shield = Add("Shield", new Vector3(-.25f, 1.06f, .29f), new Vector3(.54f, .67f, .14f), iron, PrimitiveType.Sphere);
            sword = new GameObject("Sword pivot").transform;
            sword.SetParent(model, false);
            sword.localPosition = new Vector3(.33f, .95f, .12f);
            GoblinArcher.Part(sword, PrimitiveType.Cube, "Blade", new Vector3(0, .33f, 0), new Vector3(.085f, .65f, .046f), iron);
        }

        private Transform Add(string label, Vector3 position, Vector3 scale, Material material, PrimitiveType shape = PrimitiveType.Cube) =>
            GoblinArcher.Part(model, shape, label, position, scale, material);
    }
}
