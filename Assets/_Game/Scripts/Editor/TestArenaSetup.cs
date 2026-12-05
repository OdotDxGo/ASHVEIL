using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private const string GameFolder = "Assets/_Game";
        private const string ScenePath = GameFolder + "/Scenes/TestArena.unity";
        private const string SettingsFolder = GameFolder + "/Settings";
        private const string MaterialsFolder = GameFolder + "/Materials";
        private const string UniversalPackage = "Packages/com.unity.render-pipelines.universal";

        [InitializeOnLoadMethod]
        private static void RegisterFirstOpen()
        {
            if (!Application.isBatchMode)
                EditorApplication.delayCall += CreateOnFirstOpen;
        }

        private static void CreateOnFirstOpen()
        {
            var activeScene = EditorSceneManager.GetActiveScene();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && !activeScene.isDirty
                && string.IsNullOrEmpty(activeScene.path)
                && AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) == null)
                CreateArena();
        }

        [MenuItem("Forgotten Khan/Open Test Arena")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                return;
            if (EditorSceneManager.GetActiveScene().path == ScenePath)
            {
                AddTrainingCombat(GameObject.Find("Assassin"));
                return;
            }

            bool arenaExists = AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;
            if (arenaExists)
            {
                EditorSceneManager.OpenScene(ScenePath);
                AddTrainingCombat(GameObject.Find("Assassin"));
            }
            else
                CreateArena();
        }

        public static void CreateArena()
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath) != null)
            {
                EditorSceneManager.OpenScene(ScenePath);
                AddTrainingCombat(GameObject.Find("Assassin"));
                return;
            }

            EnsureFolder(GameFolder, "Scenes");
            EnsureFolder(GameFolder, "Settings");
            EnsureFolder(GameFolder, "Materials");
            ConfigurePipeline();
            var tuning = AssetDatabase.LoadAssetAtPath<MovementTuning>(SettingsFolder + "/Movement Tuning.asset");
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<MovementTuning>();
                AssetDatabase.CreateAsset(tuning, SettingsFolder + "/Movement Tuning.asset");
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material stone = GetMaterial("Stone", new Color(0.40f, 0.40f, 0.42f));
            Material floor = GetMaterial("Floor", new Color(0.27f, 0.28f, 0.30f));
            Material edge = GetMaterial("Edges", new Color(0.67f, 0.48f, 0.26f));
            BuildGeometry(stone, floor, edge);
            BuildLighting();
            AddTrainingCombat(CreatePlayer(tuning));

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save TestArena.unity.");

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();
        }

        private static void ConfigurePipeline()
        {
            string pipelinePath = SettingsFolder + "/Arena URP.asset";
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pipelinePath);
            if (pipeline == null)
            {
                string rendererPath = SettingsFolder + "/Arena Renderer.asset";
                var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(rendererPath);
                if (renderer == null)
                {
                    renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(renderer, rendererPath);
                    ResourceReloader.ReloadAllNullIn(renderer, UniversalPackage);
                }
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, pipelinePath);
            }

            GraphicsSettings.defaultRenderPipeline = pipeline;
        }

        private static void BuildGeometry(Material stone, Material floor, Material edge)
        {
            var course = new GameObject("Test Course").transform;
            Box(course, "Start platform", new Vector3(0f, -0.5f, -5f), new Vector3(14f, 1f, 20f), floor);
            Box(course, "Landing platform", new Vector3(0f, -0.5f, 12.65f), new Vector3(14f, 1f, 9.7f), floor);
            Box(course, "Far platform", new Vector3(0f, -0.5f, 27f), new Vector3(14f, 1f, 10f), floor);
            Box(course, "Return walkway", new Vector3(8.5f, -0.5f, 10f), new Vector3(3f, 1f, 44f), floor);

            Edge(course, "First jump edge", 0f, 4.85f, 14f, edge);
            Edge(course, "First jump landing", 0f, 7.95f, 14f, edge);
            Edge(course, "Dash jump edge", 0f, 17.35f, 14f, edge);
            Edge(course, "Dash jump landing", 0f, 22.15f, 14f, edge);

            for (int i = 0; i < 8; i++)
            {
                float height = 0.25f * (i + 1);
                Box(course, $"Step {i + 1}", new Vector3(5.3f, height * 0.5f, -8f + i * 0.65f),
                    new Vector3(2.4f, height, 0.65f), stone);
            }
            Box(course, "Slam practice platform", new Vector3(5.3f, 1f, -1.45f),
                new Vector3(2.4f, 2f, 3.35f), stone);
            Box(course, "Lower landing", new Vector3(3.45f, 0.14f, -1.45f),
                new Vector3(1.3f, 0.28f, 3.35f), floor);

            Box(course, "Back wall", new Vector3(0f, 2f, -14.75f), new Vector3(14f, 4f, 0.5f), stone);
            Box(course, "Sprint lane wall", new Vector3(-6.75f, 1.5f, -5f), new Vector3(0.5f, 3f, 19f), stone);
            Box(course, "End wall", new Vector3(0f, 2f, 31.75f), new Vector3(14f, 4f, 0.5f), stone);

            foreach (float z in new[] { -8f, -2f, 12f, 27f })
            {
                Box(course, "Left pillar", new Vector3(-4.65f, 1.55f, z), new Vector3(0.95f, 3.1f, 0.95f), stone);
                if (z > 0f)
                    Box(course, "Right pillar", new Vector3(4.65f, 1.55f, z), new Vector3(0.95f, 3.1f, 0.95f), stone);
            }
        }

        private static void BuildLighting()
        {
            var lightObject = new GameObject("Directional Light", typeof(Light));
            lightObject.transform.rotation = Quaternion.Euler(49f, -32f, 0f);
            var sunlight = lightObject.GetComponent<Light>();
            sunlight.type = LightType.Directional;
            sunlight.color = new Color(1f, 0.93f, 0.85f);
            sunlight.intensity = 1.1f;
            sunlight.shadows = LightShadows.Soft;

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.43f, 0.44f, 0.49f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.014f;
            RenderSettings.fogColor = new Color(0.115f, 0.12f, 0.145f);
        }

        private static GameObject CreatePlayer(MovementTuning tuning)
        {
            var player = new GameObject("Assassin", typeof(CharacterController), typeof(Stamina));
            player.transform.position = new Vector3(0f, 0.05f, -12f);

            var motor = player.GetComponent<CharacterController>();
            motor.center = new Vector3(0f, 0.9f, 0f);
            motor.height = 1.8f;
            motor.radius = 0.32f;
            motor.stepOffset = 0.35f;
            motor.skinWidth = 0.035f;
            motor.minMoveDistance = 0f;

            var cameraObject = new GameObject("First Person Camera", typeof(Camera), typeof(AudioListener));
            cameraObject.tag = "MainCamera";
            cameraObject.transform.SetParent(player.transform, false);
            cameraObject.transform.localPosition = new Vector3(0f, 1.62f, 0f);
            var camera = cameraObject.GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            camera.fieldOfView = 76f;
            camera.nearClipPlane = 0.05f;

            player.GetComponent<Stamina>().Configure(tuning);
            player.AddComponent<AssassinMovement>().Configure(tuning, camera);
            player.AddComponent<MovementHud>();
            return player;
        }

        private static void AddTrainingCombat(GameObject player)
        {
            if (player == null || player.GetComponent<AssassinCombat>() != null)
                return;
            Camera camera = player.GetComponentInChildren<Camera>();
            if (camera == null || player.GetComponent<AssassinMovement>() == null)
                return;

            string tuningPath = SettingsFolder + "/Combat Tuning.asset";
            var tuning = AssetDatabase.LoadAssetAtPath<CombatTuning>(tuningPath);
            if (tuning == null)
            {
                tuning = ScriptableObject.CreateInstance<CombatTuning>();
                AssetDatabase.CreateAsset(tuning, tuningPath);
            }

            var targetObject = new GameObject("Training Dummy", typeof(TrainingDummy));
            targetObject.transform.position = new Vector3(2.7f, 0f, -8.5f);
            Material wood = GetMaterial("Training dummy wood", new Color(0.35f, 0.24f, 0.16f));
            Material cloth = GetMaterial("Training dummy cloth", new Color(0.62f, 0.35f, 0.24f));
            Material edge = GetMaterial("Edges", new Color(0.67f, 0.48f, 0.26f));
            Transform frame = targetObject.transform;
            DummyPart(frame, "Post", new Vector3(0f, 0.45f, 0f), new Vector3(0.24f, 0.9f, 0.24f), wood);
            DummyPart(frame, "Torso", new Vector3(0f, 1.17f, 0f), new Vector3(0.76f, 0.65f, 0.38f), cloth);
            DummyPart(frame, "Head", new Vector3(0f, 1.69f, 0f), new Vector3(0.34f, 0.34f, 0.33f), wood);
            DummyPart(frame, "Marker", new Vector3(0f, 1.28f, -0.202f), new Vector3(0.28f, 0.28f, 0.04f), edge);
            player.AddComponent<AssassinCombat>().Configure(tuning, camera, targetObject.GetComponent<TrainingDummy>());
            EditorSceneManager.MarkSceneDirty(player.scene);
        }

        private static void DummyPart(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            GameObject piece = Box(parent, name, position, size, material);
            UnityEngine.Object.DestroyImmediate(piece.GetComponent<BoxCollider>());
        }

        private static Material GetMaterial(string label, Color color)
        {
            string path = MaterialsFolder + "/" + label + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            var shader = AssetDatabase.LoadAssetAtPath<Shader>(UniversalPackage + "/Shaders/Lit.shader");
            if (shader == null)
                throw new InvalidOperationException("The URP Lit shader was not imported.");
            material = new Material(shader) { color = color };
            material.SetFloat("_Smoothness", 0.08f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void Edge(Transform parent, string name, float x, float z, float width, Material material)
        {
            GameObject edge = Box(parent, name, new Vector3(x, 0.008f, z), new Vector3(width, 0.015f, 0.16f), material);
            UnityEngine.Object.DestroyImmediate(edge.GetComponent<BoxCollider>());
        }

        private static GameObject Box(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = position;
            box.transform.localScale = size;
            box.GetComponent<Renderer>().sharedMaterial = material;
            box.isStatic = true;
            return box;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder(parent + "/" + name))
                AssetDatabase.CreateFolder(parent, name);
        }
    }
}
