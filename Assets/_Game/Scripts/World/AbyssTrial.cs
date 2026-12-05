using UnityEngine;

namespace ForgottenKhan
{
    public sealed class AbyssTrial : MonoBehaviour
    {
        [SerializeField] private AssassinSurvival player;
        [SerializeField] private FoundryEncounter keeper;
        [SerializeField] private Transform gate;
        [SerializeField] private Transform[] pendulums;
        [SerializeField] private BoxCollider[] blades;
        [SerializeField] private Transform[] crumbling;
        [SerializeField] private Collider slamSeal;
        private AssassinMovement movement;
        private CharacterController controller;
        private float[] collapseAt;
        private float[] restoreAt;
        private Vector3[] rest;
        private float nextDamage;
        private GUIStyle detail,title;
        private int checkpoint;
        private bool sealOpened;
        private bool completed;
        public static Vector3 PositionOnRoute(Vector3 point)
        {
            if(point.z<110f) return point;
            if(point.z<=127.1f) return new Vector3(3f+point.z-110f,point.y,110f-point.x);
            if(point.z<=139.1f) return new Vector3(20.1f+point.x,point.y,110f+point.z-127.1f);
            return new Vector3(20.1f+point.z-139.1f,point.y,122f-point.x);
        }

        public static bool OnSlamPlate(Vector3 feet)
        {
            Vector3 center=PositionOnRoute(new Vector3(0,0,162.8f));
            return Mathf.Abs(feet.x-center.x)<=1.2f && Mathf.Abs(feet.z-center.z)<=1.2f && Mathf.Abs(feet.y)<.85f;
        }

        public const float BounceHeight=6.4f;
        public static bool OnBounceDais(Vector3 feet)
        {
            Vector3 start=PositionOnRoute(new Vector3(0,0,160.3f));
            Vector3 end=PositionOnRoute(new Vector3(0,0,165.1f));
            return feet.x>=start.x-.08f && feet.x<=end.x+.08f && Mathf.Abs(feet.z-start.z)<=2.65f && Mathf.Abs(feet.y)<.85f;
        }

        private static float ProgressAt(Vector3 point)
        {
            float nearest=float.PositiveInfinity;
            float progress=103.6f;
            float[] breaks={103.6f,110f,127.1f,139.1f,198.1f};
            Vector2 pos=new(point.x,point.z);
            for(int i=0;i<breaks.Length-1;i++)
            {
                Vector3 a=PositionOnRoute(new Vector3(0,0,breaks[i]));
                Vector3 b=PositionOnRoute(new Vector3(0,0,breaks[i+1]));
                Vector2 start=new(a.x,a.z), delta=new(b.x-a.x,b.z-a.z);
                float t=Mathf.Clamp01(Vector2.Dot(pos-start,delta)/delta.sqrMagnitude);
                float d=(pos-start-delta*t).sqrMagnitude;
                if(d<nearest){nearest=d;progress=Mathf.Lerp(breaks[i],breaks[i+1],t);}
            }
            return progress;
        }

        private static readonly Vector3[] Stations =
        {
            new(0,-2.56f,107f),new(0,-2.56f,123f),new(0,3.74f,137f),
            new(0,3.74f,159f),new(0,3.74f,171.2f)
        };

        public void Configure(AssassinSurvival target,FoundryEncounter boss,Transform door,
            Transform[] swinging,BoxCollider[] edges,Transform[] tiles,Collider seal)
        {
            player=target;keeper=boss;gate=door;pendulums=swinging;blades=edges;crumbling=tiles;slamSeal=seal;
        }

        private void Awake()
        {
            movement=player.GetComponent<AssassinMovement>();
            controller=player.GetComponent<CharacterController>();
            collapseAt=new float[crumbling.Length];
            restoreAt=new float[crumbling.Length];
            rest=new Vector3[crumbling.Length];
            for(int i=0;i<rest.Length;i++) rest[i]=crumbling[i].position;
        }

        private void Update()
        {
            if(keeper.Won && gate.gameObject.activeSelf) gate.gameObject.SetActive(false);
            if(!keeper.Won || player.ResolvingDeath) return;
            Vector3 point=player.transform.position;
            if(point.z<104f || point.x>79f) return;
            float route=ProgressAt(point);
            if(route<105f) return;
            if(point.y < -8.4f)
            {
                Vector3 station=Stations[checkpoint];
                Quaternion facing=Quaternion.Euler(0,station.z>110f && station.z<127.1f || station.z>139.1f ? 90f : 0f,0);
                movement.Respawn(PositionOnRoute(station),facing,false);
                player.ReceiveHit(12);
                ResetTiles();
                return;
            }
            if(controller.isGrounded)
            {
                for(int i=checkpoint+1;i<Stations.Length;i++)
                {
                    Vector3 station=PositionOnRoute(Stations[i]);
                    if(Mathf.Abs(point.y-station.y)<.45f && Mathf.Abs(point.z-station.z)<1.25f && Mathf.Abs(point.x-station.x)<2.5f)
                        checkpoint=i;
                }
            }
            if(!sealOpened && Time.time-movement.LastPlateBounceTime<.25f)
            {
                sealOpened=true;
                slamSeal.gameObject.SetActive(false);
            }
            for(int i=0;i<pendulums.Length;i++)
            {
                pendulums[i].localRotation=Quaternion.Euler(0,0,Mathf.Sin(Time.time*Mathf.PI*2/3.4f+i*1.7f)*67f);
                if(Time.time>=nextDamage && blades[i].bounds.Intersects(controller.bounds))
                {
                    // ClosestPoint checks the actual rotating blade instead of just its world bounds.
                    Vector3 body=point+Vector3.up*.9f;
                    if((blades[i].ClosestPoint(body)-body).sqrMagnitude<.65f*.65f && !movement.IsInvulnerable)
                    {
                        nextDamage=Time.time+.9f;
                        player.ReceiveHit(14);
                    }
                }
            }
            AdvanceTiles(point,controller.isGrounded,Time.time);
            completed |= route>193f && Mathf.Abs(point.y-3.7f)<.7f;
        }

