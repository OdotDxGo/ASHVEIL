using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static void BuildTrapGallery(Transform root, AssassinCombat combat, float y,
            Material stone, Material paving, Material bronze, Material iron, Material green)
        {
            var gallery = root.gameObject.AddComponent<TrapGallery>();
            var wood = GetMaterial("Gallery dark oak",new Color(.24f,.13f,.07f));
            var hazard = new List<BoxCollider>();
            var posts = new Transform[4];
            var panels = new Transform[2];
            var pits = new[] {new Vector3(-2.25f,y-1.65f,155.15f),new Vector3(2.25f,y-1.65f,156.95f),new Vector3(-2.25f,y-1.65f,158.75f)};
            var flame = AssetDatabase.LoadAssetAtPath<Material>(AshArt+"/DungeonExtras/Torch flame.mat");

            GameObject Part(Transform parent,string name,Vector3 pos,Vector3 scale,Material material,PrimitiveType type)
            {
                var piece=GameObject.CreatePrimitive(type);
                piece.name=name;
                piece.transform.SetParent(parent,false);
                piece.transform.localPosition=pos;
                piece.transform.localScale=scale;
                piece.GetComponent<Renderer>().sharedMaterial=material;
                DestroyImmediateSafe(piece.GetComponent<Collider>());
                return piece;
            }

            void Edge(Transform parent,Vector3 center,Vector3 size)
            {
                var edge=parent.gameObject.AddComponent<BoxCollider>();
                edge.center=center; edge.size=size;edge.isTrigger=true;hazard.Add(edge);
            }

            void Spike(Transform parent,Vector3 pos,Quaternion direction,float length)
            {
                // A tapered stone/iron tooth, with a four-sided silhouette.
                var spike=Part(parent,"Forged spike",pos,new Vector3(.24f,length,.24f),iron,PrimitiveType.Cube);
                var teeth=AssetDatabase.LoadAssetAtPath<Mesh>(AshArt+"/Gallery tooth.asset");
                if(!teeth)
                {
                    teeth=new Mesh{name="Gallery tooth"};
                    teeth.vertices=new[]{new Vector3(-.5f,0,-.5f),new Vector3(.5f,0,-.5f),new Vector3(.5f,0,.5f),
                        new Vector3(-.5f,0,.5f),Vector3.up};
                    teeth.triangles=new[]{0,4,1,1,4,2,2,4,3,3,4,0,0,1,2,0,2,3};teeth.RecalculateNormals();teeth.RecalculateBounds();
                    AssetDatabase.CreateAsset(teeth,AshArt+"/Gallery tooth.asset");
                }
                spike.GetComponent<MeshFilter>().sharedMesh=teeth;spike.transform.localRotation=direction;
            }

            Floor(root,"Widened trap gallery",-4.65f,4.65f,139.1f,154.25f,y,paving);
            float start=154.25f;
            foreach(var pit in pits)
            {
                float near=pit.z-.76f, far=pit.z+.76f;
                Floor(root,"Safe stone landing",-5.8f,5.8f,start,near,y,paving);
                Floor(root,"Pit left walkway",-5.8f,pit.x-.82f,near,far,y,paving);
                Floor(root,"Pit right walkway",pit.x+.82f,5.8f,near,far,y,paving);
                Floor(root,"Open spike pit bottom",pit.x-.82f,pit.x+.82f,near,far,y-2.05f,stone);
                for(int side=-1;side<=1;side+=2)
                {
                    Block(root,"Pit stone lining",pit.x+side*.90f,y-.99f,pit.z,.16f,2,1.52f,stone);
                    var rim=Block(root,"Green pit rim",pit.x+side*.88f,y+.015f,pit.z,.08f,.029f,1.52f,green);
                    DestroyImmediateSafe(rim.GetComponent<Collider>());
                }
                for(int ix=-1;ix<=1;ix++)for(int iz=-1;iz<=1;iz++)
                    Spike(root,new Vector3(pit.x+ix*.43f,y-2,pit.z+iz*.40f),Quaternion.identity,.92f);
                start=far;
            }
            Floor(root,"Gallery exit landing",-5.8f,5.8f,start,160.3f,y,paving);

            for(int i=0;i<posts.Length;i++)
            {
                float z=141.2f+2*i;
                var rail=Block(root,"Transverse iron rail",0,y+.012f,z,8.4f,.026f,.27f,bronze);
                DestroyImmediateSafe(rail.GetComponent<Collider>());
                var post=new GameObject("Sliding spinning spike column").transform;
                post.SetParent(root,false);post.localPosition=new Vector3(0,y,z);
                Part(post,"Dark oak shaft",Vector3.up*1.19f,new Vector3(.8f,1.19f,.8f),wood,PrimitiveType.Cylinder);
                foreach(float band in new[]{.48f,1.19f,1.91f})
                {
                    Part(post,"Iron collar",Vector3.up*band,new Vector3(.94f,.065f,.94f),iron,PrimitiveType.Cylinder);
                    for(int tooth=0;tooth<8;tooth++)
                    {
                        float a=tooth*Mathf.PI/4;
                        Vector3 radial=new(Mathf.Cos(a),0,Mathf.Sin(a));
                        Spike(post,radial*.44f+Vector3.up*band,Quaternion.FromToRotation(Vector3.up,radial),.32f);
                    }
                }
                Edge(post,Vector3.up*1.15f,new Vector3(1.15f,2.27f,1.15f));
                posts[i]=post;
            }
            for(int i=0;i<panels.Length;i++)
            {
                int side=i==0?-1:1;
                float z=150.0f+i*2.15f;
                var panel=new GameObject("Hinged spike barricade").transform;
                panel.SetParent(root,false);panel.localPosition=new Vector3(side*4.15f,y,z);
                Part(root,"Fixed hinge post",panel.localPosition+Vector3.up*1.34f,new Vector3(.46f,1.34f,.46f),wood,PrimitiveType.Cylinder);
                for(int bar=0;bar<7;bar++)
                    Part(panel,"Vertical iron bars",new Vector3(-side*bar*.58f,1.32f,0),new Vector3(.11f,2.55f,.16f),iron,PrimitiveType.Cube);
                for(int row=0;row<5;row++)
                {
                    float h=.25f+row*.53f;
                    Part(panel,"Horizontal frame",new Vector3(-side*1.74f,h,0),new Vector3(3.6f,.10f,.18f),iron,PrimitiveType.Cube);
                    for(int bar=1;bar<=6;bar++)
                        Spike(panel,new Vector3(-side*bar*.58f,h,-.07f),Quaternion.Euler(-90,0,0),.35f);
                }
                Edge(panel,new Vector3(-side*1.74f,1.3f,-.12f),new Vector3(3.5f,2.55f,.53f));
                panels[i]=panel;
            }

            for(int i=0;i<7;i++)
            {
                float z=140.2f+i*3.18f;
                float x=z<154?-4.45f:-5.58f;
                Block(root,"Stone gallery buttress",x,y+1.5f,z,.34f,3,.55f,stone);
                Part(root,"Iron wall torch",new Vector3(x+.30f,y+1.55f,z),new Vector3(.14f,.62f,.17f),iron,PrimitiveType.Cube);
                for(int side=0;side<2;side++)
                {
                    var fire=Part(root,"Amber torch flame",new Vector3(x+.3f,y+2.03f,z),new Vector3(.43f,.76f,1),flame,PrimitiveType.Quad);
                    fire.transform.localRotation=Quaternion.Euler(0,side*90,0);
                }
                PointLight(root,"Warm gallery torch",new Vector3(x+.55f,y+2,z),new Color(1,.58f,.26f),4.4f,7);
            }

            var idle=ImportGoblinFrames("Idle");var walk=ImportGoblinFrames("Walk");
            var attack=ImportGoblinFrames("Attack",new[]{6,1,5,9,4,10,7,2,8,3});
            var paper=AssetDatabase.LoadAssetAtPath<Material>(AshArt+"/GoblinIdle/Goblin sprite.mat");
            var enemies=new DungeonGoblin[3];
            for(int i=0;i<enemies.Length;i++)
            {
                var body=new GameObject("Spike hall goblin",typeof(CharacterController),typeof(DungeonGoblin));
                body.layer=2;
                body.transform.SetParent(root,false);
                body.transform.localPosition=new Vector3((i-1)*1.1f,y+.05f,156.6f+i*1.15f);
                var motor=body.GetComponent<CharacterController>();
                motor.height=1.68f;motor.radius=.32f;motor.center=Vector3.up*.84f;
                var enemy=body.GetComponent<DungeonGoblin>();
                enemy.Configure(null,0,idle,walk,attack,paper);
                enemy.ConfigureGallery(gallery);enemies[i]=enemy;
            }
            gallery.Configure(combat,posts,panels,hazard.ToArray(),pits,enemies);
        }
    }
}
