using UnityEngine;

namespace ForgottenKhan
{
    internal sealed class Kokbori
    {
        internal const int MaxHealth = 74;
        private readonly Transform root;
        private readonly CharacterController motor;
        private readonly AssassinCombat player;
        private float pounceAt;
        private float readyAt;
        internal int Health { get; private set; }
        internal bool WindingUp => pounceAt > 0f;

        internal Kokbori(Transform arena, AssassinCombat player, Material fur, Material glow)
        {
            this.player = player;
            root = new GameObject("Kokbori", typeof(CharacterController)).transform;
            root.gameObject.layer = 2;
            root.SetParent(arena, false);
            motor = root.GetComponent<CharacterController>();
            motor.radius = .38f;
            motor.height = .96f;
            motor.center = Vector3.up * .49f;
            motor.stepOffset = .22f;
            motor.minMoveDistance = 0f;
            Part("Body", new Vector3(0,.62f,-.14f), new Vector3(.66f,.61f,1.35f), fur);
            Part("Mane", new Vector3(0,.72f,.38f), new Vector3(.69f,.77f,.68f), fur);
            Part("Head", new Vector3(0,.77f,.70f), new Vector3(.46f,.46f,.64f), fur);
            Part("Muzzle", new Vector3(0,.66f,.99f), new Vector3(.31f,.25f,.50f), fur);
            Part("Tail", new Vector3(0,.64f,-.89f), new Vector3(.17f,.19f,.73f), fur).localRotation = Quaternion.Euler(22,0,0);
            foreach (int side in new[] {-1,1})
            {
                Part("Foreleg", new Vector3(side*.23f,.29f,.36f), new Vector3(.19f,.56f,.24f), fur);
                Part("Hindleg", new Vector3(side*.22f,.28f,-.51f), new Vector3(.25f,.56f,.36f), fur);
                Part("Ear", new Vector3(side*.153f,1.04f,.62f), new Vector3(.16f,.35f,.14f), fur);
                Part("Spirit eye", new Vector3(side*.177f,.84f,.90f), new Vector3(.09f,.053f,.085f), glow);
            }
            Hide();
        }

        private Transform Part(string label, Vector3 position, Vector3 scale, Material material) =>
            GoblinArcher.Part(root, PrimitiveType.Sphere, label, position, scale, material);

        internal void Spawn(Vector3 point)
        {
            motor.enabled = false;
            root.position = point;
            root.gameObject.SetActive(true);
            motor.enabled = true;
            Health = MaxHealth;
            pounceAt = 0f;
            readyAt = Time.time + 1.25f;
        }

        internal void Hide()
        {
            root.gameObject.SetActive(false);
            Health = 0;
            pounceAt = 0f;
        }

        internal void Dispose() => Object.Destroy(root.gameObject);

        internal void Tick(bool canAct, bool bossAttacking)
        {
            if (Health <= 0 || !canAct)
                return;
            Vector3 target = player.transform.position;
            Vector3 toward = Vector3.ProjectOnPlane(target - root.position, Vector3.up);
            Vector3 chest = root.position + Vector3.up * .62f;
            Vector3 sight = player.Aim.position - chest;
            bool clear = !Physics.Raycast(chest, sight.normalized, out var hit, sight.magnitude, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform);

            if (WindingUp && Time.time >= pounceAt)
            {
                pounceAt = 0f;
                readyAt = Time.time + 1.65f;
                if (clear && toward.sqrMagnitude <= 2.15f * 2.15f && Vector3.Dot(root.forward, toward.normalized) >= .48f
                    && player.CanReceiveProjectile && !player.TryParryWolf((chest - player.Aim.position).normalized))
                    player.ReceiveWolfHit(root.position);
                return;
            }
            if (WindingUp || Time.time < readyAt || !clear)
                return;

            if (toward.sqrMagnitude > .01f)
                root.rotation = Quaternion.RotateTowards(root.rotation, Quaternion.LookRotation(toward), 150f * Time.deltaTime);
            if (toward.sqrMagnitude < 1.78f * 1.78f)
            {
                if (!bossAttacking && Vector3.Dot(root.forward,toward.normalized)>.78f)
                    pounceAt = Time.time + .48f;
                return;
            }

            var goal = target + player.transform.right * .85f;
            goal.x = Mathf.Clamp(goal.x, -9.3f, 9.3f);
            goal.z = Mathf.Clamp(goal.z, 57.25f, 73.8f);
            motor.Move(Vector3.ClampMagnitude(Vector3.ProjectOnPlane(goal - root.position, Vector3.up), 4.6f * Time.deltaTime)
                + Vector3.down * (2f * Time.deltaTime));
        }

        internal bool TryHit(Ray aim, float reach, int damage, out int applied)
        {
            applied = 0;
            if (Health <= 0) return false;
            Vector3 delta = root.position + Vector3.up * .64f - aim.origin;
            float along = Vector3.Dot(delta, aim.direction);
            float side = delta.sqrMagnitude - along * along;
            if (along <= 0f || side > .52f * .52f) return false;
            float distance = Mathf.Max(0f, along - Mathf.Sqrt(.52f * .52f - side));
            if (distance > reach || Physics.Raycast(aim, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                return false;
            applied = Mathf.Min(Health, damage);
            Health -= applied;
            if (Health > 0) EnemyHitReaction.Play(root, applied);
            if (Health == 0) Hide();
            return true;
        }
    }
}
