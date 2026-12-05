using UnityEngine;

namespace ForgottenKhan
{
    public sealed class Stamina : MonoBehaviour
    {
        [SerializeField] private MovementTuning tuning;
        private float recoveryAt;
        private float capacityBonus;

        public float Current { get; private set; }
        public float Capacity => tuning.maxStamina + capacityBonus;
        public float Fraction => Current / Capacity;
        public bool IsExhausted { get; private set; }
        public float DeniedAt { get; private set; } = float.NegativeInfinity;

        public void Configure(MovementTuning movementTuning) => tuning = movementTuning;

        private void Awake() => Refill();

        public void Refill()
        {
            Current = Capacity;
            IsExhausted = false;
            recoveryAt = 0f;
        }

        public void IncreaseCapacity(float amount)
        {
            capacityBonus += amount;
            Current += amount;
        }

        public bool TrySpend(float amount)
        {
            if (IsExhausted || Current < amount)
            {
                DeniedAt=Time.unscaledTime;
                return false;
            }

            Spend(amount);
            return true;
        }

        public bool TrySustain(float amount)
        {
            if (IsExhausted || Current <= 0f)
            {
                DeniedAt=Time.unscaledTime;
                return false;
            }

            Spend(amount);
            return !IsExhausted;
        }

        public void SprintFor(float seconds)
        {
            Spend(tuning.sprintCostPerSecond * seconds);
        }

        public void Recover()
        {
            if (Time.time < recoveryAt)
                return;

            Current = Mathf.MoveTowards(Current, Capacity, tuning.recoveryPerSecond * Time.deltaTime);
            if (IsExhausted && Fraction >= tuning.exhaustionRecoveryFraction)
                IsExhausted = false;
        }

        private void Spend(float amount)
        {
            if (amount <= 0f)
                return;

            Current = Mathf.Max(0f, Current - amount);
            IsExhausted = Current <= 0f;
            recoveryAt = Time.time + (IsExhausted ? tuning.exhaustionDelay : tuning.recoveryDelay);
        }
    }
}
