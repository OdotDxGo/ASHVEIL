using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Networking;

namespace ForgottenKhan
{
    // Compact local player model. Learned preferences affect authored attacks only.
    internal sealed class DragonLearning
    {
        [System.Serializable] private sealed class Profile
        {
            public int samples, attempts, guards, reflections;
            public float shield, near, mobility, sidestep, dash;
        }
#if KHAN_FINALE_CHECK
        private const string Key="khan.dragon.learning.v1.test";
#else
        private const string Key="khan.dragon.learning.v1";
#endif
        private Profile history=new(), live=new();
        private float sampleAt;
        private Vector3 lastPosition;
        private bool hasPosition;
        public void Load(){try{history=JsonUtility.FromJson<Profile>(PlayerPrefs.GetString(Key,""))??new Profile();}catch(System.ArgumentException){history=new Profile();}}
        public void Begin(){live=new Profile();sampleAt=0;hasPosition=false;}
        public void Observe(float now,Vector3 position,Vector3 dragon,bool shield,bool dash)
        {
            if(now<sampleAt)return;
            Vector3 delta=hasPosition?position-lastPosition:Vector3.zero;delta.y=0;
            Vector3 toward=position-dragon;toward.y=0;
            float lateral=Vector3.Dot(delta,Vector3.Cross(Vector3.up,toward.normalized));
            float n=++live.samples;
            live.shield+=((shield?1f:0)-live.shield)/n;
            live.near+=((toward.magnitude<5.5f?1f:0)-live.near)/n;
            live.mobility+=(Mathf.Clamp01(delta.magnitude/1.5f)-live.mobility)/n;
            live.sidestep+=(Mathf.Clamp(lateral/1.2f,-1f,1f)-live.sidestep)/n;
            live.dash+=((dash?1f:0)-live.dash)/n;
            lastPosition=position;hasPosition=true;sampleAt=now+.25f;
        }
        public void Guarded(bool reflected){live.guards++;if(reflected)live.reflections++;}
        private bool Ready=>live.samples>=12 || history.samples>=12;
        private float Blend(float old,float current)=>history.samples==0?current:Mathf.Lerp(old,current,Mathf.Clamp01(live.samples/24f));
        public float VolleySpacing()
        {
            if(!Ready)return .38f;
            float guard=Blend(history.shield,live.shield);
            float reflect=Blend(history.guards>0?(float)history.reflections/history.guards:0,live.guards>0?(float)live.reflections/live.guards:0);
            return Mathf.Clamp(.38f+.12f*guard+.07f*reflect-.08f*Blend(history.mobility,live.mobility),.30f,.50f);
        }
        public bool PreferSweep(float distance)=>Ready && distance<=12f && (Blend(history.shield,live.shield)>.55f || Blend(history.near,live.near)<.22f || Blend(history.dash,live.dash)>.24f);
        public float BiteLead()=>Ready?Mathf.Clamp(Blend(history.sidestep,live.sidestep)*32f,-22f,22f):0f;
        public float SweepSide()=>Ready && Blend(history.sidestep,live.sidestep)>.12f?-1f:1f;
        [System.Serializable] private sealed class Observation {public string phase;public float distance,shield,near,mobility,dash,reflection,sidestep;public int samples;}
        public string Snapshot(string phase,float distance)=>JsonUtility.ToJson(new Observation{phase=phase,distance=distance,
            shield=Blend(history.shield,live.shield),near=Blend(history.near,live.near),mobility=Blend(history.mobility,live.mobility),
            dash=Blend(history.dash,live.dash),sidestep=Blend(history.sidestep,live.sidestep),samples=live.samples+history.samples,
            reflection=Blend(history.guards>0?(float)history.reflections/history.guards:0,live.guards>0?(float)live.reflections/live.guards:0)});
        public void Remember()
        {
            if(live.samples<12)return;
            float weight=history.samples==0?1f:.35f;
            history.shield=Mathf.Lerp(history.shield,live.shield,weight);
            history.near=Mathf.Lerp(history.near,live.near,weight);
            history.mobility=Mathf.Lerp(history.mobility,live.mobility,weight);
            history.sidestep=Mathf.Lerp(history.sidestep,live.sidestep,weight);
            history.dash=Mathf.Lerp(history.dash,live.dash,weight);
            history.samples=Mathf.Min(10000,history.samples+live.samples);
            history.guards=Mathf.Min(10000,history.guards+live.guards);
            history.reflections=Mathf.Min(history.guards,history.reflections+live.reflections);
            history.attempts++;
            PlayerPrefs.SetString(Key,JsonUtility.ToJson(history));PlayerPrefs.Save();
            Begin();
        }
    }

