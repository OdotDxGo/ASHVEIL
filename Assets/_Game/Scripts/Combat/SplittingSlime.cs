using UnityEngine;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(20)]
    public sealed class SplittingSlime : MonoBehaviour
    {
        [SerializeField] private AssassinCombat player;
        [SerializeField] private Material gel;
        [SerializeField] private Material core;

        private sealed class Body
        {
            public CharacterController Motor;
            public Transform Shape;
            public int Health;
            public float WindupEnds;
            public float AttackReady;
            public Vector3 AttackDirection;
            public bool Small;
            public Transform Root => Motor.transform;
            public float Radius => Small ? .36f : .63f;
            public float CenterHeight => Small ? .31f : .53f;
        }

        private readonly Body[] bodies = new Body[3];
        private AssassinSurvival survival;
        public int Alive { get; private set; }
        public bool Nearby => (player.transform.position - transform.position).sqrMagnitude < 64f;
        public bool HasSplit => bodies[0] != null && bodies[0].Health == 0;

        public void Configure(AssassinCombat combat, Material bodyMaterial, Material coreMaterial)
        {
            player = combat;
            gel = bodyMaterial;
            core = coreMaterial;
        }

        private void Start()
        {
            survival = player.GetComponent<AssassinSurvival>();
            bodies[0] = CreateBody("Burial slime", false);
            bodies[1] = CreateBody("Slime fragment 1", true);
            bodies[2] = CreateBody("Slime fragment 2", true);
            player.RegisterSlime(this);
            ResetEncounter();
        }

        private void Update()
        {
            if (Alive == 0 || Time.timeScale <= 0f || survival?.ResolvingDeath == true)
                return;

            bool engaged = Nearby && Mathf.Abs(player.transform.position.y - transform.position.y) < 1.25f
                && Cursor.lockState == CursorLockMode.Locked;
            foreach (Body body in bodies)
            {
                if (body.Health > 0)
                    UpdateBody(body, engaged);
            }
        }

        private void UpdateBody(Body body, bool engaged)
        {
            Vector3 target = player.transform.position;
            Vector3 offset = Vector3.ProjectOnPlane(target - body.Root.position, Vector3.up);
            float range = body.Small ? 1f : 1.4f;
            bool close = offset.sqrMagnitude < range * range;
            bool clear = engaged && ClearLine(body, target + Vector3.up * .62f);
            bool windingUp = body.WindupEnds > 0f;

            if (windingUp && Time.time >= body.WindupEnds)
            {
                body.WindupEnds = 0f;
                body.AttackReady = Time.time + (body.Small ? 1.4f : 1.8f);
                if (close && clear && Vector3.Dot(offset.normalized,body.AttackDirection)>.4f && player.CanReceiveProjectile)
                    player.ReceiveSlimeHit(body.Small, body.Root.position);
            }
            else if (!windingUp && clear && Time.time >= body.AttackReady)
            {
                if (close)
                {
                    body.AttackDirection=offset.normalized;
                    body.WindupEnds = Time.time + (body.Small ? .35f : .68f);
                }
                else
                {
                    Vector3 goal = ClampToHall(target);
                    Vector3 step = Vector3.ProjectOnPlane(goal - body.Root.position, Vector3.up);
                    body.Motor.Move(Vector3.ClampMagnitude(step, (body.Small ? 2f : .9f) * Time.deltaTime)
                        + Vector3.down * (2f * Time.deltaTime));
                }
            }

            float pulse = body.WindupEnds > 0f ? .76f : 1f + .07f * Mathf.Sin(Time.time * (body.Small ? 8f : 4f));
            body.Shape.localScale = new Vector3(1f / Mathf.Sqrt(pulse), pulse, 1f / Mathf.Sqrt(pulse));
        }

        private Vector3 ClampToHall(Vector3 point) => new(Mathf.Clamp(point.x, 2.65f, 6.7f),
            transform.position.y, Mathf.Clamp(point.z, 36.5f, 48f));

        private bool ClearLine(Body body, Vector3 target)
        {
            Vector3 start = body.Root.position + Vector3.up * body.CenterHeight;
            Vector3 delta = target - start;
            return !Physics.Raycast(start, delta.normalized, out RaycastHit hit, delta.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform);
        }

        public bool TryHit(Ray ray, float reach, int damage, out int applied, out bool split, out bool killed, out int rewardSlot)
        {
            Body selected = null;
            float nearest = reach;
            foreach (Body body in bodies)
            {
                if (body == null || body.Health == 0)
                    continue;
                Vector3 delta = body.Root.position + Vector3.up * body.CenterHeight - ray.origin;
                float along = Vector3.Dot(delta, ray.direction);
                float side = delta.sqrMagnitude - along * along;
                float radiusSquared = body.Radius * body.Radius;
                if (along <= 0f || side > radiusSquared)
                    continue;
                float hit = Mathf.Max(0f, along - Mathf.Sqrt(radiusSquared - side));
                if (hit > nearest || Physics.Raycast(ray, hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    continue;
                selected = body;
                nearest = hit;
            }

            applied = 0;
            split = killed = false;
            rewardSlot = -1;
            if (selected == null)
                return false;

            rewardSlot = System.Array.IndexOf(bodies, selected);
            applied = Mathf.Min(damage, selected.Health);
            selected.Health -= applied;
            if (selected.Health > 0) EnemyHitReaction.Play(selected.Root, applied);
            killed = selected.Health == 0;
            if (killed)
            {
                Alive--;
                selected.Root.gameObject.SetActive(false);
                if (!selected.Small)
                {
                    split = true;
                    Vector3 point = selected.Root.position;
                    Vector3 across = Vector3.Cross(Vector3.up, ray.direction);
                    if (across.sqrMagnitude < .01f)
                        across = Vector3.right;
                    across = across.normalized * .68f;
                    Vector3 left = ClampToHall(point - across);
                    Vector3 right = ClampToHall(point + across);
                    if ((left - right).sqrMagnitude < .70f)
                    {
                        left = ClampToHall(point - Vector3.forward * .68f);
                        right = ClampToHall(point + Vector3.forward * .68f);
                    }
                    Spawn(bodies[1], left, 18, .65f);
                    Spawn(bodies[2], right, 18, .95f);
                }
            }

            return true;
        }

        public void ResetEncounter()
        {
            Alive = 0;
            foreach (Body body in bodies)
            {
                if (body == null)
                    continue;
                body.Health = 0;
                body.Root.gameObject.SetActive(false);
            }
            if (bodies[0] != null)
                Spawn(bodies[0], transform.position, 66, .45f);
        }

        private void Spawn(Body body, Vector3 point, int health, float delay)
        {
            body.Motor.enabled = false;
            body.Root.position = point;
            body.Health = health;
            body.WindupEnds = 0f;
            body.AttackReady = Time.time + delay;
            body.Shape.localScale = Vector3.one;
            body.Root.gameObject.SetActive(true);
            body.Motor.enabled = true;
            Alive++;
        }

        private Body CreateBody(string label, bool small)
        {
            var root = new GameObject(label, typeof(CharacterController));
            root.layer = 2;
            root.transform.SetParent(transform, false);
            var motor = root.GetComponent<CharacterController>();
            motor.radius = small ? .24f : .44f;
            motor.height = small ? .53f : .9f;
            motor.center = Vector3.up * motor.height * .5f;
            motor.stepOffset = .15f;
            motor.minMoveDistance = 0f;

            var shape = new GameObject("Gel silhouette").transform;
            shape.SetParent(root.transform, false);
            float scale = small ? .57f : 1f;
            Shape(shape, "Gel mass", new Vector3(0, .39f, 0) * scale, new Vector3(1.30f, .82f, 1.15f) * scale, gel);
            Shape(shape, "Core", new Vector3(.04f, .68f, .14f) * scale, new Vector3(.44f, .32f, .44f) * scale, core);
            Shape(shape, "Trailing gel", new Vector3(-.21f, .15f, -.43f) * scale, new Vector3(.7f, .32f, .70f) * scale, gel);

            return new Body { Motor = motor, Shape = shape, Small = small };
        }

        private static void Shape(Transform parent, string label, Vector3 position, Vector3 scale, Material material) =>
            GoblinArcher.Part(parent, PrimitiveType.Sphere, label, position, scale, material);
    }
}
