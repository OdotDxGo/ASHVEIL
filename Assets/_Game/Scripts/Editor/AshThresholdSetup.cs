using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private const string AshPath = GameFolder + "/Scenes/AshThreshold.unity";
        private const string AshArt = GameFolder + "/Art/AshThreshold";

        [MenuItem("Forgotten Khan/Open Ash Threshold")]
        public static void OpenAshThreshold()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorSceneManager.GetActiveScene().path == AshPath) return;
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(AshPath) != null)
                EditorSceneManager.OpenScene(AshPath);
            else
                BuildAshThreshold();
        }

        private static void BuildAshThreshold()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var paving = Surface("Ash flagstones", "Ash-Flagstones", new Color(.67f,.66f,.63f), new Vector2(2.3f,2.3f));
            var basalt = Surface("Ash basalt", "Ash-Basalt", new Color(.65f,.68f,.72f), new Vector2(1.7f,1.7f));
            var gold = GetMaterial("Kurgan bronze", new Color(.62f,.36f,.16f));
            var black = GetMaterial("Stone", new Color(.4f,.4f,.42f));
            var steel = GetMaterial("Goblin iron", new Color(.57f,.58f,.61f));
            var bone = GetMaterial("Skeleton bone", new Color(.76f,.69f,.53f));
            var rag = GetMaterial("Goblin leather", new Color(.3f,.16f,.115f));
            var cyan = AssetDatabase.LoadAssetAtPath<Material>(AshArt + "/Soul seams.mat");
            if (cyan == null)
            {
                cyan = new Material(gold);
                cyan.SetTexture("_BaseMap", null);
                cyan.SetColor("_BaseColor", new Color(.04f,.44f,.40f));
                cyan.EnableKeyword("_EMISSION");
                cyan.SetColor("_EmissionColor", new Color(.01f,.25f,.22f));
                AssetDatabase.CreateAsset(cyan, AshArt + "/Soul seams.mat");
            }

            var scenery = Zone("Ash basin scenery");
            var basin = Block(scenery,"Dark talus under terraces",0,-6.3f,28,78,1.2f,91,basalt);
            DestroyImmediateSafe(basin.GetComponent<Collider>());
            var crypt = Zone("01 - Broken sarcophagus");
            Floor(crypt,"Crypt floor",-4.3f,4.3f,-8,4,0,paving);
            Block(crypt,"Rear stone vault",0,1.45f,-7.6f,8.55f,3.1f,1,basalt);
            Pillar(crypt,-3.30f,-4.6f,0,3.35f,basalt);
            Pillar(crypt,2.6f,-4.6f,0,3.35f,basalt);
            Block(crypt,"Crypt lintel",0,3.02f,-4.6f,5.3f,.60f,.77f,basalt);
            Block(crypt,"Sarcophagus plinth",-2.05f,.17f,-4.98f,1.56f,.34f,2.42f,black);
            Block(crypt,"Sarcophagus bed",-2.05f,.42f,-4.98f,1.11f,.16f,1.86f,paving);
            foreach (int side in new[] {-1,1})
                Block(crypt,"Broken stone coffin rim",-2.05f+side*.65f,.63f,-4.98f,.22f,.43f,2.17f,basalt);
            var lid = Block(crypt,"Displaced coffin lid",-3.07f,.67f,-5.12f,.43f,1.2f,1.63f,paving);
            lid.transform.rotation = Quaternion.Euler(0,0,-21);
            PointLight(crypt,"Soul light from sarcophagus",new Vector3(-1.7f,1.1f,-4.85f),new Color(.32f,.82f,.75f),3f,6f);
            AshBeacon(crypt,new Vector3(2.65f,0,-3.6f),"Awakening lamp",basalt,gold);

            var trial = Zone("02 - Court of chains");
            Floor(trial,"Paved trial court",-5.5f,5.5f,4,14.3f,0,paving);
            Arch(trial,0,6.7f,0,7.5f,4.8f,basalt,gold);
            var post = new GameObject("Practice post").transform;
            post.SetParent(trial,false);
            post.position = new Vector3(-1.7f,0,10.05f);
            Block(post,"Post",0,.75f,0,.34f,1.5f,.34f,rag);
            Block(post,"Hammer target",0,1.19f,-.13f,.67f,.51f,.26f,steel);
            Block(post,"Base",0,.12f,0,.70f,.24f,.58f,basalt);
            Quaternion postRotation = Quaternion.Euler(0,15,0);
            post.rotation = postRotation;
            Block(trial,"Wall to left of seal",-3.65f,1.6f,13.65f,4.1f,3.2f,.42f,basalt);
            Block(trial,"Wall to right of seal",3.65f,1.6f,13.65f,4.1f,3.2f,.42f,basalt);
            var seal = new GameObject("Fractured training seal").transform;
            seal.SetParent(trial,false);
            seal.position = new Vector3(0,0,13.65f);
            Block(seal,"Seal slabs",0,1.25f,0,3.24f,2.5f,.42f,basalt);
            for (int side=-1; side<=1; side+=2)
            {
                Block(seal,"Seal iron edge",side*1.5f,1.25f,-.24f,.11f,2.5f,.062f,steel);
                Block(seal,"Seal shard",side*.68f,1.27f,-.228f,.07f,1.53f,.036f,cyan).transform.rotation
                    = Quaternion.Euler(0,0,side*24f);
            }
            Block(seal,"Fracture light",0,1.23f,-.225f,.08f,2.18f,.045f,cyan).transform.rotation = Quaternion.Euler(0,0,-18);
            Block(seal,"Seal crest",0,1.24f,-.276f,.56f,.56f,.095f,gold).transform.rotation = Quaternion.Euler(0,0,45);
            AshBeacon(trial,new Vector3(2.5f,0,11.5f),"Court brazier",basalt,gold);

            var fissure = Zone("03 - Fissure and lower ledge");
            Floor(fissure,"Fissure approach",-2.15f,2.28f,14.3f,19.15f,0,paving);
            Floor(fissure,"Safe ravine bottom",-2.24f,5.08f,19.15f,21.6f,-.96f,basalt);
            Floor(fissure,"Fissure landing",-3.1f,2.27f,21.6f,24,0,paving);
            Steps(fissure,"Lower ledge down",3.62f,17.45f,19.15f,2.95f,0,-.96f,6,basalt);
            Steps(fissure,"Lower ledge up",3.61f,21.6f,24,2.95f,-.96f,0,7,paving);
            Floor(fissure,"Stair access",2.20f,5.08f,16.55f,17.45f,0,paving);
            Block(fissure,"Safety kerb",-2.31f,-.40f,20.4f,.30f,1.2f,2.61f,basalt);
            Block(fissure,"Safety kerb",5.16f,-.35f,20.4f,.22f,1.26f,2.65f,basalt);
            Block(fissure,"Approach brass edge",.03f,.024f,19.04f,4.25f,.048f,.11f,gold);
            Block(fissure,"Landing brass edge",-.45f,.024f,21.72f,5.05f,.048f,.11f,gold);
            PointLight(fissure,"Glow inside fissure",new Vector3(2.2f,-.52f,20.55f),new Color(.06f,.62f,.56f),4.5f,7);
            AshBeacon(fissure,new Vector3(-1.25f,0,18.3f),"Rift brazier",basalt,gold);

            var grip = Zone("04 - Grip court");
            Floor(grip,"Grip court flagstones",-4.10f,5.10f,24,33.8f,0,paving);
            Pillar(grip,-3.55f,27.1f,0,2.55f,basalt);
            Pillar(grip,4.55f,28.2f,0,2.73f,basalt);
            for (int mark = 0; mark < 10; mark++)
            {
                float angle = mark * Mathf.PI * 2 / 10;
                var block = Block(grip,"Fragments of pull sigil",.4f + Mathf.Cos(angle)*.48f,.014f,29.0f+Mathf.Sin(angle)*.64f,
                    .22f,.025f,.058f,cyan);
                block.transform.rotation = Quaternion.Euler(0,-angle*Mathf.Rad2Deg+90f,0);
                DestroyImmediateSafe(block.GetComponent<Collider>());
            }
            var guard = new GameObject("First goblin",typeof(CharacterController),typeof(TrainingDummy));
            guard.transform.SetParent(grip,false);
            guard.transform.position = new Vector3(.20f,.045f,31.1f);
            guard.layer = 2;
            var motor = guard.GetComponent<CharacterController>();
            motor.radius = .32f;
            motor.height = 1.68f;
            motor.center = Vector3.up * .84f;
            motor.minMoveDistance = 0;
            var dummy = guard.GetComponent<TrainingDummy>();
            var settings = new SerializedObject(dummy);
            settings.FindProperty("maxHealth").intValue = 42;
            settings.FindProperty("staysDefeated").boolValue = true;
            settings.FindProperty("displayNameOverride").stringValue = "Гоблин с дубиной";
            settings.ApplyModifiedPropertiesWithoutUndo();
            DummyPart(guard.transform,"Bound chest",new Vector3(0,.98f,0),new Vector3(.51f,.61f,.36f),black);
            DummyPart(guard.transform,"Corpse mask",new Vector3(0,1.49f,-.065f),new Vector3(.32f,.34f,.34f),bone);
            DummyPart(guard.transform,"Glowing eyes",new Vector3(0,1.52f,-.233f),new Vector3(.18f,.034f,.03f),cyan);
            foreach (int side in new[] {-1,1})
            {
                DummyPart(guard.transform,"Greave",new Vector3(side*.158f,.37f,0),new Vector3(.154f,.72f,.22f),rag);
                DummyPart(guard.transform,"Pauldron",new Vector3(side*.31f,1.1f,-.03f),new Vector3(.25f,.26f,.39f),steel);
                DummyPart(guard.transform,"Clenched arm",new Vector3(side*.32f,.85f,-.01f),new Vector3(.13f,.49f,.174f),black);
            }

            var shooting = Zone("05 - Covered shooting court");
            Floor(shooting,"Shooting court floor",-5.8f,5.75f,33.8f,47.0f,0,paving);
            Pillar(shooting,.2f,34.45f,0,1.94f,basalt);
            Pillar(shooting,-2.2f,38.4f,0,2.35f,basalt);
            Pillar(shooting,2.25f,40.2f,0,1.82f,basalt);
            Block(shooting,"Range cover",4.75f,.83f,37.3f,1.15f,1.65f,1.25f,basalt);
            AshBeacon(shooting,new Vector3(-3.15f,0,40.4f),"Range brazier",basalt,gold);
            ShackleRow(shooting, -4.65f, 7.4f + 29f, steel);

            var threshold = Zone("06 - Foundry threshold");
            Floor(threshold,"Threshold courtyard",-4.8f,4.8f,47.0f,50.6f,0,paving);
            Transform campfire = AshBeacon(threshold,new Vector3(-2.37f,0,48.35f),"Threshold rest",basalt,gold);
            var gate = BuildFoundryGate(threshold, paving, basalt, gold, steel, cyan);

            var terraces = Zone("Open terraces and exterior routes");
            BuildExteriorRoutes(terraces,paving,basalt,cyan);
            var silhouette = Zone("Scenic basalt horizon");
            DressBasalt(silhouette,basalt);
            ShackleRow(crypt, .9f, -6.30f,steel);
            ShackleRow(threshold, -3.9f, 48.9f,steel);
            BuildLighting();
            ApplyEmeraldSky();

            var move = AssetDatabase.LoadAssetAtPath<MovementTuning>(SettingsFolder + "/Movement Tuning.asset");
            var combatTuning = AssetDatabase.LoadAssetAtPath<CombatTuning>(SettingsFolder + "/Combat Tuning.asset");
            var player = CreatePlayer(move);
            player.transform.position = new Vector3(0,.045f,-5.52f);
            var camera = player.GetComponentInChildren<Camera>();
            camera.clearFlags = CameraClearFlags.Skybox;
            camera.farClipPlane = 165;
            var survival = player.AddComponent<AssassinSurvival>();
            var first = AshBeacon(crypt,new Vector3(-2.9f,0,-1.05f),"Sarcophagus rest",basalt,gold);
            survival.Configure(first,gold);
            survival.ConfigureInnerCampfire(campfire);
            gate.Configure(survival);
            gate.ConfigureArchitect(BuildArchitect(player.transform));
            var combat = player.AddComponent<AssassinCombat>();
            combat.Configure(combatTuning,camera,dummy);
            BuildFoundryArena(combat,paving,basalt,gold,steel);
            player.AddComponent<GuardianFirstPerson>().Configure(
                AssetDatabase.LoadAssetAtPath<GameObject>(GameFolder + "/Art/FirstPerson/GuardianFirstPerson.prefab"));
            var tutorial = player.AddComponent<AshTutorial>();
            tutorial.Configure(combat,post,seal,guard.transform);
            tutorial.ConfigureGate(gate);

            BuildTutorialMagician(shooting,combat);
            var sprites = ImportAshSprites();
            var goblinFrames = ImportGoblinFrames("Idle");
            var goblinWalk = ImportGoblinFrames("Walk");
            var attack = ImportGoblinFrames("Attack", new[] {6, 1, 5, 9, 4, 10, 7, 2, 8, 3});
            if (goblinFrames.Length == 7)
            {
                const string folder = AshArt + "/GoblinIdle";
                var paper = AssetDatabase.LoadAssetAtPath<Material>(folder + "/Goblin sprite.mat");
                if (paper == null)
                {
                    var shader = AssetDatabase.LoadAssetAtPath<Shader>(folder + "/WhitePaperSprite.shader");
                    paper = new Material(shader);
                    AssetDatabase.CreateAsset(paper, folder + "/Goblin sprite.mat");
                }
                guard.AddComponent<AshSpiritVisual>().ConfigureGoblin(camera, goblinFrames, goblinWalk, attack, paper, combat);
            }
            else if (sprites.Length == 3)
                guard.AddComponent<AshSpiritVisual>().Configure(camera, sprites[0], null);
            BuildGoblinDungeon(combat,paving,basalt,gold,steel);
            EditorSceneManager.SaveScene(scene,AshPath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(AshPath,true) }
                .Concat(EditorBuildSettings.scenes.Where(item => item.path != AshPath && item.path != KurganPath)).ToArray();
            AssetDatabase.SaveAssets();
        }

        private static void ApplyEmeraldSky()
        {
            var key = (GameObject.Find("Directional Light") ?? GameObject.Find("Emerald moonlight")).GetComponent<Light>();
            key.name = "Emerald moonlight";
            key.transform.rotation = Quaternion.Euler(26f, 168f, 0f);
            key.color = new Color(.39f, .92f, .70f);
            key.intensity = .95f;
            RenderSettings.ambientLight = new Color(.36f, .44f, .43f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.092f, .166f, .153f);
            RenderSettings.fogDensity = .015f;

            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(AshArt + "/Emerald-Moon-Clouds.png");
            if (texture == null)
            {
                RenderSettings.skybox = AssetDatabase.LoadAssetAtPath<Material>(GameFolder + "/Art/Kurgan/Storm Sky.mat");
                return;
            }

            const string materialPath = AshArt + "/Emerald Night.mat";
            var sky = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (sky == null)
            {
                sky = new Material(AssetDatabase.LoadAssetAtPath<Shader>(AshArt + "/EmeraldNight.shader"));
                AssetDatabase.CreateAsset(sky, materialPath);
            }
            sky.mainTexture = texture;
            sky.SetColor("_Haze", new Color(.059f, .112f, .102f));
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
        }

        private static Sprite[] ImportGoblinFrames(string animation, int[] order = null)
        {
            string folder = AshArt + "/Goblin" + animation;
            var frames = new List<Sprite>();
            foreach (int frame in order ?? Enumerable.Range(1, 7).ToArray())
            {
                string path = $"{folder}/{animation}-{frame:00}.jpg";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) return Array.Empty<Sprite>();
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Multiple;
                importer.spritePixelsPerUnit = 100;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.npotScale = TextureImporterNPOTScale.None;
                var slice = new SpriteMetaData
                {
                    name = $"Goblin {animation} {frame:00}", rect = new Rect(242, 0, 593, 720),
                    alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(.596f, .016f)
                };
                typeof(TextureImporter).GetProperty("spritesheet").SetValue(importer, new[] {slice});
                importer.SaveAndReimport();
                frames.Add(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single());
            }
            return frames.ToArray();
        }

        private static Sprite[] ImportAshSprites()
        {
            string path = AshArt + "/Ash-Spirits.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return Array.Empty<Sprite>();
            string bounds = AshArt + "/Ash-Spirits-Layout.json";
            if (!File.Exists(bounds)) return Array.Empty<Sprite>();
            var data = JsonUtility.FromJson<AshSpriteLayout>(File.ReadAllText(bounds));
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 100;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.npotScale = TextureImporterNPOTScale.None;
            var slices = data.cells.Select((cell, i) => new SpriteMetaData {
                name = "Spirit " + i,
                rect = new Rect(cell.x,cell.y,cell.width,cell.height),
                alignment = (int)SpriteAlignment.Custom,
                pivot = new Vector2(cell.pivot, .02f)
            }).ToArray();
            typeof(TextureImporter).GetProperty("spritesheet").SetValue(importer, slices);
            importer.SaveAndReimport();
            return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(sprite => sprite.name).ToArray();
        }

        [Serializable] private sealed class AshSpriteLayout { public AshSpriteCell[] cells; }
        [Serializable] private struct AshSpriteCell { public int x,y,width,height; public float pivot; }

        private static Transform Zone(string name) => new GameObject(name).transform;

        private static Material Surface(string name, string image, Color color, Vector2 tiling)
        {
            var result = GetMaterial(name,color);
            result.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>($"{AshArt}/{image}.png"));
            result.SetTextureScale("_BaseMap",tiling);
            result.SetFloat("_Smoothness",.25f);
            EditorUtility.SetDirty(result);
            return result;
        }

        private static void BuildTutorialMagician(Transform shooting,AssassinCombat player)
        {
            const string folder=AshArt+"/DarkMagician";
            var data=AssetDatabase.LoadAssetAtPath<TextAsset>(folder+"/MagicianPreview.bytes");
            if(!data)return;

            var exhibit=new GameObject("Dark Magician",typeof(TutorialMagician));
            exhibit.transform.SetParent(shooting,false);
            exhibit.transform.SetPositionAndRotation(new Vector3(.35f,.035f,44.6f),Quaternion.identity);
            var materials=new Material[3];
            for(int i=0;i<materials.Length;i++)
            {
                string name=$"Magician {i+1}";
                var material=AssetDatabase.LoadAssetAtPath<Material>(folder+"/"+name+".mat");
                if(!material)
                {
                    material=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                    AssetDatabase.CreateAsset(material,folder+"/"+name+".mat");
                }
                material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(folder+$"/m002_bm0{i+1}.png"));
                EditorUtility.SetDirty(material);
                materials[i]=material;
            }
            exhibit.GetComponent<MeshRenderer>().sharedMaterials=materials;
            exhibit.GetComponent<MeshRenderer>().enabled=false;
            string flamePath=folder+"/Blue magician flame.mat";
            var flame=AssetDatabase.LoadAssetAtPath<Material>(flamePath);
            if(!flame)
            {
                flame=new Material(Shader.Find("ForgottenKhan/FoundryFire"));
                AssetDatabase.CreateAsset(flame,flamePath);
            }
            flame.SetFloat("_Blue",1);
            EditorUtility.SetDirty(flame);
            exhibit.GetComponent<TutorialMagician>().Configure(data,player,flame);
        }

        private static void PointLight(Transform parent,string label,Vector3 at,Color color,float intensity,float range)
        {
            var lamp = new GameObject(label,typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(parent,false);
            lamp.transform.position=at;
            lamp.type=LightType.Point;
            lamp.color=color;
            lamp.intensity=intensity;
            lamp.range=range;
        }

        private static Transform AshBeacon(Transform parent,Vector3 point,string label,Material stone,Material bronze)
        {
            var hearth = Fire(parent,label,point,stone,bronze);
            var lamp = parent.Find(label + " light").GetComponent<Light>();
            lamp.color = new Color(.21f, .96f, .63f);
            lamp.intensity = 4.1f;
            var embers = parent.Cast<Transform>().LastOrDefault(child => child.name == "Embers");
            if (embers != null)
            {
                var embersMaterial = AssetDatabase.LoadAssetAtPath<Material>(GameFolder + "/Materials/Stone.mat");
                if (embersMaterial != null) embers.GetComponent<MeshRenderer>().sharedMaterial = embersMaterial;
            }
            const string flamePath = AshArt + "/Green hearth.mat";
            var glowing = AssetDatabase.LoadAssetAtPath<Material>(flamePath);
            if (glowing == null)
            {
                glowing = new Material(AssetDatabase.LoadAssetAtPath<Shader>(GameFolder + "/Art/Kurgan/HearthFlame.shader"));
                glowing.SetColor("_Outer",new Color(.055f,.82f,.38f));
                glowing.SetColor("_Core",new Color(.61f,1f,.76f));
                AssetDatabase.CreateAsset(glowing,flamePath);
            }
            for (int i=0;i<3;i++)
            {
                var panel=GameObject.CreatePrimitive(PrimitiveType.Quad);
                DestroyImmediateSafe(panel.GetComponent<Collider>());
                panel.name="Hearth flames";
                panel.transform.SetParent(parent,false);
                panel.transform.position=point+Vector3.up*.62f;
                panel.transform.rotation=Quaternion.Euler(0,i*60,0);
                panel.transform.localScale=new Vector3(.76f,1.06f,1);
                var renderer=panel.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=glowing;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
            }
            return hearth;
        }

        private static void DestroyImmediateSafe(UnityEngine.Object obj)
        {
            if (obj != null) UnityEngine.Object.DestroyImmediate(obj);
        }

        private static void Pillar(Transform parent,float x,float z,float ground,float height,Material stone)
        {
            Block(parent,"Fractured pillar plinth",x,ground+.16f,z,1.30f,.32f,1.23f,stone);
            Block(parent,"Stone pier",x,ground+height*.5f,z,.97f,height,1f,stone);
            for (int layer=1;layer<4;layer++)
            {
                var line = Block(parent,"Pillar inset",x,ground+height*layer*.25f,z,1.03f,.085f,1.08f,stone);
                line.transform.Rotate(0,layer%2==0?4:-4,0);
            }
        }

        private static void Arch(Transform parent,float x,float z,float ground,float span,float height,Material stone,Material trim)
        {
            float pier=span*.5f+.55f;
            Pillar(parent,x-pier,z,ground,height*.68f,stone);
            Pillar(parent,x+pier,z,ground,height*.68f,stone);
            for(int ring=0;ring<2;ring++)
            for(int segment=0;segment<11;segment++)
            {
                float angle=(segment+.5f)*Mathf.PI/11;
                float width=span*.5f+.33f+ring*.27f;
                float rise=height*.32f+ring*.25f;
                var piece=Block(parent,"Vault voussoir",x+Mathf.Cos(angle)*width,ground+height*.68f+Mathf.Sin(angle)*rise,
                    z-(ring==0?0:.30f),span*.176f,ring==0?.73f:.30f,ring==0?.95f:.36f,ring==0?stone:trim);
                piece.transform.rotation=Quaternion.Euler(0,0,angle*Mathf.Rad2Deg-90);
            }
        }

        private static void ShackleRow(Transform parent,float x,float z,Material iron)
        {
            for(int i=0;i<9;i++)
            {
                var link=Block(parent,"Fallen chain link",x+i*.24f,.067f,z+.13f*Mathf.Sin(i*.57f),.26f,.081f,.14f,iron);
                var collider=link.GetComponent<Collider>();
                DestroyImmediateSafe(collider);
                link.transform.rotation=Quaternion.Euler(0,24*Mathf.Cos(i*.73f),i%2*36);
            }
        }

        private static void BuildExteriorRoutes(Transform parent, Material paving, Material stone, Material cyan)
        {
            TerrainStrip("Rounded practice terrace", new [] {
                new Vector3(-1.0f,-.06f,4.7f), new Vector3(-2.45f,-.058f,7.25f),
                new Vector3(-3.20f,-.056f,10.1f), new Vector3(-1.7f,-.05f,13.1f)
            }, new[]{4.2f,5.65f,5.35f,3.7f},paving);
            TerrainStrip("Curved balcony around the rift",new[]{
                new Vector3(3.18f,-.05f,16.98f), new Vector3(5.72f,-.50f,17.96f),
                new Vector3(8.43f,-.96f,19.78f), new Vector3(8.74f,-.83f,22.24f),
                new Vector3(7.15f,-.36f,24.60f), new Vector3(3.8f,-.03f,26.9f)
            },new[]{1.35f,1.40f,1.60f,1.65f,1.5f,1.35f},paving);
            TerrainStrip("Terrace beside the archer court",new[]{
                new Vector3(4.1f,-.06f,33.35f), new Vector3(7.02f,-.28f,35.7f),
                new Vector3(9.4f,-.24f,39.75f), new Vector3(8.0f,-.10f,44.3f), new Vector3(4.55f,-.025f,46.7f)
            },new[]{1.75f,1.8f,2.02f,2.35f,1.65f},stone);
            TerrainStrip("Open overlook on west ledge",new[]{
                new Vector3(-4.3f,-.03f,38.6f), new Vector3(-6.58f,-.03f,39.5f),
                new Vector3(-8.26f,-.04f,41.18f),new Vector3(-9.15f,-.05f,42.55f)
            },new[]{1.4f,1.75f,1.85f,1.35f},paving);
            for (int i=0;i<4;i++)
                Block(parent,"Low weathered overlook rail",-9.97f,.25f,i*.50f+41.66f,.30f,.58f,.51f,stone);
            PointLight(parent,"Green abyss light",new Vector3(7.7f,-1.42f,21.9f),new Color(.06f,1f,.52f),7.5f,12f);
            PointLight(parent,"Green light across the overlook",new Vector3(-9.1f,.85f,42.5f),new Color(.14f,.89f,.54f),3.9f,7f);
            PointLight(parent,"Glow across the range terrace",new Vector3(8.4f,.90f,39.6f),new Color(.17f,.85f,.59f),4.1f,8f);
            for(int i=0;i<7;i++)
                Block(parent,"Broken green trail inset",.32f+(i%2==0?.09f:-.075f),.029f,26.15f+i*.42f,.13f,.035f,.15f,cyan);

            void TerrainStrip(string name, Vector3[] path, float[] halfWidth, Material material)
            {
                string meshPath = $"{AshArt}/{name}.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null)
                {
                    var vertices=new List<Vector3>();
                    var uvs=new List<Vector2>();
                    var indices=new List<int>();
                    for(int section=0;section<path.Length-1;section++)
                    {
                        int count=section==path.Length-2?7:6;
                        for(int index=0;index<count;index++)
                        {
                            float t=index/6f;
                            Vector3 point=Spline(path[Mathf.Max(0,section-1)],path[section],path[section+1],path[Mathf.Min(path.Length-1,section+2)],t);
                            Vector3 after=Spline(path[Mathf.Max(0,section-1)],path[section],path[section+1],path[Mathf.Min(path.Length-1,section+2)],t+.008f);
                            Vector3 lateral=Vector3.Cross(Vector3.up,after-point).normalized;
                            float breadth=Mathf.Lerp(halfWidth[section],halfWidth[section+1],t);
                            float sideNoise=.18f*Mathf.Sin((section*6+index)*1.91f);
                            int start=vertices.Count;
                            Add(point-lateral*(breadth+sideNoise));
                            Add(point+lateral*(breadth-sideNoise));
                            if(start>=2)indices.AddRange(new[]{start-2,start,start-1,start-1,start,start+1});
                        }
                    }
                    mesh=new Mesh{name=name};
                    mesh.SetVertices(vertices);mesh.SetUVs(0,uvs);mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
                    AssetDatabase.CreateAsset(mesh,meshPath);
                    void Add(Vector3 vertex){ vertices.Add(vertex);uvs.Add(new Vector2(vertex.x,vertex.z)*.21f); }
                }

                var strip=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer),typeof(MeshCollider));
                strip.transform.SetParent(parent,false);
                strip.GetComponent<MeshFilter>().sharedMesh=mesh;
                strip.GetComponent<MeshRenderer>().sharedMaterial=material;
                strip.GetComponent<MeshCollider>().sharedMesh=mesh;
            }
        }

        private static Vector3 Spline(Vector3 a,Vector3 b,Vector3 c,Vector3 d,float t) =>
            .5f*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t);

        private static void DressBasalt(Transform parent,Material basalt)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(AshArt+"/Jagged basalt.asset");
            if (mesh == null)
            {
                var vertices=new List<Vector3>();
                var uv=new List<Vector2>();
                var triangles=new List<int>();
                const int sides=7;
                for(int layer=0;layer<5;layer++)
                for(int side=0;side<=sides;side++)
                {
                    float a=side*Mathf.PI*2/sides;
                    float radius=(.82f+.15f*Mathf.Cos(Mathf.PI*2*(side%sides)*3/sides+layer*1.31f))*(layer==4?.35f:1);
                    vertices.Add(new Vector3(Mathf.Cos(a)*radius+.11f*layer,layer*.25f,Mathf.Sin(a)*radius));
                    uv.Add(new Vector2(side/(float)sides,layer*.25f));
                    if(layer==0||side==sides)continue;
                    int low=(layer-1)*(sides+1)+side, high=low+sides+1;
                    triangles.AddRange(new[]{low,high,low+1,low+1,high,high+1});
                }
                int top=4*(sides+1);
                for(int i=1;i<sides-1;i++)triangles.AddRange(new[]{top,top+i+1,top+i});
                mesh=new Mesh{name="Jagged basalt outcrop"};
                mesh.SetVertices(vertices);mesh.SetUVs(0,uv);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh,AshArt+"/Jagged basalt.asset");
            }
            var random=new System.Random(71);
            for(int side=-1;side<=1;side+=2)
            {
                for(int index=0;index<12;index++)
                {
                    float z=-8+index*5.08f;
                    float near=11.0f+(float)random.NextDouble()*5.3f;
                    if (index < 2) near -= 5f;
                    Rock(new Vector3(side*near,-.75f,z),2.9f+(float)random.NextDouble()*2.55f,
                        1.6f+(float)random.NextDouble()*4.3f);
                }
                for(int index=0;index<20;index++)
                {
                    float z=-19+index*5.8f;
                    float x=side*(25.5f+(float)random.NextDouble()*15.4f);
                    Rock(new Vector3(x,-4.9f,z),6.9f+(float)random.NextDouble()*6.7f,
                        7.5f+(float)random.NextDouble()*14.5f);
                }
            }
            for(int i=0;i<15;i++)
                Rock(new Vector3((i-7)*2.3f,-.8f,51.25f+(float)random.NextDouble()*3.9f),2.4f,
                    Mathf.Abs(i-7)<2?5.25f:6.2f+(float)random.NextDouble()*6.8f);

            void Rock(Vector3 position,float width,float height)
            {
                if (position.z > 50 && Mathf.Abs(position.x) < 2.7f) return;
                var rock=new GameObject("Fractured basalt",typeof(MeshFilter),typeof(MeshRenderer));
                rock.transform.SetParent(parent,false);
                rock.transform.SetPositionAndRotation(position,Quaternion.Euler(0,(float)random.NextDouble()*360,(float)(random.NextDouble()-.5f)*16));
                rock.transform.localScale=new Vector3(width*.64f,height,width*.80f);
                rock.GetComponent<MeshFilter>().sharedMesh=mesh;
                rock.GetComponent<MeshRenderer>().sharedMaterial=basalt;
                rock.isStatic=true;
            }
        }
    }
}
