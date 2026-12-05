using UnityEngine;

namespace ForgottenKhan
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class DungeonGoblin : MonoBehaviour
    {
        [SerializeField] private GoblinDungeon dungeon;
        [SerializeField] private int room;
        [SerializeField] private Sprite[] idle, walk, attack;
        [SerializeField] private Material paper;
        private CharacterController motor;
        private SpriteRenderer art;
        [SerializeField] private TextAsset yaranzoData;
        private VertexMotionMesh motion;
        private float defeatedAt;
        [SerializeField] private TrapGallery gallery;
        public void ConfigureGallery(TrapGallery owner) => gallery=owner;
        private AssassinCombat Opponent => gallery ? gallery.Player : dungeon.Player;
        public bool IsYaranzo => yaranzoData != null;
        public string DisplayName => IsYaranzo ? "Yaranzo" : "Гоблин";
        private float Windup => IsYaranzo ? 1.05f : .7f;
        public void ConfigureYaranzo(TextAsset data) => yaranzoData = data;
        private float strikeAt, readyAt, staggerUntil;
        private Vector3 attackDirection;
        private bool walking;
        public int Health { get; private set; } = 32;
        public int Room => room;
        public void Configure(GoblinDungeon owner,int index,Sprite[] still,Sprite[] moving,Sprite[] attacking,Material material)
        { dungeon=owner; room=index; idle=still; walk=moving; attack=attacking; paper=material; }
        private void Start()
        {
            motor=GetComponent<CharacterController>();
            Opponent.Overlay?.Track(transform, IsYaranzo ? 2.48f : 1.94f, () => Health > 0 ? DisplayName : null);
            if (IsYaranzo)
            {
                Health = 54;
                return;
            }
            art=new GameObject("Goblin animated art",typeof(SpriteRenderer)).GetComponent<SpriteRenderer>();
            art.transform.SetParent(transform,false); art.sharedMaterial=paper;
            SetFrame(idle[0]);
        }
        public bool InSpikePit => gallery && gallery.IsInsideSpikePit(transform.position);

        private void Update()
        {
            if(Health<=0 || Time.timeScale<=0)return;
            if((gallery ? !gallery.Active : !dungeon.Inside) || Opponent.GetComponent<AssassinSurvival>().ResolvingDeath || Cursor.lockState!=CursorLockMode.Locked)return;
            Tick(Time.deltaTime);
        }
        private void Tick(float dt)
        {
            walking=false;
            if(gallery ? !gallery.Active : !dungeon.RoomActive(room))return;
            var player=Opponent;
            if(GetComponent<GripFall>()?.enabled == true || player.IsPulling(transform) || GetComponent<SlamLift>()?.Airborne==true || Time.time<staggerUntil)return;
            Vector3 offset=Vector3.ProjectOnPlane(player.transform.position-transform.position,Vector3.up);
            if(strikeAt>0)
            {
                if(Time.time>=strikeAt)
                {
                    strikeAt=0;readyAt=Time.time+1.25f;
                    if(offset.sqrMagnitude<2.0f*2.0f && Vector3.Dot(offset.normalized,attackDirection)>.55f && Visible())player.ReceiveDragonHit(IsYaranzo ? 14 : 9, transform.position, IsYaranzo ? "Удар Yaranzo" : "Дубина гоблина");
                }
                return;
            }
            if(Time.time<readyAt)return;
            if(offset.sqrMagnitude<1.65f*1.65f && Visible())
            {
                attackDirection=offset.normalized;
                if(attackDirection.sqrMagnitude>.001f)transform.rotation=Quaternion.LookRotation(-attackDirection);
                strikeAt=Time.time+Windup;return;
            }
            // Move only within the room; furniture remains solid and blocks attacks.
            if(!Visible())return;
            Vector3 goal=player.transform.position;
            if(gallery)
            {
                Vector3 local=gallery.transform.InverseTransformPoint(goal);
                local.z=Mathf.Clamp(local.z,154.2f,159.8f);
                goal=gallery.transform.TransformPoint(local);
            }
            else goal=dungeon.ClampToRoom(room,goal);
            Vector3 step=Vector3.ProjectOnPlane(goal-transform.position,Vector3.up);
            if(step.sqrMagnitude<.08f)return;
            var before=transform.position;
            motor.Move(Vector3.ClampMagnitude(step,1.15f*dt)+Vector3.down*2*dt);
            walking=(transform.position-before).sqrMagnitude>.00001f;
            if (gallery && gallery.transform.InverseTransformPoint(transform.position).y < 2.6f)
                TakeHit(Health);
        }
        private bool Visible()=>!Physics.Linecast(transform.position+Vector3.up,Opponent.Aim.position,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(Opponent.transform);
        private void LateUpdate()
        {
            if (IsYaranzo)
            {
                AnimateYaranzo();
                return;
            }
            if(!art || Health<=0)return;
            Vector3 away=Vector3.ProjectOnPlane(transform.position-Opponent.Aim.position,Vector3.up);
            // SpriteRenderer's visible face is local -Z. Billboard every pose,
            // even during the attack; attackDirection still controls hit logic.
            if(away.sqrMagnitude>.001f)art.transform.rotation=Quaternion.LookRotation(away,Vector3.up);
            if (Opponent.IsPulling(transform))
            {
                strikeAt = 0;
                SetFrame(idle[0]);
                return;
            }
            Sprite frame;
            if(strikeAt>0)frame=attack[Mathf.Clamp((int)((1-(strikeAt-Time.time)/.7f)*8),0,7)];
            else if(Time.time<readyAt && readyAt-Time.time>.95f)frame=attack[8+(readyAt-Time.time<1.1f?1:0)];
            else {var frames=walking?walk:idle;frame=frames[(int)(Time.time/(walking?.17f:.22f))%frames.Length];}
            SetFrame(frame);
        }
        private void AnimateYaranzo()
        {
            if (!dungeon.Inside || !dungeon.RoomActive(room)) return;
            if (Health == 0 && Time.time - defeatedAt > 2.8f)
            {
                GetComponent<MeshRenderer>().enabled = false;
                return;
            }
            if (motion == null)
            {
                motion = new VertexMotionMesh(yaranzoData, "Yaranzo animated mesh");
                GetComponent<MeshFilter>().sharedMesh = motion.Mesh;
                GetComponent<MeshRenderer>().enabled = true;
            }
            Vector3 away = Vector3.ProjectOnPlane(transform.position - dungeon.Player.transform.position, Vector3.up);
            if (Health > 0 && strikeAt == 0 && Time.time>=readyAt && away.sqrMagnitude > .001f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,Quaternion.LookRotation(away),120f*Time.deltaTime);
            if (Health == 0) motion.SetPose(4, (Time.time - defeatedAt) / 2.8f);
            else if (Time.time < staggerUntil) motion.SetPose(3, 1 - (staggerUntil - Time.time) / .36f);
            else if (strikeAt > 0) motion.SetPose(1, .58f * (1 - (strikeAt - Time.time) / Windup));
            else if (Time.time < readyAt) motion.SetPose(1, Mathf.Lerp(.58f, 1, 1 - (readyAt - Time.time) / 1.25f));
            else motion.SetPose(0, Mathf.Repeat(Time.time / motion.Duration(0), 1));
        }

        private void OnDestroy()
        {
            if (motion != null) Destroy(motion.Mesh);
        }

        private void SetFrame(Sprite frame){art.sprite=frame;art.transform.localScale=Vector3.one*(1.68f/frame.rect.height*frame.pixelsPerUnit);}
        public int TakeHit(int damage)
        {
            if(Health<=0)return 0;
            int taken=Mathf.Min(Health,Mathf.Max(0,damage));Health-=taken;
            if (Health > 0) EnemyHitReaction.Play(transform, taken);
            strikeAt=0;staggerUntil=Time.time+.36f;
            if(Health==0)
            {
                motor.enabled = false;
                if (art) art.enabled = false;
                defeatedAt = Time.time;
                if(dungeon)dungeon.DropCoin(transform.position);
            }
            return taken;
        }
    }
}
