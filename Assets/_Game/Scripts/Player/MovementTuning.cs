using UnityEngine;

namespace ForgottenKhan
{
    [CreateAssetMenu(menuName = "Forgotten Khan/Movement Tuning")]
    public sealed class MovementTuning : ScriptableObject
    {
        [Header("Camera")]
        [Min(0.01f)] public float lookSensitivity = 0.12f;

        [Header("Movement")]
        [Min(0.1f)] public float walkSpeed = 5f;
        [Min(0.1f)] public float sprintSpeed = 8.5f;
        [Min(0.1f)] public float groundAcceleration = 42f;
        [Min(0.1f)] public float airAcceleration = 15f;
        [Min(0.1f)] public float jumpHeight = 1.45f;
        [Min(0.1f)] public float gravity = 26f;

        [Header("Dash and air slam")]
        [Min(0.1f)] public float dashSpeed = 18f;
        [Range(0.2f, 0.3f)] public float dashDuration = 0.24f;
        [Min(0.1f)] public float slamSpeed = 23f;
        [Min(0f)] public float dashCost = 28f;
        [Min(0f)] public float slamCost = 18f;

        [Header("Slide")]
        [Min(0f)] public float slideCost = 12f;
        [Min(0.1f)] public float slideSpeed = 12f;
        [Min(0.1f)] public float slideDuration = 0.58f;

        [Header("Stamina")]
        [Min(1f)] public float maxStamina = 100f;
        [Min(0f)] public float sprintCostPerSecond = 23f;
        [Min(1f)] public float recoveryPerSecond = 30f;
        [Min(0f)] public float recoveryDelay = 0.65f;
        [Min(0f)] public float exhaustionDelay = 1.2f;
        [Range(0.01f, 1f)] public float exhaustionRecoveryFraction = 0.25f;
    }
}
