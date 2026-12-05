using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private const string Extras=AshArt+"/DungeonExtras";
        private static readonly string[] ExtraMaterials={"shells","table","healthbox","ammobox","crate","chest","chair","barrel"};
        private static Material ExtraMaterial(int index)
        {
            string name=ExtraMaterials[index],path=Extras+"/"+name+".mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(mat)return mat;
            foreach(string suffix in new[]{"color","metal","normal"})
            {
                string tex=Extras+"/"+name+"-"+suffix+".png";
                var importer=AssetImporter.GetAtPath(tex) as TextureImporter;
                if(!importer)continue;
                importer.maxTextureSize=1024;importer.sRGBTexture=suffix=="color";
                if(suffix=="normal")importer.textureType=TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }
            mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Extras+"/"+name+"-color.png"));
            mat.SetTexture("_MetallicGlossMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Extras+"/"+name+"-metal.png"));
            mat.EnableKeyword("_METALLICSPECGLOSSMAP");mat.SetFloat("_Smoothness",.65f);
            var normal=AssetDatabase.LoadAssetAtPath<Texture2D>(Extras+"/"+name+"-normal.png");
            if(normal){mat.SetTexture("_BumpMap",normal);mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.75f);}
            AssetDatabase.CreateAsset(mat,path);return mat;
        }
        private static GameObject ExtraPrefab(string name)
        {
            string path=Extras+"/"+name+".prefab";
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(path);if(prefab)return prefab;
            var root=new GameObject(name);Bounds bound=default;bool first=true;
            using(var r=new BinaryReader(new MemoryStream(AssetDatabase.LoadAssetAtPath<TextAsset>(Extras+"/"+name+".bytes").bytes)))
            {
                int parts=r.ReadInt32();
                for(int part=0;part<parts;part++)
                {
                    int material=r.ReadInt32(),nv=r.ReadInt32(),ni=r.ReadInt32();var vertices=new Vector3[nv];var normals=new Vector3[nv];var uv=new Vector2[nv];var indices=new int[ni];
                    for(int i=0;i<nv;i++)vertices[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<nv;i++)normals[i]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<nv;i++)uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
                    for(int i=0;i<ni;i++)indices[i]=r.ReadInt32();
                    var mesh=new Mesh{name=name+" part "+part,vertices=vertices,normals=normals,uv=uv,triangles=indices};mesh.RecalculateBounds();mesh.RecalculateTangents();
                    string mp=Extras+"/"+name+"-"+part+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(mp);
                    if(old){EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);mesh=old;}else AssetDatabase.CreateAsset(mesh,mp);
                    var item=new GameObject("Source mesh "+part,typeof(MeshFilter),typeof(MeshRenderer));item.transform.SetParent(root.transform,false);
                    item.GetComponent<MeshFilter>().sharedMesh=mesh;item.GetComponent<MeshRenderer>().sharedMaterial=ExtraMaterial(material);item.isStatic=true;
                    if(first){bound=mesh.bounds;first=false;}else bound.Encapsulate(mesh.bounds);
                }
            }
            // Debris is decoration, never a hidden trip hazard.
            if(!name.StartsWith("broken")){var collider=root.AddComponent<BoxCollider>();collider.center=bound.center;collider.size=bound.size;}
            prefab=PrefabUtility.SaveAsPrefabAsset(root,path);UnityEngine.Object.DestroyImmediate(root);return prefab;
        }
        private static GameObject PlaceExtra(Transform root,string name,float x,float z,float angle=0,float scale=1,float y=0)
        {
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(ExtraPrefab(name),root);
            obj.transform.localPosition=new Vector3(x,y,z);obj.transform.localRotation=Quaternion.Euler(0,angle,0);obj.transform.localScale=Vector3.one*scale;return obj;
        }
        private static void BuildGoblinDungeon(AssassinCombat combat,Material paving,Material stone,Material bronze,Material iron)
        {
            var root=Zone("Goblin dungeon - furnished crypt");
            var gameplay=root.gameObject.AddComponent<GoblinDungeon>();
            var dark=GetMaterial("Dungeon dark iron",new Color(.10f,.13f,.12f));
            var cloth=GetMaterial("Merchant worn green",new Color(.12f,.19f,.135f));
            var red=GetMaterial("Merchant crimson tonic",new Color(.46f,.035f,.045f));
            var green=GetMaterial("Merchant rune stone",new Color(.04f,.40f,.20f));
            green.EnableKeyword("_EMISSION");green.SetColor("_EmissionColor",new Color(.02f,.6f,.18f));
            var lightMat=GetMaterial("Dungeon coin glow",new Color(.88f,.59f,.12f));lightMat.EnableKeyword("_EMISSION");lightMat.SetColor("_EmissionColor",new Color(.26f,.12f,.015f));
            string torchPath=Extras+"/Torch flame.mat";var flame=AssetDatabase.LoadAssetAtPath<Material>(torchPath);
            if(!flame){flame=new Material(Shader.Find("ForgottenKhan/HearthFlame"));AssetDatabase.CreateAsset(flame,torchPath);}
            // Rectangles connect with 3.6 metre openings; no furniture within their swept path.
            void Room(string label,float l,float r,float n,float f,bool south,bool north,bool west=false,bool east=false)
            {
                var group=new GameObject(label).transform;group.SetParent(root,false);
                var floorMat=new Material(paving);floorMat.SetTextureScale("_BaseMap",new Vector2((r-l)*.55f,(f-n)*.55f));
                string floorPath=Extras+"/"+label+" floor.mat";var oldFloor=AssetDatabase.LoadAssetAtPath<Material>(floorPath);
                if(oldFloor){EditorUtility.CopySerialized(floorMat,oldFloor);UnityEngine.Object.DestroyImmediate(floorMat);floorMat=oldFloor;}else AssetDatabase.CreateAsset(floorMat,floorPath);
                Floor(group,"Stone floor",l,r,n,f,0,floorMat);
                Block(group,"Vault ceiling",(l+r)/2,4.8f,(n+f)/2,r-l,.5f,f-n,stone);
                void WallZ(float z,bool door)
                {
                    float mid=(l+r)/2;
                    if(!door)Block(group,"Stone wall",mid,2.35f,z,r-l,4.7f,.55f,stone);
                    else {Block(group,"Door left",(l+mid-1.8f)/2,2.35f,z,mid-1.8f-l,4.7f,.55f,stone);Block(group,"Door right",(r+mid+1.8f)/2,2.35f,z,r-mid-1.8f,4.7f,.55f,stone);Block(group,"Door lintel",mid,4.05f,z,3.6f,1.3f,.55f,stone);}
                }
                void WallX(float x,bool door)
                {
                    float mid=24.5f;
                    if(!door)Block(group,"Stone wall",x,2.35f,(n+f)/2,.55f,4.7f,f-n,stone);
                    else {if(mid-1.8f-n>.01f)Block(group,"Door south",x,2.35f,(n+mid-1.8f)/2,.55f,4.7f,mid-1.8f-n,stone);if(f-mid-1.8f>.01f)Block(group,"Door north",x,2.35f,(f+mid+1.8f)/2,.55f,4.7f,f-mid-1.8f,stone);Block(group,"Door lintel",x,4.05f,mid,.55f,1.3f,3.6f,stone);}
                }
                WallZ(n,south);WallZ(f,north);WallX(l,west);WallX(r,east);
                foreach(float z in new[]{n+1.5f,f-1.5f})
                {
                    foreach(float x in new[]{l+.45f,r-.45f})
                    {
                        if((x<(l+r)/2?west:east) && Mathf.Abs(z-24.5f)<2.3f)continue;
                        Block(group,"Wall buttress",x,2.15f,z,.38f,4.3f,.55f,stone);
                        Block(group,"Bronze moulding",x,3.55f,z,.44f,.09f,.60f,bronze);
                        Torch(group,new Vector3(x+(x<(l+r)/2?.4f:-.4f),2.1f,z));
                    }
                }
                // Longitudinal flagstone joints and wall skirting give readable scale.
                for(float z=n+.5f;z<f;z+=1.3f)
                {var line=Block(group,"Paving joint",(l+r)/2,.007f,z,r-l-.6f,.014f,.018f,dark);DestroyImmediateSafe(line.GetComponent<Collider>());}
                foreach(float x in new[]{l+.32f,r-.32f})Block(group,"Wall cornice",x,4.28f,(n+f)/2,.24f,.16f,f-n,bronze);
            }
            void Torch(Transform parent,Vector3 pos)
            {
                Block(parent,"Torch bracket",pos.x,pos.y-.2f,pos.z,.14f,.65f,.15f,iron);
                for(int i=0;i<2;i++)
                {
                    var q=GameObject.CreatePrimitive(PrimitiveType.Quad);DestroyImmediateSafe(q.GetComponent<Collider>());q.name="Amber torch flame";q.transform.SetParent(parent,false);q.transform.localPosition=pos+Vector3.up*.24f;q.transform.localRotation=Quaternion.Euler(0,90*i,0);q.transform.localScale=new Vector3(.55f,.9f,1);q.GetComponent<Renderer>().sharedMaterial=flame;
                }
                var light=new GameObject("Amber torch light",typeof(Light)).GetComponent<Light>();light.transform.SetParent(parent,false);light.transform.localPosition=pos+Vector3.up*.3f;light.type=LightType.Point;light.color=new Color(1,.61f,.27f);light.intensity=3.5f;light.range=7;light.shadows=LightShadows.None;
            }
            Room("01 Entry passage",-2.5f,2.5f,1,6,false,true);
            Room("02 Guard quarters",-5,5,6,15,true,true);
            Room("03 Chapel approach",-2.5f,2.5f,15,19,true,true);
            Room("04 Great dining hall",-6.5f,6.5f,19,31,true,true,true,true);
            // Connecting side passages share their opening centres with the hall.
            Room("05 West passage",-10,-6.5f,22.7f,26.3f,false,false,true,true);
            Room("06 East passage",6.5f,10,22.7f,26.3f,false,false,true,true);
            Room("07 Storage chamber",-20,-10,19,30,false,false,false,true);
            Room("08 Treasury chamber",10,20,19,30,false,false,true,false);
            Room("09 Merchant approach",-2.5f,2.5f,31,35,true,true);
            Room("10 Merchant refuge",-5,5,35,45,true,false);
            foreach(float z in new[]{21f,29f})
            {
                Pillar(root,-5.85f,z,0,3.2f,stone);Pillar(root,5.85f,z,0,3.2f,stone);
                for(int i=0;i<24;i++)
                {
                    float a=(i+.5f)*Mathf.PI/24,dx=-5.6f*Mathf.Sin(a),dy=1.3f*Mathf.Cos(a);
                    var voussoir=Block(root,"Chapel arch stone",5.6f*Mathf.Cos(a),3.2f+1.3f*Mathf.Sin(a),z,Mathf.Sqrt(dx*dx+dy*dy)*Mathf.PI/24*1.06f,.38f,.64f,stone);
                    voussoir.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(dy,dx)*Mathf.Rad2Deg);
                }
            }
            Arch(root,0,44.3f,0,3.2f,4.2f,stone,bronze);
            var exitInk=Block(root,"Green exit sigil",0,1.9f,44.65f,.6f,.6f,.035f,green);exitInk.transform.localRotation=Quaternion.Euler(0,0,45);DestroyImmediateSafe(exitInk.GetComponent<Collider>());
            var glow=new GameObject("Merchant face lamp",typeof(Light)).GetComponent<Light>();glow.transform.SetParent(root,false);glow.transform.localPosition=new Vector3(-2.3f,2.2f,39.8f);glow.type=LightType.Point;glow.range=4;glow.intensity=4;glow.color=new Color(1,.76f,.48f);
            foreach(float x in new[]{-3.4f,3.4f})
            {
                PlaceExtra(root,"table",x,10,90);PlaceExtra(root,"chair",x,8.65f,180);
                PlaceExtra(root,"barrel",x,13.6f,15);PlaceExtra(root,"crate",x,7.4f,8,.75f);
            }
            foreach(float x in new[]{-4.4f,4.4f})foreach(float z in new[]{21.2f,27.7f})
            {
                PlaceExtra(root,"table",x,z,90,1.12f);
                PlaceExtra(root,"chair",x,z-1.25f,180);PlaceExtra(root,"chair",x,z+1.25f,0);
            }
            PlaceExtra(root,"broken-barrel",-5.4f,29.5f,30,.75f);
            PlaceExtra(root,"broken-crate",5.1f,29.5f,17,.65f);
            for(int i=0;i<3;i++)
            {
                PlaceExtra(root,"barrel",-18.7f,21+i*1.5f,15*i);
                PlaceExtra(root,"crate",-17+i*1.4f,28.5f,0,.85f);
                PlaceExtra(root,"chest",12.3f+i*2.8f,28.9f,0,.9f);
            }
            PlaceExtra(root,"crate",-17,28.5f,7,.65f,.98f);
            PlaceExtra(root,"broken-crate",-18.3f,26.7f,20,.6f);
            PlaceExtra(root,"table",18.2f,21,0);PlaceExtra(root,"chair",18.2f,22.2f,0);
            PlaceExtra(root,"barrel",11.2f,20.3f,0,.85f);
            PlaceExtra(root,"chest",-3.8f,42.7f,0,.8f);PlaceExtra(root,"barrel",-3.9f,36.4f,0,.8f);
            PlaceExtra(root,"table",-2.3f,40.7f,0,1.35f);
            PlaceExtra(root,"chair",-2.3f,42.3f,0);
            var merchant=new GameObject("Hooded merchant").transform;merchant.SetParent(root,false);merchant.localPosition=new Vector3(-2.3f,0,42.1f);
            void Shape(PrimitiveType type,string label,Vector3 p,Vector3 size,Material mat)
            {var g=GameObject.CreatePrimitive(type);g.name=label;g.transform.SetParent(merchant,false);g.transform.localPosition=p;g.transform.localScale=size;g.GetComponent<Renderer>().sharedMaterial=mat;DestroyImmediateSafe(g.GetComponent<Collider>());}
            Shape(PrimitiveType.Capsule,"Layered green cloak",new Vector3(0,.81f,0),new Vector3(.62f,.72f,.4f),cloth);
            Shape(PrimitiveType.Sphere,"Heavy hood",new Vector3(0,1.58f,-.02f),new Vector3(.46f,.55f,.46f),cloth);
            Shape(PrimitiveType.Sphere,"Hood shadow",new Vector3(0,1.58f,-.21f),new Vector3(.29f,.36f,.09f),dark);
            Shape(PrimitiveType.Cube,"Bronze half mask",new Vector3(0,1.48f,-.26f),new Vector3(.22f,.14f,.045f),bronze);
            foreach(int side in new[]{-1,1})
            {Shape(PrimitiveType.Capsule,"Cloak sleeve",new Vector3(side*.36f,1.13f,-.2f),new Vector3(.21f,.33f,.22f),cloth);Shape(PrimitiveType.Sphere,"Glove",new Vector3(side*.36f,1.02f,-.4f),new Vector3(.16f,.12f,.19f),dark);}
            var leather=GetMaterial("Merchant dark leather",new Color(.21f,.105f,.055f));
            var face=GetMaterial("Merchant weathered skin",new Color(.46f,.32f,.23f));
            foreach(int side in new[]{-1,1})
            {
                Shape(PrimitiveType.Capsule,"Leather boot",new Vector3(side*.14f,.22f,-.07f),new Vector3(.22f,.25f,.32f),leather);
                Shape(PrimitiveType.Sphere,"Eye beneath hood",new Vector3(side*.065f,1.62f,-.245f),new Vector3(.053f,.025f,.022f),face);
                Shape(PrimitiveType.Cube,"Bronze hood edge",new Vector3(side*.134f,1.60f,-.239f),new Vector3(.02f,.26f,.035f),bronze);
                Shape(PrimitiveType.Sphere,"Leather coin purse",new Vector3(side*.23f,.77f,-.19f),new Vector3(.16f,.23f,.13f),leather);
                Shape(PrimitiveType.Cube,"Purse clasp",new Vector3(side*.23f,.83f,-.258f),new Vector3(.064f,.035f,.025f),bronze);
            }
            Shape(PrimitiveType.Cube,"Crossbody leather strap",new Vector3(0,1.08f,-.202f),new Vector3(.075f,.48f,.025f),leather);
            merchant.GetChild(merchant.childCount-1).localRotation=Quaternion.Euler(0,0,-29);
            Shape(PrimitiveType.Cube,"Belt",new Vector3(0,.84f,-.196f),new Vector3(.43f,.085f,.038f),leather);
            Shape(PrimitiveType.Cube,"Bronze buckle",new Vector3(0,.84f,-.225f),new Vector3(.11f,.085f,.032f),bronze);
            Shape(PrimitiveType.Sphere,"Bronze mantle clasp",new Vector3(.11f,1.28f,-.235f),new Vector3(.12f,.12f,.045f),bronze);
            Shape(PrimitiveType.Sphere,"Scale base",new Vector3(.08f,1.08f,-1.40f),new Vector3(.28f,.08f,.22f),bronze);
            Shape(PrimitiveType.Cube,"Scale stem",new Vector3(.08f,1.25f,-1.40f),new Vector3(.038f,.32f,.038f),bronze);
            Shape(PrimitiveType.Cube,"Scale beam",new Vector3(.08f,1.39f,-1.40f),new Vector3(.53f,.028f,.035f),bronze);
            foreach(float x in new[]{-.15f,.31f})
            {
                Shape(PrimitiveType.Cube,"Scale suspension",new Vector3(x,1.30f,-1.40f),new Vector3(.012f,.18f,.012f),bronze);
                Shape(PrimitiveType.Sphere,"Scale pan",new Vector3(x,1.19f,-1.40f),new Vector3(.15f,.035f,.15f),bronze);
            }
            for(int i=0;i<3;i++)
            {
                var bottle=GameObject.CreatePrimitive(PrimitiveType.Sphere);bottle.name="Red healing flask";bottle.transform.SetParent(root,false);bottle.transform.localPosition=new Vector3(-3.05f+i*.28f,1.17f,40.7f);bottle.transform.localScale=new Vector3(.18f,.24f,.18f);bottle.GetComponent<Renderer>().sharedMaterial=red;DestroyImmediateSafe(bottle.GetComponent<Collider>());
                Block(root,"Flask stopper",-3.05f+i*.28f,1.31f,40.7f,.075f,.09f,.075f,bronze);
                var rune=Block(root,"Upgrade runestone",-1.9f+i*.20f,1.09f,40.7f,.14f,.08f,.26f,green);DestroyImmediateSafe(rune.GetComponent<Collider>());
            }
            var bars=new GameObject("Clear rooms to open merchant gate").transform;bars.SetParent(root,false);
            for(int i=-5;i<=5;i++)Block(bars,"Iron gate bar",i*.31f,1.65f,33,.055f,3.3f,.09f,iron);
            Block(bars,"Gate brace",0,1.4f,33,3.55f,.12f,.12f,iron);
            // Coordinates stay separate from the existing downstream foundry and dragon encounters.
            root.position=new Vector3(GoblinDungeon.OriginX,0,0);
            var portal=Zone("Goblin crypt entry facade");
            Block(portal,"Crypt wall left",-6.9f,2.4f,34.1f,9.8f,4.8f,1.1f,stone);
            Block(portal,"Crypt wall right",6.9f,2.4f,34.1f,9.8f,4.8f,1.1f,stone);
            Arch(portal,0,33.9f,0,3.2f,4.6f,stone,bronze);
            var barrier=Block(portal,"Crypt entrance transition",0,1.65f,34.0f,3.8f,3.3f,.25f,dark).transform;
            Torch(portal,new Vector3(-2.4f,2,33.3f));Torch(portal,new Vector3(2.4f,2,33.3f));
            var areas=new[]{new Bounds(new Vector3(GoblinDungeon.OriginX,1,10.5f),new Vector3(10,5,9)),new Bounds(new Vector3(GoblinDungeon.OriginX,1,25),new Vector3(13,5,12)),new Bounds(new Vector3(GoblinDungeon.OriginX-15,1,24.5f),new Vector3(10,5,11)),new Bounds(new Vector3(GoblinDungeon.OriginX+15,1,24.5f),new Vector3(10,5,11))};
            var still=ImportGoblinFrames("Idle");var walking=ImportGoblinFrames("Walk");var attacking=ImportGoblinFrames("Attack",new[]{6,1,5,9,4,10,7,2,8,3});
            var paper=AssetDatabase.LoadAssetAtPath<Material>(AshArt+"/GoblinIdle/Goblin sprite.mat");
            var enemies=new List<DungeonGoblin>();
            for(int room=0;room<4;room++)foreach(int side in new[]{-1,1})
            {
                var obj=new GameObject("Room "+room+" goblin "+side,typeof(CharacterController),typeof(DungeonGoblin));obj.layer=2;obj.transform.SetParent(root,false);
                obj.transform.position=areas[room].center+new Vector3(side*1.6f,-.955f,side*.9f);
                var motor=obj.GetComponent<CharacterController>();motor.radius=.32f;motor.height=1.68f;motor.center=Vector3.up*.84f;motor.stepOffset=.3f;motor.minMoveDistance=0;
                var enemy=obj.GetComponent<DungeonGoblin>();enemy.Configure(gameplay,room,still,walking,attacking,paper);enemies.Add(enemy);
            }
            const string yaranzoFolder = AshArt + "/Yaranzo";
            var yaranzoData = AssetDatabase.LoadAssetAtPath<TextAsset>(yaranzoFolder + "/YaranzoPreview.bytes");
            var yaranzoMaterials = new Material[5];
            for (int i = 0; i < yaranzoMaterials.Length; i++)
            {
                string path = yaranzoFolder + $"/Yaranzo {i}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!material)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(yaranzoFolder + $"/YaranzoTexture{i}.png"));
                    material.SetFloat("_Smoothness", .16f);
                    AssetDatabase.CreateAsset(material, path);
                }
                yaranzoMaterials[i] = material;
            }
            for (int room = 0; room < areas.Length; room++)
            {
                var obj = new GameObject($"Yaranzo - room {room + 1}", typeof(CharacterController),
                    typeof(DungeonGoblin), typeof(MeshFilter), typeof(MeshRenderer));
                obj.layer = 2;
                obj.transform.SetParent(root, false);
                obj.transform.position = areas[room].center + new Vector3(0, -.955f, 2.5f);
                obj.transform.rotation = Quaternion.identity;
                var motor = obj.GetComponent<CharacterController>();
                motor.radius = .44f;
                motor.height = 2.1f;
                motor.center = Vector3.up * 1.05f;
                motor.minMoveDistance = 0;
                var renderer = obj.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = yaranzoMaterials;
                renderer.enabled = false;
                var enemy = obj.GetComponent<DungeonGoblin>();
                enemy.Configure(gameplay, room, still, walking, attacking, paper);
                enemy.ConfigureYaranzo(yaranzoData);
                enemies.Add(enemy);
            }
            gameplay.Configure(combat,barrier,bars,merchant,lightMat,areas,enemies.ToArray());
        }
    }
}
