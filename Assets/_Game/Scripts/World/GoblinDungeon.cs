using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class GoblinDungeon : MonoBehaviour
    {
        public const float OriginX=-120f;
        [SerializeField] private AssassinCombat player;
        [SerializeField] private Transform entranceBarrier,exitBars,merchant;
        [SerializeField] private Material coinMaterial;
        [SerializeField] private Bounds[] rooms;
        [SerializeField] private DungeonGoblin[] goblins;
        private readonly List<Transform> coins=new();
        private readonly HashSet<int> awakened=new();
        private AssassinMovement movement;
        private bool shopping;
        private string notice="";
        private float noticeUntil,transitionUntil;
        private bool scanFinished;
        private float scanStart=-1;
        private ArchitectGuide architect;
        private GUIStyle hintTitle, hintText;
        public AssassinCombat Player=>player;
        public AssassinSurvival Survival{get;private set;}
        public bool Completed{get;private set;}
        public bool Inside=>player && player.transform.position.x<OriginX+26 && player.transform.position.x>OriginX-26;
        public int Coins{get;private set;}
        public int Remaining{get{int n=0;foreach(var g in goblins)if(g.Health>0)n++;return n;}}
        public IEnumerable<DungeonGoblin> Enemies=>goblins;
        public Vector3 Entry=>new(OriginX,.045f,3.5f);
        public Vector3 MerchantPoint=>merchant.position;
        public Vector3 NextEnemyPoint(Vector3 from)
        {
            Vector3 point = Entry;
            float closest = float.PositiveInfinity;
            foreach (var goblin in goblins)
            {
                if (goblin.Health <= 0) continue;
                float distance = (goblin.transform.position - from).sqrMagnitude;
                if (distance >= closest) continue;
                closest = distance;
                point = goblin.transform.position + Vector3.up * 1.2f;
            }
            return point;
        }
        public void Configure(AssassinCombat combat,Transform barrier,Transform bars,Transform shop,Material gold,Bounds[] areas,DungeonGoblin[] enemies)
        {player=combat;entranceBarrier=barrier;exitBars=bars;merchant=shop;coinMaterial=gold;rooms=areas;goblins=enemies;}
        private void Start()
        {
            Survival=player.GetComponent<AssassinSurvival>();movement=player.GetComponent<AssassinMovement>();
            player.Overlay?.Track(merchant, 2.12f, () => "Торговец");
            player.ConfigureGoblinDungeon(this);architect=FindFirstObjectByType<ArchitectGuide>();
        }
        private void Update()
        {
            if(Survival.ResolvingDeath || Cursor.lockState!=CursorLockMode.Locked)return;
            Advance();
        }
        private void Advance()
        {
            Vector3 pos=player.transform.position;
            if(!Inside)
            {
                shopping=false;
                if(!Completed && player.Target.Health<=0 && Mathf.Abs(pos.x)<12 && pos.z>32.7f && pos.z<47 && Time.time>transitionUntil)
                    Enter();
                return;
            }
            if(!scanFinished)
            {
                if(scanStart<0)scanStart=Time.time;
                if(architect)architect.ShowScan(new Vector3(OriginX,2.1f,7),Mathf.Clamp01((Time.time-scanStart)/4));
                if(Time.time-scanStart>=4){scanFinished=true;if(architect)architect.EndScan();}
            }
            for(int i=0;i<rooms.Length;i++)if(rooms[i].Contains(pos))awakened.Add(i);
            CollectCoins();
            if(exitBars.gameObject.activeSelf && Remaining==0)exitBars.gameObject.SetActive(false);
            if(pos.z<2.5f && Time.time>transitionUntil)Leave(false);
            if(pos.z>43 && Remaining==0 && Time.time>transitionUntil)Leave(true);
            bool near=Vector3.Distance(pos,merchant.position)<3.1f;
            if(!near)shopping=false;
            var key=Keyboard.current;
            if(near && key?.fKey.wasPressedThisFrame==true){shopping=!shopping;GameJamPolish.For(player)?.ButtonSound();}
            if(shopping && key?.digit1Key.wasPressedThisFrame==true){GameJamPolish.For(player)?.ButtonSound();BuyHealth();}
            if(shopping && key?.digit2Key.wasPressedThisFrame==true){GameJamPolish.For(player)?.ButtonSound();BuyDamage();}
        }
        public void Enter()
        {
            if(Completed || player.Target.Health>0)return;
            movement.Respawn(Entry,Quaternion.identity,false);transitionUntil=Time.time+1;
            scanStart=-1;scanFinished=false;shopping=false;
        }
        private void Leave(bool finished)
        {
            if(architect)architect.EndScan();
            Completed|=finished; shopping=false;
            if(Completed)entranceBarrier.gameObject.SetActive(false);
            movement.Respawn(finished?new Vector3(1.65f,.045f,36.5f):new Vector3(0,.045f,31.9f),finished?Quaternion.identity:Quaternion.Euler(0,180,0),false);
            transitionUntil=Time.time+1;
        }
        public bool RoomActive(int room)=>Inside && scanFinished && awakened.Contains(room);
        public Vector3 ClampToRoom(int room,Vector3 p)
        {var b=rooms[room];p.x=Mathf.Clamp(p.x,b.min.x+.7f,b.max.x-.7f);p.z=Mathf.Clamp(p.z,b.min.z+.7f,b.max.z-.7f);return p;}
        public void DropCoin(Vector3 at)
        {
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cylinder);obj.name="Goblin coin +1";
            Destroy(obj.GetComponent<Collider>());obj.transform.SetParent(transform,true);
            obj.transform.position=new Vector3(at.x,.52f,at.z);obj.transform.localScale=new Vector3(.30f,.035f,.30f);
            obj.transform.rotation=Quaternion.Euler(90,0,0);obj.GetComponent<Renderer>().sharedMaterial=coinMaterial;
            coins.Add(obj.transform);
        }
        private void CollectCoins()
        {
            for(int i=coins.Count-1;i>=0;i--)
            {
                var c=coins[i];c.Rotate(Vector3.up,60*Time.deltaTime,Space.World);
                var at=c.position;at.y=.48f+.06f*Mathf.Sin(Time.time*2+c.GetInstanceID());c.position=at;
                if((Vector3.ProjectOnPlane(c.position-player.transform.position,Vector3.up)).sqrMagnitude>1.1f*1.1f)continue;
                Coins++;Destroy(c.gameObject);coins.RemoveAt(i);Say("Монета подобрана · +1");GameJamPolish.For(player)?.GoldSound();
            }
        }
        public bool BuyHealth()
        {
            if(!Inside || Vector3.Distance(player.transform.position,merchant.position)>3.1f || Coins<2 || Survival.Health>=Survival.MaxHealth)
            {Say("Нужно 2 монеты и неполное здоровье");return false;}
            if(!Survival.RestoreMerchantHealth(35))return false;
            Coins-=2;Say("Лечение · +35 HP");return true;
        }
        public bool BuyDamage()
        {
            if(!Inside || Vector3.Distance(player.transform.position,merchant.position)>3.1f || Coins<3){Say("Нужно 3 монеты");return false;}
            Coins-=3;Survival.AddMerchantDamage();Say("Оружие усилено · +1 к урону");return true;
        }
        private void Say(string value){notice=value;noticeUntil=Time.time+2;}
        public bool TryStrike(Ray ray,float reach,int damage,out string message)
        {
            message="";if(!Inside)return false;
            DungeonGoblin nearest=null;float distance=reach+.4f;
            foreach(var g in goblins)
            {
                if(g.Health<=0)continue;
                Vector3 chest=g.transform.position+Vector3.up;
                float along=Vector3.Dot(chest-ray.origin,ray.direction);
                if(along<0 || along>distance || (ray.GetPoint(along)-chest).sqrMagnitude>.85f*.85f)continue;
                if(Physics.Linecast(ray.origin,chest,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                nearest=g;distance=along;
            }
            if(!nearest)return false;
            int dealt=nearest.TakeHit(damage);player.ReportEnemyDamage(dealt);
            message=nearest.Health==0?$"{nearest.DisplayName} повержен · подбери монету":$"{nearest.DisplayName} · −{dealt} HP";return true;
        }
        public void Slam(Vector3 origin)
        {
            if(!Inside)return;
            foreach(var g in goblins)
            {
                if(g.Health<=0 || Vector3.Distance(g.transform.position,origin)>2.75f || Physics.Linecast(origin+Vector3.up*.3f,g.transform.position+Vector3.up,Physics.DefaultRaycastLayers))continue;
                player.ReportEnemyDamage(g.TakeHit(30));
                if(g.Health>0)(g.GetComponent<SlamLift>()??g.gameObject.AddComponent<SlamLift>()).Launch();
            }
        }
        private void OnGUI()
        {
            if (!Inside || Survival == null || Survival.ResolvingDeath || Cursor.lockState != CursorLockMode.Locked
                || Event.current.type != EventType.Repaint) return;
            float scale = AshHudStyle.Scale;
            bool near=Vector3.Distance(player.transform.position,merchant.position)<3.1f;
            string body=shopping?"[1] Лечение +35 HP — 2 монеты\n[2] Урон оружия +1 — 3 монеты\n[F] Закрыть лавку":near?"Торговец · нажми F\nЛечение и усиление оружия за монеты":!scanFinished?"Убивай гоблинов, чтобы заработать монеты.\nПодбирай их: у выхода обменяешь на здоровье или урон.":Remaining>0?$"Зачисти комнаты: осталось врагов — {Remaining}.\nПроверь оба боковых прохода в центральном зале.":"Путь открыт. Торговец ждёт в дальней комнате.\nЗа его лавкой — выход к Dark Magician.";
            string message = Time.time < noticeUntil ? notice : body;
            float width = Mathf.Min(525f * scale, Screen.width * .51f);
            float portrait = near ? 0f : 71f * scale;
            float textWidth = width - portrait - 28f * scale;
            hintTitle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, normal = { textColor = AshHudStyle.Gold } };
            hintText ??= new GUIStyle(GUI.skin.label) { wordWrap = true, normal = { textColor = AshHudStyle.Text } };
            hintTitle.fontSize = Mathf.RoundToInt(16f * scale);
            hintText.fontSize = Mathf.RoundToInt(19f * scale);
            string label = $"{(near ? "ТОРГОВЕЦ" : "АРХИТЕКТОР")}  ·  МОНЕТЫ {Coins}";
            hintTitle.wordWrap = true;
            float titleHeight = hintTitle.CalcHeight(new GUIContent(label), textWidth);
            float textHeight = hintText.CalcHeight(new GUIContent(message), textWidth);
            var rect = new Rect(16f * scale, Mathf.Max(117f, 140f * scale), width,
                Mathf.Max(86f * scale, titleHeight + textHeight + 25f * scale));
            AshHudStyle.Panel(rect, scale);
            if (!near)
                AshHudStyle.Portrait(new Rect(rect.x + 5f * scale, rect.y + 7f * scale, portrait, rect.height - 14f * scale));
            float x = rect.x + portrait + 14f * scale;
            float y = rect.y + 9f * scale;
            GUI.Label(new Rect(x, y, textWidth, titleHeight), label, hintTitle);
            GUI.Label(new Rect(x, y + titleHeight + 4f * scale, textWidth, textHeight), message, hintText);
        }
    }
}
