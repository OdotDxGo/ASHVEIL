using UnityEngine;
using UnityEditor;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static void BuildDragonPrison(AssassinCombat hero,Material stone,Material floor,Material gold,Material iron,Material jade,Material fire)
        {
            var root=Zone("09 - Prison of the Dragon");
            const float ground=-4.3f, upper=3.7f;
            Vector3 Ring(float degrees,float radius,float y,float centerX=102){
                float a=degrees*Mathf.Deg2Rad;
                return new Vector3(centerX-radius*Mathf.Cos(a),y,122-radius*Mathf.Sin(a));
            }
            void Beam(string name,Vector3 a,Vector3 b,float w,float h,Material mat,bool solid=true){
                var o=Block(root,name,(a.x+b.x)/2,(a.y+b.y)/2,(a.z+b.z)/2,w,h,Vector3.Distance(a,b),mat);
                o.transform.rotation=Quaternion.LookRotation(b-a);
                if(!solid)DestroyImmediateSafe(o.GetComponent<Collider>());
            }
            Floor(root,"Balcony overlooking altar",78.7f,88,119.5f,124.5f,upper-.035f,floor);
            foreach(float z in new[]{120.35f,123.65f})
                Beam("Balcony overlook rail",new Vector3(87.8f,upper+1,z-.7f),new Vector3(87.8f,upper+1,z+.7f),.16f,.22f,gold);
            for(int step=0;step<40;step++){
                float x=88f+step*.25f;
                Floor(root,"Direct stair to dragon arena",x,x+.25f,121,123,upper-(step+1)*.2f,floor);
            }
            // Outer enclosure and ceiling ribs. The west bay is the entrance.
            for(int i=0;i<48;i++){
                float a=i*7.5f,b=a+7.5f;
                if(i>0 && i<47)Beam("Polygonal abbey enclosure",Ring(a,37,4,116),Ring(b,37,4,116),.95f,26,stone);
                if(i%4!=2)continue;
                var basePt=Ring(a,35,ground,116);Pillar(root,basePt.x,basePt.z,ground,12,stone);
            }
            DressMoonlitDragonArena(root,ground,stone,floor,gold,iron,jade);
            ArenaCylinder(root,"Circular arena paving",new Vector3(116,ground-.55f,122),28f,1.1f,floor);
            var disc=root.Find("Circular arena paving").gameObject;
            DestroyImmediateSafe(disc.GetComponent<Collider>());
            disc.AddComponent<MeshCollider>().sharedMesh=disc.GetComponent<MeshFilter>().sharedMesh;
            for(int i=0;i<10;i++){
                float a=14+i*34;
                var foot=Ring(a,32,ground,116);
                var chapel=Zone("Cliff reliquary");chapel.SetParent(root,false);
                Arch(chapel,0,0,0,4.6f,8.5f,stone,gold);
                Block(chapel,"Recess backing",0,3.5f,.8f,4.6f,7,.4f,stone);
                Block(chapel,"Embroidered hanging",0,4.3f,.48f,1.65f,4,.09f,GetMaterial("Ossuary patina",Color.gray));
                var sigil=Block(chapel,"Funerary seal",0,4.8f,.40f,.6f,.6f,.09f,gold);
                sigil.transform.Rotate(0,0,45);
                chapel.position=foot;chapel.rotation=Quaternion.LookRotation((foot-new Vector3(116,ground,122)).normalized);
                // Niches stand beyond the outer rail and do not form route obstacles.
                foreach(var col in chapel.GetComponentsInChildren<Collider>())DestroyImmediateSafe(col);
            }
            const string dragonFolder=AshArt+"/Dragon";
            var mage=Zone("Red dragon altar");mage.SetParent(root,false);
            mage.position=new Vector3(116,ground+.025f,122);
            string dragonPath=dragonFolder+"/RedDragon.fbx";
            var dragonImporter=(ModelImporter)AssetImporter.GetAtPath(dragonPath);
            if(dragonImporter.animationType!=ModelImporterAnimationType.Legacy){
                dragonImporter.animationType=ModelImporterAnimationType.Legacy;
                dragonImporter.SaveAndReimport();
            }
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(dragonPath);
            var dragon=Object.Instantiate(model,mage,false);
            var animation=dragon.GetComponent<Animation>();
            if(animation)animation.playAutomatically=false;
            var renderers=dragon.GetComponentsInChildren<SkinnedMeshRenderer>();
            var bounds=new Bounds();
            bool hasVertex=false;
            Mesh visibleMesh=null;
            foreach(var renderer in renderers){
                var probe=new Mesh{name="Red dragon visible rest pose"};
                renderer.BakeMesh(probe);
                var vertices=probe.vertices;
                for(int i=0;i<vertices.Length;i++){
                    Vector3 point=renderer.transform.TransformPoint(vertices[i]);
                    vertices[i]=point;
                    if(hasVertex)bounds.Encapsulate(point);
                    else{bounds=new Bounds(point,Vector3.zero);hasVertex=true;}
                }
                probe.vertices=vertices;
                visibleMesh=probe;
                var surfaces=renderer.sharedMaterials;
                for(int i=0;i<surfaces.Length;i++){
                    var name=surfaces[i].name;
                    var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(dragonFolder+"/"+name+".png");
                    if(!texture)continue;
                    var surface=GetMaterial("Arena "+name,Color.white);
                    surface.mainTexture=texture;
                    EditorUtility.SetDirty(surface);
                    surfaces[i]=surface;
                }
                renderer.sharedMaterials=surfaces;
            }
            float scale=12f/Mathf.Max(bounds.size.x,bounds.size.z);
            var points=visibleMesh.vertices;
            var origin=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z);
            for(int i=0;i<points.Length;i++)points[i]=(points[i]-origin)*scale;
            visibleMesh.vertices=points;
            AddDragonPoseShapes(visibleMesh,points);
            visibleMesh.RecalculateNormals();
            visibleMesh.RecalculateBounds();
            string meshPath=dragonFolder+"/Visible Dragon.asset";
            var savedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if(savedMesh){
                EditorUtility.CopySerialized(visibleMesh,savedMesh);
                DestroyImmediateSafe(visibleMesh);
            }else{
                AssetDatabase.CreateAsset(visibleMesh,meshPath);
                savedMesh=visibleMesh;
            }
            var visible=new GameObject("Visible red dragon",typeof(SkinnedMeshRenderer));
            visible.transform.SetParent(mage,false);
            var visibleSkin=visible.GetComponent<SkinnedMeshRenderer>();
            visibleSkin.sharedMesh=savedMesh;
            visibleSkin.sharedMaterials=renderers[0].sharedMaterials;
            visibleSkin.localBounds=new Bounds(Vector3.up*2.4f,new Vector3(16,8,16));
            visibleSkin.updateWhenOffscreen=true;
            var mouth=new GameObject("Dragon mouth").transform;
            mouth.SetParent(mage,false);
            var head=new Bounds();
            bool first=true;
            foreach(var point in points){
                if(point.z<2.6f || Mathf.Abs(point.x)>.6f || point.y<1.45f)continue;
                if(first){head=new Bounds(point,Vector3.zero);first=false;}
                else head.Encapsulate(point);
            }
            mouth.localPosition=first?new Vector3(0,2.35f,3.6f):new Vector3(head.center.x,head.center.y,head.max.z+.075f);
            Debug.Log("DRAGON MOUTH "+mouth.localPosition);
            foreach(var skin in renderers)skin.enabled=false;
            var prison=root.gameObject.AddComponent<DragonPrison>();
            prison.Configure(hero,mage);
            var floorWarning=GetMaterial("Dragon breath warning",new Color(1f,.045f,.025f));
            floorWarning.shader=Shader.Find("Unlit/Color");
            floorWarning.color=new Color(1f,.045f,.025f);
            EditorUtility.SetDirty(floorWarning);
            prison.ConfigureDragonVisual(visibleSkin,mouth,GetMaterial("Keeper emerald flame",Color.green),floorWarning);
            var preview=root.gameObject.AddComponent<DragonMotionPreview>();
            preview.Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(dragonFolder+"/DragonPreview.bytes"),visibleSkin);
            hero.ConfigurePrison(prison);
        }

        private static void AddDragonPoseShapes(Mesh mesh,Vector3[] points){
            mesh.ClearBlendShapes();
            var inhale=new Vector3[points.Length];
            var exhale=new Vector3[points.Length];
            var stepLeft=new Vector3[points.Length];
            var stepRight=new Vector3[points.Length];
            var fall=new Vector3[points.Length];
            var zero=new Vector3[points.Length];
            for(int i=0;i<points.Length;i++){
                Vector3 p=points[i];
                float neck=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,3.6f,p.z))
                    *Mathf.SmoothStep(0,1,Mathf.InverseLerp(1f,2.15f,p.y));
                inhale[i]=new Vector3(0,.47f*neck,-.36f*neck);
                exhale[i]=new Vector3(0,-.13f*neck,.27f*neck);
                float foot=(1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.1f,1.5f,p.y)))
                    *Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,1.15f,Mathf.Abs(p.x)));
                Vector3 shift=new Vector3(.17f*foot,.32f*foot,.29f*foot);
                if(p.x<0)stepLeft[i]=shift;
                else stepRight[i]=new Vector3(-shift.x,shift.y,shift.z);
                fall[i]=new Vector3(0,-p.y*.65f,0);
            }
            mesh.AddBlendShapeFrame("Inhale",100,inhale,zero,zero);
            mesh.AddBlendShapeFrame("Exhale",100,exhale,zero,zero);
            mesh.AddBlendShapeFrame("Left foot",100,stepLeft,zero,zero);
            mesh.AddBlendShapeFrame("Right foot",100,stepRight,zero,zero);
            mesh.AddBlendShapeFrame("Collapse",100,fall,zero,zero);
        }
    }
}
