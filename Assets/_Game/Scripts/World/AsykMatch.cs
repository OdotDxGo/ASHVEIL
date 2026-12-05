using UnityEngine;

namespace ForgottenKhan
{
    internal sealed class AsykMatch
    {
        private const int Throws = 3;
        private const float FlightTime = .46f;
        internal const float HitWindow = .10f;
        internal int Shots { get; private set; }
        internal int Hits { get; private set; }
        internal int Discount { get; private set; }
        internal bool Started { get; private set; }
        internal bool Finished => Shots == Throws && !InFlight;
        internal bool InFlight { get; private set; }
        internal bool LastHit { get; private set; }
        internal float LastAim { get; private set; }
        private float startedAt;
        private float thrownAt;

        internal float Marker(float now) => Mathf.PingPong((now - startedAt) * 1.14f, 1f);
        internal float Flight(float now) => Mathf.Clamp01((now - thrownAt) / FlightTime);
        internal int Price(int original) => (original * (100 - Discount) + 99) / 100;
        internal void ConsumeDiscount() => Discount = 0;

        internal void PlayOrThrow(float now)
        {
            if (!Started)
            {
                Started = true;
                startedAt = now;
                return;
            }

            if (Finished || InFlight)
                return;

            LastAim = Marker(now);
            LastHit = Mathf.Abs(LastAim - .5f) <= HitWindow;
            thrownAt = now;
            Shots++;
            InFlight = true;
        }

        internal void Update(float now)
        {
            if (!InFlight || Flight(now) < 1f)
                return;

            InFlight = false;
            if (LastHit) Hits++;
            if (!Finished) return;
            Discount = Hits switch { 1 => 10, 2 => 25, 3 => 50, _ => 0 };
        }
    }
}