    public sealed class DragonPrison : MonoBehaviour
    {
        [SerializeField] private AssassinCombat hero;
        [SerializeField] private Transform mage;
        [SerializeField] private Material forgeFire,warningMaterial;
        private Transform[] fireTongues;
        private Light fireGlow;
        private GameObject fireStream;
        private AssassinSurvival life;
        private AssassinMovement movement;
        private DragonMotionPreview motionPreview;
        private int bossHealth=MaxHealth;
        private bool victory,engaged;
        private readonly DragonLearning learning=new();
        private bool learningAttempt;
        private float volleySpacing=.38f, sweepSide=1f, nextSweepAllowed;
        private string gpuEndpoint,gpuAdvice,gpuPhase;
        private int gpuGeneration;
        private Coroutine gpuRequest;
        [System.Serializable] private sealed class GPUReply {public string move,source;}
        private AudioSource dragonFlightAudio;
        private AudioSource dragonFireAudio;
        private float nextRoar;
        [SerializeField] private SkinnedMeshRenderer dragonSkin;
        [SerializeField] private Transform mouth;
        private enum Move { Idle, Takeoff, AirBreath, Volley, Landing, Ground, Bite, Sweep, Dead }
        private const int MaxHealth=240;
        private const float FlightHeight=5f;
        private const float SweepDuration=1.55f;
        private const float SweepWarning=.4f;
        private const float SweepAngle=46f;
        private Move move;
        private float moveStarted,ready,hitUntil,fireUntil,nextFireHit,fireDistance,attackStarted;
        private float volleyNext, nextAllySweepHit;
        private int volleyRemaining,biteClip;
        private bool biteApplied;
        private Vector3 positionAtTakeoff,landingFrom,direction,breathOrigin;
        private Quaternion lockedHeading;
        private LineRenderer warning;
        private const float FireWidth=3.2f;
        private readonly List<Fireball> shots=new();

        private sealed class Fireball {
            public GameObject Body;
            public Vector3 Heading;
            public float Expires;
            public bool Reflected;
        }
        public bool Defeated => victory;
        public Vector3 ObjectivePoint => (engaged ? mage.position : Arena) + Vector3.up * 1.4f;

        private static readonly Vector3 Arena=new(116,-4.3f,122);

        public void Configure(AssassinCombat player,Transform dragonAnchor){
            hero=player;mage=dragonAnchor;
        }

        public void ConfigureDragonVisual(SkinnedMeshRenderer skin,Transform muzzle,Material flameMaterial,Material floorWarning){
            dragonSkin=skin;mouth=muzzle;forgeFire=flameMaterial;warningMaterial=floorWarning;
        }

        private void LateUpdate(){
            UpdateDragonAudio();
            if(!motionPreview || motionPreview.Active)return;
            float elapsed=Time.time-moveStarted;
            int clip=move switch{
                Move.Takeoff=>2, Move.AirBreath=>10, Move.Volley=>11, Move.Landing=>4,
                Move.Bite=>biteClip, Move.Sweep=>9, Move.Dead=>16, _=>0
            };
            float duration=move switch{
                Move.Takeoff=>1.45f, Move.AirBreath=>1.1f, Move.Volley=>1.55f,
                Move.Landing=>1.55f, Move.Bite=>.84f, Move.Sweep=>SweepWarning+SweepDuration,
                Move.Dead=>.65f, _=>2f
            };
            float progress=clip==0?Mathf.Repeat(elapsed,duration)/duration:elapsed/duration;
            if(Time.time<hitUntil && move!=Move.Dead && move!=Move.Landing && move!=Move.Takeoff){
                clip=13;
                progress=1-(hitUntil-Time.time)/.34f;
            }
            motionPreview.ShowBattlePose(clip,progress);
        }

