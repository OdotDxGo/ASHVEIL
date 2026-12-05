using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private const string KurganPath = GameFolder + "/Scenes/ForgottenKhanKurgan.unity";

        public static void OpenKurgan()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;

            if (EditorSceneManager.GetActiveScene().path == KurganPath)
            {
                AddGoblinToCamp();
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(KurganPath) != null)
            {
                EditorSceneManager.OpenScene(KurganPath);
                AddGoblinToCamp();
                return;
            }

            BuildKurgan();
        }

        private static void BuildKurgan()
        {
            EnsureFolder(GameFolder, "Scenes");
            EnsureFolder(GameFolder, "Settings");
            EnsureFolder(GameFolder, "Materials");
            ConfigurePipeline();
            string tuningPath = SettingsFolder + "/Movement Tuning.asset";
            var tuning = AssetDatabase.LoadAssetAtPath<MovementTuning>(tuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<MovementTuning>();
                AssetDatabase.CreateAsset(tuning, tuningPath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var stone = GetMaterial("Kurgan basalt", new Color(0.24f, 0.23f, 0.24f));
            var slate = GetMaterial("Kurgan slate", new Color(0.34f, 0.34f, 0.36f));
            var earth = GetMaterial("Steppe earth", new Color(0.30f, 0.24f, 0.17f));
            var gold = GetMaterial("Kurgan bronze", new Color(0.62f, 0.36f, 0.16f));

            Transform zone = new GameObject("01 - Steppe and watch camp").transform;
            Floor(zone, "Steppe", -21, 19, -23, 5, 0, earth);
            for (int i = 0; i < 5; i++)
            {
                float z = -15 + i * 3.4f;
                Balbal(zone, -3.5f, z, stone);
                Balbal(zone, 3.5f, z, stone);
            }
            var checkpoint = Fire(zone, "First campfire", new Vector3(-6, 0, -10), stone, gold);
            Fire(zone, "Goblin watch camp", new Vector3(11, 0, -6), stone, gold);
            Block(zone, "Palisade", 9, 0.8f, -7, 0.35f, 1.6f, 6, earth);
            Floor(zone, "Camp approach", 5, 12, 5, 9, 0, earth);
            Block(zone, "Camp shelter", 13.3f, 1.15f, -5, 3.2f, 2.3f, 2.4f, earth);

            zone = new GameObject("02 - Portal and descent").transform;
            Block(zone, "West mound", -5.1f, 1.3f, 6.4f, 4.1f, 2.6f, 6, earth);
            Block(zone, "East mound", 5.1f, 1.3f, 6.4f, 4.1f, 2.6f, 6, earth);
            Block(zone, "Portal lintel", 0, 3.15f, 4.5f, 6.4f, 0.7f, 1.6f, stone);
            Block(zone, "West gatepost", -2.95f, 1.5f, 4.5f, 1, 3, 1.5f, stone);
            Block(zone, "East gatepost", 2.95f, 1.5f, 4.5f, 1, 3, 1.5f, stone);
            Block(zone, "Lintel inlay", 0, 3.13f, 3.68f, 4.7f, 0.19f, 0.08f, gold);
            Steps(zone, "Descent", 0, 5, 14, 5.2f, 0, -3, 12, slate);
            for (int side = -1; side <= 1; side += 2)
                Block(zone, "Descent wall", side * 2.9f, -0.4f, 10, 0.5f, 5.2f, 9, stone);
            Fire(zone, "Entry brazier", new Vector3(2, -0.4f, 6.2f), stone, gold);

            zone = new GameObject("03 - Burial passages").transform;
            Floor(zone, "Approach to gap", -5, 5, 14, 23, -3, slate);
            Floor(zone, "Landing from gap", -5, 5, 25.2f, 35, -3, slate);
            Floor(zone, "Right ledge around gap", 3.35f, 4.8f, 22.9f, 25.3f, -3, slate);
            Block(zone, "Jump edge", -0.75f, -2.988f, 22.91f, 7.3f, 0.024f, 0.13f, gold);
            Block(zone, "Landing edge", -0.75f, -2.988f, 25.29f, 7.3f, 0.024f, 0.13f, gold);
            Block(zone, "Chicane", -2.9f, -1.5f, 19, 4.2f, 3, 0.9f, stone);
            Block(zone, "Chicane", 3.45f, -1.5f, 28.5f, 3.1f, 3, 0.9f, stone);
            for (int side = -1; side <= 1; side += 2)
                Block(zone, "Passage wall", side * 5.15f, -0.75f, 24.5f, 0.55f, 4.5f, 21, stone);
            Block(zone, "Passage roof", 0, 1.6f, 24.5f, 11, 0.55f, 21, stone);
            Fire(zone, "Jump light", new Vector3(-3.6f, -3, 21.8f), stone, gold);
            Fire(zone, "Landing light", new Vector3(3.6f, -3, 26.4f), stone, gold);

            zone = new GameObject("04 - Sarcophagus hall").transform;
            Floor(zone, "Hall floor", -11, 11, 35, 51, -3, slate);
            Block(zone, "Sarcophagus base", 0, -2.45f, 42, 3.8f, 1.1f, 5.2f, stone);
            Block(zone, "Sarcophagus lid", 0, -1.77f, 42, 4.15f, 0.32f, 5.5f, gold);
            Block(zone, "West wall before shortcut", -11.16f, -0.7f, 38.2f, 0.5f, 4.6f, 6.4f, stone);
            Block(zone, "West wall beyond shortcut", -11.16f, -0.7f, 47.6f, 0.5f, 4.6f, 6.8f, stone);
            Block(zone, "East wall", 11.16f, -0.7f, 43, 0.5f, 4.6f, 16, stone);
            Block(zone, "West threshold wall", -8, -0.7f, 35.1f, 6, 4.6f, 0.5f, stone);
            Block(zone, "East threshold wall", 8, -0.7f, 35.1f, 6, 4.6f, 0.5f, stone);
            Block(zone, "Hall vault", 0, 4, 43, 23, 0.6f, 16, stone);
            Fire(zone, "West brazier", new Vector3(-5, -3, 39), stone, gold);
            Fire(zone, "East brazier", new Vector3(5, -3, 47), stone, gold);
            Steps(zone, "Stair to overlook", 8, 37, 44, 2.2f, -3, -0.9f, 9, slate);
            Floor(zone, "Upper flanking ledge", 6.9f, 9.1f, 44, 54, -0.9f, slate);
            Block(zone, "Upper path marker", 8, -0.87f, 46, 1.1f, 0.05f, 0.4f, gold);
            Floor(zone, "Processional corridor", -4.5f, 4.5f, 51, 56, -3, slate);
            Block(zone, "Rear left wall", -7.75f, -0.5f, 51, 6.5f, 5, 0.5f, stone);
            Block(zone, "Rear right wall below ledge", 7.75f, -1.95f, 51, 6.5f, 2.1f, 0.5f, stone);
            Floor(zone, "Flank drop landing", 6, 10, 53, 57, -3, slate);

            zone = new GameObject("05 - Return shortcut").transform;
            Floor(zone, "Gate approach", -17.6f, -10.95f, 41.35f, 44.15f, -3, slate);
            var gate = Block(zone, "Shortcut gate", -11.18f, -1.55f, 42.75f, 0.5f, 2.9f, 2.9f, gold);
            gate.isStatic = false;
            gate.AddComponent<KurganShortcut>();
            Floor(zone, "Lower return walk", -18, -14, 30, 44.15f, -3, slate);
            var ramp = Block(zone, "Return ramp", -16, -1.76f, 19.45f, 4, 0.5f, 21.25f, slate);
            ramp.transform.localRotation = Quaternion.Euler(8.13f, 0, 0);
            Floor(zone, "Upper return walk", -18, -14, 3, 9.1f, 0, earth);
            for (int side = -1; side <= 1; side += 2)
                Block(zone, "Return outer wall", -16 + side * 2.28f, 0, 20.5f, 0.5f, 6, 34.2f, stone);
            Fire(zone, "Return exit", new Vector3(-16, 0, 5), stone, gold);

            zone = new GameObject("06 - Altyn Zhauynger arena").transform;
            Floor(zone, "Duel floor", -13, 13, 56, 81, -3, slate);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(zone, "Side wall", side * 13.05f, 0.5f, 68.5f, 0.65f, 7, 25, stone);
                for (int i = 0; i < 3; i++)
                {
                    float z = 60 + i * 7f;
                    Block(zone, "Pillar", side * 10.5f, 0, z, 1.5f, 6, 1.5f, stone);
                    Fire(zone, "Arena brazier", new Vector3(side * 8.5f, -3, z + 0.8f), stone, gold);
                }
            }
            Block(zone, "West entry wall", -9.15f, 0.5f, 56.1f, 7.7f, 7, 0.45f, stone);
            Block(zone, "Divider between entrances", 5.3f, 0.5f, 56.1f, 1.6f, 7, 0.45f, stone);
            Block(zone, "East entry wall", 11.6f, 0.5f, 56.1f, 3.2f, 7, 0.45f, stone);
            Block(zone, "Rear wall", 0, 0.5f, 80.8f, 26, 7, 0.55f, stone);
            Block(zone, "Throne dais", 0, -2.53f, 75.5f, 9, 0.94f, 6, stone);
            Block(zone, "Seat", 0, -1.75f, 77, 2.6f, 0.60f, 1.6f, gold);
            Block(zone, "Throne back", 0, -0.45f, 77.75f, 2.6f, 3.2f, 0.62f, stone);
            Block(zone, "Throne inlay", 0, -0.33f, 77.42f, 1.25f, 1.9f, 0.08f, gold);
            Block(zone, "Arena roof", 0, 4.08f, 68.5f, 27, 0.5f, 25, stone);

            BuildLighting();
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.53f, 0.50f, 0.49f);
            RenderSettings.fogDensity = 0.011f;
            RenderSettings.fogColor = new Color(0.21f, 0.23f, 0.26f);
            var assassin = CreatePlayer(tuning);
            assassin.transform.position = new Vector3(0, 0.05f, -17);
            assassin.AddComponent<AssassinSurvival>().Configure(checkpoint, gold);
            AddGoblinToCamp();
            var passages = GameObject.Find("03 - Burial passages").transform;
            var skeleton = new GameObject("Skeleton Warrior", typeof(SkeletonWarrior));
            skeleton.transform.SetParent(passages, false);
            skeleton.transform.SetLocalPositionAndRotation(new Vector3(0f, -2.96f, 29.8f), Quaternion.Euler(0, 180, 0));
            var bone = GetMaterial("Skeleton bone", new Color(0.76f, 0.69f, 0.53f));
            var iron = GetMaterial("Goblin iron", new Color(0.57f, 0.58f, 0.61f));
            skeleton.GetComponent<SkeletonWarrior>().Configure(assassin.GetComponent<AssassinCombat>(), bone, iron);
            var hall = GameObject.Find("04 - Sarcophagus hall").transform;
            var rats = new GameObject("Rat Pack", typeof(RatPack));
            rats.transform.SetParent(hall, false);
            rats.transform.localPosition = new Vector3(-5.2f, -2.96f, 39.4f);
            var fur = GetMaterial("Goblin leather", new Color(0.30f, 0.16f, 0.115f));
            rats.GetComponent<RatPack>().Configure(assassin.GetComponent<AssassinCombat>(), fur, gold);
            var slime = new GameObject("Slime Encounter", typeof(SplittingSlime));
            slime.transform.SetParent(hall, false);
            slime.transform.localPosition = new Vector3(5.1f, -2.96f, 45.5f);
            var gel = GetMaterial("Slime gel", new Color(0.19f, 0.44f, 0.29f));
            slime.GetComponent<SplittingSlime>().Configure(assassin.GetComponent<AssassinCombat>(), gel, gold);
            var mimic = new GameObject("Chest Mimic", typeof(ChestMimic));
            mimic.transform.SetParent(hall, false);
            mimic.transform.SetLocalPositionAndRotation(new Vector3(-6.2f, -2.96f, 47.2f), Quaternion.Euler(0, 180, 0));
            var timber = GetMaterial("Training dummy wood", new Color(0.35f, 0.24f, 0.16f));
            mimic.GetComponent<ChestMimic>().Configure(assassin.GetComponent<AssassinCombat>(), timber, gold, bone);
            BuildRouteDetails(assassin.GetComponent<AssassinSurvival>());
            BuildBossDetails(assassin.GetComponent<AssassinCombat>());
            BuildMerchantYurt(assassin.GetComponent<AssassinSurvival>());
            var viewmodel = AssetDatabase.LoadAssetAtPath<GameObject>(GameFolder + "/Art/FirstPerson/GuardianFirstPerson.prefab");
            assassin.AddComponent<GuardianFirstPerson>().Configure(viewmodel);
            BuildKurganArt(assassin.GetComponentInChildren<Camera>());
            if (!EditorSceneManager.SaveScene(scene, KurganPath))
                throw new InvalidOperationException("Could not save the kurgan scene.");
            if (!EditorBuildSettings.scenes.Any(entry => entry.path == KurganPath))
                EditorBuildSettings.scenes = EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(KurganPath, true)).ToArray();
            AssetDatabase.SaveAssets();
        }

        private static void AddGoblinToCamp()
        {
            var player = GameObject.Find("Assassin");
            var camp = GameObject.Find("01 - Steppe and watch camp");
            if (player == null || camp == null || player.GetComponent<AssassinCombat>() != null)
                return;
            var view = player.GetComponentInChildren<Camera>();
            if (view == null || player.GetComponent<AssassinMovement>() == null)
                return;

            string configPath = SettingsFolder + "/Combat Tuning.asset";
            var tuning = AssetDatabase.LoadAssetAtPath<CombatTuning>(configPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<CombatTuning>();
                AssetDatabase.CreateAsset(tuning, configPath);
            }
            var skin = GetMaterial("Goblin olive", new Color(0.31f, 0.40f, 0.24f));
            var leather = GetMaterial("Goblin leather", new Color(0.30f, 0.16f, 0.115f));
            var steel = GetMaterial("Goblin iron", new Color(0.57f, 0.58f, 0.61f));
            var goblin = new GameObject("Goblin Swordsman", typeof(CharacterController), typeof(TrainingDummy));
            goblin.transform.SetParent(camp.transform, false);
            goblin.transform.localPosition = new Vector3(7.2f, 0.035f, -5.2f);
            goblin.layer = 2; // Ignore weapon rays. The combat target has its own hit volume.
            var motor = goblin.GetComponent<CharacterController>();
            motor.height = 1.6f;
            motor.center = new Vector3(0f, 0.8f, 0f);
            motor.radius = 0.33f;
            motor.minMoveDistance = 0f;

            var model = new GameObject("Greybox model").transform;
            model.SetParent(goblin.transform, false);
            DummyPart(model, "Tunic", new Vector3(0, 0.92f, 0), new Vector3(0.55f, 0.55f, 0.39f), leather);
            DummyPart(model, "Head", new Vector3(0, 1.37f, -0.035f), new Vector3(0.44f, 0.36f, 0.38f), skin);
            DummyPart(model, "Nose", new Vector3(0, 1.35f, -0.25f), new Vector3(0.15f, 0.11f, 0.12f), skin);
            for (int side = -1; side <= 1; side += 2)
            {
                DummyPart(model, "Ear", new Vector3(side * 0.25f, 1.42f, 0), new Vector3(0.16f, 0.1f, 0.15f), skin);
                DummyPart(model, "Boot and leg", new Vector3(side * 0.15f, 0.33f, 0), new Vector3(0.17f, 0.66f, 0.26f), leather);
            }
            var arm = new GameObject("Sword arm").transform;
            arm.SetParent(model, false);
            arm.localPosition = new Vector3(0.36f, 1.13f, 0f);
            DummyPart(arm, "Arm", new Vector3(0, -0.17f, -0.055f), new Vector3(0.17f, 0.39f, 0.18f), skin);
            DummyPart(arm, "Sword guard", new Vector3(0, -0.35f, -0.23f), new Vector3(0.27f, 0.09f, 0.09f), steel);
            DummyPart(arm, "Sword", new Vector3(0, -0.35f, -0.56f), new Vector3(0.11f, 0.052f, 0.65f), steel);
            foreach (Transform part in model.GetComponentsInChildren<Transform>())
                part.gameObject.isStatic = false;

            var combat = player.AddComponent<AssassinCombat>();
            combat.Configure(tuning, view, goblin.GetComponent<TrainingDummy>());
            goblin.AddComponent<GoblinSwordsman>().Configure(combat, model, arm);
            var archer = new GameObject("Goblin Archer");
            archer.transform.SetParent(camp.transform, false);
            archer.transform.localPosition = new Vector3(11.7f, 0.03f, -1.3f);
            archer.AddComponent<GoblinArcher>().Configure(combat, skin, leather, GetMaterial("Kurgan bronze", new Color(0.62f, 0.36f, 0.16f)));
            EditorSceneManager.MarkSceneDirty(player.scene);
        }

        private static GameObject Block(Transform parent, string label, float x, float y, float z, float w, float h, float d, Material material) =>
            Box(parent, label, new Vector3(x, y, z), new Vector3(w, h, d), material);

        private static void Floor(Transform parent, string label, float left, float right, float near, float far, float y, Material material) =>
            Block(parent, label, (left + right) / 2, y - 0.5f, (near + far) / 2, right - left, 1, far - near, material);

        private static void Steps(Transform parent, string label, float x, float start, float end, float width, float from, float to, int count, Material material)
        {
            float depth = (end - start) / count;
            float bottom = Mathf.Min(from, to) - 0.4f;
            for (int i = 0; i < count; i++)
            {
                float top = Mathf.Lerp(from, to, (i + 1f) / count);
                Block(parent, label, x, (top + bottom) / 2, start + depth * (i + 0.5f), width, top - bottom, depth, material);
            }
        }

        private static void Balbal(Transform parent, float x, float z, Material material)
        {
            Block(parent, "Balbal body", x, 0.6f, z, 0.48f, 1.2f, 0.44f, material);
            var head = Block(parent, "Balbal head", x, 1.4f, z, 0.39f, 0.41f, 0.38f, material);
            head.transform.Rotate(0, 12, 4);
        }

        private static Transform Fire(Transform parent, string label, Vector3 point, Material baseMaterial, Material glow)
        {
            var hearth = Block(parent, label, point.x, point.y + 0.16f, point.z, 0.72f, 0.32f, 0.72f, baseMaterial);
            Block(parent, "Embers", point.x, point.y + 0.34f, point.z, 0.55f, 0.08f, 0.55f, glow);
            var lamp = new GameObject(label + " light", typeof(Light));
            lamp.transform.SetParent(parent);
            lamp.transform.position = point + Vector3.up * 0.9f;
            var light = lamp.GetComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1, 0.59f, 0.29f);
            light.range = 8;
            light.intensity = 3.2f;
            return hearth.transform;
        }
    }
}
