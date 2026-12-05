using UnityEngine;

namespace ForgottenKhan
{
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private Vector3 hitCenter = new(0f, 1.3f, 0f);
        [SerializeField, Min(0.1f)] private float radius = 0.62f;
        [SerializeField, Min(1)] private int maxHealth = 100;
        [SerializeField, Min(0.1f)] private float rebuildDelay = 1.3f;
        private float rebuildAt;
        [SerializeField] private bool staysDefeated;
        [SerializeField] private string displayNameOverride;
        private bool respawnsAutomatically;
        public GoblinSwordsman Goblin { get; private set; }
        public string DisplayName => !string.IsNullOrEmpty(displayNameOverride)
            ? displayNameOverride : Goblin == null ? "Манекен" : "Гоблин-мечник";

        public int Health { get; private set; }
        public int MaxHealth => maxHealth;

        private void Awake()
        {
            Goblin = GetComponent<GoblinSwordsman>();
            respawnsAutomatically = !staysDefeated && Goblin == null && GetComponent<SkeletonWarrior>() == null;
            Rebuild();
        }

        private void Update()
        {
            if (respawnsAutomatically && Health == 0 && Time.time >= rebuildAt)
                Rebuild();
        }

        public void Rebuild() => Health = maxHealth;

        private Vector3 Rear => transform.forward;

        public bool CanStrike(Vector3 eye, float reach, float halfAngle)
        {
            Vector3 towardDummy = transform.TransformPoint(hitCenter) - eye;
            float distance = towardDummy.magnitude;
            return distance > 0.001f && distance <= reach
                && IsInSector(eye, -Rear, halfAngle)
                && !Physics.Raycast(eye, towardDummy / distance, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public bool CanBeBackstabbed(Ray aim, float reach, float halfAngle) =>
            IsInSector(aim.origin, Rear, halfAngle) && IsInReach(aim, reach);

        private bool IsInSector(Vector3 observer, Vector3 direction, float halfAngle)
        {
            Vector3 offset = Vector3.ProjectOnPlane(observer - transform.position, Vector3.up);
            Vector3 facing = Vector3.ProjectOnPlane(direction, Vector3.up);
            return offset.sqrMagnitude > 0.01f
                && Vector3.Dot(offset.normalized, facing.normalized) >= Mathf.Cos(halfAngle * Mathf.Deg2Rad);
        }

        public bool IsInReach(Ray ray, float reach)
        {
            Vector3 toTarget = transform.TransformPoint(hitCenter) - ray.origin;
            float alongRay = Vector3.Dot(toTarget, ray.direction);
            float distanceSquared = toTarget.sqrMagnitude - alongRay * alongRay;
            float radiusSquared = radius * radius;
            if (alongRay <= 0f || distanceSquared > radiusSquared)
                return false;

            float contact = Mathf.Max(0f, alongRay - Mathf.Sqrt(radiusSquared - distanceSquared));
            return contact <= reach
                && !Physics.Raycast(ray, contact, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        public int TakeHit(int damage, bool heavy = false)
        {
            int applied = Mathf.Min(damage, Health);
            Health -= applied;
            if (Health > 0) EnemyHitReaction.Play(transform, applied);
            if (Health == 0)
                rebuildAt = Time.time + rebuildDelay;
            Goblin?.ReceiveHit(heavy ? applied * 2 : applied);
            return applied;
        }
    }
}
