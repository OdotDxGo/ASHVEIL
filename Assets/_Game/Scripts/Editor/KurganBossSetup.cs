using UnityEngine;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static void BuildBossDetails(AssassinCombat assassin)
        {
            var arena = GameObject.Find("06 - Altyn Zhauynger arena").transform;
            var bone = GetMaterial("Skeleton bone", new Color(.76f, .69f, .53f));
            var iron = GetMaterial("Goblin iron", new Color(.57f, .58f, .61f));
            var gold = GetMaterial("Kurgan bronze", new Color(.62f, .36f, .16f));
            var boss = new GameObject("Altyn Zhauynger", typeof(AltynZhauynger));
            boss.transform.SetParent(arena, false);
            boss.transform.SetLocalPositionAndRotation(new Vector3(0, -2.96f, 69.6f), Quaternion.Euler(0, 180, 0));
            var summons = new SkeletonWarrior[2];
            for (int i = 0; i < summons.Length; i++)
            {
                var guard = new GameObject($"Summoned guard {i + 1}", typeof(SkeletonWarrior));
                guard.transform.SetParent(arena, false);
                guard.transform.SetLocalPositionAndRotation(new Vector3(i == 0 ? -3.65f : 3.65f, -2.96f, 66.1f),
                    Quaternion.Euler(0, 180, 0));
                summons[i] = guard.GetComponent<SkeletonWarrior>();
                summons[i].Configure(assassin, bone, iron, true);
                guard.SetActive(false);
            }

            boss.GetComponent<AltynZhauynger>().Configure(assassin, summons, gold);
        }
    }
}
