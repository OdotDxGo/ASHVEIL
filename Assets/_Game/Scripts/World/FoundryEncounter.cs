using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    public sealed class FoundryEncounter : MonoBehaviour
    {
        private sealed class Fighter
        {
            public GameObject Body;
            public Animator Animator;
            public CharacterController Motor;
            public int Health;
            public float Ready, Strike, RiseUntil;
            public int State;
            public FoundrySummonEffect Summon;
            public bool Rising;
            public float LaunchUntil;
            public float LaunchGround;
            public float Expires;
            public Transform Lift;
        }

        private sealed class Bolt
        {
            public GameObject Art;
            public Vector3 Velocity;
            public float Expires;
            public int Bounces;
            public bool Reflected;
            public int Damage;
        }

        [SerializeField] private GameObject keeperPrefab, skeletonPrefab;
        [SerializeField] private Material fire, rune, debris, fireball;
        [SerializeField] private AssassinCombat player;
        private readonly List<Fighter> skeletons = new();
        private readonly List<Fighter> allies = new();
        private ArchitectGuide architect;
        private GameObject keeperEcho;
        private Material allyMaterial;
        private GUIStyle rewardStyle,architectHeading;
        private float scanStarted=-1f, summonReady, claimedUntil, noGroundUntil;
        private bool scanComplete, summonUnlocked;
        private const float ScanDuration=2.1f;
        private const float SummonCooldown=22f;
        private const float AllyLifetime=14f;
        private const int AllyHealth=24;
        private const int AllyDamage=6;
        private readonly List<Bolt> bolts = new();
        private readonly List<GameObject> signs = new();
        private static readonly Vector3 BossHome = new(0,-2.6f,95f);
        private static readonly Vector3[] Graves =
        {
            new(-6,-2.6f,87), new(6,-2.6f,87), new(-6,-2.6f,93), new(6,-2.6f,93)
        };
        private Fighter boss;
        private AssassinSurvival survival;
        private Camera playerView;
        private bool startedSummoning;
        private float nextFire, fireAt, nextSummon, riseAt;
        private Vector3 aim;
        private int wave, fireVolley;
        private bool ricochetCast;
        private float ricochetHintUntil;
        public const int KeeperHealth=190;
        public const int SoldierHealth=42;
        private const float RiseDuration = 40f/24f;
        private const float SummonLead = .98f;
        private readonly FoundrySummonEffect[] summonedGraves = new FoundrySummonEffect[2];
        public bool Won { get; private set; }
        public bool SummonUnlocked => summonUnlocked;
        public float SummonCooldownRemaining => Mathf.Max(0,summonReady-Time.time);
        public float SummonCooldownFraction => Mathf.Clamp01(SummonCooldownRemaining/SummonCooldown);
        public Vector3 ObjectivePoint => keeperEcho ? keeperEcho.transform.position
            : (boss == null ? BossHome : boss.Body.transform.position) + Vector3.up * 1.4f;

        public void Configure(AssassinCombat target, GameObject keeper, GameObject soldier, Material flame, Material glyph, Material stone, Material spiritFire)
        {
            player = target;
            keeperPrefab = keeper;
            skeletonPrefab = soldier;
            fire = flame;
            rune = glyph;
            debris = stone;
            fireball = spiritFire;
        }

        private void Awake()
        {
            survival = player.GetComponent<AssassinSurvival>();
            playerView = player.Aim.GetComponent<Camera>();
            architect = FindFirstObjectByType<ArchitectGuide>();
        }

        private void Update()
        {
            if(player.Matrix && player.Matrix.InArena)return;
            if (Won)
            {
                UpdateKeeperReward();
                return;
            }
            Vector3 hero = player.transform.position;
            if (survival.ResolvingDeath) return;

            if (boss == null)
            {
                if (hero.z < 69f) return;
                boss = CreateFighter(keeperPrefab, BossHome, KeeperHealth, false);
                Play(boss, "Hover");
                GameJamPolish.For(player)?.Title("Хранитель душ", "Литейная · зал мёртвых");
                nextFire = Time.time + 3.0f;
            }

            if (hero.z < 69f)
            {
                fireAt = 0;
                nextFire = Time.time + 1.2f;
                nextSummon = Time.time + 3f;
                CompleteEmergence();
                foreach (var soldier in skeletons)
                {
                    soldier.Strike=0;
                    if (soldier.Motor.enabled)
                    {
                        if (soldier.LaunchUntil>0f)
                        {
                            var position=soldier.Body.transform.position;
                            soldier.Body.transform.position=new Vector3(position.x,soldier.LaunchGround,position.z);
                            soldier.LaunchUntil=0f;
                        }
                        Play(soldier,"CombatIdle");
                    }
                    else AdvanceSoldier(soldier,soldier.Body.transform.position);
                }
                Play(boss,"Hover");
                AdvanceBolts();
                return;
            }

            if(fireAt==0)Watch(boss.Body.transform, hero);
            float distance = Vector3.Distance(boss.Body.transform.position,hero);
            if (distance > 9f && fireAt == 0)
            {
                Vector3 position=boss.Body.transform.position;
                // Stay in the clear aisle north of the lift and cast down either flank.
                Vector3 destination=new(Mathf.Clamp(hero.x,-8f,8f),BossHome.y,Mathf.Clamp(hero.z,88f,97f));
                boss.Body.transform.position=Vector3.MoveTowards(position,destination,Time.deltaTime*1.6f);
                Play(boss,"Flight");
            }
            else Play(boss,"Hover");
            if (fireAt > 0 && Time.time >= fireAt)
            {
                fireAt = 0;
                if(ricochetCast)SpawnRicochetVolley(boss.Body.transform.position+Vector3.up*1.6f,aim);
                else SpawnBolt(boss.Body.transform.position + Vector3.up * 1.6f, aim);
            }
            if (fireAt == 0 && Time.time >= nextFire)
            {
                aim = hero + Vector3.up * .92f;
                ricochetCast=(fireVolley++%2)==0;
                float warning=ricochetCast?1.65f:1.10f;
                fireAt = Time.time + warning;
                nextFire = Time.time + (boss.Health < KeeperHealth/2 ? 4.8f : 5.5f);
                if(ricochetCast)ricochetHintUntil=Time.unscaledTime+4.5f;
                CreateFire(boss.Body.transform.position + Vector3.up * 1.6f,Vector3.up,warning,.65f,false,false);
            }

            if (skeletons.Count == 0 && riseAt <= 0f && (startedSummoning ? Time.time >= nextSummon : CanSeeKeeper()))
            {
                AddSign(boss.Body.transform.position+Vector3.up*2.35f,.29f,rune,.78f,PrimitiveType.Sphere);
                for (int i=0; i<2; i++)
                    summonedGraves[i]=MarkGrave(Graves[(wave+i)%Graves.Length]);
                startedSummoning = true;
                riseAt = Time.time + SummonLead;
                nextSummon = Time.time + 12.5f;
            }
            CompleteEmergence();

            foreach (Fighter soldier in skeletons) AdvanceSoldier(soldier, hero);
            AdvanceBolts();
            signs.RemoveAll(item => item == null);
        }

        private void CompleteEmergence()
        {
            if (riseAt > 0 && Time.time >= riseAt)
            {
                riseAt = 0;
                for (int i=0; i<2; i++)
                {
                    var unit = CreateFighter(skeletonPrefab, Graves[(wave+i)%Graves.Length], SoldierHealth, true);
                    unit.RiseUntil = Time.time + RiseDuration + i*.26f;
                    unit.Summon = summonedGraves[i];
                    skeletons.Add(unit);
                }
                wave = (wave + 2) % Graves.Length;
            }
        }

        public void ResetAfterDeath()
        {
            if (!Won && boss != null) ResetFight();
            for(int i=allies.Count-1;i>=0;i--)RemoveAlly(i);
        }

        private bool CanSeeKeeper()
        {
            Vector3 origin = playerView.transform.position;
            Vector3 center = boss.Body.transform.position;
            return Visible(center + Vector3.up * 1.45f) || Visible(center + Vector3.up * 2.3f);

            bool Visible(Vector3 point)
            {
                Vector3 screen = playerView.WorldToViewportPoint(point);
                return screen.z > playerView.nearClipPlane && screen.x > .035f && screen.x < .965f &&
                    screen.y > .035f && screen.y < .965f &&
                    !Physics.Linecast(origin, point, ~(1 << 2), QueryTriggerInteraction.Ignore);
            }
        }

        private Fighter CreateFighter(GameObject prefab, Vector3 point, int hp, bool soldier)
        {
            var body = new GameObject(soldier ? "Призванный скелет" : "Хранитель душ");
            body.transform.SetParent(transform);
            body.transform.position = point;
            var lift = new GameObject("Emergence offset").transform;
            lift.SetParent(body.transform,false);
            var art = Instantiate(prefab, lift);
            // FBX fronts face local -Z. Combat bodies face local +Z.
            art.transform.localRotation = Quaternion.Euler(0, 180, 0) * art.transform.localRotation;
            var fighter = new Fighter { Body = body, Animator = art.GetComponent<Animator>(), Health = hp, State = -1, Lift = lift };
            if (soldier)
            {
                body.layer = 2;
                fighter.Motor = body.AddComponent<CharacterController>();
                fighter.Motor.height = 2.65f;
                fighter.Motor.radius = .30f;
                fighter.Motor.center = Vector3.up * 1.325f;
                fighter.Motor.enabled = false;
                lift.localPosition = Vector3.down * 3.93f;
            }
            player.Overlay?.Track(body.transform, soldier ? 2.75f : 3.2f,
                () => fighter.Health > 0 && (!soldier || fighter.Motor.enabled) ? body.name : null);
            return fighter;
        }

        private void CreateKeeperEcho(Vector3 deathPosition)
        {
            keeperEcho=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            keeperEcho.name="Эхо силы Хранителя";
            keeperEcho.transform.SetParent(transform);
            keeperEcho.transform.position=deathPosition+Vector3.up*1.25f;
            keeperEcho.transform.localScale=Vector3.one*.38f;
            keeperEcho.GetComponent<Renderer>().sharedMaterial=rune;
            var collider=keeperEcho.GetComponent<Collider>();
            collider.enabled=false;
            Destroy(collider);
        }

        private void UpdateKeeperReward()
        {
            if(survival.ResolvingDeath || Time.timeScale<=0)return;
            var keys=Keyboard.current;
            bool interact=Cursor.lockState==CursorLockMode.Locked && keys?.vKey.wasPressedThisFrame==true;
            if(!summonUnlocked && keeperEcho)
            {
                Vector3 point=keeperEcho.transform.position;
                float distance=Vector3.Distance(player.transform.position,point);
                if(!scanComplete && (distance<16f || scanStarted>=0))
                {
                    if(scanStarted<0)scanStarted=Time.time;
                    float progress=Mathf.Clamp01((Time.time-scanStarted)/ScanDuration);
                    if(architect)architect.ShowScan(point,progress);
                    if(progress>=1)
                    {
                        scanComplete=true;
                        if(architect)architect.EndScan();
                    }
                }
                else if(interact)TryClaimSummon();
                return;
            }

            if(!summonUnlocked)return;
            if(interact && Time.time>=summonReady && !TrySummonAllies())
                noGroundUntil=Time.time+1.8f;
            for(int i=allies.Count-1;i>=0;i--)
            {
                Fighter unit=allies[i];
                Transform body=unit.Body.transform;
                if(Time.time>=unit.Expires || body.position.y<player.transform.position.y-5f
                    || (body.position-player.transform.position).sqrMagnitude>30f*30f)
                {
                    RemoveAlly(i);
                    continue;
                }

                Transform enemy=player.FindSummonTarget(body.position);
                Vector3 destination=enemy?enemy.position:body.position;
                AdvanceSoldier(unit,destination,true,enemy);
            }
        }

        private bool TryClaimSummon()
        {
            if(summonUnlocked || !scanComplete || !keeperEcho
                || Vector3.Distance(player.transform.position,keeperEcho.transform.position)>=3.5f)return false;

            summonUnlocked=true;
            GameJamPolish.For(player)?.PickupSound();
            claimedUntil=Time.time+5f;
            Destroy(keeperEcho);
            return true;
        }

        private bool TrySummonAllies()
        {
            Vector3 forward=player.transform.forward;
            int spawned=0;
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 spot=player.transform.position+forward*1.35f+player.transform.right*(i*1.2f);
                if(!Physics.Raycast(spot+Vector3.up*.8f,Vector3.down,out var floor,1.75f,~(1<<2),QueryTriggerInteraction.Ignore)
                   || floor.normal.y<.65f)continue;
                Vector3 feet=floor.point+Vector3.up*.035f;
                if(Physics.CheckCapsule(feet+Vector3.up*.3f,feet+Vector3.up*1.78f,.26f,~(1<<2),QueryTriggerInteraction.Ignore))
                    continue;

                Fighter unit=CreateFighter(skeletonPrefab,feet,AllyHealth,true);
                unit.Body.name="Союзный скелет";
                unit.Body.transform.localScale=Vector3.one*.82f;
                unit.Body.transform.rotation=Quaternion.LookRotation(forward);
                unit.RiseUntil=Time.time+RiseDuration+.18f;
                unit.Expires=Time.time+AllyLifetime;
                unit.Summon=MarkGrave(feet);
                if(!allyMaterial && Resources.Load<Shader>("KeeperReward/VioletSkeleton") is Shader ghostShader)
                    allyMaterial=new Material(ghostShader);
                if(allyMaterial)
                {
                    foreach(var renderer in unit.Body.GetComponentsInChildren<Renderer>(true))
                    {
                        Material[] materials=renderer.sharedMaterials;
                        for(int slot=0;slot<materials.Length;slot++)materials[slot]=allyMaterial;
                        renderer.sharedMaterials=materials;
                        renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }
                allies.Add(unit);
                spawned++;
            }
            if(spawned==0)return false;
            summonReady=Time.time+SummonCooldown;
            return true;
        }

        private void RemoveAlly(int index)
        {
            Destroy(allies[index].Body);
            allies.RemoveAt(index);
        }

        public bool IsSummonedAlly(CharacterController controller) =>
            allies.Exists(ally=>ally.Motor==controller);

        public void DamageAllies(Vector3 origin,Vector3 direction,float range,float width,int damage)
        {
            for(int i=allies.Count-1;i>=0;i--)
            {
                Fighter unit=allies[i];
                if(!unit.Motor.enabled)continue;
                Vector3 offset=unit.Body.transform.position-origin;
                if(Mathf.Abs(offset.y)>2.2f)continue;
                offset.y=0;
                float along=Vector3.Dot(offset,direction);
                if(along<0 || along>range || (offset-direction*along).sqrMagnitude>width*width)continue;
                player.ConfirmEnemyHit(Mathf.Min(unit.Health, damage));
            unit.Health-=damage;
                if(unit.Health<=0)RemoveAlly(i);
            }
        }

        private void OnDestroy()
        {
            if(allyMaterial)Destroy(allyMaterial);
        }

        private void AdvanceSoldier(Fighter f, Vector3 hero, bool ally=false, Transform enemy=null)
        {
            Transform body = f.Body.transform;
            if((!ally || enemy) && f.Strike<=0 && Time.time>=f.Ready)Watch(body,hero);
            if (!f.Motor.enabled)
            {
                float progress = 1f - (f.RiseUntil-Time.time)/RiseDuration;
                if (progress < 0f) return;
                if (!f.Rising)
                {
                    f.Rising = true;
                    if (f.Summon != null) f.Summon.Burst();
                    Play(f,"Rise");
                }
                PoseEmergence(f,progress);
                if (progress >= 1f)
                {
                    f.Motor.enabled = true;
                    f.Ready = Time.time + .24f;
                    Play(f,"CombatIdle");
                }
                return;
            }

            if(ally && (!enemy || !enemy.gameObject.activeInHierarchy))
            {
                f.Strike=0;
                Play(f,"CombatIdle");
                return;
            }

            if (f.LaunchUntil>Time.time)
            {
                float phase=1f-(f.LaunchUntil-Time.time)/.62f;
                body.position=new Vector3(body.position.x,f.LaunchGround+Mathf.Sin(phase*Mathf.PI)*1.65f,body.position.z);
                return;
            }
            if (f.LaunchUntil>0)
            {
                body.position=new Vector3(body.position.x,f.LaunchGround,body.position.z);
                f.LaunchUntil=0;
            }

            Vector3 delta = hero-body.position;
            float distance = new Vector2(delta.x,delta.z).magnitude;
            if (f.Strike > 0 && Time.time >= f.Strike)
            {
                f.Strike = 0;
                if(ally)
                {
                    if(enemy && distance<3.7f && Mathf.Abs(delta.y)<1.5f && Vector3.Dot(body.forward,Vector3.ProjectOnPlane(delta,Vector3.up).normalized)>.5f && HasLine(body.position+Vector3.up,hero+Vector3.up))
                        player.HitSummonTarget(enemy,AllyDamage);
                }
                else if(distance<2.2f && Mathf.Abs(delta.y)<1.2f && Vector3.Dot(body.forward,Vector3.ProjectOnPlane(delta,Vector3.up).normalized)>.5f && HasLine(body.position+Vector3.up,hero+Vector3.up))
                    player.ReceiveFoundrySkeletonHit(body.position);
            }
            if (Time.time < f.Ready) return;
            if (distance < (ally?3.15f:1.65f) && Mathf.Abs(delta.y) < 1.2f && Vector3.Dot(body.forward,Vector3.ProjectOnPlane(delta,Vector3.up).normalized)>.8f)
            {
                f.Ready = Time.time + 2.15f;
                f.Strike = Time.time + .58f;
                Play(f,"SwordAttack",true);
                return;
            }
            Vector3 direction=Vector3.ProjectOnPlane(delta,Vector3.up).normalized;
            if(ally && !Physics.Raycast(body.position+direction*.72f+Vector3.up*.35f,Vector3.down,1.05f,~(1<<2),QueryTriggerInteraction.Ignore))
            {
                Play(f,"CombatIdle");
                return;
            }
            f.Motor.Move((direction*(ally?3.1f:1.85f) + Vector3.down*5f)*Time.deltaTime);
            Play(f,"Walk");
        }

        private FoundrySummonEffect MarkGrave(Vector3 point)
        {
            var seal = new GameObject("Summoning fractures", typeof(FoundrySummonEffect));
            seal.transform.SetParent(transform);
            seal.transform.position=point;
            signs.Add(seal);
            Destroy(seal,SummonLead+RiseDuration+.55f);
            var effect=seal.GetComponent<FoundrySummonEffect>();
            effect.Configure(rune,debris);
            return effect;
        }

        private static void PoseEmergence(Fighter unit,float progress)
        {
            // A quick breach exposes the raised sword while the skull is still below the floor.
            float depth = progress < .12f
                ? Mathf.Lerp(3.93f,2.19f,Mathf.SmoothStep(0f,1f,Mathf.Clamp01(progress/.12f)))
                : Mathf.Lerp(2.19f,0f,Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.20f,1f,progress)));
            unit.Lift.localPosition=Vector3.down*depth;
        }

        private static void Play(Fighter f, string state, bool restart = false)
        {
            int hash = Animator.StringToHash(state);
            if (f.State == hash && !restart) return;
            f.State = hash;
            f.Animator.Play(hash,0,0);
        }

        private static void Watch(Transform actor, Vector3 point)
        {
            Vector3 direction = Vector3.ProjectOnPlane(point-actor.position,Vector3.up);
            if (direction.sqrMagnitude > .001f) actor.rotation = Quaternion.RotateTowards(actor.rotation,Quaternion.LookRotation(direction),105f*Time.deltaTime);
        }

        private static bool HasLine(Vector3 from, Vector3 to) =>
            !Physics.Linecast(from,to,~((1<<2)),QueryTriggerInteraction.Ignore) ||
            Physics.Linecast(from,to,out var hit,~(1<<2),QueryTriggerInteraction.Ignore) &&
            hit.collider.GetComponentInParent<AssassinCombat>() != null;

        public bool TryStrike(Ray ray, float range, int damage, out string feedback)
        {
            feedback = null;
            if (boss == null || Won) return false;
            float reach = Physics.Raycast(ray,out var wall,range,~(1<<2),QueryTriggerInteraction.Ignore)
                ? wall.distance : range;
            Fighter nearest = null;
            Consider(boss,.92f);
            foreach (var skeleton in skeletons)
                if (skeleton.Motor.enabled) Consider(skeleton,.65f);
            if (nearest == null) return false;
            feedback=DamageFighter(nearest,damage);
            return true;

            void Consider(Fighter f, float radius)
            {
                Vector3 center = f.Body.transform.position+Vector3.up*(f==boss ? 1.47f : 1.34f);
                float t = Vector3.Dot(center-ray.origin,ray.direction);
                if (t <= 0 || t-radius > reach || (ray.GetPoint(t)-center).sqrMagnitude > radius*radius) return;
                reach = t-radius;
                nearest = f;
            }
        }

        private string DamageFighter(Fighter unit,int damage)
        {
            unit.Health-=damage;
            if (unit.Health > 0) EnemyHitReaction.Play(unit.Body.transform, damage);
            bool keeper=unit==boss;
            if(unit.Health>0) return (keeper?"Хранитель душ":"Скелет")+$" · −{damage} HP";
            player.DropSoul(unit.Body.transform.position,keeper?50:30);
            Destroy(unit.Body);
            if(keeper)
            {
                Won=true;
                GameJamPolish.For(player)?.Victory("Хранитель душ");
                CreateKeeperEcho(unit.Body.transform.position);
                ResetFight();
                survival.GrantFateDie();
                return "Хранитель душ повержен";
            }
            skeletons.Remove(unit);
            if (skeletons.Count==0) nextSummon=Mathf.Max(nextSummon,Time.time+4f);
            return "Скелет повержен";
        }

        public void Slam(Vector3 center,float radius,int damage)
        {
            if(boss==null || Won) return;
            for(int i=skeletons.Count-1;i>=0;i--)
            {
                var unit=skeletons[i];
                if(!unit.Motor.enabled || !Within(unit)) continue;
                DamageFighter(unit,damage);
                if(unit.Health>0)
                {
                    if(unit.LaunchUntil<=Time.time) unit.LaunchGround=unit.Body.transform.position.y;
                    unit.LaunchUntil=Time.time+.62f;
                    unit.Strike=0;
                    unit.Ready=Time.time+.78f;
                    Play(unit,"CombatIdle");
                }
            }
            if(boss!=null && Within(boss)) DamageFighter(boss,damage);

            bool Within(Fighter unit)
            {
                Vector3 target=unit.Body.transform.position;
                return Mathf.Abs(target.y-center.y)<1.5f &&
                    Vector3.ProjectOnPlane(target-center,Vector3.up).sqrMagnitude<=radius*radius &&
                    HasLine(center+Vector3.up*.32f,target+Vector3.up*.75f);
            }
        }

        private void SpawnBolt(Vector3 origin, Vector3 target)
        {
            GameJamPolish.For(player)?.EnemyCast(origin);
            Vector3 direction = (target-origin).normalized;
            var orb = CreateFire(origin+direction*.7f,direction,4f,.72f,true,false);
            bolts.Add(new Bolt {Art=orb,Velocity=direction*9.5f,Expires=Time.time+3.9f,Damage=18});
        }

        private void SpawnRicochetVolley(Vector3 origin,Vector3 target)
        {
            GameJamPolish.For(player)?.EnemyCast(origin);
            Vector3 forward=Vector3.ProjectOnPlane(target-origin,Vector3.up).normalized;
            if(forward.sqrMagnitude<.01f)forward=Vector3.back;
            foreach(float angle in new[]{-52f,-26f,0f,26f,52f})
            {
                Vector3 direction=Quaternion.AngleAxis(angle,Vector3.up)*forward;
                var orb=CreateFire(origin+direction*.7f,direction,6.2f,.57f,true,false);
                bolts.Add(new Bolt{Art=orb,Velocity=direction*8.2f,Expires=Time.time+6f,Bounces=2,Damage=10});
            }
            Debug.Log("FOUNDRY RICOCHET VOLLEY · 5 projectiles");
        }

        private void AdvanceBolts()
        {
            for (int i=bolts.Count-1; i>=0; i--)
            {
                Bolt bolt = bolts[i];
                if (bolt.Art == null) { bolts.RemoveAt(i); continue; }
                Vector3 point = bolt.Art.transform.position;
                Vector3 delta = bolt.Velocity*Time.deltaTime;
                if(delta.sqrMagnitude<.000001f)continue;
                if(Time.time>=bolt.Expires){Destroy(bolt.Art);bolts.RemoveAt(i);continue;}
                if (Physics.SphereCast(point,.17f,delta.normalized,out var hit,delta.magnitude,~(1<<2),QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider.GetComponentInParent<AssassinCombat>() == player)
                    {
                        if(!bolt.Reflected && player.TryReflectFireball(bolt.Velocity.normalized) && boss!=null)
                        {
                            bolt.Reflected=true;bolt.Bounces=0;
                            bolt.Velocity=(boss.Body.transform.position+Vector3.up*1.6f-point).normalized*11f;
                            bolt.Art.transform.position=point+bolt.Velocity.normalized*.45f;
                            bolt.Art.GetComponent<FoundryFireballVisual>().Redirect(bolt.Velocity);
                            continue;
                        }
                        if(!bolt.Reflected)player.ReceiveFoundryFireball(point-bolt.Velocity*.1f,bolt.Damage);
                        else {bolt.Art.transform.position+=delta;continue;}
                    }
                    else if(!bolt.Reflected && bolt.Bounces>0 && Mathf.Abs(hit.normal.y)<.55f)
                    {
                        bolt.Bounces--;
                        bolt.Velocity=Vector3.Reflect(bolt.Velocity,hit.normal);
                        bolt.Art.transform.position=point+delta.normalized*hit.distance+hit.normal*.04f;
                        bolt.Art.GetComponent<FoundryFireballVisual>().Redirect(bolt.Velocity);
                        CreateFire(hit.point,Vector3.up,.42f,.7f,false,true);
                        Debug.Log("FOUNDRY RICOCHET BOUNCE");
                        continue;
                    }
                    CreateFire(hit.point,Vector3.up,.42f,1.05f,false,true);
                }
                else
                {
                    if(bolt.Reflected && boss!=null)
                    {
                        Vector3 target=boss.Body.transform.position+Vector3.up*1.6f;
                        float t=Mathf.Clamp01(Vector3.Dot(target-point,delta)/delta.sqrMagnitude);
                        if((point+delta*t-target).sqrMagnitude<1.15f*1.15f)
                        {
                            Destroy(bolt.Art);bolts.RemoveAt(i);
                            DamageFighter(boss,18);
                            if(Won)return;
                            continue;
                        }
                    }
                    bolt.Art.transform.position += delta;
                    continue;
                }
                Destroy(bolt.Art);
                bolts.RemoveAt(i);
            }
        }

        private GameObject CreateFire(Vector3 point,Vector3 direction,float lifetime,float size,bool flying,bool burst)
        {
            var obj=new GameObject("Keeper emerald fire",typeof(FoundryFireballVisual));
            obj.layer=2;
            obj.transform.position=point;
            obj.GetComponent<FoundryFireballVisual>().Configure(fireball,direction,size,flying,burst);
            signs.Add(obj);
            Destroy(obj,lifetime);
            return obj;
        }

        private GameObject AddSign(Vector3 point, float size, Material material, float seconds, PrimitiveType primitive)
        {
            var obj = GameObject.CreatePrimitive(primitive);
            var collider = obj.GetComponent<Collider>();
            collider.enabled = false;
            Destroy(collider);
            obj.layer = 2;
            obj.transform.position=point;
            obj.transform.localScale = primitive == PrimitiveType.Cylinder ? new Vector3(size,.013f,size) : Vector3.one*size;
            obj.GetComponent<Renderer>().sharedMaterial = material;
            signs.Add(obj);
            Destroy(obj,seconds);
            return obj;
        }

        private void ResetFight()
        {
            if (boss != null) Destroy(boss.Body);
            boss = null;
            foreach (var soldier in skeletons) Destroy(soldier.Body);
            foreach (var sign in signs) Destroy(sign);
            skeletons.Clear();
            signs.Clear();
            bolts.Clear();
            wave=0;
            fireVolley=0;ricochetHintUntil=0;ricochetCast=false;
            startedSummoning=false;
            fireAt=riseAt=nextSummon=0;
        }

        private void DrawKeeperReward()
        {
            if(survival.ResolvingDeath || Cursor.lockState!=CursorLockMode.Locked)return;
            bool announcement=!summonUnlocked || Time.time<claimedUntil;
            if(summonUnlocked && !announcement && Time.time>=noGroundUntil)return;
            string message;
            if(summonUnlocked)
            {
                float left=Mathf.Max(0,summonReady-Time.time);
                message=Time.time<noGroundUntil?"Найди свободное место на полу"
                    :announcement?"Сила Хранителя твоя. Нажми V, чтобы призвать скелетов."
                    :left>0?$"Призыв · {Mathf.CeilToInt(left)} с":"V · призвать скелетов";
            }
            else
            {
                if(!keeperEcho || Vector3.Distance(player.transform.position,keeperEcho.transform.position)>16f)return;
                message=!scanComplete?"Дешифрую способность Хранителя душ…"
                    :"Подойди к эссенции Хранителя и нажми V, чтобы забрать способность призыва.";
            }

            float scale = AshHudStyle.Scale;
            rewardStyle ??= new GUIStyle(GUI.skin.label)
            {
                wordWrap = true, alignment = TextAnchor.MiddleLeft,
                normal = { textColor = AshHudStyle.Text }
            };
            rewardStyle.fontSize = Mathf.Clamp(Mathf.RoundToInt(20f * scale), 14, 34);
            float width = Mathf.Min((announcement ? 505f : 265f) * scale, Screen.width * .51f);
            float portrait = announcement ? 77f * scale : 0f;
            float textWidth = width - portrait - 28f * scale;
            float messageHeight = rewardStyle.CalcHeight(new GUIContent(message), textWidth);
            float top = announcement ? 53f * scale : 12f * scale;
            var rect = new Rect(16f * scale, Mathf.Max(117f, 140f * scale), width,
                Mathf.Max(announcement ? 135f * scale : 48f * scale, top + messageHeight + 18f * scale));
            AshHudStyle.Panel(rect, scale);
            float x = rect.x + portrait + 14f * scale;
            if (announcement)
            {
                AshHudStyle.Portrait(new Rect(rect.x + 6f * scale, rect.y + 8f * scale, portrait, rect.height - 16f * scale));
                architectHeading ??= new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold, wordWrap=true, normal = { textColor = AshHudStyle.Gold }
                };
                architectHeading.fontSize = Mathf.RoundToInt(17f * scale);
                GUI.Label(new Rect(x, rect.y + 9f * scale, textWidth, 39f * scale), "ДЕШИФРОВКА СПОСОБНОСТИ", architectHeading);
            }
            GUI.Label(new Rect(x, rect.y + top, textWidth, messageHeight), message, rewardStyle);
        }

        private void OnGUI()
        {
            if(GameJamPolish.For(player)?.Opening==true || GameJamPolish.For(player)?.ChoosingReward==true)return;
            if(player.Matrix && player.Matrix.InArena)return;
            if (Event.current.type != EventType.Repaint) return;
            if(Won)
            {
                DrawKeeperReward();
                return;
            }
            if(boss == null || player.transform.position.z<69 || player.transform.position.z>111 || Mathf.Abs(player.transform.position.x)>30f)return;
            if(Time.unscaledTime<ricochetHintUntil)
            {
                float s=AshHudStyle.Scale,w=Mathf.Min(Screen.width*.76f,680*s),pad=15*s;
                const string warning="Осторожно! Хранитель выпускает пять огненных шаров. Они отскакивают от стен — следи за траекторией и держи щит.";
                var hintStyle=new GUIStyle(AshHudStyle.Label(Mathf.RoundToInt(18*s),AshHudStyle.Text,TextAnchor.MiddleLeft)){wordWrap=true};
                float textWidth=w-95*s,bodyHeight=hintStyle.CalcHeight(new GUIContent(warning),textWidth);
                var hint=new Rect((Screen.width-w)*.5f,Screen.height*.19f,w,Mathf.Max(108*s,bodyHeight+55*s));
                AshHudStyle.Panel(hint,s);AshHudStyle.Portrait(new Rect(hint.x+5*s,hint.y+10*s,65*s,hint.height-20*s));
                GUI.Label(new Rect(hint.x+80*s,hint.y+pad,textWidth,22*s),"АРХИТЕКТОР · РИКОШЕТ",AshHudStyle.Label(Mathf.RoundToInt(16*s),AshHudStyle.Gold,TextAnchor.MiddleLeft,true));
                GUI.Label(new Rect(hint.x+80*s,hint.y+40*s,textWidth,bodyHeight),warning,hintStyle);
            }
            float width = Mathf.Min(Screen.width*.65f,570);
            var bar = new Rect((Screen.width-width)/2,Screen.height-72,width,13);
            AshHudStyle.Panel(new Rect(bar.x-12,bar.y-36,width+24,57),1f);
            GUI.color = new Color(.08f,.04f,.025f,.95f);
            GUI.DrawTexture(bar,Texture2D.whiteTexture);
            if (!Won)
            {
                bar.width *= Mathf.Max(0,boss.Health)/KeeperHealth;
                GUI.color = new Color(.29f,.82f,.55f);
                GUI.DrawTexture(bar,Texture2D.whiteTexture);
            }
            GUI.color = Color.white;
            var style = new GUIStyle(GUI.skin.label) {alignment=TextAnchor.MiddleCenter,fontSize=22};
            GUI.Label(new Rect(0,bar.y-34,Screen.width,31),Won ? "Хранитель душ повержен" : "Хранитель душ",style);
        }
    }
}