        private void Awake(){
            learning.Load();
            string configured=System.Environment.GetEnvironmentVariable("KHAN_AI_ENDPOINT");
            if(System.Uri.TryCreate(configured,System.UriKind.Absolute,out var uri) && uri.Scheme=="http" && uri.IsLoopback && uri.AbsolutePath=="/decide")
                gpuEndpoint=new System.Uri(uri,"/dragon").AbsoluteUri;
            life=hero.GetComponent<AssassinSurvival>();
            movement=hero.GetComponent<AssassinMovement>();
            motionPreview=GetComponent<DragonMotionPreview>();
            warning=new GameObject("Red breath warning on floor").AddComponent<LineRenderer>();
            warning.transform.SetParent(transform);
            warning.transform.rotation=Quaternion.Euler(90,0,0);
            warning.alignment=LineAlignment.TransformZ;
            warning.positionCount=2;
            warning.startWidth=warning.endWidth=FireWidth;
            mouth.localPosition=new Vector3(0,1.66f,3.45f);
            warning.sharedMaterial=warningMaterial;
            warning.enabled=false;
        }
        private void UpdateFireVisual(){
            bool active=Time.time<fireUntil && !victory && fireDistance>.05f;
            if(!active){
                if(fireStream)fireStream.SetActive(false);
                return;
            }

            if(!fireStream){
                fireStream=new GameObject("Dragon forge fire");
                fireStream.transform.SetParent(transform,false);
                fireTongues=new Transform[32];
                var properties=new MaterialPropertyBlock();
                for(int i=0;i<fireTongues.Length;i++){
                    var card=GameObject.CreatePrimitive(PrimitiveType.Quad);
                    card.name="Forge flame tongue";
                    card.transform.SetParent(fireStream.transform,false);
                    card.GetComponent<Collider>().enabled=false;
                    Destroy(card.GetComponent<Collider>());
                    var renderer=card.GetComponent<Renderer>();
                    renderer.sharedMaterial=forgeFire;
                    renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    properties.SetFloat("_Phase",i*1.37f);
                    renderer.SetPropertyBlock(properties);
                    fireTongues[i]=card.transform;
                }
                fireGlow=fireStream.AddComponent<Light>();
                fireGlow.color=new Color(.16f,1f,.45f);
                fireGlow.range=9f;
            }

            fireStream.SetActive(true);
            float age=Time.time-attackStarted;
            float length=Mathf.Min(fireDistance,age*65f);
            fireGlow.transform.position=breathOrigin+direction*Mathf.Min(3.2f,length*.4f);
            fireGlow.intensity=5f+1.3f*Mathf.Sin(age*38f);
            Vector3 side=Vector3.Cross(Vector3.up,direction);
            for(int i=0;i<fireTongues.Length;i++){
                float t=Mathf.Repeat(i/(float)fireTongues.Length+age*.8f,1f);
                float spread=Mathf.Lerp(.12f,.93f,t);
                Vector3 position=breathOrigin+direction*(t*length)
                    +side*(spread*Mathf.Sin(i*2.4f+age*13f))+Vector3.up*(spread*.47f*Mathf.Cos(i*1.55f+age*9f));
                Vector3 aim=position-hero.Aim.position;
                if(aim.sqrMagnitude<.001f)aim=direction;
                Vector3 up=Vector3.ProjectOnPlane(direction,aim.normalized);
                if(up.sqrMagnitude<.01f)up=Vector3.up;
                var tongue=fireTongues[i];
                tongue.SetPositionAndRotation(position,Quaternion.LookRotation(aim,up));
                float size=Mathf.Lerp(.56f,2.8f,t);
                tongue.localScale=new Vector3(size,size*1.7f,1);
            }
        }

