using UnityEngine;

namespace ForgottenKhan
{
    [CreateAssetMenu(menuName = "Forgotten Khan/Combat Tuning")]
    public sealed class CombatTuning : ScriptableObject
    {
        [System.Serializable]
        public struct Attack
        {
            public string label;
            [Min(0f)] public float cost;
            [Min(0f)] public float windup;
            [Min(0f)] public float recovery;
            [Min(0f)] public float reach;
            [Min(1)] public int damage;

            public Attack(string label, float cost, float windup, float recovery, float reach, int damage)
            {
                this.label = label;
                this.cost = cost;
                this.windup = windup;
                this.recovery = recovery;
                this.reach = reach;
                this.damage = damage;
            }
        }

        public Attack light = new("Лёгкая атака", 14f, 0.12f, 0.25f, 2.25f, 22);
        public Attack heavy = new("Тяжёлая атака", 32f, 0.36f, 0.55f, 2.6f, 45);

        [Header("Backstab")]
        public Attack backstab = new("Удар в спину", 24f, 0.18f, 0.48f, 1.7f, 65);
        [Range(5f, 89f)] public float backstabHalfAngle = 50f;

        [Header("Parry and riposte")]
        [Min(0f)] public float parryCost = 12f;
        [Min(0.05f)] public float parryWindow = 0.22f;
        [Min(0f)] public float parryRecovery = 0.26f;
        [Min(0.1f)] public float riposteWindow = 1.15f;
        [Min(1)] public int riposteDamage = 50;

        [Header("Assassin poise")]
        [Min(1f)] public float maxPoise = 100f;
        [Min(0f)] public float poiseRecoveryDelay = 3.2f;
        [Min(1f)] public float poiseRecoveryPerSecond = 36f;
        [Min(0.01f)] public float hitStagger = 0.25f;
        [Min(0.01f)] public float poiseBreakStagger = 0.8f;

        [Header("Training dummy")]
        [Min(0.1f)] public float dummyReach = 2f;
        [Min(0.1f)] public float dummyWindup = 1.1f;
        [Min(0.1f)] public float dummyRecovery = 1.8f;
        [Range(5f, 89f)] public float dummyStrikeHalfAngle = 75f;
        [Min(1f)] public float dummyPoiseDamage = 40f;
    }
}
