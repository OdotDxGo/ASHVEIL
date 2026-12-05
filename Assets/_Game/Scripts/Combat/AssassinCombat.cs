using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(Stamina), typeof(AssassinMovement))]
    public sealed class AssassinCombat : MonoBehaviour
    {
        private enum AttackKind { Standard, Riposte, Backstab }

        [SerializeField] private CombatTuning tuning;
        [SerializeField] private TrainingDummy target;
        [SerializeField] private Camera view;
        private Stamina stamina;
        private CombatImpact impact;
        private AssassinMovement movement;
        private CombatTuning.Attack? pendingAttack;
        private CombatTuning.Attack? frozenAttack;
        private float frozenHitAt, frozenReadyAt;
        private float hitAt;
        private float readyAt;
        private AttackKind pendingKind;
        private float parryUntil;
        private float riposteUntil;
        private float dummyStrikeAt;
        private float dummySwingUntil;
        private float dummyReadyAt;
        private float poise;
        private float poiseRecoverAt;
        private float feedbackUntil;
        private string feedback;
        private bool wasLocked;
        private GuardianFirstPerson guardian;
        private AshTutorial ashTutorial;
        private bool pendingDash;
        private bool shieldHeld;
        private float lastShieldRaise;
        private float pullReadyAt;
        private float gripDistance;
        private CharacterController pulled;
        private readonly Collider[] pullHits = new Collider[32];

        [SerializeField] private DragonPrison prison;
        public void ConfigurePrison(DragonPrison value) => prison=value;
        public float EnemyHitAt { get; private set; } = float.NegativeInfinity;
        public float TrainingDamageAt { get; private set; } = float.NegativeInfinity;
        public bool HasTutorial => ashTutorial != null;
        public FoundryEncounter Foundry => foundry;
        public DragonPrison Prison => prison;
        public MatrixKeeper Matrix { get; private set; }
        public void InstallMatrix() { if (!Matrix) Matrix=MatrixKeeper.Create(this); }

        public void ConfirmEnemyHit(int damage)
        {
            if (damage > 0)
            {
                EnemyHitAt = Time.unscaledTime;
                GameJamPolish.For(this)?.Hit();
            }
        }

        public void ReportEnemyDamage(int damage)
        {
            ConfirmEnemyHit(damage);
            survival?.ReportAttack(damage);
        }

        public bool UsesHammer => guardian != null;
        public bool ShieldHeld => shieldHeld;
        public float AttackCooldown => Mathf.Max(0,readyAt-Time.time);
        public float AttackRecoveryFraction => Mathf.Clamp01(AttackCooldown/Mathf.Max(.01f,tuning.heavy.windup+tuning.heavy.recovery));
        public float AttackCost => tuning.light.cost;
        public float PullCooldown => Mathf.Max(0,pullReadyAt-Time.time);
        public float PullCost => 21f;
        public float ReflectionAt {get;private set;}=float.NegativeInfinity;
        public bool IsPulling(Transform enemy) => pulled != null && pulled.transform == enemy;
        public TrainingDummy Target => target;
        public GoblinDungeon Dungeon { get; private set; }
        public void ConfigureGoblinDungeon(GoblinDungeon dungeon) => Dungeon=dungeon;
        public AltynZhauynger Boss { get; private set; }
        public void RegisterBoss(AltynZhauynger boss) => Boss = boss;
        public ChestMimic Mimic { get; private set; }
        public void RegisterMimic(ChestMimic mimic) => Mimic = mimic;
        public SplittingSlime Slime { get; private set; }
        public void RegisterSlime(SplittingSlime slime) => Slime = slime;
        public RatPack Rats { get; private set; }
        public void RegisterRats(RatPack rats) => Rats = rats;
        public SkeletonWarrior Skeleton { get; private set; }
        public void RegisterSkeleton(SkeletonWarrior skeleton) => Skeleton = skeleton;
        public GoblinArcher Archer { get; private set; }
        public TutorialMagician TutorialMagician { get; private set; }
        public void ConfigureTutorialMagician(TutorialMagician magician) => TutorialMagician=magician;
        public Transform Aim => view.transform;
        public bool CanReceiveProjectile => !movement.IsInvulnerable && survival?.ResolvingDeath != true;
        public void RegisterArcher(GoblinArcher archer) => Archer = archer;
        public string Feedback => Time.time < feedbackUntil ? feedback : string.Empty;
        public bool IsParrying => Time.time < parryUntil;
        public bool CanRiposte => Time.time < riposteUntil && target.Health > 0;
        public bool BackstabReady { get; private set; }
        public bool BossFinisherReady => Boss?.CanExecute == true;
        public bool FinisherReady { get; private set; }
        public bool DummyWindingUp => dummyStrikeAt > 0f && target.Health > 0;
        private float DummyWindupDuration => ashTutorial != null ? 1.55f : tuning.dummyWindup;
        private float DummyRecoveryDuration => ashTutorial != null ? 2.15f : tuning.dummyRecovery;
        private float DummySwingDuration => ashTutorial != null ? .55f : .34f;
        public float DummyWindupProgress => Mathf.Clamp01(1f - (dummyStrikeAt - Time.time) / DummyWindupDuration);
        public bool DummySwinging => Time.time < dummySwingUntil && target.Health > 0;
        public float DummySwingProgress => Mathf.Clamp01(1f - (dummySwingUntil - Time.time) / DummySwingDuration);
        public bool DummyStrikeIsImminent => DummyWindingUp && dummyStrikeAt - Time.time <= tuning.parryWindow;
        public int Parries { get; private set; }
        public int TrainingHits { get; private set; }
        public float PoiseFraction => poise / tuning.maxPoise;
        public bool IsPoiseBroken => poise <= 0f;

        public void Configure(CombatTuning combatTuning, Camera playerView, TrainingDummy combatTarget)
        {
            tuning = combatTuning;
            view = playerView;
            target = combatTarget;
        }

        private AssassinSurvival survival;
        public AshOverlay Overlay { get; private set; }

        private void Awake()
        {
            stamina = GetComponent<Stamina>();
            survival = GetComponent<AssassinSurvival>();
            movement = GetComponent<AssassinMovement>();
            guardian = GetComponent<GuardianFirstPerson>();
            ashTutorial = GetComponent<AshTutorial>();
            if (survival && !GetComponent<GameJamPolish>()) gameObject.AddComponent<GameJamPolish>();
            if (survival && !GetComponent<AshOverlay>())
            {
                Overlay = gameObject.AddComponent<AshOverlay>();
                Overlay.Configure(this);
                if(target)Overlay.Track(target.transform, 1.92f, () => target.Health > 0 ? target.DisplayName : null);
            }
            poise = tuning.maxPoise;
            impact = gameObject.AddComponent<CombatImpact>();
            impact.Configure(view.transform);
        }

        private void Update()
        {
            if (GameJamPolish.For(this)?.Opening == true) return;
            if (Matrix && Matrix.InDimension) return;
            if(GameJamPolish.For(this)?.PlayerTimeStopActive==true)
            {
                UpdateFrozenAttack();
                return;
            }
            if (Time.timeScale <= 0f || survival?.ResolvingDeath == true || Boss?.Executing == true)
                return;

            RecoverPoise();
            bool locked = Cursor.lockState == CursorLockMode.Locked;
            bool readMouse = locked && wasLocked;
            wasLocked = locked;
            bool specialMovement = movement.IsInvulnerable || movement.IsSlamming;
            BackstabReady = false;
            FinisherReady = false;
            Keyboard keyboard = Keyboard.current;
            bool parryPressed = !UsesHammer && keyboard?.eKey.wasPressedThisFrame == true;
            bool finishPressed = UsesHammer ? keyboard?.fKey.wasPressedThisFrame == true : parryPressed;
            Mouse mouse = Mouse.current;
            bool left = readMouse && !movement.SlamConsumedClick && mouse?.leftButton.wasPressedThisFrame == true;

            if (pendingAttack.HasValue && (!locked || (specialMovement && !pendingDash)))
            {
                pendingAttack = null;
                Show("Замах прерван");
            }

            if (!locked)
            {
                dummySwingUntil = dummyStrikeAt = parryUntil = riposteUntil = 0f;
                ReleasePull();
                SetShield(false);
                return;
            }

            if (UsesHammer)
            {
                if (mouse?.rightButton.isPressed != true || mouse.rightButton.wasReleasedThisFrame)
                    dragonReflectionUsed = false;
                AdvancePull(Time.deltaTime, keyboard?.eKey.isPressed == true && !specialMovement);
                bool wantsShield = !pulled && !specialMovement && !pendingAttack.HasValue && Time.time >= readyAt
                    && mouse?.rightButton.isPressed == true;
                SetShield(wantsShield && stamina.TrySustain(9f * Time.deltaTime));
                if (keyboard?.eKey.wasPressedThisFrame == true && !shieldHeld && !specialMovement
                    && !pendingAttack.HasValue && Time.time >= readyAt)
                    BeginPull();
                if (left && movement.IsDashing && !pendingAttack.HasValue && Time.time >= readyAt)
                    Begin(new CombatTuning.Attack("Удар из рывка", 16f, .12f, .53f, 2.8f, 34), AttackKind.Standard, dash: true);
            }
            if (!DummyWindingUp || hitAt < dummyStrikeAt)
                ResolvePendingAttack();
            if (specialMovement)
                parryUntil = 0f;
            else if (Time.time >= readyAt && !pendingAttack.HasValue)
            {
                FinisherReady = target.Health > 0 && target.Goblin?.IsStaggered == true
                    && target.IsInReach(new Ray(view.transform.position, view.transform.forward), 1.35f);
                if (finishPressed && Boss?.StartExecution() == true)
                {
                    parryUntil = riposteUntil = 0f;
                    impact.Play(0.10f, 0.078f);
                    Show("Добивание", 1.15f);
                    return;
                }
                if (finishPressed && FinisherReady)
                {
                    int damage = target.TakeHit(target.Health);
                    ReportKill(damage, target, target.Health == 0);
                    FinisherReady = false;
                    dummySwingUntil = dummyStrikeAt = parryUntil = riposteUntil = 0f;
                    readyAt = Time.time + 0.45f;
                    impact.Play(0.095f, 0.055f);
                    Show("Гоблин добит", 0.95f);
                }
                else if (parryPressed)
                {
                    BeginParry();
                }
            }

            UpdateDummyStrike();
            ResolvePendingAttack();
            if (specialMovement || shieldHeld || parryPressed || Time.time < readyAt || pendingAttack.HasValue)
                return;

            bool heavy = UsesHammer ? left && (keyboard?.leftShiftKey.isPressed == true || keyboard?.rightShiftKey.isPressed == true)
                : keyboard?.gKey.wasPressedThisFrame == true || (readMouse && mouse?.rightButton.wasPressedThisFrame == true);
            bool light = UsesHammer ? left : keyboard?.fKey.wasPressedThisFrame == true || left;
            BackstabReady = !UsesHammer && !CanRiposte && target.Health > 0 && IsBackstabInReach(tuning.backstab.reach);
            if (heavy)
                Begin(tuning.heavy, AttackKind.Standard);
            else if (light)
            {
                if (CanRiposte)
                    Begin(tuning.light, AttackKind.Riposte);
                else if (BackstabReady)
                    Begin(tuning.backstab, AttackKind.Backstab);
                else
                    Begin(tuning.light, AttackKind.Standard);
            }
        }

        public void ResetTraining()
        {
            impact.Clear();
            shieldHeld = false;
            dragonReflectionUsed = false;
            ReleasePull();
            pullReadyAt = 0f;
            guardian?.ResetPose();
            pendingAttack = null;
            readyAt = feedbackUntil = 0f;
            parryUntil = riposteUntil = dummySwingUntil = dummyStrikeAt = 0f;
            dummyReadyAt = Time.time + 0.45f;
            Parries = TrainingHits = 0;
            FinisherReady = false;
            poise = tuning.maxPoise;
            poiseRecoverAt = 0f;
            target.Rebuild();
            ashTutorial?.RestoreGuard();
            target.Goblin?.ResetEncounter();
            Archer?.ResetEncounter();
            TutorialMagician?.ResetEncounter();
            Skeleton?.ResetEncounter();
            Rats?.ResetEncounter();
            Slime?.ResetEncounter();
            Mimic?.ResetEncounter();
            Boss?.ResetEncounter();
            foundry?.ResetAfterDeath();
        }

        private void BeginParry()
        {
            if (!stamina.TrySpend(tuning.parryCost))
            {
                Show("Мало выносливости");
                return;
            }

            parryUntil = Time.time + tuning.parryWindow;
            readyAt = parryUntil + tuning.parryRecovery;
            Show("Парирование", tuning.parryWindow);
        }

        private void UpdateDummyStrike()
        {
            if (target.Health == 0 || IsPulling(target.transform) || target.GetComponent<GripFall>()?.enabled == true || target.GetComponent<SlamLift>()?.Airborne == true || (target.Goblin != null && target.Goblin.IsStaggered))
            {
                dummyStrikeAt = riposteUntil = 0f;
                return;
            }
            if (!DummyWindingUp && Time.time >= dummyReadyAt && CanDummyStrike())
            {
                dummyStrikeAt = Time.time + DummyWindupDuration;
                return;
            }
            if (!DummyWindingUp || Time.time < dummyStrikeAt)
                return;

            float strikeTime = dummyStrikeAt;
            dummyStrikeAt = 0f;
            dummyReadyAt = Time.time + DummyRecoveryDuration;
            dummySwingUntil = Time.time + DummySwingDuration;
            target.Goblin?.ResolveSwing();
            if (movement.IsInvulnerable || !CanDummyStrike())
            {
                Show("Уклонение");
                return;
            }

            var aim = new Ray(view.transform.position, view.transform.forward);
            if (parryUntil > strikeTime && parryUntil - tuning.parryWindow <= strikeTime
                && target.IsInReach(aim, tuning.dummyReach))
            {
                Parries++;
                parryUntil = 0f;
                readyAt = Time.time;
                riposteUntil = Time.time + tuning.riposteWindow;
                Show("Парировано! F · ответный удар", tuning.riposteWindow);
                impact.Play(0.045f, 0.033f, parried: true);
                return;
            }

            ReceiveHit(ashTutorial!=null?17:25, tuning.dummyPoiseDamage, $"{target.DisplayName} попал", target.transform.position);
        }

        private bool dragonReflectionUsed;
        public bool GuardDragonFireball(Vector3 incoming, out bool reflected)
        {
            reflected = false;
            if (!shieldHeld || !CanReceiveProjectile || Vector3.Dot(Aim.forward, -incoming) < .35f)
                return false;
            if (dragonReflectionUsed) return true;
            reflected = TryReflectFireball(incoming);
            dragonReflectionUsed = reflected;
            return true;
        }

        public bool TryReflectFireball(Vector3 incoming)
        {
            if(!shieldHeld || !CanReceiveProjectile || Vector3.Dot(Aim.forward,-incoming)<.35f)return false;
            Show("Огненный шар отражён",.85f);
            ReflectionAt=Time.unscaledTime;
            GameJamPolish.For(this)?.Reflection();
            impact.Play(.045f,.033f,parried:true);
            return true;
        }

        public bool TryReflectArrow(Vector3 incoming)
        {
            if (UsesHammer && shieldHeld && Time.time - lastShieldRaise <= .22f && Vector3.Dot(Aim.forward, -incoming) >= .42f)
            {
                Show("Стрела отражена щитом", .85f);
                ReflectionAt=Time.unscaledTime;
                GameJamPolish.For(this)?.Reflection();
                return true;
            }
            bool reflected = TryDirectionalParry(-incoming, "Стрела отражена");
            if (reflected) GameJamPolish.For(this)?.Reflection();
            return reflected;
        }

        public bool TryParryWolf(Vector3 threat) => TryDirectionalParry(threat, "Выпад Көкбөрі парирован");

        public bool TryParryBoss(Vector3 threat) => TryDirectionalParry(threat, "Алдаспан парирован");

        public bool TryParrySkeleton(Vector3 threat) => TryDirectionalParry(threat, "Удар скелета парирован");

        private bool TryDirectionalParry(Vector3 towardThreat, string message)
        {
            if (!CanReceiveProjectile || !IsParrying || Vector3.Dot(Aim.forward, towardThreat) < 0.42f)
                return false;

            Parries++;
            parryUntil = 0f;
            readyAt = Time.time;
            Show(message, 0.85f);
            impact.Play(0.045f, 0.033f, parried: true);
            return true;
        }

        public void ReceiveWolfHit(Vector3 from) => ReceiveHit(19, 29f, "Көкбөрі попал", from);
        public void ReceiveBossHit(Vector3 from) => ReceiveHit(36, 55f, "Алтын Жауынгер попал", from);
        public void ReceiveMimicHit(Vector3 from) => ReceiveHit(27, 38f, "Мимик укусил", from);
        public void ReceiveSlimeHit(bool small, Vector3 from) =>
            ReceiveHit(small ? 8 : 19, small ? 11f : 28f, small ? "Мелкий слизень попал" : "Слизень попал", from);
        public void ReceiveRatBite(Vector3 from) => ReceiveHit(7, 10f, "Крыса укусила", from);
        public void ReceiveSkeletonHit(Vector3 from) => ReceiveHit(24, 35f, "Скелет попал", from);
        [SerializeField] private FoundryEncounter foundry;
        public void ConfigureFoundry(FoundryEncounter encounter) => foundry = encounter;
        public Transform FindSummonTarget(Vector3 from)
        {
            Transform closest=null;
            float distance=12f*12f;
            if(Dungeon)foreach(var g in Dungeon.Enemies)if(g.Health>0)Consider(g.transform);
            if(prison && prison.TryGetSummonTarget(out var dragon))Consider(dragon);
            if(Archer && Archer.Health>0)Consider(Archer.transform);
            if(Skeleton && Skeleton.Body && Skeleton.Health>0)Consider(Skeleton.transform);
            if(target && target.Goblin && target.Health>0)Consider(target.transform);
            return closest;

            void Consider(Transform candidate)
            {
                if(!candidate.gameObject.activeInHierarchy || Mathf.Abs(candidate.position.y-from.y)>2f)return;
                float gap=(candidate.position-from).sqrMagnitude;
                if(gap>=distance || Physics.Linecast(from+Vector3.up,candidate.position+Vector3.up,~(1<<2),QueryTriggerInteraction.Ignore))return;
                closest=candidate;
                distance=gap;
            }
        }

        public void HitSummonTarget(Transform enemy,int damage)
        {
            if(enemy.TryGetComponent<DungeonGoblin>(out var goblin))ConfirmEnemyHit(goblin.TakeHit(damage));
            else if(prison && prison.TryGetSummonTarget(out var dragon) && enemy==dragon)prison.HitBySummon(damage);
            else if(Archer && enemy==Archer.transform && Archer.Health>0)ReportArcherHit(Archer.TakeHit(damage));
            else if(Skeleton && Skeleton.Body && enemy==Skeleton.transform && Skeleton.Health>0)
                ReportKill(Skeleton.TakeHit(damage,false,transform.position,out _),Skeleton,Skeleton.Health==0);
            else if(target && target.Goblin && enemy==target.transform && target.Health>0)
                ReportKill(target.TakeHit(damage),target,target.Health==0);
        }

        public void DamageSummonedSkeletons(Vector3 origin,Vector3 direction,float range,float width,int damage) =>
            foundry?.DamageAllies(origin,direction,range,width,damage);

        public void ReceiveFoundrySkeletonHit(Vector3 from) => ReceiveHit(14, 22f, "Меч скелета", from);
        public void ReceiveDragonHit(int damage, Vector3 from, string message) =>
            ReceiveHit(damage, 28f, message, from);
        public void ReceiveFoundryFireball(Vector3 from,int damage=18) => ReceiveHit(damage, 24f, "Огненный шар Хранителя", from);
        public void ReceiveArrow(Vector3 from) => ReceiveHit(ashTutorial!=null?13:18, 24f, "Стрела попала", from);
        public void ReportArcherHit(int damage) => ReportKill(damage, Archer, Archer.Health == 0);

        [SerializeField] private Material soulFire;
        public void ConfigureSoulFire(Material material) => soulFire=material;

        public void DropSoul(Vector3 position,int health=25)
        {
            BurningSoul.Drop(survival,position,soulFire,health);
        }

        private void ReportKill(int damage, Component enemy, bool killed)
        {
            ReportEnemyDamage(damage);
            if (killed && damage > 0)
            {
                survival?.AwardEnemyGold(enemy, 25);
                DropSoul(enemy.transform.position);
            }
        }

        public void BeginSlam()
        {
            pendingAttack=null;
            SetShield(false);
            guardian?.Animate("HeavyStrike",.55f);
            Show("Слэм");
        }

        public void LandSlam(Vector3 point)
        {
            Matrix?.Slam(point);
            if(prison) prison.Slam(point);
            Dungeon?.Slam(point);
            impact.Play(.09f,.07f);
            // Slam affects nearby enemies with a clear path from the impact.
            if (target.Health>0 && InSlamRange(target.transform.position))
            {
                int damage=target.TakeHit(30,true);
                ReportKill(damage,target,target.Health==0);
                dummyStrikeAt=0f;
                dummyReadyAt=Time.time+1.0f;
                if (target.Health>0) LaunchNearby(target.transform);
            }
            if (Archer!=null && Archer.Health>0 && InSlamRange(Archer.transform.position))
            {
                int damage=Archer.TakeHit(30);
                ReportKill(damage,Archer,Archer.Health==0);
                if(Archer.Health>0) LaunchNearby(Archer.transform);
            }
            foundry?.Slam(point,2.75f,30);
            if(soulFire!=null)
                DropSlamBurst(point);
            Show("Удар о землю · Пробел — высокий отскок",1.1f);

            bool InSlamRange(Vector3 at)
            {
                Vector3 offset=at-point;
                return Mathf.Abs(offset.y)<1.4f && Vector3.ProjectOnPlane(offset,Vector3.up).sqrMagnitude<=2.75f*2.75f
                    && !Physics.Linecast(point+Vector3.up*.3f,at+Vector3.up*.6f,~(1<<2),QueryTriggerInteraction.Ignore);
            }
        }

        private static void LaunchNearby(Transform enemy)
        {
            var launch=enemy.GetComponent<SlamLift>();
            if(launch==null) launch=enemy.gameObject.AddComponent<SlamLift>();
            launch.Launch();
        }

        private void DropSlamBurst(Vector3 point)
        {
            var fx=new GameObject("Slam impact",typeof(FoundryFireballVisual));
            fx.transform.position=point+Vector3.up*.16f;
            fx.GetComponent<FoundryFireballVisual>().Configure(soulFire,Vector3.up,1.45f,false,true);
            Destroy(fx,.42f);
        }

        private void ReceiveHit(int damage, float poiseDamage, string message, Vector3 from)
        {
            if (movement.IsInvulnerable)
            {
                Show("Уклонение");
                return;
            }
            Vector3 incoming = Vector3.ProjectOnPlane(from - transform.position, Vector3.up);
            if (shieldHeld && Vector3.Dot(transform.forward, incoming.normalized) >= .32f)
            {
                if (stamina.TrySpend(Mathf.Max(5f, damage * .55f)))
                {
                    Show("Щит поглотил удар", .72f);
                    impact.Play(.035f, .02f, parried: true);
                    return;
                }
                SetShield(false);
            }

            if (survival != null && survival.ReceiveHit(damage))
            {
                pendingAttack = null;
                parryUntil = riposteUntil = 0f;
                return;
            }

            if (survival == null) TrainingDamageAt = Time.unscaledTime;
            TrainingHits++;
            bool interrupted = pendingAttack.HasValue;
            pendingAttack = null;
            parryUntil = riposteUntil = 0f;
            poise = Mathf.Max(0f, poise - poiseDamage);
            impact.Play(0.055f, IsPoiseBroken ? 0.061f : 0.041f);
            poiseRecoverAt = Time.time + tuning.poiseRecoveryDelay;
            if (IsPoiseBroken)
            {
                readyAt = Time.time + tuning.poiseBreakStagger;
                Show("Стойка сломана", tuning.poiseBreakStagger);
            }
            else
            {
                readyAt = Mathf.Max(readyAt, Time.time + tuning.hitStagger);
                Show(interrupted ? "Удар прервал замах" : message);
            }
        }

        private void RecoverPoise()
        {
            if (IsPoiseBroken)
            {
                if (Time.time >= readyAt)
                    poise = tuning.maxPoise;
            }
            else if (Time.time >= poiseRecoverAt)
            {
                poise = Mathf.MoveTowards(poise, tuning.maxPoise, tuning.poiseRecoveryPerSecond * Time.deltaTime);
            }
        }

        public void PreparePlayerTimeStop()
        {
            pendingAttack=null;frozenAttack=null;frozenReadyAt=0;
            ReleasePull();SetShield(false);
        }

        public void FinishPlayerTimeStop()
        {
            frozenAttack=null;guardian?.ResetPose();
        }

        private void UpdateFrozenAttack()
        {
            if(survival?.ResolvingDeath==true || Cursor.lockState!=CursorLockMode.Locked)return;
            float now=Time.unscaledTime;
            if(frozenAttack.HasValue && now>=frozenHitAt)
            {
                Resolve(frozenAttack.Value);frozenAttack=null;
            }
            if(frozenAttack.HasValue || now<frozenReadyAt || Mouse.current?.leftButton.wasPressedThisFrame!=true ||
                movement.SlamConsumedClick || movement.IsSlamming)return;
            bool heavy=Keyboard.current?.leftShiftKey.isPressed==true;
            var attack=heavy?tuning.heavy:tuning.light;
            if(!stamina.TrySpend(attack.cost))return;
            float windup=heavy ? .75f : .28f,duration=heavy ? 1.4f : .72f;
            frozenAttack=attack;frozenHitAt=now+windup;frozenReadyAt=now+duration;pendingKind=AttackKind.Standard;
            guardian?.Animate(heavy?"HeavyStrike":"LightStrike",duration,windup,true);
            GameJamPolish.For(this)?.Swing(heavy);
        }

        private bool CanDummyStrike() =>
            (target.Goblin == null || target.Goblin.CanAttack)
            && target.CanStrike(view.transform.position, tuning.dummyReach, tuning.dummyStrikeHalfAngle);

        private bool IsBackstabInReach(float reach) =>
            target.CanBeBackstabbed(new Ray(view.transform.position, view.transform.forward), reach, tuning.backstabHalfAngle);

        private void SetShield(bool value)
        {
            if (shieldHeld == value) return;
            shieldHeld = value;
            if (value) GameJamPolish.For(this)?.Shield();
            if (value) lastShieldRaise = Time.time;
            guardian?.Animate(value ? "ShieldRaise" : "ShieldLower", value ? .333f : .4f);
        }

        private TrapGallery trapGallery;
        public void ConfigureTrapGallery(TrapGallery gallery) => trapGallery=gallery;

        private void BeginPull()
        {
            if (Time.time < pullReadyAt || !stamina.TrySpend(21f)) return;
            pullReadyAt = Time.time + 1.65f;
            GameJamPolish.For(this)?.Pull();
            readyAt = Time.time + .55f;
            guardian.Animate("Pull", .833f);
            pulled = FindPullTarget();
            if (pulled)
            {
                gripDistance = Mathf.Clamp(Vector3.Distance(pulled.bounds.center, Aim.position), 1.8f, 4.2f);
                var fall = pulled.GetComponent<GripFall>();
                if (fall) fall.enabled = false;
            }
            Show(pulled ? "Удерживай E и веди цель прицелом" : "Захват · нет цели", 1.1f);
        }

        private CharacterController FindPullTarget()
        {
            int count = Physics.OverlapSphereNonAlloc(Aim.position, 5f, pullHits, 1 << 2, QueryTriggerInteraction.Ignore);
            CharacterController selected = null;
            float best = .09f;
            for (int index = 0; index < count; index++)
            {
                if (pullHits[index] is not CharacterController candidate || !candidate.enabled
                    || candidate.transform == transform || foundry?.IsSummonedAlly(candidate)==true
                    || candidate.GetComponent<AltynZhauynger>() != null)
                    continue;
                Vector3 offset = candidate.bounds.center - Aim.position;
                bool smallGoblin = target && candidate.transform == target.transform ||
                    (candidate.TryGetComponent<DungeonGoblin>(out var goblin) && !goblin.IsYaranzo);
                if (!smallGoblin || offset.sqrMagnitude > 25f || offset.sqrMagnitude < .25f) continue;
                float score = 1f - Vector3.Dot(Aim.forward, offset.normalized) + offset.magnitude * .004f;
                if (score >= best || Physics.Raycast(Aim.position, offset.normalized, offset.magnitude,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                best = score;
                selected = candidate;
            }
            return selected;
        }

        private void AdvancePull(float deltaTime, bool held)
        {
            if (!pulled) return;
            if (!held || !pulled.enabled || !pulled.gameObject.activeInHierarchy)
            {
                ReleasePull();
                return;
            }

            var goal = Aim.position + Aim.forward * gripDistance;
            pulled.Move(Vector3.ClampMagnitude(goal - pulled.bounds.center, 14f * deltaTime));
        }

        private void ReleasePull()
        {
            var body = pulled;
            pulled = null;
            if (!body || !body.enabled || !body.gameObject.activeInHierarchy) return;
            var fall = body.GetComponent<GripFall>();
            if (!fall) fall = body.gameObject.AddComponent<GripFall>();
            fall.Begin();
        }

        private void Begin(CombatTuning.Attack attack, AttackKind kind, bool dash = false)
        {
            if (!stamina.TrySpend(attack.cost))
            {
                Show("Мало выносливости");
                return;
            }

            if (UsesHammer)
            {
                bool heavy = attack.damage >= tuning.heavy.damage;
                if (heavy)
                {
                    attack.windup = .75f;
                    attack.recovery = .65f;
                }
                else if (!dash)
                {
                    attack.windup = .28f;
                    attack.recovery = .44f;
                }
                guardian.Animate(dash ? "DashStrike" : heavy ? "HeavyStrike" : "LightStrike",
                    attack.windup + attack.recovery, attack.windup);
            }
            pendingDash = dash;
            GameJamPolish.For(this)?.Swing(attack.damage >= tuning.heavy.damage);
            pendingAttack = attack;
            pendingKind = kind;
            if (kind == AttackKind.Riposte)
                riposteUntil = 0f;
            hitAt = Time.time + attack.windup;
            readyAt = hitAt + attack.recovery;
            Show(kind == AttackKind.Riposte ? "Ответный удар · замах" : attack.label + " · замах", attack.windup);
        }

        private void Resolve(CombatTuning.Attack attack)
        {
            var ray = new Ray(view.transform.position, view.transform.forward);
            bool heavy = pendingKind == AttackKind.Standard && attack.damage >= tuning.heavy.damage;
            int attackDamage = Mathf.Max(1, attack.damage + (survival?.WeaponDamageBonus(heavy) ?? 0));
            if (Matrix && Matrix.Strike(ray,attack.reach,attackDamage,out string matrixFeedback))
            {
                impact.Play(heavy ? .065f : .04f,heavy ? .048f : .024f);
                Show(matrixFeedback);
                return;
            }
            if (ashTutorial != null && ashTutorial.TryStrike(ray, attack.reach, heavy, out string tutorialFeedback))
            {
                impact.Play(heavy ? .065f : .04f, heavy ? .048f : .024f);
                Show(tutorialFeedback);
                return;
            }
            if (trapGallery && trapGallery.TryStrike(ray,attack.reach,attackDamage))
            { impact.Play(.045f,.032f); return; }
            if (Dungeon && Dungeon.TryStrike(ray,attack.reach,attackDamage,out string dungeonMessage))
            { impact.Play(.045f,.032f); Show(dungeonMessage); return; }
            if (prison && prison.Strike(ray,attack.reach,attackDamage,out string prisonMessage))
            {
                survival?.ReportAttack(attackDamage); impact.Play(.045f,.032f); Show(prisonMessage); return;
            }
            if (foundry != null && foundry.TryStrike(ray, attack.reach, attackDamage, out string foundryFeedback))
            {
                survival?.ReportAttack(attackDamage);
                impact.Play(.045f, .032f);
                Show(foundryFeedback, 1.1f);
                return;
            }
            bool canHit = pendingKind == AttackKind.Backstab
                ? IsBackstabInReach(attack.reach)
                : target.IsInReach(ray, attack.reach);
            if (pendingKind == AttackKind.Standard && Boss != null
                && Boss.TryHit(ray, attack.reach, attackDamage, attack.damage >= tuning.heavy.damage, out int bossDamage, out string bossFeedback))
            {
                ReportEnemyDamage(bossDamage);
                impact.Play(0.045f, 0.031f);
                Show(bossFeedback, 1.1f);
                return;
            }

            if (pendingKind == AttackKind.Standard && Archer != null
                && Archer.TryGetHitDistance(ray, attack.reach, out float archerDistance)
                && (target.Health == 0 || !canHit || archerDistance < Vector3.Distance(ray.origin, target.transform.position + Vector3.up)))
            {
                int archerDamage = Archer.TakeHit(attackDamage);
                ReportArcherHit(archerDamage);
                impact.Play(0.035f, 0.023f);
                Show(Archer.Health == 0 ? "Лучник повержен" : $"Лучник · −{archerDamage} HP");
                return;
            }

            if (pendingKind == AttackKind.Standard && Mimic != null
                && Mimic.TryHit(ray, attack.reach, attackDamage, out int mimicDamage))
            {
                ReportEnemyDamage(mimicDamage);
                if (Mimic.Health == 0)
                    survival?.AwardEnemyGold(Mimic, 40);
                impact.Play(0.042f, 0.031f);
                Show(Mimic.Health == 0 ? "Мимик повержен · +40 золота" : $"Мимик · −{mimicDamage} HP", .95f);
                return;
            }

            if (pendingKind == AttackKind.Standard && Rats != null
                && Rats.TryHit(ray, attack.reach, attackDamage, out int ratDamage, out bool ratKilled, out int ratSlot))
            {
                ReportEnemyDamage(ratDamage);
                if (ratKilled)
                    survival?.AwardEnemyGold(Rats, 4, ratSlot);
                impact.Play(0.025f, 0.017f);
                Show(ratKilled ? "Крыса повержена" : $"Крыса · −{ratDamage} HP");
                return;
            }

            if (pendingKind == AttackKind.Standard && Slime != null
                && Slime.TryHit(ray, attack.reach, attackDamage, out int slimeDamage, out bool split, out bool slimeKilled, out int slimeSlot))
            {
                ReportEnemyDamage(slimeDamage);
                if (slimeKilled)
                    survival?.AwardEnemyGold(Slime, split ? 12 : 5, slimeSlot);
                impact.Play(0.035f, 0.024f);
                Show(split ? "Слизень разделился!" : slimeKilled ? "Слизень повержен" : $"Слизень · −{slimeDamage} HP", .85f);
                return;
            }

            if (pendingKind == AttackKind.Standard && Skeleton != null && Skeleton.Health > 0
                && Skeleton.Body.IsInReach(ray, attack.reach))
            {
                int damageToSkeleton = Skeleton.TakeHit(attackDamage, heavy, ray.origin, out bool blocked);
                ReportKill(damageToSkeleton, Skeleton, Skeleton.Health == 0);
                impact.Play(0.04f, 0.028f, parried: blocked);
                Show(Skeleton.Health == 0 ? "Скелет повержен" : Skeleton.Staggered ? "Стойка скелета сломана"
                    : blocked ? "Скелет блокирует" : $"Скелет · −{damageToSkeleton} HP");
                return;
            }

            if (target.Health == 0 || !canHit)
            {
                Show("Промах");
                return;
            }

            int damage = target.TakeHit(pendingKind == AttackKind.Riposte ? tuning.riposteDamage + (survival?.WeaponDamageBonus(false) ?? 0) : attackDamage, heavy);
            ReportKill(damage, target, target.Health == 0);
            if (damage > 0 && pendingKind != AttackKind.Standard) GameJamPolish.For(this)?.Critical();
            bool strong = pendingKind != AttackKind.Standard || attack.damage >= tuning.heavy.damage;
            impact.Play(strong ? 0.065f : 0.035f, strong ? 0.048f : 0.023f);
            string hit = pendingKind switch
            {
                AttackKind.Riposte => "Рипост",
                AttackKind.Backstab => "Удар в спину",
                _ => "Попадание"
            };
            Show(target.Health == 0 ? $"{target.DisplayName} повержен"
                : target.Goblin != null && target.Goblin.IsStaggered ? "Гоблин оглушён" : $"{hit} · −{damage} HP");
        }

        private void ResolvePendingAttack()
        {
            if (!pendingAttack.HasValue || Time.time < hitAt)
                return;

            Resolve(pendingAttack.Value);
            pendingAttack = null;
        }

        private void Show(string message, float duration = 0.55f)
        {
            feedback = message;
            feedbackUntil = Time.time + duration;
        }
    }
}