        private Vector3 Muzzle => mouth.position;
        private bool Airborne => move==Move.Takeoff || move==Move.AirBreath || move==Move.Volley;
        private bool Enraged => bossHealth<=MaxHealth*.4f;

        private void Start()
        {
            hero.Overlay?.Track(mage, 4.6f, () => victory ? null : "Красный дракон");
        }

        private void EnterArena(){
            movement.Respawn(Arena+new Vector3(0,.08f,10f),Quaternion.Euler(0,180f,0),false);
            ready=Time.time+1.5f;
        }

        private void SetMove(Move next){
            move=next;
            moveStarted=Time.time;
            if(next==Move.Takeoff || next==Move.AirBreath)RequestGPU("air");
            else if(next==Move.Landing || next==Move.Ground)RequestGPU("ground");
            if ((next==Move.Takeoff || next==Move.Sweep) && Time.time>=nextRoar)
            {
                GameJamPolish.For(hero)?.DragonRoar(mage.position);
                nextRoar=Time.time+12f;
            }
        }

        private void UpdateDragonAudio()
        {
            var polish=GameJamPolish.For(hero);
            bool nearby=hero && life && mage && engaged && !victory && !life.ResolvingDeath &&
                (!hero.Matrix || !hero.Matrix.InArena) && Flat(hero.transform.position-Arena).sqrMagnitude<32f*32f &&
                (!motionPreview || !motionPreview.Active);
            if (nearby && Airborne && polish && polish.DragonWings)
            {
                if (!dragonFlightAudio)
                {
                    dragonFlightAudio=mage.gameObject.AddComponent<AudioSource>();
                    dragonFlightAudio.playOnAwake=false;
                    dragonFlightAudio.loop=true;
                    dragonFlightAudio.spatialBlend=.85f;
                    dragonFlightAudio.minDistance=5f;
                    dragonFlightAudio.maxDistance=35f;
                    dragonFlightAudio.volume=.42f;
                    dragonFlightAudio.clip=polish.DragonWings;
                }
                if (!dragonFlightAudio.isPlaying) dragonFlightAudio.Play();
            }
            else if (dragonFlightAudio && dragonFlightAudio.isPlaying) dragonFlightAudio.Stop();
            bool breathingFire=nearby && (move==Move.Volley || (move==Move.Sweep && Time.time<fireUntil));
            if (breathingFire && polish && polish.DragonFire)
            {
                if (!dragonFireAudio) dragonFireAudio=GameJamPolish.SpatialSource(mouth ? mouth : mage,polish.DragonFire,.57f,true);
                if (!dragonFireAudio.isPlaying) dragonFireAudio.Play();
            }
            else if (dragonFireAudio && dragonFireAudio.isPlaying) dragonFireAudio.Stop();
            if (nearby && !Airborne) polish?.HeavyFootstep(mage);
        }

