using UnityEngine;

namespace ForgottenKhan
{
    public sealed class GripFall : MonoBehaviour
    {
        private CharacterController body;
        private float velocity;

        public void Begin()
        {
            body = GetComponent<CharacterController>();
            velocity = 0f;
            enabled = true;
        }

        private void LateUpdate()
        {
            if (!body || !body.enabled)
            {
                enabled = false;
                return;
            }

            velocity -= 21f * Time.deltaTime;
            var contact = body.Move(Vector3.up * velocity * Time.deltaTime);
            if (TryGetComponent<DungeonGoblin>(out var goblin) && goblin.InSpikePit)
            {
                goblin.TakeHit(goblin.Health);
                enabled = false;
            }
            else if ((contact & CollisionFlags.Below) != 0)
                enabled = false;
        }
    }
}
