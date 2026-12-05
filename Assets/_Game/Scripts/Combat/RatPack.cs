using UnityEngine;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(20)]
    public sealed class RatPack : MonoBehaviour
    {
        [SerializeField] private AssassinCombat player;
        [SerializeField] private Material fur;
        [SerializeField] private Material eyes;

        private const int RatHealth = 18;
        private const float BiteRange = 1.2f;
        private const float Windup = 0.42f;
        private readonly Rat[] rats = new Rat[4];
        private AssassinSurvival survival;
        private Rat attacker;
        private float nextBite;

        private sealed class Rat
        {
            public Transform Root;
            public Transform Model;
            public CharacterController Motor;
            public Vector3 Home;
            public int Health;
            public int Slot;
            public float RecoverUntil;
        }

        public int Alive { get; private set; }
        public bool WindingUp => attacker != null;
        public bool Nearby => (player.transform.position - transform.position).sqrMagnitude <= 81f;

        public void Configure(AssassinCombat combat, Material furMaterial, Material eyeMaterial)
        {
            player = combat;
            fur = furMaterial;
            eyes = eyeMaterial;
        }

        private void Start()
        {
            survival = player.GetComponent<AssassinSurvival>();
            for (int index = 0; index < rats.Length; index++)
            {
                float angle = index * Mathf.PI / 2f;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 0.85f;
                rats[index] = BuildRat(index, transform.position + offset);
            }
            player.RegisterRats(this);
            ResetEncounter();
        }

        private void Update()
        {
            if (Alive == 0 || Time.timeScale <= 0f || survival?.ResolvingDeath == true)
                return;

            Vector3 target = player.transform.position;
            bool engaged = Nearby && Mathf.Abs(target.y - transform.position.y) < 1.1f
                && Cursor.lockState == CursorLockMode.Locked;
            if (!engaged)
                attacker = null;
            else if (attacker != null && Time.time >= nextBite)
                ResolveBite();

            for (int index = 0; index < rats.Length; index++)
            {
                Rat rat = rats[index];
                if (rat.Health == 0)
                    continue;

                Vector3 delta = Flat(target - rat.Root.position);
                bool active = engaged && ClearLine(rat);
                if (active && attacker == null && Time.time >= nextBite && Time.time>=rat.RecoverUntil && delta.sqrMagnitude <= BiteRange * BiteRange)
                {
                    attacker = rat;
                    if(delta.sqrMagnitude>.001f)rat.Root.rotation=Quaternion.LookRotation(delta);
                    nextBite = Time.time + Windup;
                }

                if (attacker != rat && Time.time>=rat.RecoverUntil && delta.sqrMagnitude > 0.001f && active)
                    rat.Root.rotation = Quaternion.RotateTowards(rat.Root.rotation,Quaternion.LookRotation(delta),130f*Time.deltaTime);
                if (attacker != rat && Time.time>=rat.RecoverUntil)
                {
                    Vector3 goal = active ? Flank(index, target) : rat.Home;
                    Vector3 offset = Flat(goal - rat.Root.position);
                    if (!active || delta.sqrMagnitude > 0.65f * 0.65f)
                        rat.Motor.Move(Vector3.ClampMagnitude(offset, (active ? 3f : 1.65f) * Time.deltaTime)
                            + Vector3.down * (2f * Time.deltaTime));
                }

                float creep = active ? Mathf.Abs(Mathf.Sin(Time.time * 16f + index)) * 0.05f : 0f;
                rat.Model.localPosition = Vector3.up * (attacker == rat ? 0.13f : creep);
            }
        }

        private Vector3 Flank(int index, Vector3 target)
        {
            Vector3 across = Flat(player.transform.right);
            Vector3 along = Flat(player.transform.forward);
            Vector3 offset = (across * (index % 2 == 0 ? -1f : 1f) + along * (index < 2 ? 0.30f : -0.75f)) * 0.78f;
            return new Vector3(Mathf.Clamp(target.x + offset.x, -9f, -2.35f),
                transform.position.y, Mathf.Clamp(target.z + offset.z, 35.85f, 44.8f));
        }

        private void ResolveBite()
        {
            Rat rat = attacker;
            attacker = null;
            rat.RecoverUntil=Time.time+.55f;
            nextBite = Time.time + 0.65f;
            Vector3 offset = player.transform.position - rat.Root.position;
            if (offset.sqrMagnitude <= BiteRange * BiteRange && Vector3.Dot(Flat(offset).normalized,rat.Root.forward)>.5f && ClearLine(rat) && player.CanReceiveProjectile)
                player.ReceiveRatBite(rat.Root.position);
        }

        private bool ClearLine(Rat rat)
        {
            Vector3 point = rat.Root.position + Vector3.up * 0.30f;
            Vector3 delta = player.transform.position + Vector3.up * 0.5f - point;
            return !Physics.Raycast(point, delta.normalized, out RaycastHit hit, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform);
        }

        public bool TryHit(Ray aim, float reach, int damage, out int applied, out bool killed, out int rewardSlot)
        {
            Rat selected = null;
            float nearest = reach;
            foreach (Rat rat in rats)
            {
                if (rat.Health == 0)
                    continue;

                Vector3 offset = rat.Root.position + Vector3.up * 0.31f - aim.origin;
                float along = Vector3.Dot(offset, aim.direction);
                float side = offset.sqrMagnitude - along * along;
                const float radiusSquared = 0.44f * 0.44f;
                if (along <= 0f || side > radiusSquared)
                    continue;

                float contact = Mathf.Max(0f, along - Mathf.Sqrt(radiusSquared - side));
                if (contact > nearest || Physics.Raycast(aim, contact, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;

                selected = rat;
                nearest = contact;
            }

            applied = 0;
            killed = false;
            rewardSlot = -1;
            if (selected == null)
                return false;

            rewardSlot = selected.Slot;
            applied = Mathf.Min(selected.Health, damage);
            selected.Health -= applied;
            if (selected.Health > 0) EnemyHitReaction.Play(selected.Root, applied);
            killed = selected.Health == 0;
            if (killed)
            {
                Alive--;
                selected.Root.gameObject.SetActive(false);
                if (attacker == selected)
                {
                    attacker = null;
                    nextBite = Time.time + 0.35f;
                }
            }

            return true;
        }

        public void ResetEncounter()
        {
            Alive = rats.Length;
            attacker = null;
            nextBite = Time.time + 0.4f;
            foreach (Rat rat in rats)
            {
                rat.Motor.enabled = false;
                rat.Root.SetPositionAndRotation(rat.Home, Quaternion.identity);
                rat.Model.localPosition = Vector3.zero;
                rat.Health = RatHealth;
                rat.Root.gameObject.SetActive(true);
                rat.Motor.enabled = true;
            }
        }

        private Rat BuildRat(int index, Vector3 home)
        {
            var root = new GameObject($"Rat {index + 1}", typeof(CharacterController));
            root.layer = 2;
            root.transform.SetParent(transform);
            root.transform.position = home;
            var motor = root.GetComponent<CharacterController>();
            motor.radius = .18f;
            motor.height = .42f;
            motor.center = Vector3.up * .22f;
            motor.stepOffset = .15f;
            motor.minMoveDistance = 0f;

            var model = new GameObject("Rat model").transform;
            model.SetParent(root.transform, false);
            Part(model, "Body", new Vector3(0, .23f, -.07f), new Vector3(.34f, .30f, .59f), fur);
            Part(model, "Head", new Vector3(0, .21f, .24f), new Vector3(.23f, .21f, .30f), fur);
            Part(model, "Tail", new Vector3(0, .12f, -.48f), new Vector3(.051f, .05f, .40f), fur);
            for (int side = -1; side <= 1; side += 2)
            {
                Part(model, "Ear", new Vector3(side * .085f, .33f, .17f), new Vector3(.10f, .12f, .055f), fur);
                Part(model, "Eye", new Vector3(side * .083f, .25f, .32f), Vector3.one * .041f, eyes);
            }
            return new Rat { Root = root.transform, Model = model, Motor = motor, Home = home, Health = RatHealth, Slot = index };
        }

        private static void Part(Transform parent, string label, Vector3 position, Vector3 scale, Material material) =>
            GoblinArcher.Part(parent, PrimitiveType.Sphere, label, position, scale, material);

        private static Vector3 Flat(Vector3 offset) => Vector3.ProjectOnPlane(offset, Vector3.up);
    }
}