        private void OnDisable() { EndLearning(); if (dragonFlightAudio) dragonFlightAudio.Stop(); if (dragonFireAudio) dragonFireAudio.Stop(); }
        private void EndLearning(){if(learningAttempt){learning.Remember();learningAttempt=false;}CancelGPU();}
        private void CancelGPU(){gpuGeneration++;gpuAdvice=null;gpuPhase=null;if(gpuRequest!=null){StopCoroutine(gpuRequest);gpuRequest=null;}}
        private void RequestGPU(string phase){
            if(gpuEndpoint==null)return;
            if(gpuPhase==phase && (gpuAdvice!=null || gpuRequest!=null))return;
            CancelGPU();gpuPhase=phase;
            gpuRequest=StartCoroutine(FetchGPU(phase,gpuGeneration));
        }
        private System.Collections.IEnumerator FetchGPU(string phase,int generation){
            string json=learning.Snapshot(phase,Flat(hero.transform.position-mage.position).magnitude);
            using var req=new UnityWebRequest(gpuEndpoint,"POST");
            req.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(json));
            req.downloadHandler=new DownloadHandlerBuffer();req.timeout=2;req.redirectLimit=0;
            req.SetRequestHeader("Content-Type","application/json");
            yield return req.SendWebRequest();
            if(generation!=gpuGeneration)yield break;
            gpuRequest=null;
            if(req.result!=UnityWebRequest.Result.Success || req.downloadedBytes>1024)yield break;
            GPUReply reply=null;try{reply=JsonUtility.FromJson<GPUReply>(req.downloadHandler.text);}catch(System.ArgumentException){}
            if(reply?.source=="model" && (phase=="air"?(reply.move=="VolleyFast"||reply.move=="VolleySlow"||reply.move=="VolleyNormal"):(reply.move=="Bite"||reply.move=="Sweep")))gpuAdvice=reply.move;
        }
        private string TakeGPU(string phase){
            if(gpuPhase!=phase)return null;
            string choice=gpuAdvice;CancelGPU();
            if(choice!=null)Debug.Log("DRAGON AI GPU: "+choice);
            return choice;
        }
        private void OnApplicationPause(bool paused){if(paused)learning.Remember();}