        private void AdvanceTiles(Vector3 point,bool grounded,float now)
        {
            for(int i=0;i<crumbling.Length;i++)
            {
                var tile=crumbling[i];
                if(!tile.gameObject.activeSelf)
                {
                    if(now>=restoreAt[i]) {tile.gameObject.SetActive(true);tile.position=rest[i];collapseAt[i]=0;}
                    continue;
                }
                Vector3 offset=point-rest[i];
                if(collapseAt[i]==0 && grounded && Mathf.Abs(offset.x)<1.12f && Mathf.Abs(offset.z)<1.10f && Mathf.Abs(offset.y-.36f)<.4f)
                    collapseAt[i]=now+.65f;
                if(collapseAt[i]>0)
                {
                    float elapsed=now-collapseAt[i];
                    if(elapsed>=0)
                    {
                        tile.position=rest[i]+Vector3.down*(elapsed*elapsed*18f);
                        if(elapsed>.65f){ tile.gameObject.SetActive(false);restoreAt[i]=now+2.2f; }
                    }
                    else tile.position=rest[i]+Vector3.right*Mathf.Sin(now*48f)*.025f;
                }
            }
        }

        private void ResetTiles()
        {
            for(int i=0;i<crumbling.Length;i++)
            {
                crumbling[i].gameObject.SetActive(true);
                crumbling[i].position=rest[i];
                collapseAt[i]=restoreAt[i]=0;
            }
        }

        public bool Completed => completed;

        public bool TryGetObjective(Vector3 point, out string heading, out string action, out Vector3 waypoint)
        {
            heading = action = "";
            waypoint = Vector3.zero;
            if (point.x >= 79f || point.z < 104f || !keeper.Won) return false;
            float z = ProgressAt(point);
            if (z < 105f) return false;
            if(z<121){heading="Разлом";action=z<111?"Поверни направо к двум плитам. Прыжок и Q — через разлом.":"Пробел и Q вперёд — перепрыгни две платформы.";}
            else if(z<139){heading="Подъём над Бездной";action="Поверни налево. Прыгай вперёд по ступеням — Пробел.";}
            else if(z<149){heading="Шипастые столбы";action="Пережди столб на каменной площадке. Q — рывок через рельс.";}
            else if(z<154){heading="Поворотные панели";action="Следи за размахом и проходи, когда панель отвернётся.";}
            else if(z<160.3f){heading="Открытые ямы";action="Удерживай E на гоблине в пределах 5 м. Наведи его над ямой и отпусти E.";}
            else if(z<170){heading="Пружинная печать";action=sealOpened?"Печать подбрасывает автоматически. Держи вперёд к верхнему уступу.":"Прыгни вниз на платформу. Она сама подбросит тебя вверх — удерживай вперёд.";}
            else if(!completed){heading="Падающий мост";action="Не стой на плитах. Прыгай или используй Q к следующей.";}
            else {heading="Испытание пройдено";action="Ты достиг ворот следующего данжа.";}
            Vector3 target = z < 121f ? new Vector3(0,-1.5f,121f)
                : z < 139f ? new Vector3(0,4.55f,138f)
                : z < 149f ? new Vector3(0,4.55f,149f)
                : z < 154f ? new Vector3(0,4.55f,154f)
                : z < 160.3f ? new Vector3(0,4.55f,160.6f)
                : z < 170f ? new Vector3(0,sealOpened ? 4.5f : .4f,sealOpened ? 170f : 162.8f)
                : new Vector3(0,4.5f,194f);
            waypoint = PositionOnRoute(target);
            return true;
        }

        private void OnGUI()
        {
            if (player.ResolvingDeath || Cursor.lockState != CursorLockMode.Locked || Event.current.type != EventType.Repaint
                || !TryGetObjective(player.transform.position, out _, out string action, out _)) return;
            float scale = AshHudStyle.Scale;
            float width = Mathf.Min(510f * scale, Screen.width * .53f);
            float portraitWidth = 65f * scale;
            float textWidth = width - portraitWidth - 23f * scale;
            title ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, normal = { textColor = AshHudStyle.Gold } };
            detail ??= new GUIStyle(GUI.skin.label) { wordWrap = true, normal = { textColor = AshHudStyle.Text } };
            title.fontSize = Mathf.RoundToInt(16f * scale);
            detail.fontSize = Mathf.RoundToInt(19f * scale);
            float bodyHeight = detail.CalcHeight(new GUIContent(action), textWidth);
            var frame = new Rect(17f * scale, Mathf.Max(133f, 156f * scale), width,
                Mathf.Max(80f * scale, 39f * scale + bodyHeight));
            AshHudStyle.Panel(frame, scale);
            AshHudStyle.Portrait(new Rect(frame.x + 4f * scale, frame.y + 6f * scale, portraitWidth, frame.height - 12f * scale));
            float x = frame.x + portraitWidth + 9f * scale;
            GUI.Label(new Rect(x, frame.y + 8f * scale, textWidth, 22f * scale), "АРХИТЕКТОР", title);
            GUI.Label(new Rect(x, frame.y + 30f * scale, textWidth, bodyHeight), action, detail);
        }
    }
}
