using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ForgottenKhan
{
    [RequireComponent(typeof(AssassinMovement))]
    public sealed class AssassinSurvival : MonoBehaviour
    {
        [SerializeField] private Transform campfire;
        [SerializeField] private Transform innerCampfire;
        [SerializeField] private Transform bossRest;
        [SerializeField] private Material graveMaterial;
        private AssassinMovement movement;
        private Stamina stamina;
        private DeathRoll deathRoll;
        private bool ownsFateDie;
        public bool OwnsFateDie => ownsFateDie;
        private bool rollUsed;
        private bool fell;
        private float graceUntil;
        private Vector3 lastGround;
        private Vector3 checkpoint;
        private Transform activeCampfire;
        private Quaternion checkpointRotation;
        private Transform grave;
        private int lostGold;
        private int rally;
        private float rallyUntil;
        private float messageUntil;
        private string message;

        private const int BaseHealth = 100;
        private const int MaxLevel = 5;
        private readonly HashSet<(Component Encounter, int Slot)> paidEnemies = new();

        public int Level { get; private set; } = 1;
        private int jamHealthBonus, jamDamageBonus;
        public int MaxHealth => BaseHealth + (Level - 1) * 8 + jamHealthBonus;
        public void AddJamHealth(int amount) { jamHealthBonus += amount; Health += amount; }
        public void AddJamDamage(int amount) => jamDamageBonus += amount;
        public bool SabreOwned { get; private set; }
        public bool SabreEquipped { get; private set; }
        public bool WeaponBlessed { get; private set; }
        public bool FlaskImproved { get; private set; }
        public int FlaskHealing => FlaskImproved ? 65 : 45;
        public int DamageBonus => (Level - 1) * 2;
        public int LevelCost => 35 + (Level - 1) * 25;
        public bool AtMaxLevel => Level == MaxLevel;
        public bool InnerCampfireActive => innerCampfire != null && activeCampfire == innerCampfire;
        public bool CanTrainHere => NearbyCampfire != null;
        public int Health { get; private set; } = BaseHealth;
        public int Flasks { get; private set; } = 3;
        public int Gold { get; private set; }
        public bool ResolvingDeath => deathRoll != null && deathRoll.Active;
        public bool RollAvailable => ownsFateDie && !rollUsed;
        public int Rally => Time.time < rallyUntil ? rally : 0;
        public string Message => Time.time < messageUntil ? message
            : GraveNear ? "T · Вернуть золото" : NearbyCampfire != null ? "T · Отдохнуть у костра" : "";
        private bool GraveNear => grave != null && Vector3.Distance(transform.position, grave.position) < 1.35f;
        private Transform NearbyCampfire => IsNear(bossRest) ? bossRest : IsNear(innerCampfire) ? innerCampfire : IsNear(campfire) ? campfire : null;
        private bool IsNear(Transform fire) => fire != null && (transform.position - fire.position).sqrMagnitude <= 2.3f * 2.3f;

        [SerializeField] private AshFoundryGate seal;
        public void ConfigureBossRest(Transform fire) => bossRest=fire;
        public void ConfigureSeal(AshFoundryGate gate) => seal = gate;
        public bool AtSealPanel => seal && !seal.IsOpening && seal.OnReadingPad(transform.position) && Cursor.lockState==CursorLockMode.Locked;
        public bool HasInteraction => AtSealPanel || GraveNear || NearbyCampfire != null;
        public int InteractionFrame { get; private set; } = -1;
        public void MarkInteraction() => InteractionFrame=Time.frameCount;

        public void ConfigureInnerCampfire(Transform fire) => innerCampfire = fire;

        public void Configure(Transform fire, Material material)
        {
            campfire = fire;
            graveMaterial = material;
        }

        private void Awake()
        {
            movement = GetComponent<AssassinMovement>();
            stamina = GetComponent<Stamina>();
            activeCampfire = campfire;
            checkpoint = campfire == null ? transform.position : campfire.position + new Vector3(1.45f, -0.11f, 0f);
            checkpointRotation = transform.rotation;
            lastGround = transform.position;
        }

        private void Update()
        {
            if (ResolvingDeath || Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked)
                return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard?.tKey.wasPressedThisFrame == true)
                Interact();
            else if (keyboard?.lKey.wasPressedThisFrame == true && CanTrainHere)
                TryLevelUp();
            else if (keyboard?.hKey.wasPressedThisFrame == true && Flasks > 0 && Health < MaxHealth)
            {
                Flasks--;
                Heal(FlaskHealing);
                Show("Кумыс · здоровье восстановлено");
            }
            else if (keyboard?.xKey.wasPressedThisFrame == true && SabreOwned)
                SwapWeapon();
        }

        private void Interact()
        {
            if (seal != null && seal.TryActivateSeal()) {MarkInteraction();return;}
            if (GraveNear)
            {
                MarkInteraction();
                Gold += lostGold;
                ClearGrave();
                Show("Золото возвращено");
            }
            else if (NearbyCampfire is Transform fire)
            {
                MarkInteraction();
                activeCampfire = fire;
                checkpoint = fire.position + new Vector3(1.45f, -0.11f, 0f);
                Restore();
                rollUsed = false;
                Show("Отдых у костра");
            }
        }

        public void RecordGround(Vector3 point) => lastGround = point;
        public void SetMatrixCheckpoint(Vector3 point, Quaternion rotation)
        {
            checkpoint=point;
            checkpointRotation=rotation;
            lastGround=point;
        }

        public float DamageTakenAt { get; private set; } = float.NegativeInfinity;

        public bool ReceiveHit(int damage)
        {
            if (ResolvingDeath || Time.time < graceUntil)
                return true;

            int applied = Mathf.Min(Health, damage);
            Health -= applied;
            if (applied > 0) DamageTakenAt = Time.unscaledTime;
            if (Health == 0)
            {
                BeginFatal();
                return true;
            }

            rally = Rally + applied;
            rallyUntil = Time.time + 3f;
            return false;
        }

        public bool TryLevelUp()
        {
            if (!CanTrainHere || ResolvingDeath)
                return false;
            if (AtMaxLevel || Gold < LevelCost)
            {
                Show(AtMaxLevel ? "Достигнут максимальный уровень" : "Мало золота для уровня");
                return false;
            }

            TrySpendGold(LevelCost);
            Level++;
            stamina.IncreaseCapacity(6f);
            Heal(8);
            Show($"Уровень {Level} · +8 HP, +6 выносливости, +2 урона");
            return true;
        }

        public void ReportAttack(int damage)
        {
            if (Rally > 0)
                Heal(Mathf.Min(Rally, damage));
        }

        public int MerchantDamageBonus { get; private set; }
        public void AddMerchantDamage() => MerchantDamageBonus++;
        public bool RestoreMerchantHealth(int amount)
        {
            if(ResolvingDeath || Health>=MaxHealth || amount<=0)return false;
            Heal(amount);return true;
        }
        public int WeaponDamageBonus(bool heavy) => MerchantDamageBonus + DamageBonus + jamDamageBonus + (WeaponBlessed ? 4 : 0)
            + (SabreEquipped ? (heavy ? 9 : -3) : 0);

        public bool TryBuySabre(int cost)
        {
            if (SabreOwned || !TrySpendGold(cost)) return false;
            SabreOwned = SabreEquipped = true;
            return true;
        }

        public bool TryBuyBlessing(int cost)
        {
            if (WeaponBlessed || !TrySpendGold(cost)) return false;
            WeaponBlessed = true;
            return true;
        }

        public bool TryBuyFlaskUpgrade(int cost)
        {
            if (FlaskImproved || !TrySpendGold(cost)) return false;
            FlaskImproved = true;
            return true;
        }

        public void SwapWeapon()
        {
            if (!SabreOwned) return;
            SabreEquipped = !SabreEquipped;
            if (GetComponent<GuardianFirstPerson>() != null)
                Show(SabreEquipped ? "Молот · тяжёлый боёк" : "Молот · обычный боёк");
            else
                Show(SabreEquipped ? "Оружие · степная сабля" : "Оружие · клинок ассасина");
        }

        private bool TrySpendGold(int amount)
        {
            if (amount <= 0 || Gold < amount) return false;
            Gold -= amount;
            return true;
        }

        public void AwardGold(int amount) => Gold += amount;

        public void AwardEnemyGold(Component encounter, int amount, int slot = 0)
        {
            if (paidEnemies.Add((encounter, slot)))
                AwardGold(amount);
        }

        public void GrantFateDie()
        {
            if (ownsFateDie) return;
            ownsFateDie=true;
            GameJamPolish.For(this)?.PickupSound();
            if (deathRoll==null) deathRoll=gameObject.AddComponent<DeathRoll>();
            Show("Получена Кость судьбы");
        }

        public void BeginFatal(bool fromFall = false)
        {
            if (ResolvingDeath)
                return;

            Health = 0;
            GameJamPolish.For(this)?.DeathSound();
            if (!ownsFateDie || rollUsed)
            {
                Die();
                return;
            }

            rollUsed = true;
            fell = fromFall;
            rally = 0;
            if (deathRoll == null)
                deathRoll = gameObject.AddComponent<DeathRoll>();
            deathRoll.Begin(this, graveMaterial);
        }

        public void ResolveRoll(int restoredHealth)
        {
            if (restoredHealth == 0)
            {
                Die();
                return;
            }

            Health = restoredHealth;
            GameJamPolish.For(this)?.RespawnSound();
            graceUntil = Time.time + 1.25f;
            if (fell)
                movement.Respawn(lastGround + Vector3.up * 0.05f, transform.rotation, resetEncounter: false);
            Show(restoredHealth == MaxHealth ? "Натуральная 20 · полное здоровье" : "Кости дали второй шанс");
        }

        private void Die()
        {
            ClearGrave();
            lostGold = Gold;
            Gold = 0;
            if (lostGold > 0)
                PlaceGrave();

            Restore();
            rollUsed = false;
            graceUntil = 0f;
            movement.Respawn(checkpoint, checkpointRotation);
            GameJamPolish.For(this)?.RespawnSound();
            if(GetComponent<AssassinCombat>()?.Matrix is MatrixKeeper matrix && matrix.InArena) matrix.ResetFight();
            lastGround = checkpoint;
            Show(lostGold > 0 ? "Ты погиб · золото у надгробия" : "Ты погиб · возвращение к костру");
        }

        public bool TryAbsorbSoul(int amount)
        {
            if (ResolvingDeath || Health >= MaxHealth || amount <= 0) return false;
            int before=Health;
            Heal(amount);
            Show($"Душа поглощена · +{Health-before} HP");
            GameJamPolish.For(this)?.PickupSound();
            return true;
        }

        private void Heal(int amount)
        {
            Health = Mathf.Min(MaxHealth, Health + amount);
            rally = Mathf.Max(0, Rally - amount);
        }

        private void Restore()
        {
            Health = MaxHealth;
            Flasks = 3;
            rally = 0;
            stamina.Refill();
        }

        private void PlaceGrave()
        {
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Надгробие";
            marker.layer = 2;
            grave = marker.transform;
            grave.position = lastGround + Vector3.up * 0.32f;
            grave.localScale = new Vector3(0.35f, 0.64f, 0.15f);
            marker.GetComponent<Collider>().enabled = false;
            marker.GetComponent<Renderer>().sharedMaterial = graveMaterial;
        }

        private void ClearGrave()
        {
            if (grave != null)
                Destroy(grave.gameObject);
            grave = null;
            lostGold = 0;
        }

        private void Show(string value)
        {
            message = value;
            messageUntil = Time.time + 2.5f;
        }
    }
}