        private void Update(){
            if(hero.Matrix && hero.Matrix.InArena){EndLearning();return;}
            var keys=Keyboard.current;
            if(!life.ResolvingDeath && keys?.digit0Key.wasPressedThisFrame==true && motionPreview){
                if(motionPreview.Active)motionPreview.Close();
                else{
                    EndLearning();
                    EnterArena();
                    ClearShots();
                    fireUntil=0;
                    warning.enabled=false;
                    UpdateFireVisual();
                    motionPreview.Open();
                }
                return;
            }
            if(motionPreview && motionPreview.Active){
                motionPreview.HandleKeys(keys);
                return;
            }
            if(!life.ResolvingDeath && keys?.oKey.wasPressedThisFrame==true)EnterArena();
            Vector3 p=hero.transform.position;
            if(p.x<79 || life.ResolvingDeath){
                EndLearning();
                ClearShots();
                warning.enabled=false;
                fireUntil=0;
                UpdateFireVisual();
                return;
            }
            if(p.y< -7){EnterArena();return;}
            if(victory)return;
            if(Flat(p-Arena).sqrMagnitude>27.8f*27.8f || p.y>Arena.y+3.8f){EndLearning();return;}
            if(!engaged){
                if(p.y>Arena.y+.45f)return;
                engaged=true;
                GameJamPolish.For(hero)?.Title("Красный дракон", "Лунная арена");
                ready=Time.time+1.1f;
                SetMove(Move.Idle);
            }

            if(!learningAttempt){learning.Begin();learningAttempt=true;}
            learning.Observe(Time.time,p,mage.position,hero.ShieldHeld,movement.IsDashing);

            UpdateFireballs();
            float elapsed=Time.time-moveStarted;
            Vector3 toward=Flat(p-mage.position);
            Quaternion facing=toward.sqrMagnitude>.01f?Quaternion.LookRotation(toward):mage.rotation;
            switch(move){
                case Move.Idle:
                    Face(facing);
                    if(Time.time>=ready){
                        positionAtTakeoff=mage.position;
                        SetMove(Move.Takeoff);
                    }
                    break;
                case Move.Takeoff:
                    Vector3 departure=Vector3.ClampMagnitude(Flat(positionAtTakeoff-Arena)-mage.forward*7,19);
                    mage.position=Vector3.Lerp(positionAtTakeoff,Arena+departure+Vector3.up*FlightHeight,Mathf.SmoothStep(0,1,elapsed/1.45f));
                    if(elapsed>=1.45f)BeginVolley(facing);
                    break;
                case Move.Volley:
                    if(volleyRemaining>0 && Time.time>=volleyNext){
                        SpawnFireball();
                        volleyRemaining--;
                        volleyNext=Time.time+volleySpacing;
                    }
                    if(elapsed>=1.55f && Time.time>=ready)SetMove(Move.AirBreath);
                    break;
                case Move.AirBreath:
                    Face(facing);
                    if(elapsed>=1.1f && Quaternion.Angle(mage.rotation,facing)<8)BeginVolley(facing);
                    break;
                case Move.Landing:
                    mage.position=Vector3.Lerp(landingFrom,new Vector3(landingFrom.x,Arena.y+.025f,landingFrom.z),Mathf.SmoothStep(0,1,elapsed/1.55f));
                    if(elapsed>=1.55f){ready=Time.time+.6f;SetMove(Move.Ground);}
                    break;
                case Move.Ground:
                    if(Time.time<ready)break;
                    if(!Enraged && toward.magnitude>12f){Face(facing);mage.position+=Vector3.ClampMagnitude(toward,3.4f*Time.deltaTime);break;}
                    string advised=Time.time>=nextSweepAllowed?TakeGPU("ground"):null;
                    if(Enraged || (Time.time>=nextSweepAllowed && (advised=="Sweep" || (advised==null && learning.PreferSweep(toward.magnitude))))){
                        mage.rotation=facing;
                        lockedHeading=facing;
                        sweepSide=learning.SweepSide();
                        nextSweepAllowed=Time.time+8f;
                        SetMove(Move.Sweep);
                        break;
                    }
                    float angle=Vector3.SignedAngle(mage.forward,toward,Vector3.up);
                    if(toward.magnitude>4.8f){
                        Face(facing);
                        mage.position+=Vector3.ClampMagnitude(toward,3.4f*Time.deltaTime);
                        break;
                    }
                    biteClip=angle>24?7:angle< -24?6:5;
                    if(Mathf.Abs(angle)>100){Face(facing);break;}
                    lockedHeading=Quaternion.AngleAxis(Mathf.Clamp(angle+learning.BiteLead(),-62,62),Vector3.up)*mage.rotation;
                    biteApplied=false;
                    SetMove(Move.Bite);
                    break;
                case Move.Bite:
                    if(elapsed>=.38f && !biteApplied){
                        biteApplied=true;
                        hero.DamageSummonedSkeletons(mage.position,lockedHeading*Vector3.forward,5.4f,2.1f,20);
                        Vector3 offset=Flat(p-mage.position);
                        if(offset.magnitude<=5.4f && Vector3.Dot(offset.normalized,lockedHeading*Vector3.forward)>.80f
                            && p.y<Arena.y+1.6f && hero.CanReceiveProjectile)
                            hero.ReceiveDragonHit(20,mage.position,"Укус дракона");
                    }
                    if(elapsed>=.84f){ready=Time.time+.5f;SetMove(Move.Ground);}
                    break;
                case Move.Sweep:
                    UpdateSweep(p,elapsed);
                    break;
            }
            UpdateFireVisual();
        }

        private static Vector3 Flat(Vector3 value){value.y=0;return value;}
        private void Face(Quaternion target) =>
            mage.rotation=Quaternion.RotateTowards(mage.rotation,target,120f*Time.deltaTime);

        private void BeginVolley(Quaternion facing){
            mage.rotation=facing;
            volleyRemaining=3;
            string advised=TakeGPU("air");
            volleySpacing=advised switch {"VolleyFast"=>.30f,"VolleySlow"=>.50f,"VolleyNormal"=>.38f,_=>learning.VolleySpacing()};
            volleyNext=Time.time+volleySpacing;
            ready=Time.time+Mathf.Max(2.1f,3*volleySpacing+.35f);
            SetMove(Move.Volley);
        }

