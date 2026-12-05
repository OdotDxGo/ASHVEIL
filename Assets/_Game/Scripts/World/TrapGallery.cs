using UnityEngine;

namespace ForgottenKhan
{
    public sealed class TrapGallery : MonoBehaviour
    {
        [SerializeField] private AssassinCombat player;
        [SerializeField] private Transform[] posts, panels;
        [SerializeField] private BoxCollider[] edges;
        [SerializeField] private Vector3[] pits;
        [SerializeField] private DungeonGoblin[] enemies;
        private float nextHit;
        public AssassinCombat Player => player;
        public bool Active
        {
            get
            {
                Vector3 p = transform.InverseTransformPoint(player.transform.position);
                return p.z >= 139 && p.z <= 160.3f && Mathf.Abs(p.x) < 6.3f && p.y > 0;
            }
        }

        public void Configure(AssassinCombat combat, Transform[] columns, Transform[] gates,
            BoxCollider[] hazards, Vector3[] holes, DungeonGoblin[] goblins)
        {
            player = combat; posts = columns; panels = gates; edges = hazards; pits = holes; enemies = goblins;
        }

        private void Start() => player.ConfigureTrapGallery(this);

        private void Update()
        {
            for (int i = 0; i < posts.Length; i++)
            {
                Vector3 p = posts[i].localPosition;
                p.x = Mathf.Sin(Time.time * 1.7f + i * 1.4f) * 3.5f;
                posts[i].localPosition = p;
                posts[i].localRotation = Quaternion.Euler(0, Time.time * 160, 0);
            }
            for (int i = 0; i < panels.Length; i++)
                panels[i].localRotation = Quaternion.Euler(0, (i == 0 ? 1 : -1) * Mathf.Lerp(15, 110, .5f + .5f * Mathf.Sin(Time.time * 1.8f + i * 2)), 0);
            if (!Active || Time.time < nextHit) return;
            Vector3 pWorld = player.transform.position;
            Vector3 local = transform.InverseTransformPoint(pWorld);
            foreach (var pit in pits)
                if (Mathf.Abs(local.x-pit.x)<.74f && Mathf.Abs(local.z-pit.z)<.69f && local.y<2.6f)
                {
                    player.GetComponent<AssassinMovement>().Respawn(transform.TransformPoint(new Vector3(0,3.75f,153.55f)), transform.rotation, false);
                    player.GetComponent<AssassinSurvival>().ReceiveHit(22);
                    nextHit = Time.time + 1;
                    return;
                }
            if (player.GetComponent<AssassinMovement>().IsInvulnerable) return;
            foreach (var edge in edges)
                if ((edge.ClosestPoint(pWorld+Vector3.up*.9f)-pWorld-Vector3.up*.9f).sqrMagnitude < .42f*.42f)
                {
                    player.ReceiveDragonHit(14,edge.transform.position,"Ловушка галереи");
                    nextHit=Time.time+.85f;
                    return;
                }
        }

        public bool TryStrike(Ray ray, float reach, int damage)
        {
            if (!Active) return false;
            foreach (var enemy in enemies)
            {
                if (enemy.Health <= 0) continue;
                Vector3 body = enemy.transform.position + Vector3.up;
                float distance = Vector3.Dot(body-ray.origin,ray.direction);
                if (distance < 0 || distance > reach || (ray.GetPoint(distance)-body).sqrMagnitude > .75f*.75f) continue;
                if (Physics.Linecast(ray.origin,body,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                player.ConfirmEnemyHit(enemy.TakeHit(damage));
                return true;
            }
            return false;
        }

        public bool IsInsideSpikePit(Vector3 worldPosition)
        {
            Vector3 local = transform.InverseTransformPoint(worldPosition);
            if (local.y >= 2.7f) return false;
            foreach (var pit in pits)
                if (Mathf.Abs(local.x-pit.x)<.82f && Mathf.Abs(local.z-pit.z)<.76f) return true;
            return false;
        }
    }
}
