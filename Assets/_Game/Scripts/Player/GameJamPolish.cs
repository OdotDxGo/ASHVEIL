using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    [RequireComponent(typeof(AssassinCombat))]
    public sealed class GameJamPolish : MonoBehaviour
    {
        private AssassinCombat combat;
        private AssassinSurvival life;
        private Stamina stamina;
        private CharacterController motor;
        private AudioSource audio, atmosphere;
        private AudioClip step, swing, heavy, shield, pull, hit, reward, wind, enemyAttack, projectile;
        private AudioClip jump, land, dash, breath, death, respawn;
        private AudioSource breathing;
        private AudioClip critical, reflection, timeTick, timeBlast, heavyStep, dragonWings, dragonRoar;
        private AudioClip dragonFire, matrixMecha, matrixScan, matrixPulse, matrixPylon;
        private AudioClip goldSound, buttonSound, pickupSound, portalSound;
        private AudioSource clockAudio, blastAudio, chargeAudio;
        private float clockStopAt, chargeStopAt;
        private readonly List<AudioClip> generatedClips = new();
        private readonly Dictionary<Transform, (Vector3 position, float distance)> heavySteps = new();
        private bool breathTriggered;
        private readonly HashSet<Component> windingEnemies = new();
        private readonly HashSet<string> seen = new();
        private readonly HashSet<string> earned = new();
        private readonly Queue<string> rewards = new();
        private RewardCardMenu cardMenu;
        private Color originalAmbient, originalFog;
        private float nextStep, titleUntil, titleStart, rewardUntil;
        private string title, subtitle, rewardText;
        private int previousGold;
        private bool opening, openingFirstFrame;
        private Quaternion openingAim;
        private bool timeStopUnlocked, playerTimeStopped;
        private float playerStopUntil, playerStopReady, playerStopScale;
        private MatrixTimeField playerTimeEffect;
        private bool finalePending,finaleActive,finaleCompleted;
        private float finaleReadyAt,finaleStarted,finaleScale;
        private Transform finaleDragon;
        private Quaternion finaleAimStart,finaleAimTarget;
        private ArchitectGuide finaleGuide;
        private static readonly string[] FinaleLines={
            "Ты доказал, что достоин силы, которую несёшь.",
            "Ты вышел за пределы моих расчётов. Но то, что ждёт тебя дальше, ещё неизвестно.",
            "Это только начало, Хан. Твоя история ещё не закончена."
        };

        public static GameJamPolish For(Component player) => player ? player.GetComponent<GameJamPolish>() : null;
        public bool Opening => finaleActive || (opening && (!openingFirstFrame || Time.unscaledTime < titleUntil));
        public bool FinaleActive => finaleActive;
        public bool ChoosingReward => cardMenu != null && cardMenu.IsOpen;
        public bool PlayerTimeStopActive => playerTimeStopped;
        public float TimeStopCooldown => Mathf.Max(0,playerStopReady-Time.unscaledTime);
        public bool TimeStopUnlocked => timeStopUnlocked;
        public void GrantTimeStop()
        {
            timeStopUnlocked=true;
            Discover("Таймстоп открыт · T");
        }
        public void Swing(bool strong) => Play(strong || combat.UsesHammer ? heavy : swing, .52f, combat.UsesHammer ? (strong ? .70f : .82f) : 1f);
        public void JumpSound() => Play(jump, .48f);
        public void LandSound() => Play(land, .44f);
        public void DashSound() => Play(dash, .48f);
        public void DeathSound() { breathing.Stop(); Play(death, .65f); }
        public void RespawnSound() => StartCoroutine(PlayRespawn());
        private System.Collections.IEnumerator PlayRespawn()
        {
            yield return new WaitForSecondsRealtime(.35f);
            Play(respawn, .48f);
        }
        public void Shield() => Play(shield, .48f);
        public void Pull() => Charge(1.65f);
        public void Hit() => Play(hit, .39f);
        public void Critical() => Play(critical, .55f);
        public void GoldSound() => Play(goldSound, .55f);
        public void ButtonSound() => Play(buttonSound, .40f);
        public void PickupSound() => Play(pickupSound, .52f);
        public void PortalSound(Vector3 position) => SpatialCue(portalSound,position,.7f);
        public void Reflection() => Play(reflection, .48f);
        public void Charge(float duration = 3f)
        {
            if (!pull || !chargeAudio) return;
            chargeAudio.Stop(); chargeAudio.PlayOneShot(pull, .4f);
            chargeStopAt = Time.unscaledTime + duration;
        }
        public void TimeShift()
        {
            if (!clockAudio || !blastAudio) return;
            clockAudio.Stop(); blastAudio.Stop();
            if (timeTick) clockAudio.PlayOneShot(timeTick, .38f);
            if (timeBlast) blastAudio.PlayOneShot(timeBlast, .52f);
            clockStopAt = Time.unscaledTime + 1.4f;
        }
        public void HeavyFootstep(Transform actor)
        {
            if (!actor || !heavyStep || !actor.gameObject.activeInHierarchy) return;
            var pos = actor.position;
            if (!heavySteps.TryGetValue(actor, out var state)) { heavySteps[actor] = (pos, 0); return; }
            float delta = Vector3.ProjectOnPlane(pos-state.position, Vector3.up).magnitude;
            float distance = delta > 2.5f ? 0 : state.distance + delta;
            if (distance >= .95f)
            {
                distance = 0;
                if ((pos-transform.position).sqrMagnitude < 625f) AudioSource.PlayClipAtPoint(heavyStep, pos, .50f);
            }
            heavySteps[actor] = (pos, distance);
        }
        public void DragonRoar(Vector3 pos) { if (dragonRoar) AudioSource.PlayClipAtPoint(dragonRoar, pos, .6f); }
        public AudioClip DragonWings => dragonWings;
        public AudioClip DragonFire => dragonFire;
        public AudioClip MatrixMecha => matrixMecha;
        public void MatrixScan(Vector3 position) => SpatialCue(matrixScan, position, .58f);
        public void MatrixPulse(Vector3 position)
        {
            SpatialCue(matrixPulse,position,.75f);
            SpatialCue(projectile,position,.25f);
        }
        public void MatrixPylon(Vector3 position) => SpatialCue(matrixPylon,position,.7f);
        public static AudioSource SpatialSource(Transform anchor, AudioClip clip, float volume, bool loop)
        {
            var source=anchor.gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false; source.clip=clip; source.volume=volume; source.loop=loop;
            source.spatialBlend=.8f; source.minDistance=5f; source.maxDistance=32f;
            return source;
        }
        private void SpatialCue(AudioClip clip,Vector3 position,float volume)
        {
            if (!clip) return;
            var emitter=new GameObject("Encounter audio · "+clip.name);
            emitter.transform.position=position;
            var source=SpatialSource(emitter.transform,clip,volume,false);
            source.Play(); Destroy(emitter,clip.length+.1f);
        }
        public void EnemyCast(Vector3 position) => AudioSource.PlayClipAtPoint(projectile, position, .5f);
        public void Discover(string message, bool playReward=true)
        {
            rewardText = message;
            rewardUntil = Time.unscaledTime + 3.2f;
            if(playReward)Play(reward, .65f);
        }

        private void Awake()
        {
            combat = GetComponent<AssassinCombat>();
            life = GetComponent<AssassinSurvival>();
            stamina = GetComponent<Stamina>();
            motor = GetComponent<CharacterController>();
            audio = gameObject.AddComponent<AudioSource>();
            audio.playOnAwake = false;
            atmosphere = gameObject.AddComponent<AudioSource>();
            atmosphere.playOnAwake = false;
            atmosphere.loop = true;
            atmosphere.volume = .10f;
            step = Resources.Load<AudioClip>("PlayerAudio/Step") ?? Tone("Footstep", .14f, 85, 50, .8f);
            swing = Resources.Load<AudioClip>("PlayerAudio/Swing") ?? Tone("Weapon sweep", .27f, 470, 100, .8f);
            heavy = swing;
            jump = Resources.Load<AudioClip>("PlayerAudio/Jump");
            land = Resources.Load<AudioClip>("PlayerAudio/Land");
            dash = Resources.Load<AudioClip>("PlayerAudio/Dash");
            breath = Resources.Load<AudioClip>("PlayerAudio/Breath");
            death = Resources.Load<AudioClip>("PlayerAudio/Death");
            respawn = Resources.Load<AudioClip>("PlayerAudio/Respawn");
            breathing = gameObject.AddComponent<AudioSource>();
            breathing.playOnAwake = false;
            breathing.clip = breath;
            breathing.volume = .26f;
            shield = Resources.Load<AudioClip>("PlayerAudio/MagicShield") ?? Tone("Violet ward", .65f, 180, 520, .22f);
            pull = Resources.Load<AudioClip>("PlayerAudio/MagicCharge") ?? Tone("Soul grasp", .5f, 480, 90, .35f);
            hit = Resources.Load<AudioClip>("PlayerAudio/EnemyDamage") ?? Tone("Enemy impact", .23f, 120, 60, .6f);
            critical = Resources.Load<AudioClip>("PlayerAudio/Critical");
            reflection = Resources.Load<AudioClip>("PlayerAudio/Reflection");
            timeTick = Resources.Load<AudioClip>("PlayerAudio/TimeTick");
            timeBlast = Resources.Load<AudioClip>("PlayerAudio/TimeBlast");
            heavyStep = Resources.Load<AudioClip>("PlayerAudio/HeavyStep");
            dragonWings = Resources.Load<AudioClip>("PlayerAudio/DragonWings");
            dragonRoar = Resources.Load<AudioClip>("PlayerAudio/DragonRoar");
            dragonFire = Resources.Load<AudioClip>("PlayerAudio/DragonFire");
            matrixMecha = Resources.Load<AudioClip>("PlayerAudio/MatrixMecha");
            matrixScan = Resources.Load<AudioClip>("PlayerAudio/MatrixScan");
            matrixPulse = Resources.Load<AudioClip>("PlayerAudio/MatrixPulse");
            matrixPylon = Resources.Load<AudioClip>("PlayerAudio/MatrixPylon");
            goldSound = Resources.Load<AudioClip>("PlayerAudio/Gold");
            buttonSound = Resources.Load<AudioClip>("PlayerAudio/Button");
            pickupSound = Resources.Load<AudioClip>("PlayerAudio/Pickup");
            portalSound = Resources.Load<AudioClip>("PlayerAudio/Portal");
            clockAudio = gameObject.AddComponent<AudioSource>(); clockAudio.playOnAwake = false;
            blastAudio = gameObject.AddComponent<AudioSource>(); blastAudio.playOnAwake = false;
            chargeAudio = gameObject.AddComponent<AudioSource>(); chargeAudio.playOnAwake = false;
            enemyAttack = Tone("Enemy warning", .32f, 75, 125, .65f);
            projectile = Tone("Fireball launch", .38f, 260, 85, .75f);
            reward = Tone("Soul reward", .85f, 392, 660, .08f);
            wind = Tone("Dungeon atmosphere", 4f, 39, 39, .55f, true);
            atmosphere.clip = wind;
            cardMenu = new RewardCardMenu(ButtonSound);
        }

        private void Start()
        {
            originalAmbient = RenderSettings.ambientLight;
            originalFog = RenderSettings.fogColor;
            previousGold = life ? life.Gold : 0;
            atmosphere.Play();
            if (combat.HasTutorial)
            {
                SecretRuneCache.Create(life);
                combat.InstallMatrix();
                openingAim=combat.Aim.localRotation;
                opening = true;
                Title("ASHVEIL", "За завесой даже время может сломаться", 4f);
            }
        }

        public void Title(string name, string description, float seconds = 2.8f)
        {
            if (!seen.Add(name)) return;
            title = name;
            subtitle = description;
            titleStart = Time.unscaledTime;
            titleUntil = titleStart + seconds;
            if (!opening) Play(reward, .35f);
        }

        public void Victory(string name)
        {
            if (!earned.Add(name)) return;
            rewards.Enqueue(name);
            Discover("Победа · " + name + " · выбери дар");
        }

        public void BeginDragonFinale(Transform dragon)
        {
            if(finalePending || finaleActive || finaleCompleted)return;
            finalePending=true;finaleDragon=dragon;finaleReadyAt=Time.time+.8f;
        }

        private bool UpdateDragonFinale()
        {
            if(finalePending && !playerTimeStopped && Time.timeScale>0f && Time.time>=finaleReadyAt && !ChoosingReward)
            {
                finalePending=false;finaleActive=true;finaleStarted=Time.unscaledTime;
                GetComponent<CombatImpact>()?.Clear();
                finaleScale=Time.timeScale;Time.timeScale=0f;
                finaleAimStart=combat.Aim.localRotation;
                Vector3 target=finaleDragon?finaleDragon.position+Vector3.up*1.35f:combat.Aim.position+combat.Aim.forward*4f;
                Vector3 delta=target-combat.Aim.position;
                finaleAimTarget=delta.sqrMagnitude>.1f?Quaternion.Inverse(combat.Aim.parent.rotation)*Quaternion.LookRotation(delta,Vector3.up):finaleAimStart;
                finaleGuide=FindFirstObjectByType<ArchitectGuide>();
                if(finaleGuide)finaleGuide.BeginFinale();
                Discover("Красный дракон повержен",false);
            }
            if(!finaleActive)return false;
            float age=Time.unscaledTime-finaleStarted;
            var keys=Keyboard.current;
            if(age>=11.7f || (age>1.2f && (keys?.spaceKey.wasPressedThisFrame==true || keys?.enterKey.wasPressedThisFrame==true)))
            {
                EndDragonFinale(true);
                return true;
            }
            return true;
        }

        private void EndDragonFinale(bool award)
        {
            if(!finaleActive)return;
            finaleActive=false;finaleCompleted=true;
            if(finaleGuide)finaleGuide.EndFinale();
            if(combat)combat.Aim.localRotation=finaleAimStart;
            if(Mathf.Approximately(Time.timeScale,0f))Time.timeScale=finaleScale;
            if(!award)return;
            Victory("Красный дракон");
            if(!ChoosingReward && rewards.Count>0)cardMenu.Open(rewards.Peek());
        }

        private void Update()
        {
            if (clockAudio.isPlaying && Time.unscaledTime >= clockStopAt) clockAudio.Stop();
            if (chargeAudio.isPlaying && Time.unscaledTime >= chargeStopAt) chargeAudio.Stop();
            if(playerTimeStopped && (Time.unscaledTime>=playerStopUntil || life?.ResolvingDeath==true))
                FinishPlayerTimeStop();
            if (!life || life.ResolvingDeath) return;
            if(UpdateDragonFinale())return;
            if (stamina && stamina.Fraction < .25f && !breathTriggered && breath)
            {
                breathTriggered = true;
                breathing.Play();
            }
            else if (stamina && stamina.Fraction > .65f)
            {
                breathTriggered = false;
                if (breathing.isPlaying) breathing.Stop();
            }
            var keys = Keyboard.current;
            bool timeKey=keys?.rKey.wasPressedThisFrame==true || (keys?.tKey.wasPressedThisFrame==true && !HasContextInteraction());
            if(timeStopUnlocked && !playerTimeStopped && !ChoosingReward && !Opening && Time.timeScale>0f &&
                Cursor.lockState==CursorLockMode.Locked && Time.unscaledTime>=playerStopReady && timeKey)
            {
                GetComponent<CombatImpact>()?.Clear();
                combat.PreparePlayerTimeStop();
                playerStopScale=Time.timeScale;
                playerTimeStopped=true;
                playerStopUntil=Time.unscaledTime+3f;
                playerStopReady=Time.unscaledTime+20f;
                Time.timeScale=0f;
                playerTimeEffect=MatrixTimeField.Create(transform.position+Vector3.up,3f);
                TimeShift();
            }
            if (opening && (openingFirstFrame && Time.unscaledTime >= titleUntil || keys?.spaceKey.wasPressedThisFrame == true))
            {
                opening = false;
                titleUntil = Time.unscaledTime;
                combat.Aim.localRotation=openingAim;
            }
            Vector3 p = transform.position;
            Color ambient = originalAmbient, fog = originalFog;
            if (combat.HasTutorial)
            {
                if (p.x < -80f) { ambient = new Color(.49f,.37f,.27f); fog = new Color(.17f,.105f,.09f); }
                else if (combat.Matrix && combat.Matrix.InArena) { ambient = new Color(.36f,.38f,.49f); fog = new Color(.06f,.09f,.14f); }
                else if (p.x > 79f) { ambient = new Color(.46f,.40f,.43f); fog = new Color(.15f,.11f,.15f); }
                else if (p.z > 104f) { ambient = new Color(.33f,.38f,.50f); fog = new Color(.08f,.11f,.20f); }
                else if (p.z > 59f) { ambient = new Color(.48f,.39f,.29f); fog = new Color(.15f,.10f,.065f); }
            }
            else if (p.z > 58f) { ambient=new Color(.51f,.39f,.29f); fog=new Color(.20f,.13f,.10f); }
            else if (p.z > 7f) { ambient=new Color(.40f,.43f,.49f); fog=new Color(.13f,.16f,.21f); }
            float blend = 1f - Mathf.Exp(-Time.deltaTime * 1.8f);
            RenderSettings.ambientLight = Color.Lerp(RenderSettings.ambientLight, ambient, blend);
            RenderSettings.fogColor = Color.Lerp(RenderSettings.fogColor, fog, blend);
            if (motor && motor.isGrounded && GetComponent<AssassinMovement>()?.IsDashing != true && GetComponent<AssassinMovement>()?.IsSliding != true && new Vector2(motor.velocity.x,motor.velocity.z).sqrMagnitude > .4f && Time.time >= nextStep)
            {
                nextStep = Time.time + Mathf.Clamp(1.6f / Mathf.Max(1f,motor.velocity.magnitude), .22f,.55f);
                Play(step,.33f);
            }
            CueEnemy(combat.Target,combat.DummyWindingUp);
            CueEnemy(combat.Archer,combat.Archer && combat.Archer.Drawing);
            CueEnemy(combat.Skeleton,combat.Skeleton && combat.Skeleton.WindingUp);
            CueEnemy(combat.Boss,combat.Boss && combat.Boss.WindingUp);
            if (combat.Skeleton && combat.Skeleton.Health > 0) HeavyFootstep(combat.Skeleton.transform);
            if (combat.Boss && combat.Boss.Health > 0) HeavyFootstep(combat.Boss.transform);
            CueEnemy(combat.Mimic,combat.Mimic && combat.Mimic.WindingUp);
            CueEnemy(combat.Rats,combat.Rats && combat.Rats.WindingUp);
            if (life.Gold > previousGold) { GoldSound(); Discover("+" + (life.Gold - previousGold) + " золота",false); }
            previousGold = life.Gold;
            if (ChoosingReward)
            {
                int result=cardMenu.Tick();
                if (result==0) { life.AddJamDamage(4); Claim("Сила · +4 урона"); }
                else if (result==1) { stamina.IncreaseCapacity(20f); Claim("Выносливость · +20"); }
                else if (result==2) { life.AddJamHealth(20); Claim("Жизнь · +20 HP"); }
            }
            else if (rewards.Count > 0 && !Opening && Time.unscaledTime >= titleUntil && Time.timeScale > 0f)
            {
                GetComponent<CombatImpact>()?.Clear();
                cardMenu.Open(rewards.Peek());
            }
        }

        private void Claim(string message) { rewards.Dequeue(); Discover(message); }
        private bool HasContextInteraction()
        {
            if(life.InteractionFrame==Time.frameCount || life.HasInteraction || combat.Mimic?.CanOpen==true)return true;
            foreach(var cache in FindObjectsByType<KurganCache>(FindObjectsSortMode.None))if(cache.CanOpen())return true;
            foreach(var rune in FindObjectsByType<SecretRuneCache>(FindObjectsSortMode.None))if(rune.Near())return true;
            return false;
        }
        private void FinishPlayerTimeStop()
        {
            if(!playerTimeStopped)return;
            playerTimeStopped=false;
            TimeShift();
            if(Mathf.Approximately(Time.timeScale,0))Time.timeScale=playerStopScale;
            if(playerTimeEffect)Destroy(playerTimeEffect.gameObject);
            combat?.FinishPlayerTimeStop();
        }
        private void LateUpdate()
        {
            if(finaleActive)
            {
                float age=Time.unscaledTime-finaleStarted;
                combat.Aim.localRotation=Quaternion.Slerp(finaleAimStart,finaleAimTarget,Mathf.SmoothStep(0,1,Mathf.Clamp01(age/1.25f)));
                if(finaleGuide)finaleGuide.PoseFinale(combat.Aim,age);
                return;
            }
            if (opening && Opening && openingFirstFrame)
            {
                float progress=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-titleStart)/2.8f));
                combat.Aim.localRotation=openingAim*Quaternion.Euler(Mathf.Lerp(18f,0f,progress),0,0);
            }
        }
        private void CueEnemy(Component enemy,bool winding)
        {
            if (!enemy) return;
            if (!winding) { windingEnemies.Remove(enemy); return; }
            if (Vector3.SqrMagnitude(enemy.transform.position-transform.position)<225f && windingEnemies.Add(enemy))
                AudioSource.PlayClipAtPoint(enemyAttack,enemy.transform.position,.36f);
        }
        private void Play(AudioClip clip, float volume, float pitchScale = 1f)
        {
            if (!clip || !audio) return;
            audio.pitch = Random.Range(.92f,1.08f) * pitchScale;
            audio.PlayOneShot(clip,volume);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || !life || life.ResolvingDeath) return;
            if(finaleActive){DrawDragonFinale();return;}
            if (opening && !openingFirstFrame)
            {
                openingFirstFrame=true;
                titleStart=Time.unscaledTime;
                titleUntil=titleStart+4f;
            }
            int depth=GUI.depth;
            GUI.depth=-100;
            float w=Screen.width, h=Screen.height;
            float remaining=titleUntil-Time.unscaledTime;
            var centered=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=Mathf.Clamp(Screen.height/22,22,48),normal={textColor=new Color(1f,.88f,.62f)}};
            var small=new GUIStyle(centered){fontSize=Mathf.Clamp(Screen.height/40,14,26),fontStyle=FontStyle.Normal};
            if (remaining > 0)
            {
                float age=Time.unscaledTime-titleStart;
                float alpha=Mathf.Clamp01(Mathf.Min(age*3f,remaining*2f));
                if(opening) Fill(new Rect(0,0,w,h),new Color(0,0,0,Mathf.Clamp01(1f-age/2.5f)));
                Fill(new Rect(0,0,w,h*.12f),new Color(0,0,0,alpha*.92f));
                Fill(new Rect(0,h*.88f,w,h*.12f),new Color(0,0,0,alpha*.92f));
                Fill(new Rect(w*.12f,h*.37f,w*.76f,h*.20f),new Color(.015f,.025f,.025f,alpha*.88f));
                GUI.Label(new Rect(0,h*.39f,w,h*.09f),title,centered);
                GUI.Label(new Rect(0,h*.48f,w,h*.06f),subtitle,small);
                if(opening) GUI.Label(new Rect(0,h*.91f,w,h*.05f),"Пробел · пропустить",small);
            }
            if (ChoosingReward) cardMenu.Draw();
            if (rewardUntil>Time.unscaledTime && rewards.Count==0 && remaining<=0)
                GUI.Label(new Rect(0,h*.2f,w,50),rewardText,small);
            GUI.depth=depth;
        }

        private void DrawDragonFinale()
        {
            float age=Time.unscaledTime-finaleStarted,w=Screen.width,h=Screen.height,s=AshHudStyle.Scale;
            int depth=GUI.depth;GUI.depth=-350;
            float alpha=Mathf.SmoothStep(0,1,Mathf.Clamp01(age/.5f));
            Fill(new Rect(0,0,w,h*.12f),new Color(0,0,0,.96f*alpha));
            Fill(new Rect(0,h*.78f,w,h*.22f),new Color(0,0,0,.96f*alpha));
            var titleStyle=AshHudStyle.Label(Mathf.Clamp(Mathf.RoundToInt(24*s),16,36),AshHudStyle.Gold,TextAnchor.MiddleCenter,true);
            GUI.Label(new Rect(0,h*.025f,w,h*.06f),"КРАСНЫЙ ДРАКОН ПОВЕРЖЕН",titleStyle);
            int index=Mathf.Clamp(Mathf.FloorToInt(age/3.9f),0,FinaleLines.Length-1);
            var bodyStyle=new GUIStyle(AshHudStyle.Label(Mathf.Clamp(Mathf.RoundToInt(23*s),17,32),AshHudStyle.Text,TextAnchor.MiddleCenter)){wordWrap=true};
            float width=Mathf.Min(w*.86f,1000*s),pad=14*s,portrait=102*s;
            float textWidth=width-portrait-3*pad;
            float textHeight=bodyStyle.CalcHeight(new GUIContent(FinaleLines[index]),textWidth);
            var panel=new Rect((w-width)*.5f,h*.79f,width,Mathf.Max(portrait+12*s,textHeight+48*s));
            AshHudStyle.Panel(panel,s);
            AshHudStyle.Portrait(new Rect(panel.x+pad,panel.center.y-portrait*.5f,portrait,portrait),.98f);
            float textX=panel.x+portrait+2*pad;
            float contentY=panel.center.y-(textHeight+33*s)*.5f;
            GUI.Label(new Rect(textX,contentY,textWidth,23*s),"АРХИТЕКТОР",titleStyle);
            GUI.Label(new Rect(textX,contentY+29*s,textWidth,textHeight),FinaleLines[index],bodyStyle);
            GUI.Label(new Rect(0,h*.95f,w,h*.04f),"ПРОБЕЛ / ENTER · продолжить",AshHudStyle.Label(Mathf.RoundToInt(13*s),AshHudStyle.Text,TextAnchor.MiddleCenter));
            GUI.depth=depth;
        }

        private static void Fill(Rect rect,Color color)
        {
            var saved=GUI.color; GUI.color=color; GUI.DrawTexture(rect,Texture2D.whiteTexture); GUI.color=saved;
        }

        private AudioClip Tone(string name,float seconds,float first,float last,float noiseAmount,bool loop=false)
        {
            const int rate=22050;
            int count=Mathf.RoundToInt(seconds*rate);
            var samples=new float[count];
            var random=new System.Random(name.Length*173);
            float phase=0f, filtered=0f;
            for(int i=0;i<count;i++)
            {
                float t=i/(float)count;
                phase+=Mathf.Lerp(first,last,t)*Mathf.PI*2f/rate;
                filtered=Mathf.Lerp(filtered,(float)random.NextDouble()*2f-1f,.12f);
                float envelope=loop?Mathf.Sin(t*Mathf.PI):Mathf.Min(1,t*28f)*Mathf.Pow(1-t,2);
                samples[i]=(Mathf.Sin(phase)*.45f+filtered*noiseAmount)*envelope;
            }
            var clip=AudioClip.Create(name,count,1,rate,false); clip.SetData(samples,0); generatedClips.Add(clip); return clip;
        }

        private void OnDestroy()
        {
            EndDragonFinale(false);
            FinishPlayerTimeStop();
            cardMenu?.Close();
            foreach(var clip in generatedClips) if(clip) Destroy(clip);
        }
    }
}