        private void SpawnFireball(){
            GameJamPolish.For(hero)?.EnemyCast(mage.position);
            var ball=new GameObject("Dragon homing fireball");
            ball.transform.SetParent(transform);
            ball.transform.position=Muzzle;
            ball.AddComponent<FoundryFireballVisual>().Configure(forgeFire,mage.forward,.72f,true,false);
            shots.Add(new Fireball{Body=ball,Heading=mage.forward,Expires=Time.time+9});
        }

        private void UpdateFireballs(){
            for(int i=shots.Count-1;i>=0;i--){
                Fireball shot=shots[i];
                Vector3 point=shot.Body.transform.position;
                Vector3 target=shot.Reflected?mage.position+Vector3.up*1.2f:hero.transform.position+Vector3.up;
                Vector3 offset=target-point;
                float step=(shot.Reflected?25f:11f)*Time.deltaTime;
                if(Time.time>=shot.Expires){RemoveShot(i);continue;}
                if(offset.magnitude<=step+.55f){
                    if(shot.Reflected){
                        RemoveShot(i);
                        HitBoss(24,true);
                        if(!Airborne)return;
                        continue;
                    }
                    if(hero.GuardDragonFireball(shot.Heading,out bool reflected)){
                        learning.Guarded(reflected);
                        if(!reflected){RemoveShot(i);continue;}
                        shot.Reflected=true;
                        shot.Heading=(mage.position+Vector3.up*1.2f-point).normalized;
                        shot.Expires=Time.time+6;
                        continue;
                    }
                    if(hero.CanReceiveProjectile)hero.ReceiveDragonHit(16,point-shot.Heading,"Огненный шар");
                    RemoveShot(i);
                    continue;
                }
                shot.Heading=Vector3.RotateTowards(shot.Heading,offset.normalized,Time.deltaTime*5f,0);
                shot.Body.transform.position=point+shot.Heading*step;
            }
        }

        private void RemoveShot(int index){
            Destroy(shots[index].Body);
            shots.RemoveAt(index);
        }

        private void ClearShots(){
            for(int i=shots.Count-1;i>=0;i--)RemoveShot(i);
        }

