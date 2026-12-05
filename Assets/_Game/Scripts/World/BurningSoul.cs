using UnityEngine;

namespace ForgottenKhan
{
    public sealed class BurningSoul : MonoBehaviour
    {
        private AssassinSurvival owner;
        private Vector3 origin;
        private float born;
        private int health;

        public static void Drop(AssassinSurvival player, Vector3 position, Material fire, int healing)
        {
            if (player == null || fire == null) return;
            var soul = new GameObject("Горящая душа",typeof(BurningSoul),typeof(FoundryFireballVisual));
            soul.layer=2;
            soul.transform.position=position+Vector3.up*.7f;
            var pickup=soul.GetComponent<BurningSoul>();
            pickup.owner=player;
            pickup.origin=soul.transform.position;
            pickup.born=Time.time;
            pickup.health=healing;
            soul.GetComponent<FoundryFireballVisual>().Configure(fire,Vector3.up,.36f,false,false);
            Destroy(soul,22f);
        }

        private void Update()
        {
            if (owner==null) { Destroy(gameObject); return; }
            if (owner.ResolvingDeath) return;
            Vector3 destination=owner.transform.position+Vector3.up*.85f;
            float age=Time.time-born;
            bool reachable=!Physics.Linecast(transform.position,destination,out var obstacle,~(1<<2),QueryTriggerInteraction.Ignore) || obstacle.transform.IsChildOf(owner.transform);
            if (reachable && owner.Health < owner.MaxHealth && age>.18f && Vector3.Distance(destination,transform.position)<2.2f)
                transform.position=Vector3.MoveTowards(transform.position,destination,Time.deltaTime*9f);
            else transform.position=origin+Vector3.up*(.12f+.14f*Mathf.Sin(age*4f));
            if (reachable && Vector3.Distance(destination,transform.position)<.55f && owner.TryAbsorbSoul(health))
                Destroy(gameObject);
        }
    }
}
