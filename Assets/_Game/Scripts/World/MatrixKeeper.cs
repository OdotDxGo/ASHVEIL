using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ForgottenKhan
{
    public sealed class MatrixKeeper : MonoBehaviour
    {
        public const int MaxHealth = 180;
        private static readonly Vector3 Center = new(240f, 2f, 122f);
        private static readonly Vector3 DoorPoint = new(77f, 3.7f, 122f);
        private static readonly Vector3 Entry = Center + new Vector3(0,.05f,-9.5f);
        private static readonly Vector3 Exit = Center + new Vector3(0,.05f,10.7f);
        private enum Attack { Rest, Tiles, Scan, Pulse, Melee, TimeStop }
        private AssassinCombat combat;
        private AssassinSurvival life;
        private AssassinMovement movement;
        private Transform arena, boss, art, portal, door, overhead, shieldField;
        private Renderer screenPart, backPart;
        private MatrixMotionRig motionRig;
        private float runPhase;
        private AudioSource mechaAudio;
        private Vector3 audioLastPosition;
        private Quaternion audioLastRotation;
        private bool audioPoseKnown;
        private float introUntil;
        private readonly List<Transform> tiles = new();
        private readonly List<Renderer> panels = new();
        private readonly List<Transform> pylons = new();
        private readonly List<Transform> floating = new();
        private readonly List<Material> ownedMaterials = new();
        private Material metal, graphite, teal, violet, orange, screen, wallSkin;
        private AnimationClip idle, run, skill, ragdoll;
        private AnimationClip[] attacks;
        private AnimationClip currentClip;
        private GameObject model;
        private float clipStart, attackAt, nextAttack, vulnerableUntil, transitionAt, glitchUntil, nextScreen;
        private float timeWindupAt, frozenAt, frozenUntil, frozenStrikeAt, frozenScale, nextGlitch, nextVoice, subtitleUntil, scanStarted;
        private int cycle, brokenPylons;
        private Attack attack;
        private bool entered, won, leaving, phaseTwo, attackApplied, frozen, timeStrikeLanded, scanned;
        private Vector3 lockedPosition, scanDirection, lockedAimPoint;
        private GameObject pulse;
        private readonly RaycastHit[] pulseObstructions = new RaycastHit[16];
        private Vector3 pulseDirection;
        private float pulseExpires;
        private bool pulseReflected;
        private Texture2D screenTexture;
        private AudioSource voice;
        private AudioClip introVoice,startVoice,errorVoice,scanVoice;
        private float priorityVoiceUntil;
        private string speech;
        private Transform essence;
        private ArchitectGuide architect;
        private MatrixTimeField timeEffect;
        private MatrixDimensionPuzzle dimension;
        private MatrixBrain brain;
        private ArchitectHints guideHints;
        private float dimensionAt;
        private GUIStyle label, header;
        public int Health { get; private set; } = MaxHealth;
        public bool Defeated => won;
        public bool DecryptionComplete => scanned;
        public string BrainSource => brain ? brain.Source : "LOCAL";
        public bool InArena => combat && combat.transform.position.x > 190f;
        public bool Approaching => combat && !won && combat.transform.position.x > 70f && combat.transform.position.x < 79f &&
            Mathf.Abs(combat.transform.position.z - 122f) < 4f && combat.transform.position.y > 2.4f;
        public bool InDimension => dimension && dimension.Active;
        public Vector3 ObjectivePoint => InDimension ? dimension.Objective : InArena ? (won ? (!scanned && essence?essence.position:Exit) : boss.position + Vector3.up * 1.7f) : DoorPoint + Vector3.up;
        private bool Vulnerable => (phaseTwo && !InDimension && dimensionAt<=0f) || Time.time < vulnerableUntil || (pylons.Count>0 && brokenPylons>=pylons.Count);

        public static MatrixKeeper Create(AssassinCombat player)
        {
            var root = new GameObject("Matrix Sanctuary");
            var encounter = root.AddComponent<MatrixKeeper>();
            encounter.combat = player;
            encounter.life = player.GetComponent<AssassinSurvival>();
            encounter.movement = player.GetComponent<AssassinMovement>();
            encounter.brain = root.AddComponent<MatrixBrain>();
            encounter.brain.Initialize();
            encounter.guideHints = root.AddComponent<ArchitectHints>();
            encounter.Build();
            return encounter;
        }

        private Material Surface(string name, Color color, bool luminous = false)
        {
            var shader = Shader.Find(luminous ? "Universal Render Pipeline/Unlit" : "Universal Render Pipeline/Lit");
            var material = new Material(shader) { name = name, color = color };
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
            if (!luminous && material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .55f);
            ownedMaterials.Add(material);
            return material;
        }

        private Transform Group(string name, Transform parent, Vector3 position)
        {
            var result = new GameObject(name).transform;
            result.SetParent(parent,false);
            result.position = position;
            return result;
        }

        private Transform Block(string name, Transform parent, Vector3 local, Vector3 size, Material surface, bool solid = true)
        {
            var item = GameObject.CreatePrimitive(PrimitiveType.Cube);
            item.name = name;
            item.transform.SetParent(parent,false);
            item.transform.localPosition=local;
            item.transform.localScale=size;
            item.GetComponent<Renderer>().sharedMaterial=surface;
            if (!solid) item.GetComponent<Collider>().enabled=false;
            return item.transform;
        }

        private void Lamp(Transform parent, Vector3 local, Color color, float intensity, float range)
        {
            var lamp = new GameObject("Matrix illumination",typeof(Light));
            lamp.transform.SetParent(parent,false);
            lamp.transform.localPosition=local;
            var light=lamp.GetComponent<Light>();
            light.type=LightType.Point;
            light.color=color;light.intensity=intensity;light.range=range;
            light.shadows=LightShadows.None;
        }

        private void Build()
        {
            graphite=Surface("Graphite structure",new Color(.11f,.13f,.17f));
            metal=Surface("Gunmetal panels",new Color(.72f,.76f,.82f));
            wallSkin=Surface("Recessed wall modules",new Color(.67f,.72f,.8f));
            var floorTexture=Resources.Load<Texture2D>("MatrixKeeper/FloorPanel");
            var wallTexture=Resources.Load<Texture2D>("MatrixKeeper/WallPanel");
            if(floorTexture)metal.SetTexture("_BaseMap",floorTexture);
            if(wallTexture)wallSkin.SetTexture("_BaseMap",wallTexture);
            teal=Surface("Cyan circuitry",new Color(.025f,1f,.82f),true);
            violet=Surface("Violet circuitry",new Color(.65f,.12f,1f),true);
            orange=Surface("Hazard cells",new Color(1f,.12f,.055f),true);

            door=Group("Matrix door",transform,DoorPoint);
            Block("Door barrier",door,new Vector3(.65f,2.3f,0),new Vector3(.28f,4.6f,6.2f),wallSkin);
            for(int side=-1;side<=1;side+=2)
            {
                Block("Door rail",door,new Vector3(.46f,2.4f,side*2.14f),new Vector3(.55f,4.8f,.35f),metal);
                Block("Door neon",door,new Vector3(.13f,2.4f,side*2.03f),new Vector3(.08f,4.5f,.12f),violet,false);
            }
            for(int i=0;i<7;i++)
                Block("Door data strip",door,new Vector3(.47f,.48f+i*.59f,0),new Vector3(.035f,.035f,3.7f),teal,false);
            Lamp(door,new Vector3(-1f,2.3f,0),new Color(.48f,.1f,1f),5f,6f);

            arena=Group("MATRIX · isolated arena",transform,Center);
            Block("Continuous combat floor",arena,new Vector3(0,-.36f,0),new Vector3(27,.72f,27),graphite);
            Block("Vault ceiling",arena,new Vector3(0,11.6f,0),new Vector3(29,.6f,29),graphite);
            for(int i=-3;i<=3;i++)
            {
                Block("Ceiling rib",arena,new Vector3(i*3.7f,10.97f,0),new Vector3(.65f,.55f,26),metal,false);
                Block("Ceiling data rail",arena,new Vector3(i*3.7f,10.66f,0),new Vector3(.10f,.045f,26),i%2==0?violet:teal,false);
            }
            for(int x=-5;x<=5;x++)
            for(int z=-5;z<=5;z++)
            {
                if(Mathf.Abs(x)+Mathf.Abs(z)>8) continue;
                Vector3 at=new(x*2.35f,.025f,z*2.35f);
                var tile=Block("Matrix floor cell",arena,at,new Vector3(2.29f,.05f,2.29f),metal,false);
                tiles.Add(tile);
                panels.Add(tile.GetComponent<Renderer>());
                Block("Cell circuit",arena,at+new Vector3(0,.033f,-1.11f),new Vector3(2.29f,.016f,.035f),(x+z)%3==0?violet:teal,false);
                Block("Cell circuit",arena,at+new Vector3(-1.11f,.033f,0),new Vector3(.035f,.016f,2.29f),(x+z)%3==0?violet:teal,false);
            }
            for(int i=0;i<16;i++)
            {
                float angle=i*Mathf.PI/8;
                Vector3 direction = new(Mathf.Sin(angle),0,Mathf.Cos(angle));
                Vector3 at=direction*13.1f;
                var wall=Group("Technical wall segment",arena,Center+at);
                wall.rotation=Quaternion.LookRotation(direction);
                Block("Wall module",wall,new Vector3(0,5.5f,0),new Vector3(5.4f,11f,.8f),graphite);
                Block("Recessed metal",wall,new Vector3(0,5.5f,-.46f),new Vector3(4.8f,9.8f,.15f),wallSkin,false);
                Block("Vertical structural buttress",wall,new Vector3(2.48f,5.25f,-.77f),new Vector3(.44f,10.5f,.55f),graphite);
                for(int j=0;j<6;j++)
                    Block("Inset vent rib",wall,new Vector3(1.65f,1.2f+j*.20f,-.63f),new Vector3(1.02f,.085f,.16f),metal,false);
                for(int row=0;row<3;row++)
                    Block("Horizontal data line",wall,new Vector3(0,2.1f+row*3.3f,-.58f),new Vector3(5.2f,.055f,.055f),row==1?violet:teal,false);
                Block("Vertical data rail",wall,new Vector3(-2.35f,5.5f,-.62f),new Vector3(.06f,10.7f,.045f),teal,false);
                if(i%2==0)
                {
                    Lamp(arena,direction*9f+Vector3.up*6.6f,i%4==0?new Color(.32f,.62f,1f):new Color(.68f,.2f,1f),7f,16f);
                    var fragment=Block("Floating data fragment",arena,direction*11.2f+Vector3.up*(3.9f+i%3),Vector3.one*.55f,i%4==0?teal:violet,false);
                    floating.Add(fragment);
                }
            }
            overhead=Group("Broken ring",arena,Center+Vector3.up*4.9f);
            for(int i=0;i<26;i++)
            {
                if(i%7==0 || i%7==1) continue;
                float a=i*Mathf.PI*2/26;
                var piece=Block("Suspended matrix arc",overhead,new Vector3(Mathf.Sin(a)*5.4f,0,Mathf.Cos(a)*5.4f),new Vector3(1.24f,.20f,.42f),violet,false);
                piece.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
            }
            for(int i=0;i<4;i++)
            {
                Vector3 at=new(i%2==0?-7.2f:7.2f,0,i<2?-5.4f:5.4f);
                var pylon=Group("Matrix shield pylon "+i,arena,Center+at);
                Block("Pylon foot",pylon,new Vector3(0,.22f,0),new Vector3(2.1f,.44f,2.1f),graphite);
                var column=Block("Obelisk armor",pylon,new Vector3(0,1.55f,0),new Vector3(1.22f,2.8f,1.22f),wallSkin);
                column.localRotation=Quaternion.Euler(0,45,0);
                var core=Block("Active field",pylon,new Vector3(0,3.06f,0),new Vector3(.6f,.48f,.6f),violet,false);
                core.localRotation=Quaternion.Euler(25,45,0);
                for(int side=-1;side<=1;side+=2)
                {
                    Block("Pylon trace",pylon,new Vector3(side*.66f,1.5f,0),new Vector3(.07f,2.6f,.12f),teal,false);
                    Block("Pylon trace",pylon,new Vector3(0,1.5f,side*.66f),new Vector3(.12f,2.6f,.07f),teal,false);
                }
                pylons.Add(core);
            }
            portal=Group("Exit portal to dragon",arena,Exit);
            Block("Portal base",portal,new Vector3(0,.2f,0),new Vector3(3.2f,.4f,1.8f),graphite);
            for(int side=-1;side<=1;side+=2)
            {
                Block("Exit pillar",portal,new Vector3(side*1.55f,1.6f,0),new Vector3(.55f,3.2f,.55f),metal);
                Block("Exit rail",portal,new Vector3(side*1.22f,1.6f,-.32f),new Vector3(.09f,3.2f,.09f),teal,false);
            }
            Block("Exit lintel",portal,new Vector3(0,3.2f,0),new Vector3(3.5f,.4f,.65f),metal);
            Block("Exit field",portal,new Vector3(0,1.65f,0),new Vector3(2.4f,2.7f,.055f),violet,false);
            portal.gameObject.SetActive(false);
            boss=Group("Хранитель матрицы",arena,Center+Vector3.up*.04f);
            voice=boss.gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;voice.pitch=.79f;voice.spatialBlend=.68f;voice.maxDistance=28f;
            introVoice=Resources.Load<AudioClip>("MatrixKeeper/IntroDialogue");
            startVoice=Resources.Load<AudioClip>("MatrixKeeper/CombatDialogue");
            errorVoice=Resources.Load<AudioClip>("MatrixKeeper/ErrorVoice");
            scanVoice=Resources.Load<AudioClip>("MatrixKeeper/ArchitectScan");
            architect=FindFirstObjectByType<ArchitectGuide>();
            art=Group("TV boss model pivot",boss,boss.position);
            LoadModel();
            shieldField=Group("Matrix core protection",boss,boss.position+Vector3.up*1.55f);
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8f;
                var segment=Block("Shield field segment",shieldField,new Vector3(Mathf.Sin(a)*1.63f,0,Mathf.Cos(a)*1.63f),new Vector3(.55f,.035f,.07f),violet,false);
                segment.localRotation=Quaternion.Euler(0,a*Mathf.Rad2Deg,0);
            }
            arena.gameObject.SetActive(false);
        }

        private void LoadModel()
        {
            var prefab=Resources.Load<GameObject>("MatrixKeeper/Keeper");
            if(!prefab) { Block("Matrix guardian fallback",art,new Vector3(0,1.5f,0),new Vector3(1,3,1),metal,false); return; }
            model=Instantiate(prefab,art,false);
            foreach(var animator in model.GetComponentsInChildren<Animator>(true)) animator.enabled=false;
            foreach(var animation in model.GetComponentsInChildren<Animation>(true)) animation.enabled=false;
            var clips=Resources.LoadAll<AnimationClip>("MatrixKeeper/Keeper");
            AnimationClip Find(string name)=>clips.FirstOrDefault(c=>c.name.EndsWith(name,System.StringComparison.OrdinalIgnoreCase));
            idle=Find("@idle");run=Find("@Run");skill=Find("@Skill");ragdoll=Find("@ragdoll");
            attacks=Enumerable.Range(1,6).Select(i=>Find("@Attack "+i)).Where(c=>c).ToArray();
            if(idle)idle.SampleAnimation(model,0);
            var renderers=model.GetComponentsInChildren<Renderer>(true);
            var materials=new Dictionary<string,Material>();
            foreach(var renderer in renderers)
            {
                if(renderer is SkinnedMeshRenderer skin) skin.updateWhenOffscreen=true;
                var slots=renderer.sharedMaterials;
                for(int i=0;i<slots.Length;i++)
                {
                    string name=slots[i]?.name;
                    if(string.IsNullOrEmpty(name))continue;
                    if(!materials.TryGetValue(name,out var material))
                    {
                        string textureName=name;
                        var texture=Resources.Load<Texture2D>("MatrixKeeper/"+textureName);
                        if(!texture && name.EndsWith(" (Instance)"))texture=Resources.Load<Texture2D>("MatrixKeeper/"+name.Replace(" (Instance)",""));
                        material=Surface(name,Color.white);
                        if(texture){material.mainTexture=texture;material.SetTexture("_BaseMap",texture);}
                        if(name.Contains("gbox_ekran"))
                        {
                            screen=material;
                            screenTexture=new Texture2D(128,64,TextureFormat.RGB24,false);
                            screenTexture.filterMode=FilterMode.Point;
                            screen.mainTexture=screenTexture;
                            screen.SetTexture("_BaseMap",screenTexture);
                            screen.EnableKeyword("_EMISSION");
                            screen.SetColor("_EmissionColor",Color.white*.65f);
                        }
                        materials[name]=material;
                    }
                    slots[i]=material;
                }
                renderer.sharedMaterials=slots;
            }
            screenPart=renderers.FirstOrDefault(t=>t.name.ToLowerInvariant().Contains("ekran"));
            backPart=renderers.FirstOrDefault(t=>t.name.ToLowerInvariant().Contains("back"));
            motionRig=new MatrixMotionRig(art,model,idle,run,skill,attacks);
            Debug.Log($"MATRIX MODEL: {clips.Length} clips, {renderers.Length} renderers, motion scale={motionRig.Scale:F3}, stride={motionRig.RunStride:F2}");
            Play(idle);
            UpdateScreen();
        }

        private void Play(AnimationClip clip, bool restart=false)
        {
            if(!clip || (!restart && currentClip==clip))return;
            currentClip=clip;clipStart=Time.time;
            SamplePose(clip,clip==run?runPhase*clip.length:0);
        }

        private void SamplePose(AnimationClip clip,float time)
        {
            if(!clip || !model)return;
            if(motionRig!=null)motionRig.Sample(clip,time);else clip.SampleAnimation(model,time);
        }

        private void MoveRun(float distance)
        {
            if(!run)return;
            Play(run);
            runPhase=Mathf.Repeat(runPhase+distance/Mathf.Max(.1f,motionRig?.RunStride??2f),1f);
            SamplePose(run,runPhase*run.length);
        }

        private AnimationClip ClipFor(Attack move)
        {
            int number=move switch { Attack.Melee=>1,Attack.Tiles=>3,Attack.Scan=>4,Attack.Pulse=>5,_=>1 };
            return attacks?.FirstOrDefault(c=>c.name.EndsWith("@Attack "+number,System.StringComparison.OrdinalIgnoreCase))??idle;
        }

        private void Speak(string text,AudioClip clip,float seconds,bool priority=false)
        {
            if(!priority && Time.unscaledTime<priorityVoiceUntil)return;
            if(priority)
            {
                seconds=Mathf.Max(seconds,clip?clip.length+.15f:seconds);
                priorityVoiceUntil=Time.unscaledTime+seconds;
                if(voice)voice.Stop();
            }
            speech=text;subtitleUntil=Time.unscaledTime+seconds;
            if(clip && voice && voice.gameObject.activeInHierarchy)
            {
                voice.pitch=priority?1f:.79f;
                voice.PlayOneShot(clip,.85f);
            }
        }

        private void Update()
        {
            if(!combat || !life)return;
            float now=Time.unscaledTime;
            if(life.ResolvingDeath){guideHints.Hide();if(frozen)EndFrozen(false);return;}
            if(Approaching && (FlatDistance(combat.transform.position,DoorPoint)<2.8f || combat.transform.position.x>75.4f) && !entered && transitionAt==0 && Time.timeScale>0)
            {
                transitionAt=now+.9f;glitchUntil=now+1.5f;
                GameJamPolish.For(combat)?.PortalSound(DoorPoint);
            }
            if(transitionAt>0 && now>=transitionAt)
            {
                transitionAt=0;
                if(leaving)
                {
                    leaving=false;arena.gameObject.SetActive(false);
                    movement.Respawn(new Vector3(83.2f,3.75f,122),Quaternion.Euler(0,90,0),false);
                    life.SetMatrixCheckpoint(new Vector3(83.2f,3.75f,122),Quaternion.Euler(0,90,0));
                    door.gameObject.SetActive(false);
                }
                else
                {
                    entered=true;arena.gameObject.SetActive(true);
                    movement.Respawn(Entry,Quaternion.identity,false);
                    life.SetMatrixCheckpoint(Entry,Quaternion.identity);
                    life.RestoreMerchantHealth(life.MaxHealth);
                    combat.GetComponent<Stamina>()?.Refill();
                    ResetFight();
                    nextAttack=Time.time+Mathf.Max(6.2f,introVoice?introVoice.length+.2f:6.2f);
                    introUntil=nextAttack;
                    Speak("Кто ты такой? Тебя нет в системе. Почему Архитектор сохранил тебя?",introVoice,6f,true);
                    GameJamPolish.For(combat)?.Title("ХРАНИТЕЛЬ МАТРИЦЫ","ОБЪЕКТ ОБНАРУЖЕН",2.5f);
                }
            }
            if(!InArena){guideHints.Hide();return;}
            if (!won && !InDimension) GameJamPolish.For(combat)?.HeavyFootstep(boss);
            UpdateGuideHint();
            if(dimensionAt>0f && now>=dimensionAt)
            {
                dimensionAt=0f;
                combat.GetComponent<CombatImpact>()?.Clear();
                if(pulse){Destroy(pulse);pulse=null;}
                ClearWarning();
                arena.gameObject.SetActive(false);
                dimension=MatrixDimensionPuzzle.Enter(this,combat);
                Debug.Log("MATRIX DIMENSION ENTERED");
                return;
            }
            if(InDimension || dimensionAt>0f)return;
            if(frozen){AdvanceFrozen(now);return;}
            if(overhead)overhead.Rotate(0,8f*Time.deltaTime,0);
            if(phaseTwo)
            {
                for(int i=0;i<tiles.Count;i++)
                {
                    var tile=tiles[i];
                    Vector3 local=tile.localPosition;
                    local.y=.025f+(i%7==cycle%7 ? Mathf.Abs(Mathf.Sin(Time.time*2f+i))*.14f : 0f);
                    tile.localPosition=local;
                }
            }
            for(int i=0;i<floating.Count;i++)
            {
                var piece=floating[i];
                piece.Rotate(11f*Time.deltaTime,24f*Time.deltaTime,0);
                piece.localPosition+=Vector3.up*(Mathf.Sin(Time.time*1.4f+i)*.18f*Time.deltaTime);
            }
            if(Time.timeScale<=0)return;
            if(shieldField)
            {
                shieldField.gameObject.SetActive(!Vulnerable && !won);
                shieldField.Rotate(0,28f*Time.deltaTime,0);
            }
            if(won)
            {
                AdvanceEssenceScan();
                if(scanned && transitionAt==0 && !GameJamPolish.For(combat).ChoosingReward && Vector3.Distance(combat.transform.position,Exit)<1.65f)
                { leaving=true;transitionAt=now+.9f;glitchUntil=now+1.5f; }
                return;
            }
            if(combat.transform.position.y<Center.y-4f)
            { movement.Respawn(Entry,Quaternion.identity,false); return; }
            Vector3 toward=Vector3.ProjectOnPlane(combat.transform.position-boss.position,Vector3.up);
            brain.Observe(combat.transform.position,toward.magnitude,combat.ShieldHeld,movement.IsDashing);
            bool facingPlayer=toward.sqrMagnitude<.1f;
            if(attack==Attack.Rest && !facingPlayer)
            {
                Quaternion facing=Quaternion.LookRotation(toward);
                boss.rotation=Quaternion.RotateTowards(boss.rotation,facing,100f*Time.deltaTime);
                facingPlayer=Quaternion.Angle(boss.rotation,facing)<8f;
            }
            if(now>=nextGlitch){glitchUntil=now+.30f;nextGlitch=now+Random.Range(9f,17f);}
            if(now>=nextVoice){Speak("Устранить ошибку.",errorVoice,2.1f);nextVoice=now+Random.Range(10f,20f);}
            if(currentClip && currentClip!=run && model)
            {
                float elapsed=Time.time-clipStart;
                float at=currentClip==idle?Mathf.Repeat(elapsed,Mathf.Max(.01f,currentClip.length)):
                    attack==Attack.TimeStop?Mathf.Min(elapsed,currentClip.length):Mathf.Clamp01(elapsed/1.55f)*currentClip.length;
                SamplePose(currentClip,at);
            }
            if(now>=nextScreen){nextScreen=now+.125f;UpdateScreen();}
            AdvancePulse();
            if(attack==Attack.Rest)
            {
                if(Time.time>=nextAttack-.95f && Time.time<nextAttack)
                    brain.RequestAdvice(brain.Snapshot(phaseTwo?2:1,cycle+1,toward.magnitude,Vulnerable));
                if(!facingPlayer || Time.time<introUntil){Play(idle);return;}
                if(Time.time>=nextAttack) BeginAttack(toward);
                else if(toward.magnitude>4f && FlatDistance(boss.position,Center)<9f &&
                    !Physics.Raycast(boss.position+Vector3.up, boss.forward, .9f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                {
                    float amount=Time.deltaTime*(phaseTwo?2.2f:1.65f);
                    boss.position+=boss.forward*amount;
                    MoveRun(amount);
                }
                else Play(idle);
                return;
            }
            if(attack==Attack.TimeStop)
            {
                if(now>=timeWindupAt+3f)BeginFrozen(now);
                return;
            }
            float elapsedAttack=Time.time-attackAt;
            if(elapsedAttack>=.8f)
                brain.RequestAdvice(brain.Snapshot(phaseTwo?2:1,cycle+1,toward.magnitude,Vulnerable));
            if(attack==Attack.Tiles && elapsedAttack>=1.05f && !attackApplied)
            {
                attackApplied=true;
                for(int i=0;i<tiles.Count;i++)
                    if(panels[i].sharedMaterial==orange && FlatDistance(tiles[i].position,combat.transform.position)<1.3f)
                    { combat.ReceiveDragonHit(11,tiles[i].position,"Сектор перезаписан");break; }
                glitchUntil=now+.3f;
            }
            else if(attack==Attack.Scan && elapsedAttack>=.85f && !attackApplied)
            {
                attackApplied=true;
                Vector3 delta=Vector3.ProjectOnPlane(combat.transform.position-boss.position,Vector3.up);
                if(delta.magnitude<13f && Vector3.Dot(delta.normalized,scanDirection)>.35f)
                    combat.ReceiveDragonHit(12,boss.position,"Волна сканирования");
                glitchUntil=now+.25f;
            }
            else if(attack==Attack.Pulse && elapsedAttack>=.65f && !attackApplied)
            { attackApplied=true;LaunchPulse(); }
            else if(attack==Attack.Melee && elapsedAttack>=.55f && !attackApplied)
            {
                attackApplied=true;
                if(toward.magnitude<3.2f && Vector3.Dot(toward.normalized,scanDirection)>.50f)combat.ReceiveDragonHit(15,boss.position,"Удар Хранителя");
            }
            if(elapsedAttack>=1.55f)
            {
                attack=Attack.Rest;
                nextAttack=Time.time+(phaseTwo?1.8f:2.2f);
                ClearWarning();
            }
        }

        private void BeginAttack(Vector3 toward)
        {
            cycle++;
            if(cycle%5==0)
            {
                attack=Attack.TimeStop;
                timeWindupAt=Time.unscaledTime;
                GameJamPolish.For(combat)?.Charge();
                Play(skill,true);
                glitchUntil=timeWindupAt+.45f;
                Speak("Устранить ошибку.",errorVoice,2.1f);
                return;
            }
            var observation=brain.Snapshot(phaseTwo?2:1,cycle,toward.magnitude,Vulnerable);
            attack=brain.Choose(observation) switch
            {
                MatrixBrain.Move.Melee=>Attack.Melee,
                MatrixBrain.Move.Tiles=>Attack.Tiles,
                MatrixBrain.Move.Scan=>Attack.Scan,
                _=>Attack.Pulse
            };
            // Open the first encounter with a readable reflection opportunity.
            if(cycle==1)
            {
                attack=Attack.Pulse;
                Speak("Обнаружено нарушение протокола. Запускаю процедуру устранения.",startVoice,8f,true);
                nextVoice=Mathf.Max(nextVoice,priorityVoiceUntil+.5f);
            }
            Debug.Log($"MATRIX AI {brain.Source} · {attack} · encounter {brain.Attempts + 1}");
            if(cycle==3 && observation.samples>=8)
                Speak("Поведенческий паттерн распознан. Адаптация.",null,2f);
            attackAt=Time.time;attackApplied=false;
            lockedPosition=combat.transform.position;
            scanDirection=boss.forward;
            lockedAimPoint=combat.Aim.position;
            Play(ClipFor(attack),true);
            if(attack==Attack.Tiles)
            {
                for(int i=0;i<tiles.Count;i++)
                {
                    Vector3 at=tiles[i].position;
                    bool danger=FlatDistance(at,lockedPosition)<(phaseTwo?4.25f:2.7f);
                    if(phaseTwo && i%9==cycle%9)danger=true;
                    if(danger)panels[i].sharedMaterial=orange;
                }
            }
            else if(attack==Attack.Scan)
            {
                for(int i=0;i<tiles.Count;i++)
                {
                    Vector3 delta=Vector3.ProjectOnPlane(tiles[i].position-boss.position,Vector3.up);
                    if(delta.sqrMagnitude>.01f && Vector3.Dot(delta.normalized,scanDirection)>.35f)panels[i].sharedMaterial=orange;
                }
            }
            if (attack==Attack.Scan) GameJamPolish.For(combat)?.MatrixScan(boss.position);
            else if (attack!=Attack.Pulse) GameJamPolish.For(combat)?.EnemyCast(boss.position);
        }

        private void UpdateGuideHint()
        {
            if(GameJamPolish.For(combat)?.ChoosingReward==true){guideHints.Hide();return;}
            string state, line;
            if(InDimension || dimensionAt>0f)
            {state="dimension";line="Соедини три блока с разъёмами того же цвета. Удерживай E.";}
            else if(won)
            {state="won";line="Матрица отключена. Дождись дешифровки способности и пройди в портал.";}
            else if(frozen)
            {state="frozen";line="Время остановлено. Дождись восстановления движения.";}
            else if(attack==Attack.TimeStop)
            {state="time";line="Таймстоп заряжается. Пока можешь двигаться, отойди подальше.";}
            else if(pulse && !pulseReflected)
            {state="pulse";line="Импульс приближается. Повернись к нему и подними щит.";}
            else if(attack==Attack.Tiles && !attackApplied)
            {state="tiles";line="Красные плиты опасны. Немедленно покинь отмеченную область.";}
            else if(attack==Attack.Scan && !attackApplied)
            {state="scan";line="Волна сканирования. Уклоняйся в сторону из конуса.";}
            else if(attack==Attack.Melee && !attackApplied)
            {state="melee";line="Хранитель замахнулся. Увеличь дистанцию.";}
            else if(Vulnerable)
            {state="open";line="Защита снята. Сейчас можно наносить урон ядру.";}
            else
            {state="shield";line="Бей даже через щит. Отрази один импульс ПКМ, чтобы открыть ядро на 14 секунд.";}
            guideHints.Show(state,line,phaseTwo?2:1,combat.ShieldHeld);
        }

        private void BeginFrozen(float now)
        {
            combat.GetComponent<CombatImpact>()?.Clear();
            frozen=true;
            frozenAt=now;
            frozenUntil=now+3f;
            frozenScale=Time.timeScale;
            frozenStrikeAt=0f;
            timeStrikeLanded=false;
            lockedPosition=combat.transform.position;
            Time.timeScale=0f;
            GameJamPolish.For(combat)?.TimeShift();
            timeEffect=MatrixTimeField.Create(boss.position+Vector3.up*1.6f,3f);
            Play(idle,true);
        }

        private void AdvanceFrozen(float now)
        {
            if(now>=frozenUntil)
            {
                EndFrozen(timeStrikeLanded);
                return;
            }
            Vector3 delta=Vector3.ProjectOnPlane(lockedPosition-boss.position,Vector3.up);
            if(frozenStrikeAt==0f)
            {
                bool aligned=true;
                if(delta.sqrMagnitude>.001f)
                {
                    Quaternion target=Quaternion.LookRotation(delta);
                    boss.rotation=Quaternion.RotateTowards(boss.rotation,target,220f*Time.unscaledDeltaTime);
                    aligned=Quaternion.Angle(boss.rotation,target)<8f;
                }
                if(delta.magnitude>2.15f)
                {
                    if(!aligned)
                    {
                        Play(idle);
                        SamplePose(idle,0);
                        return;
                    }
                    float amount=Mathf.Min(delta.magnitude-2.1f,3.5f*Time.unscaledDeltaTime);
                    if(!Physics.Raycast(boss.position+Vector3.up,boss.forward,Mathf.Max(.18f,amount),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    {boss.position+=boss.forward*amount;MoveRun(amount);}
                    else Play(idle);
                }
                else if(aligned && frozenUntil-now>.55f)
                {
                    frozenStrikeAt=now;
                    scanDirection=boss.forward;
                    Play(ClipFor(Attack.Melee),true);
                }
            }
            if(frozenStrikeAt>0f)
            {
                float phase=Mathf.Clamp01((now-frozenStrikeAt)/.72f);
                if(currentClip && model)SamplePose(currentClip,phase*currentClip.length);
                if(phase>=.55f && delta.magnitude<2.6f && Vector3.Dot(delta.normalized,scanDirection)>.48f)
                    timeStrikeLanded=true;
            }
        }

        private void EndFrozen(bool damage)
        {
            if(!frozen)return;
            frozen=false;
            GameJamPolish.For(combat)?.TimeShift();
            if(Mathf.Approximately(Time.timeScale,0))Time.timeScale=frozenScale;
            if(timeEffect)Destroy(timeEffect.gameObject);
            attack=Attack.Rest;nextAttack=Time.time+1.4f;Play(idle,true);
            if(damage)combat.ReceiveDragonHit(17,boss.position,"Время восстановлено · удар Хранителя");
        }

        private void LaunchPulse()
        {
            GameJamPolish.For(combat)?.MatrixPulse(boss.position);
            if(pulse)Destroy(pulse);
            pulse=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pulse.name="Matrix charge";
            pulse.transform.position=boss.position+Vector3.up*1.65f;
            pulse.transform.localScale=Vector3.one*.55f;
            pulse.GetComponent<Collider>().enabled=false;
            pulse.GetComponent<Renderer>().sharedMaterial=violet;
            pulseDirection=(lockedAimPoint-pulse.transform.position).normalized;
            pulseExpires=Time.time+5f;pulseReflected=false;
        }

        private void AdvancePulse()
        {
            if(!pulse)return;
            Vector3 old=pulse.transform.position;
            Vector3 target=pulseReflected?boss.position+Vector3.up*1.5f:combat.Aim.position;
            if(pulseReflected)pulseDirection=(target-old).normalized;
            Vector3 next=old+pulseDirection*(pulseReflected?14f:8f)*Time.deltaTime;
            Vector3 delta=next-old;
            float ratio=delta.sqrMagnitude>.000001f?Mathf.Clamp01(Vector3.Dot(target-old,delta)/delta.sqrMagnitude):0;
            bool hit=(old+delta*ratio-target).sqrMagnitude<.65f*.65f;
            if(Time.time>pulseExpires || PulseObstructed(old,hit?old+delta*ratio:next))
            {Destroy(pulse);pulse=null;return;}
            if(hit)
            {
                if(pulseReflected)
                {
                    Destroy(pulse);pulse=null;
                    if(brokenPylons<pylons.Count)
                    {
                        brokenPylons=Mathf.Min(pylons.Count,brokenPylons+1);
                        GameJamPolish.For(combat)?.MatrixPylon(pylons[brokenPylons-1].position);
                        pylons[brokenPylons-1].gameObject.SetActive(false);
                        vulnerableUntil=Time.time+14f;glitchUntil=Time.unscaledTime+.7f;
                    }
                    else Damage(18);
                    return;
                }
                if(combat.TryReflectFireball(pulseDirection))
                { brain.Reflected();pulseReflected=true;pulseDirection=(boss.position+Vector3.up*1.5f-old).normalized; pulse.GetComponent<Renderer>().sharedMaterial=teal; }
                else {combat.ReceiveDragonHit(12,boss.position,"Импульс матрицы");Destroy(pulse);pulse=null;return;}
            }
            else pulse.transform.position=next;
        }

        private bool PulseObstructed(Vector3 start,Vector3 end)
        {
            Vector3 path=end-start;
            if(path.sqrMagnitude<.000001f)return false;
            int count=Physics.RaycastNonAlloc(start,path.normalized,pulseObstructions,path.magnitude,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++)
            {
                Transform obstacle=pulseObstructions[i].transform;
                // Actor hits are resolved by the sphere/segment check above, not
                // treated as walls (the player capsule can overlap the camera).
                if(!obstacle || obstacle==combat.transform || obstacle.IsChildOf(combat.transform) ||
                    obstacle==boss || obstacle.IsChildOf(boss))continue;
                return true;
            }
            return false;
        }

        public bool Strike(Ray ray,float reach,int damage,out string feedback)
        {
            feedback="";
            if(!InArena || won || InDimension || dimensionAt>0f)return false;
            var hitbox=new Bounds(boss.position+Vector3.up*1.55f,new Vector3(2.65f,3.6f,2.65f));
            float allowedReach=reach+.55f;
            Vector3 contact;
            if(hitbox.IntersectRay(ray,out float distance) && distance<=allowedReach)
                contact=ray.GetPoint(distance);
            else
            {
                // First-person weapon swings cover a small arc rather than one pixel.
                Vector3 toward=hitbox.center-ray.origin;
                contact=hitbox.ClosestPoint(ray.origin);
                if(Vector3.Distance(contact,ray.origin)>allowedReach || Vector3.Dot(ray.direction,toward.normalized)<.85f)return false;
            }
            if(PulseObstructed(ray.origin,contact))return false;
            bool open=Vulnerable;
            int applied=open?damage:Mathf.Max(1,Mathf.RoundToInt(damage*.50f));
            Damage(applied);
            feedback=won?"Хранитель матрицы повержен":$"−{applied} HP · {(open?"Ядро":"через щит")} · {Health} HP";
            return true;
        }

        public void Slam(Vector3 point)
        {
            if(InArena && !won && !InDimension && dimensionAt<=0f && FlatDistance(point,boss.position)<3.5f)Damage(Vulnerable?30:15);
        }

        private void Damage(int amount)
        {
            int before=Health;
            Health=Mathf.Max(0,Health-amount);
            combat.ConfirmEnemyHit(before-Health);
            if(Health>0)EnemyHitReaction.Play(boss,before-Health);
            if(!phaseTwo && Health<=MaxHealth/2 && Health>0)
            {
                phaseTwo=true;glitchUntil=Time.unscaledTime+1.2f;
                dimensionAt=Time.unscaledTime+.85f;
                GameJamPolish.For(combat)?.Title("СБОЙ МАТРИЦЫ","ИЗОЛИРОВАННОЕ ИЗМЕРЕНИЕ");
            }
            if(Health!=0)return;
            won=true;attack=Attack.Rest;
            brain.Remember();
            if(pulse){Destroy(pulse);pulse=null;}
            ClearWarning();
            foreach(var pylon in pylons)pylon.gameObject.SetActive(false);
            if(ragdoll && model)ragdoll.SampleAnimation(model,ragdoll.length);
            boss.gameObject.SetActive(false);
            life.AwardGold(40);
            essence=Block("Essence of stopped time",arena,boss.position-Center+Vector3.up*1.45f,
                Vector3.one*.67f,violet,false);
            essence.localRotation=Quaternion.Euler(45,45,45);
            scanStarted=Time.time;
            scanned=false;
            glitchUntil=Time.unscaledTime+.8f;
        }

        private void AdvanceEssenceScan()
        {
            if(scanned)return;
            if(!essence)return;
            float progress=Mathf.Clamp01((Time.time-scanStarted)/3.2f);
            essence.Rotate(25f*Time.deltaTime,50f*Time.deltaTime,0,Space.World);
            if(architect)architect.ShowScan(essence.position,progress);
            if(progress<1f)return;
            scanned=true;
            if(architect)architect.EndScan();
            if(scanVoice)AudioSource.PlayClipAtPoint(scanVoice,essence.position,.85f);
            Destroy(essence.gameObject);
            portal.gameObject.SetActive(true);
            GameJamPolish.For(combat)?.PortalSound(portal.position);
            var polish=GameJamPolish.For(combat);
            polish?.GrantTimeStop();
            polish?.Title("СПОСОБНОСТЬ ПОЛУЧЕНА","ТАЙМСТОП · T",2.8f);
            polish?.Victory("Хранитель Матрицы");
        }

        public void ResetFight()
        {
            if(won)return;
            brain.BeginAttempt();
            if(frozen)EndFrozen(false);
            dimensionAt=0f;
            if(dimension){Destroy(dimension.gameObject);dimension=null;}
            if(entered)arena.gameObject.SetActive(true);
            Health=MaxHealth;phaseTwo=false;brokenPylons=0;vulnerableUntil=0;cycle=0;attack=Attack.Rest;nextAttack=Time.time+3.4f;
            nextGlitch=Time.unscaledTime+12f;nextVoice=Time.unscaledTime+11f;
            boss.position=Center+Vector3.up*.04f;
            if(pulse){Destroy(pulse);pulse=null;}
            foreach(var pylon in pylons)pylon.gameObject.SetActive(true);
            foreach(var tile in tiles)
            {
                Vector3 local=tile.localPosition;local.y=.025f;tile.localPosition=local;
            }
            runPhase=0;ClearWarning();Play(idle,true);
        }

        public void ReturnFromDimension()
        {
            if(dimension){dimension.gameObject.SetActive(false);Destroy(dimension.gameObject);dimension=null;}
            arena.gameObject.SetActive(true);
            movement.Respawn(Entry,Quaternion.identity,false);
            attack=Attack.Rest;
            nextAttack=Time.time+3f;
            vulnerableUntil=Time.time+14f;
            glitchUntil=Time.unscaledTime+1f;
            ClearWarning();Play(idle);
            GameJamPolish.For(combat)?.Title("СВЯЗЬ ВОССТАНОВЛЕНА","ЯДРО ОТКРЫТО",2f);
        }

        private void ClearWarning(){foreach(var panel in panels)panel.sharedMaterial=metal;}
        private static float FlatDistance(Vector3 a,Vector3 b)=>Vector2.Distance(new(a.x,a.z),new(b.x,b.z));

        private void UpdateScreen()
        {
            if(!screenTexture)return;
            Color32[] pixels=new Color32[128*64];
            float state=Vulnerable?.65f:phaseTwo?.34f:.80f;
            for(int y=0;y<64;y++)
            for(int x=0;x<128;x++)
            {
                int noise=(x*17+y*31+(int)(Time.unscaledTime*12)*53)%23;
                float value=(y%4==0?.38f:state)+noise*.007f;
                bool glitch=phaseTwo && ((y+(int)(Time.unscaledTime*9))%15<3);
                pixels[y*128+x]=glitch?new Color(.55f,.05f,.9f):new Color(value,value,value);
            }
            screenTexture.SetPixels32(pixels);screenTexture.Apply(false);
        }

        private void OnGUI()
        {
            if(Event.current.type!=EventType.Repaint || !combat || !life || life.ResolvingDeath || GameJamPolish.For(combat)?.ChoosingReward==true)return;
            label??=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,normal={textColor=new Color(.77f,1f,.97f)}};
            header??=new GUIStyle(label){fontSize=22};
            label.fontSize=Mathf.Clamp(Screen.height/42,14,26);
            header.fontSize=Mathf.Clamp(Screen.height/32,18,34);
            float w=Screen.width,h=Screen.height;
            if(Approaching && !entered) GUI.Label(new Rect(0,h*.48f,w,35),"СИГНАЛ МАТРИЦЫ · приближайся к двери",label);
            float glitch=glitchUntil-Time.unscaledTime;
            if(glitch>0)
            {
                var previous=GUI.color;
                for(int i=0;i<13;i++)
                {
                    float time=Time.unscaledTime*13f;
                    float x=Mathf.Repeat(i*.173f+time*.078f,1f)*w;
                    float y=Mathf.Repeat(i*.223f+time*.14f,1f)*h;
                    AshHudStyle.Fill(new Rect(x-w*.55f,y,w*.78f,3+i%4*5),new Color(i%2==0?.56f:0f,.2f,1f,.22f*Mathf.Clamp01(glitch*2)));
                }
                GUI.color=previous;
            }
            if(!InArena || InDimension || Cursor.lockState!=CursorLockMode.Locked)return;
            if(Time.unscaledTime<subtitleUntil)
            {
                var sub=new Rect(w*.20f,h*.66f,w*.60f,45f);
                AshHudStyle.Fill(sub,new Color(.012f,.018f,.025f,.85f));
                GUI.Label(sub,speech,label);
            }
            if(won)
            {
                string heading=scanned?"МАТРИЦА ОТКЛЮЧЕНА · портал открыт":"ДЕШИФРОВКА СПОСОБНОСТИ ХРАНИТЕЛЯ МАТРИЦЫ";
                var style=new GUIStyle(header){wordWrap=true};
                float decryptionWidth=Mathf.Min(w*.84f,780),pad=16f*AshHudStyle.Scale;
                float textHeight=style.CalcHeight(new GUIContent(heading),decryptionWidth-2*pad);
                var frame=new Rect((w-decryptionWidth)*.5f,h*.13f,decryptionWidth,Mathf.Max(80f*AshHudStyle.Scale,textHeight+pad*2+12f));
                AshHudStyle.Panel(frame,AshHudStyle.Scale);
                GUI.Label(new Rect(frame.x+pad,frame.y+pad,frame.width-2*pad,textHeight),heading,style);
                if(!scanned)
                    AshHudStyle.Meter(new Rect(frame.x+pad,frame.yMax-pad-5f,frame.width-2*pad,5f),Mathf.Clamp01((Time.time-scanStarted)/3.2f),new Color(.10f,.96f,.83f));
                return;
            }
            float width=Mathf.Min(w*.57f,620),xLeft=(w-width)*.5f,yBottom=h-145;
            AshHudStyle.Fill(new Rect(xLeft-12,yBottom-37,width+24,68),new Color(.015f,.024f,.04f,.94f));
            GUI.Label(new Rect(xLeft,yBottom-34,width,30),
                BrainSource=="GPU"?"ХРАНИТЕЛЬ МАТРИЦЫ · NEURAL":"ХРАНИТЕЛЬ МАТРИЦЫ · АДАПТАЦИЯ",header);
            AshHudStyle.Fill(new Rect(xLeft,yBottom,width,10),new Color(.12f,.06f,.20f));
            AshHudStyle.Fill(new Rect(xLeft,yBottom,width*(float)Health/MaxHealth,10),new Color(.58f,.17f,.93f));
            string hint=frozen?$"ВРЕМЯ ОСТАНОВЛЕНО · {Mathf.CeilToInt(frozenUntil-Time.unscaledTime)}":
                attack==Attack.TimeStop?$"ТАЙМСТОП · ОТОЙДИ! {Mathf.CeilToInt(timeWindupAt+3f-Time.unscaledTime)}":
                Vulnerable?"ЯДРО ОТКРЫТО · полный урон":attack==Attack.Tiles?"ПЕРЕЗАПИСЬ · уйди с красных плит":attack==Attack.Scan?"СКАНИРОВАНИЕ · уклонись Q":"ЩИТ · 50% урона · отрази импульс ПКМ";
            GUI.Label(new Rect(xLeft,yBottom+10,width,25),hint,label);
        }

        private void LateUpdate()
        {
            bool active=combat && life && boss && InArena && !InDimension && !won && !life.ResolvingDeath && boss.gameObject.activeInHierarchy;
            if (!active)
            {
                audioPoseKnown=false;
                if (mechaAudio && mechaAudio.isPlaying) mechaAudio.Stop();
                return;
            }
            bool moving=audioPoseKnown && ((boss.position-audioLastPosition).sqrMagnitude>.000004f || Quaternion.Angle(boss.rotation,audioLastRotation)>.2f);
            bool animating=attack!=Attack.Rest || frozen;
            audioLastPosition=boss.position; audioLastRotation=boss.rotation; audioPoseKnown=true;
            var polish=GameJamPolish.For(combat);
            if (polish && polish.MatrixMecha)
            {
                if (!mechaAudio) mechaAudio=GameJamPolish.SpatialSource(boss,polish.MatrixMecha,.27f,true);
                float targetVolume=(moving || animating)?.27f:0f;
                mechaAudio.volume=Mathf.MoveTowards(mechaAudio.volume,targetVolume,Time.unscaledDeltaTime*1.8f);
                if (!mechaAudio.isPlaying) mechaAudio.Play();
            }
        }

        private void OnDestroy()
        {
            if(frozen)EndFrozen(false);
            if(pulse)Destroy(pulse);
            if(screenTexture)Destroy(screenTexture);
            foreach(var material in ownedMaterials)if(material)Destroy(material);
        }
    }
}