        private void UpdateSweep(Vector3 p,float elapsed){
            float progress=Mathf.Clamp01((elapsed-SweepWarning)/SweepDuration);
            Quaternion heading=Quaternion.AngleAxis(sweepSide*Mathf.Lerp(SweepAngle,-SweepAngle,progress),Vector3.up)*lockedHeading;
            mage.rotation=heading;
            direction=heading*Vector3.forward;
            breathOrigin=Muzzle;
            fireDistance=Physics.Raycast(breathOrigin,direction,out var hit,40f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                ? hit.distance : 40f;
            if(elapsed<SweepWarning){
                Vector3 start=new(breathOrigin.x,Arena.y+.045f,breathOrigin.z);
                warning.SetPosition(0,start);
                warning.SetPosition(1,start+direction*fireDistance);
                warning.enabled=true;
                return;
            }
            warning.enabled=false;
            attackStarted=moveStarted+SweepWarning;
            fireUntil=attackStarted+SweepDuration;
            if(Time.time>=nextAllySweepHit)
            {
                nextAllySweepHit=Time.time+.45f;
                hero.DamageSummonedSkeletons(breathOrigin,direction,fireDistance,2.1f,18);
            }
            Vector3 offset=Flat(p-breathOrigin);
            float along=Vector3.Dot(offset,direction);
            if(Time.time>=nextFireHit && along>=0 && along<=fireDistance &&
                (offset-direction*along).sqrMagnitude<4.4f && p.y<Arena.y+1.8f && hero.CanReceiveProjectile){
                nextFireHit=Time.time+.45f;
                hero.ReceiveDragonHit(18,breathOrigin,"Огненная волна");
            }
            if(progress>=1){
                fireUntil=0;
                ready=Time.time+2;
                SetMove(Move.Ground);
            }
        }

        public bool TryGetSummonTarget(out Transform target)
        {
            target=mage;
            return engaged && !victory && !Airborne && move!=Move.Landing
                && !(motionPreview && motionPreview.Active);
        }

        public void HitBySummon(int damage)
        {
            if(TryGetSummonTarget(out _))HitBoss(damage,false);
        }

        public bool Strike(Ray ray,float reach,int damage,out string feedback){
            feedback=null;
            if(!engaged || victory || Airborne || move==Move.Landing || (motionPreview && motionPreview.Active))return false;
            var box=new Bounds(mage.position+Vector3.up,new Vector3(3.2f,3.1f,5.2f));
            if(!box.IntersectRay(ray,out var distance) || distance>reach)return false;
            HitBoss(damage,false);
            feedback=victory?"Красный дракон повержен":"Красный дракон · "+bossHealth+" HP";
            return true;
        }

        public void Slam(Vector3 p){
            if(engaged && !victory && !Airborne && move!=Move.Landing && !(motionPreview && motionPreview.Active)
               && Vector3.Distance(p,mage.position)<3.6f)HitBoss(30,false);
        }

        private void HitBoss(int damage,bool reflected){
            int previous=bossHealth;
            bossHealth=Mathf.Max(0,bossHealth-damage);
            if (bossHealth > 0) EnemyHitReaction.Play(mage, previous - bossHealth);
            hero.ConfirmEnemyHit(previous - bossHealth);
            hitUntil=Time.time+.34f;
            if(bossHealth==0){
                EndLearning();
                victory=true;
                GameJamPolish.For(hero)?.BeginDragonFinale(mage);
                SetMove(Move.Dead);
                fireUntil=0;
                warning.enabled=false;
                UpdateFireVisual();
                ClearShots();
                hero.DropSoul(mage.position,50);
            }else if(reflected && previous>MaxHealth*.7f && bossHealth<=MaxHealth*.7f){
                landingFrom=mage.position;
                ClearShots();
                SetMove(Move.Landing);
            }
        }

        private void OnGUI(){
            if(GameJamPolish.For(hero)?.Opening==true || GameJamPolish.For(hero)?.ChoosingReward==true)return;
            if(hero.Matrix && hero.Matrix.InArena)return;
            var p=hero.transform.position;
            if((motionPreview && motionPreview.Active) || p.x<79 || life.ResolvingDeath || Cursor.lockState!=CursorLockMode.Locked)return;
            string hint=Airborne?$"ПКМ · поднимай щит заново для отражения ({Mathf.Clamp((MaxHealth-bossHealth)/24,0,3)}/3)":move==Move.Landing?"Дракон приземляется":
                move==Move.Bite?"Укус · уходи в сторону":move==Move.Sweep?"Огненная волна · двигайся вдоль края":"Подойди и атакуй";
            string text=victory?"Красный дракон повержен":engaged?$"Красный дракон · {bossHealth}/{MaxHealth} HP   |   {hint}":
                "Логово красного дракона · спустись по лестнице";
            var frame=new Rect(Screen.width*.25f,Screen.height*.1f,Screen.width*.5f,46);
            AshHudStyle.Panel(new Rect(frame.x-8,frame.y-6,frame.width+16,frame.height+14),1f);
            var prev=GUI.color;GUI.color=new Color(.03f,.12f,.09f,.9f);GUI.DrawTexture(frame,Texture2D.whiteTexture);GUI.color=prev;
            GUI.Label(frame,text,new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontSize=Mathf.Clamp(Screen.height/45,15,28),normal={textColor=new Color(.76f,1,.83f)}});
            if (engaged && !victory)
            {
                GUI.color=new Color(.14f,.055f,.04f);
                GUI.DrawTexture(new Rect(frame.x,frame.yMax-5,frame.width,5),Texture2D.whiteTexture);
                GUI.color=new Color(.94f,.42f,.17f);
                GUI.DrawTexture(new Rect(frame.x,frame.yMax-5,frame.width*Mathf.Clamp01((float)bossHealth/MaxHealth),5),Texture2D.whiteTexture);
                GUI.color=prev;
            }
        }
    }
}
