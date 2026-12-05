using System.Collections.Generic;
using UnityEngine;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(20)]
    public sealed class AltynZhauynger : MonoBehaviour
    {
        [SerializeField] private AssassinCombat player;
        [SerializeField] private SkeletonWarrior[] summons;
        [SerializeField] private Material finishTemplate;
        public const int MaxHealth = 280;
        private const float Reach = 3.2f;
        private const float WindupDuration = 1.28f;
        private CharacterController motor;
        private AssassinSurvival survival;
        private Transform model;
        private Transform swordArm;
        private Transform torso;
        private Quaternion armRest;
        private Quaternion torsoRest;
        private Vector3 home;
        private float swingAt;
        private float readyAt;
        private float strikeAnimationUntil;
        private bool summoned;
        private Kokbori wolf;
        private float dashUntil;
        private Vector3 dashDirection;
        private bool dashHit;
        private float poise;
        private float recoverPoiseAt;
        private float staggerUntil;
        private float executionUntil;
        private Quaternion executionBase;
        private const float MaxPoise = 115f;
        public const int VictoryGold = 150;
        private readonly List<GameObject> fog = new();
        private readonly List<Material> materials = new();
        private Texture2D fogTexture;
        private Material fogMaterial;

        public int Health { get; private set; } = MaxHealth;
        public bool Engaged { get; private set; }
        public bool Defeated => Health == 0;
        public bool WindingUp => swingAt > 0f;
        public bool PhaseTwo { get; private set; }
        public int WolfHealth => wolf?.Health ?? 0;
        public bool WolfWindingUp => wolf?.WindingUp == true;
        public bool Staggered => Time.time < staggerUntil;
        public bool Executing => executionUntil > 0f;
        public float PoiseFraction => poise / MaxPoise;
        public bool CanExecute => !Defeated && Engaged && Staggered && Health <= MaxHealth / 4
            && (player.transform.position - transform.position).sqrMagnitude < 2.6f * 2.6f
            && CanAimAtBoss(new Ray(player.Aim.position, player.Aim.forward), 2.5f);
        public bool StrikeImminent => WindingUp && swingAt - Time.time <= .22f;
        public bool NearThreshold => player.transform.position.z >= 51.5f && player.transform.position.z <= 57.5f;

        public void Configure(AssassinCombat combat, SkeletonWarrior[] reinforcements, Material template)
        {
            player = combat;
            summons = reinforcements;
            finishTemplate = template;
        }

        private void Start()
        {
            home = transform.position;
            survival = player.GetComponent<AssassinSurvival>();
            gameObject.layer = 2;
            motor = gameObject.AddComponent<CharacterController>();
            motor.radius = .57f;
            motor.height = 2.9f;
            motor.center = Vector3.up * 1.45f;
            motor.stepOffset = .24f;
            motor.minMoveDistance = 0f;
            LoadModel();
            CreateFog();
            var wolfFur = MakeWolfFinish(new Color(.13f,.28f,.36f), .12f);
            var wolfGlow = MakeWolfFinish(new Color(.02f,.75f,.86f), 1.2f);
            wolf = new Kokbori(transform.parent, player, wolfFur, wolfGlow);
            player.RegisterBoss(this);
            ResetEncounter();
        }

        private void Update()
        {
            if (Defeated || survival?.ResolvingDeath == true || Time.timeScale <= 0f)
                return;

            if (Executing)
            {
                float fall = 1f - Mathf.Clamp01((executionUntil - Time.time) / .88f);
                model.localRotation = executionBase * Quaternion.Euler(82f * Mathf.SmoothStep(0, 1, fall), 0, 0);
                if (Time.time >= executionUntil) CompleteVictory();
                return;
            }

            if (!Staggered && poise <= 0f) poise = MaxPoise * .55f;
            if (!Staggered && Time.time >= recoverPoiseAt) poise = Mathf.MoveTowards(poise, MaxPoise, Time.deltaTime * 22f);

            Vector3 position = player.transform.position;
            if (!Engaged)
            {
                if (position.z >= 57.15f && position.z < 79f && position.y < -1f)
                    BeginEncounter();
                else
                    return;
            }

            bool canAct = Cursor.lockState == CursorLockMode.Locked && position.z >= 56.5f;
            Vector3 toward = Vector3.ProjectOnPlane(position - transform.position, Vector3.up);
            wolf.Tick(canAct, WindingUp || Time.time < dashUntil);
            if (Staggered)
            {
                if (torso != null) torso.localRotation = torsoRest * Quaternion.Euler(26f, 0, 0);
                return;
            }

            if (dashUntil > 0f)
            {
                if (Time.time >= dashUntil)
                    dashUntil = 0f;
                else if (canAct)
                {
                    motor.Move(dashDirection * (12f * Time.deltaTime));
                    Vector3 close = Vector3.ProjectOnPlane(position - transform.position, Vector3.up);
                    if (!dashHit && CanStrike(close))
                    {
                        dashHit = true;
                        ResolveWeaponStrike();
                    }
                }
                Pose();
                return;
            }

            if (WindingUp && Time.time >= swingAt)
            {
                swingAt = 0f;
                strikeAnimationUntil = Time.time + .30f;
                readyAt = Time.time + 1.2f;
                if (PhaseTwo && canAct)
                {
                    dashDirection = transform.forward;
                    dashUntil = Time.time + .24f;
                    dashHit = CanStrike(toward);
                    if (dashHit) ResolveWeaponStrike();
                }
                else if (canAct && CanStrike(toward))
                    ResolveWeaponStrike();
            }
            else if (!WindingUp && canAct && Time.time >= readyAt && toward.sqrMagnitude > .001f)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 100f * Time.deltaTime);
                if (!WolfWindingUp && (CanStrike(toward) || (PhaseTwo && toward.sqrMagnitude < 36f
                    && Vector3.Dot(transform.forward, toward.normalized) > .88f)))
                    swingAt = Time.time + (PhaseTwo ? .88f : WindupDuration);
                else if (toward.sqrMagnitude > 2.6f * 2.6f)
                    motor.Move(Vector3.ClampMagnitude(toward, 1.45f * Time.deltaTime) + Vector3.down * (2f * Time.deltaTime));
            }

            Pose();
        }

        private bool CanStrike(Vector3 toward)
        {
            if (toward.sqrMagnitude > Reach * Reach || Vector3.Dot(transform.forward, toward.normalized) < .61f
                || Mathf.Abs(player.transform.position.y - transform.position.y) > 1.85f)
                return false;

            Vector3 start = transform.position + Vector3.up * 1.5f;
            Vector3 ray = player.Aim.position - start;
            return !Physics.Raycast(start, ray.normalized, out RaycastHit hit, ray.magnitude,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(player.transform);
        }

        private void Pose()
        {
            if (swordArm == null || torso == null)
                return;

            float charge = WindingUp ? Mathf.Clamp01(1f - (swingAt - Time.time) / (PhaseTwo ? .88f : WindupDuration)) : 0f;
            float swing = Mathf.Clamp01((strikeAnimationUntil - Time.time) / .30f);
            Quaternion armPose = Quaternion.Euler(-137f * charge + 52f * swing, 18f * swing, -23f * charge);
            swordArm.localRotation = Quaternion.RotateTowards(swordArm.localRotation, armRest * armPose, 650f * Time.deltaTime);
            torso.localRotation = torsoRest * Quaternion.Euler(-8f * charge, -16f * charge + 18f * swing, 0);
        }

        private void BeginEncounter()
        {
            Engaged = true;
            GameJamPolish.For(player)?.Title("Алтын Жауынгер", "Курган · бессмертный страж");
            SetFog(true, true);
            readyAt = Time.time + .95f;
        }

        public bool TryHit(Ray aim, float reach, int damage, bool heavy, out int applied, out string feedback)
        {
            applied = 0;
            feedback = "";
            if (!Engaged || Defeated)
                return false;

            foreach (var skeleton in summons)
            {
                if (!skeleton.isActiveAndEnabled || skeleton.Body == null || skeleton.Health <= 0
                    || !skeleton.Body.IsInReach(aim, reach))
                    continue;
                applied = skeleton.TakeHit(damage, heavy, aim.origin, out bool blocked);
                feedback = blocked ? "Страж отбил удар" : skeleton.Health == 0 ? "Страж повержен" : $"Страж · −{applied} HP";
                return true;
            }

            if (wolf.TryHit(aim, reach, damage, out applied))
            {
                feedback = WolfHealth == 0 ? "Көкбөрі повержен" : $"Көкбөрі · −{applied} HP";
                return true;
            }
            if (!CanAimAtBoss(aim, reach))
                return false;

            applied = Mathf.Min(damage, Health);
            Health -= applied;
            if (Health > 0) EnemyHitReaction.Play(transform, applied);
            feedback = $"Алтын Жауынгер · −{applied} HP";
            ReducePoise(heavy ? 43f : 17f);
            if (Defeated)
            {
                CompleteVictory();
                feedback = "Алтын Жауынгер повержен";
            }
            else if (!PhaseTwo && Health <= MaxHealth / 2)
            {
                PhaseTwo = true;
                summoned = true;
                foreach (var skeleton in summons) skeleton.gameObject.SetActive(false);
                wolf.Spawn(new Vector3(transform.position.x < 0f ? 4.5f : -4.5f, home.y, 66.8f));
                feedback = "Алтын Жауынгер призвал Көкбөрі";
            }
            else if (!summoned && Health * 4 <= MaxHealth * 3)
            {
                summoned = true;
                foreach (var skeleton in summons)
                    skeleton.gameObject.SetActive(true);
                feedback = "Алтын Жауынгер призвал стражей";
            }
            return true;
        }

        private bool CanAimAtBoss(Ray aim, float reach)
        {
            Vector3 delta = transform.position + Vector3.up * 1.43f - aim.origin;
            float along = Vector3.Dot(aim.direction, delta);
            float side = delta.sqrMagnitude - along * along;
            const float radiusSquared = .94f * .94f;
            if (along <= 0f || side > radiusSquared) return false;
            float contact = Mathf.Max(0, along - Mathf.Sqrt(radiusSquared - side));
            return contact <= reach && !Physics.Raycast(aim, contact, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        private void ResolveWeaponStrike()
        {
            if (!player.CanReceiveProjectile) return;
            Vector3 threat = (transform.position + Vector3.up * 1.75f - player.Aim.position).normalized;
            if (player.TryParryBoss(threat))
            {
                readyAt += .45f;
                ReducePoise(45f);
            }
            else
                player.ReceiveBossHit(transform.position);
        }

        private void ReducePoise(float damage)
        {
            if (Staggered) return;
            poise = Mathf.Max(0f, poise - damage);
            recoverPoiseAt = Time.time + 4f;
            if (poise > 0f) return;
            staggerUntil = Time.time + 2.4f;
            swingAt = dashUntil = 0f;
        }

        public bool StartExecution()
        {
            if (!CanExecute || Executing) return false;
            executionBase = model.localRotation;
            executionUntil = Time.time + .88f;
            swingAt = dashUntil = 0f;
            return true;
        }

        private void CompleteVictory()
        {
            Health = 0;
            swingAt = dashUntil = executionUntil = 0f;
            SetFog(false, false);
            foreach (var skeleton in summons) skeleton.gameObject.SetActive(false);
            wolf.Hide();
            motor.enabled = false;
            foreach (var light in GetComponentsInChildren<Light>()) light.enabled = false;
            model.gameObject.SetActive(false);
            survival?.AwardGold(VictoryGold);
            GameJamPolish.For(player)?.Victory("Алтын Жауынгер");
        }

        private Material MakeWolfFinish(Color color, float glow)
        {
            var shader = Resources.Load<Shader>("AltynZhauynger/ArmorFinish");
            var material = shader != null ? new Material(shader) : new Material(finishTemplate);
            material.SetColor(shader != null ? "_Tint" : "_BaseColor", color);
            if (shader != null) material.SetFloat("_Glow", glow);
            materials.Add(material);
            return material;
        }

        public void ResetEncounter()
        {
            if (Defeated) return;
            wolf.Hide();
            motor.enabled = false;
            transform.SetPositionAndRotation(home, Quaternion.Euler(0, 180, 0));
            motor.enabled = true;
            foreach (var light in GetComponentsInChildren<Light>()) light.enabled = true;
            if (model != null) model.gameObject.SetActive(true);
            if (swordArm != null) swordArm.localRotation = armRest;
            if (torso != null) torso.localRotation = torsoRest;
            foreach (var skeleton in summons)
            {
                skeleton.ResetEncounter();
                skeleton.gameObject.SetActive(false);
            }
            SetFog(true, false);
            Health = MaxHealth;
            Engaged = summoned = PhaseTwo = false;
            poise = MaxPoise;
            staggerUntil = recoverPoiseAt = dashUntil = executionUntil = 0f;
            swingAt = readyAt = strikeAnimationUntil = 0f;
        }

        private void LoadModel()
        {
            var asset = Resources.Load<GameObject>("AltynZhauynger/AltynZhauynger");
            if (asset == null)
            {
                Debug.LogError("Altyn Zhauynger FBX is missing.", this);
                model = new GameObject("Missing model").transform;
                model.SetParent(transform, false);
                return;
            }

            model = Instantiate(asset, transform, false).transform;
            Transform face = null;
            foreach (Transform child in model.GetComponentsInChildren<Transform>())
            {
                if (child.name == "Face_Forward") face = child;
                if (child.name == "Weapon_Arm") swordArm = child;
                if (child.name == "Torso_Pivot") torso = child;
            }
            if (face != null)
            {
                Vector3 authoredForward = Vector3.ProjectOnPlane(transform.InverseTransformPoint(face.position), Vector3.up);
                model.localRotation = Quaternion.Inverse(Quaternion.LookRotation(authoredForward)) * model.localRotation;
            }
            if (swordArm != null) armRest = swordArm.localRotation;
            if (torso != null) torsoRest = torso.localRotation;
            ApplyFinishes();
            AddModelLight("Armor key", new Vector3(1.5f, 2.55f, 2.0f), new Color(1f, .77f, .54f), 3.2f);
            AddModelLight("Turquoise rim", new Vector3(-1.55f, 2.25f, -1.05f), new Color(.42f, .76f, .91f), 1.55f);
        }

        private void AddModelLight(string label, Vector3 point, Color color, float intensity)
        {
            var lamp = new GameObject(label, typeof(Light));
            lamp.transform.SetParent(transform, false);
            lamp.transform.localPosition = point;
            var light = lamp.GetComponent<Light>();
            light.type = LightType.Point;
            light.range = 4.8f;
            light.color = color;
            light.intensity = intensity;
        }

        private void ApplyFinishes()
        {
            var finishes = new Dictionary<string, Material>();
            var shader = Resources.Load<Shader>("AltynZhauynger/ArmorFinish");
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                var parts = renderer.sharedMaterials;
                for (int i = 0; i < parts.Length; i++)
                {
                    string name = parts[i] == null ? "" : parts[i].name.Replace('_', ' ');
                    if (!finishes.TryGetValue(name, out Material material))
                    {
                        material = shader != null ? new Material(shader) : new Material(finishTemplate);
                        Color color = name switch
                        {
                            "Antique Gold" => new Color(.57f, .30f, .061f),
                            "Worn Gold" => new Color(.76f, .53f, .20f),
                            "Oxide Cloth" => new Color(.22f, .032f, .053f),
                            "Charcoal Leather" => new Color(.11f, .073f, .06f),
                            "Turquoise" => new Color(.025f, .46f, .36f),
                            "Spirit Light" => new Color(.035f, .82f, .68f),
                            "Aldaspan Steel" => new Color(.27f, .31f, .35f),
                            _ => new Color(.16f, .17f, .16f)
                        };
                        if (shader != null)
                        {
                            material.SetColor("_Tint", color);
                            material.SetFloat("_Gloss", name == "Oxide Cloth" ? .08f : .39f);
                            material.SetFloat("_Glow", name == "Spirit Light" ? 1.7f : 0f);
                        }
                        else
                        {
                            material.SetTexture("_BaseMap", Texture2D.whiteTexture);
                            material.SetColor("_BaseColor", color);
                        }
                        finishes.Add(name, material);
                        materials.Add(material);
                    }
                    parts[i] = material;
                }
                renderer.sharedMaterials = parts;
            }
        }

        private void CreateFog()
        {
            var shader = Shader.Find("Sprites/Default");
            if (shader == null)
                return;
            fogMaterial = new Material(shader);
            fogTexture = new Texture2D(96, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
            for (int y = 0; y < fogTexture.height; y++)
            for (int x = 0; x < fogTexture.width; x++)
            {
                float u = (float)x / fogTexture.width;
                float v = (float)y / fogTexture.height;
                float haze = Mathf.PerlinNoise(u * 6 + v * 1.7f, v * 4) * .65f
                    + Mathf.PerlinNoise(u * 20, v * 14) * .35f;
                fogTexture.SetPixel(x, y, new Color(.78f, .73f, .62f, .33f + haze * .59f));
            }
            fogTexture.Apply();
            fogMaterial.mainTexture = fogTexture;
            CreateFogPanel("Processional fog", -.35f, 9.1f);
            CreateFogPanel("Flank fog", 8.0f, 4.1f);
        }

        private void CreateFogPanel(string label, float x, float width)
        {
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = label;
            panel.transform.SetParent(transform.parent, false);
            panel.transform.position = new Vector3(x, -1.43f, 56.34f);
            panel.transform.localScale = new Vector3(width, 3.16f, 1f);
            panel.GetComponent<Collider>().enabled = false;
            panel.GetComponent<MeshRenderer>().sharedMaterial = fogMaterial;
            panel.AddComponent<BoxCollider>().size = new Vector3(1f, 1f, .22f);
            fog.Add(panel);
        }

        private void SetFog(bool visible, bool solid)
        {
            foreach (var panel in fog)
            {
                panel.SetActive(visible);
                panel.GetComponent<BoxCollider>().enabled = solid;
            }
        }

        private void OnDestroy()
        {
            wolf?.Dispose();
            foreach (var panel in fog)
                if (panel != null) Destroy(panel);
            foreach (var material in materials)
                Destroy(material);
            if (fogMaterial != null) Destroy(fogMaterial);
            if (fogTexture != null) Destroy(fogTexture);
        }
    }
}
