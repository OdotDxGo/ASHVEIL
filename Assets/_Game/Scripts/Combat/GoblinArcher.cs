using UnityEngine;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(20)]
    public sealed class GoblinArcher : MonoBehaviour
    {
        [SerializeField] private AssassinCombat player;
        [SerializeField] private Material skin;
        [SerializeField] private Material leather;
        [SerializeField] private Material bronze;

        private const int MaxHealth = 65;
        private const float DrawTime = 0.9f;
        private const float Range = 12f;
        private const int Environment = Physics.DefaultRaycastLayers;
        private Transform model;
        private CharacterController motor;
        private Vector3 home;
        private Transform bow;
        private Transform arrow;
        private Vector3 direction;
        private Vector3 lockedTarget;
        private float drawEnds;
        private float nextShot;
        private float arrowExpires;
        private bool reflected;
        private AssassinSurvival survival;

        public int Health { get; private set; } = MaxHealth;
        public bool Drawing => drawEnds > 0f;
        public bool ArrowImminent
        {
            get
            {
                if (arrow == null || !arrow.gameObject.activeSelf || reflected)
                    return false;
                Vector3 target = PlayerChest();
                Vector3 projected = ClosestPoint(arrow.position, arrow.position + direction * 2.15f, target);
                return (projected - target).sqrMagnitude <= 0.52f * 0.52f;
            }
        }
        private Vector3 Chest => transform.position + Vector3.up * 1.2f;

        public void Configure(AssassinCombat combat, Material olive, Material hide, Material metal)
        {
            player = combat;
            skin = olive;
            leather = hide;
            bronze = metal;
        }

        private void Start()
        {
            survival = player.GetComponent<AssassinSurvival>();
            home = transform.position;
            gameObject.layer = 2;
            motor = gameObject.AddComponent<CharacterController>();
            motor.radius = .33f;
            motor.height = 1.58f;
            motor.center = Vector3.up * .79f;
            motor.minMoveDistance = 0;
            player.RegisterArcher(this);
            BuildModel();
            ResetEncounter();
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || survival?.ResolvingDeath == true)
                return;

            if (arrow.gameObject.activeSelf)
                AdvanceArrow(Time.deltaTime);

            if (GetComponent<SlamLift>()?.Airborne == true)
            {
                drawEnds=0;
                return;
            }
            if (Health == 0 || player.IsPulling(transform))
                return;

            Vector3 target = PlayerChest();
            Vector3 offset = target - Chest;
            bool canShoot = Cursor.lockState == CursorLockMode.Locked && offset.sqrMagnitude <= Range * Range
                && !Blocked(Chest, target, player.transform);
            if (!canShoot && !Drawing)
            {
                drawEnds = 0f;
                AimBow(0f);
                return;
            }

            var heading = Vector3.ProjectOnPlane(offset, Vector3.up);
            if (!Drawing && Time.time>=nextShot-.65f && heading.sqrMagnitude > 0.001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(heading),115f*Time.deltaTime);

            if (!Drawing && canShoot && Time.time >= nextShot && !arrow.gameObject.activeSelf &&
                Vector3.Dot(transform.forward,heading.normalized)>.85f)
            {
                lockedTarget=target;
                drawEnds = Time.time + DrawTime;
            }

            AimBow(Drawing ? 1f - (drawEnds - Time.time) / DrawTime : 0f);
            if (Drawing && Time.time >= drawEnds)
            {
                drawEnds = 0f;
                nextShot = Time.time + 1.55f;
                Fire(lockedTarget);
            }
        }

        private Vector3 PlayerChest() => Vector3.Lerp(player.transform.position, player.Aim.position, 0.76f);

        private void Fire(Vector3 target)
        {
            reflected = false;
            arrow.position = Chest + transform.forward * 0.45f;
            direction = (target - arrow.position).normalized;
            arrow.rotation = Quaternion.LookRotation(direction);
            arrowExpires = Time.time + 1.6f;
            arrow.gameObject.SetActive(true);
        }

        private void AdvanceArrow(float delta)
        {
            Vector3 point = arrow.position;
            Vector3 next = point + direction * ((reflected ? 16f : 10f) * delta);
            Transform receiver = reflected ? transform : player.transform;
            Vector3 aim = reflected ? Chest : PlayerChest();
            float radius = reflected ? 0.43f : 0.52f;
            Vector3 contact = ClosestPoint(point, next, aim);
            bool inReach = (aim - contact).sqrMagnitude <= radius * radius;
            if (Time.time >= arrowExpires || Blocked(point, inReach ? contact : next, receiver))
            {
                arrow.gameObject.SetActive(false);
                return;
            }

            if (!inReach)
            {
                arrow.position = next;
                return;
            }

            if (reflected)
            {
                if (Health > 0)
                    player.ReportArcherHit(TakeHit(MaxHealth));
            }
            else if (player.TryReflectArrow(direction))
            {
                Reflect(contact);
                return;
            }
            else if (player.CanReceiveProjectile)
            {
                player.ReceiveArrow(point - direction * .1f);
            }

            arrow.gameObject.SetActive(false);
        }

        private void Reflect(Vector3 contact)
        {
            reflected = true;
            direction = (Chest - contact).normalized;
            arrow.position = contact + direction * 0.55f;
            arrow.rotation = Quaternion.LookRotation(direction);
            arrowExpires = Time.time + 1.4f;
        }

        private static Vector3 ClosestPoint(Vector3 start, Vector3 end, Vector3 target)
        {
            Vector3 segment = end - start;
            float lengthSquared = segment.sqrMagnitude;
            return lengthSquared < 0.000001f ? start
                : start + segment * Mathf.Clamp01(Vector3.Dot(target - start, segment) / lengthSquared);
        }

        private static bool Blocked(Vector3 start, Vector3 end, Transform receiver)
        {
            Vector3 offset = end - start;
            float distance = offset.magnitude;
            return distance > 0.001f && Physics.Raycast(start, offset / distance, out RaycastHit hit,
                distance, Environment, QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(receiver);
        }

        public bool TryGetHitDistance(Ray ray, float reach, out float distance)
        {
            Vector3 offset = Chest - ray.origin;
            float along = Vector3.Dot(offset, ray.direction);
            float sideSquared = offset.sqrMagnitude - along * along;
            const float radiusSquared = 0.59f * 0.59f;
            distance = Mathf.Max(0f, along - Mathf.Sqrt(Mathf.Max(0f, radiusSquared - sideSquared)));
            return Health > 0 && along > 0f && sideSquared <= radiusSquared && distance <= reach
                && !Blocked(ray.origin, ray.GetPoint(distance), transform);
        }

        public int TakeHit(int damage)
        {
            int applied = Mathf.Min(Health, damage);
            Health -= applied;
            if (Health > 0) EnemyHitReaction.Play(transform, applied);
            if (Health == 0)
            {
                drawEnds = 0f;
                model.gameObject.SetActive(false);
                motor.enabled = false;
            }
            return applied;
        }

        public void ResetEncounter()
        {
            Health = MaxHealth;
            if (motor != null)
            {
                motor.enabled = false;
                transform.position = home;
                motor.enabled = true;
            }
            drawEnds = 0f;
            nextShot = Time.time + 1.35f;
            if (model != null) model.gameObject.SetActive(true);
            if (arrow != null) arrow.gameObject.SetActive(false);
        }

        private void AimBow(float draw) => bow.localRotation = Quaternion.Euler(33f * (1f - draw), 0, 0);

        private void BuildModel()
        {
            model = new GameObject("Archer model").transform;
            model.SetParent(transform, false);
            Part(model, PrimitiveType.Cube, "Hide tunic", new Vector3(0, .94f, 0), new Vector3(.52f, .57f, .34f), leather);
            Part(model, PrimitiveType.Sphere, "Goblin head", new Vector3(0, 1.38f, .05f), new Vector3(.41f, .38f, .34f), skin);
            foreach (int side in new[] { -1, 1 })
            {
                Part(model, PrimitiveType.Cube, "Boot", new Vector3(side * .14f, .32f, 0), new Vector3(.17f, .64f, .25f), leather);
                Part(model, PrimitiveType.Cube, "Ear", new Vector3(side * .26f, 1.45f, .06f), new Vector3(.18f, .09f, .11f), skin);
                Part(model, PrimitiveType.Cube, "Arm", new Vector3(side * .29f, 1.12f, .20f), new Vector3(.13f, .15f, .43f), skin);
            }
            bow = new GameObject("Bow").transform;
            bow.SetParent(model, false);
            bow.localPosition = new Vector3(-.27f, 1.15f, .46f);
            Part(bow, PrimitiveType.Cube, "Grip", Vector3.zero, new Vector3(.07f, .35f, .07f), leather);
            foreach (int side in new[] { -1, 1 })
            {
                Transform limb = Part(bow, PrimitiveType.Cube, "Bow limb", new Vector3(0, side * .28f, -.07f),
                    new Vector3(.046f, .33f, .05f), bronze);
                limb.localRotation = Quaternion.Euler(side * -28f, 0, 0);
            }
            Part(bow, PrimitiveType.Cube, "String", new Vector3(0, 0, -.16f), new Vector3(.012f, .79f, .012f), skin);

            // The projectile root is detached so turning the archer cannot bend an arrow already in flight.
            arrow = new GameObject("Goblin arrow").transform;
            Part(arrow, PrimitiveType.Cube, "Shaft", Vector3.zero, new Vector3(.033f, .033f, .52f), leather);
            Part(arrow, PrimitiveType.Cube, "Bronze head", Vector3.forward * .26f, new Vector3(.073f, .073f, .13f), bronze);
            arrow.gameObject.SetActive(false);
        }

        internal static Transform Part(Transform parent, PrimitiveType shape, string label, Vector3 position,
            Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = label;
            var collider = part.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            return part.transform;
        }

        private void OnDestroy()
        {
            if (arrow != null)
                Destroy(arrow.gameObject);
        }
    }
}
