using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEngine.Rendering;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static void DressMoonlitDragonArena(Transform root,float ground, Material stone,Material paving,Material bronze,Material iron,Material jade)
        {
            var center = new Vector3(116,ground,122);
            const float radius = 36.5f;
            Vector3 At(float angle,float r,float height) =>
                center+new Vector3(-Mathf.Cos(angle*Mathf.Deg2Rad)*r,height,-Mathf.Sin(angle*Mathf.Deg2Rad)*r);
            Vector3 Vault(float a,float t) => At(a,radius*Mathf.Cos(t),12.6f+16.7f*Mathf.Sin(t));
            bool OpenBay(float a) => a>=142f && a<=224f;
            const float crown=1.40f, opening=0.42f;
            var vertices=new List<Vector3>();
            var uv=new List<Vector2>();
            var indices=new List<int>();
            for(int bay=0;bay<48;bay++)
            for(int course=0;course<12;course++)
            {
                float a=bay*7.5f,b=a+7.5f;
                float low=course*crown/12,high=(course+1)*crown/12;
                if(OpenBay(a+3.75f) && low>=opening)continue;
                int v=vertices.Count;
                vertices.Add(Vault(a,low));vertices.Add(Vault(b,low));vertices.Add(Vault(a,high));vertices.Add(Vault(b,high));
                float u=bay*.53f,w=course*.53f;
                uv.Add(new Vector2(u,w));uv.Add(new Vector2(u+.53f,w));uv.Add(new Vector2(u,w+.53f));uv.Add(new Vector2(u+.53f,w+.53f));
                indices.AddRange(new[]{v,v+1,v+2,v+1,v+3,v+2});
            }
            var roof=new Mesh{name="Cutaway ribbed stone dome"};
            roof.SetVertices(vertices);roof.SetUVs(0,uv);roof.SetTriangles(indices,0);roof.RecalculateNormals();roof.RecalculateBounds();roof.RecalculateTangents();
            const string roofPath=AshArt+"/Dragon/Moonlit dome.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(roofPath);
            if(existing){EditorUtility.CopySerialized(roof,existing);DestroyImmediateSafe(roof);roof=existing;}else AssetDatabase.CreateAsset(roof,roofPath);
            var shell=new GameObject("Stone dome with open moon window",typeof(MeshFilter),typeof(MeshRenderer));
            shell.transform.SetParent(root,false);shell.GetComponent<MeshFilter>().sharedMesh=roof;shell.GetComponent<Renderer>().sharedMaterial=stone;
            shell.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.TwoSided;

            GameObject Detail(string name,Vector3 p,Vector3 size,Material mat)
            {
                var g=Block(root,name,p.x,p.y,p.z,size.x,size.y,size.z,mat);
                DestroyImmediateSafe(g.GetComponent<Collider>());return g;
            }
            void Beam(string name, Vector3 a, Vector3 b, float width, float thickness, Material mat)
            {
                var o=Detail(name,(a+b)*.5f,new Vector3(width,thickness,Vector3.Distance(a,b)*1.05f),mat);
                o.transform.rotation=Quaternion.LookRotation(b-a);
            }
            for(int i=0;i<16;i++)
            {
                float a=i*22.5f;
                float limit=OpenBay(a) && i%2!=0?.47f:crown;
                for(int j=0;j<16;j++)
                {
                    Vector3 p=Vault(a,limit*j/16),q=Vault(a,limit*(j+1)/16);
                    Beam("Basalt vault rib",p-Vector3.up*.30f,q-Vector3.up*.30f,.65f,.66f,stone);
                    Beam("Thin bronze rib inlay",p-Vector3.up*.64f,q-Vector3.up*.64f,.09f,.08f,bronze);
                }
            }
            for(int i=0;i<48;i++)
            {
                float a=i*7.5f,b=a+7.5f;
                Beam("Upper abbey cornice",At(a,35.8f,12.5f),At(b,35.8f,12.5f),.82f,.40f,stone);
                Beam("Cornice bronze seam",At(a,35.45f,12.31f),At(b,35.45f,12.31f),.095f,.075f,bronze);
            }
            ArenaCylinder(root,"Decorative perimeter flagstones",center-Vector3.up*.67f,36.6f,1.1f,paving);
            DestroyImmediateSafe(root.Find("Decorative perimeter flagstones").GetComponent<Collider>());
            var torch=AssetDatabase.LoadAssetAtPath<Material>(AshArt+"/DungeonExtras/Torch flame.mat");
            for(int i=0;i<14;i++)
            {
                float a=12+i*25.5f;
                Vector3 bracket=At(a,31.4f,3.3f);
                Detail("Iron wall torch bracket",bracket,new Vector3(.26f,.86f,.26f),iron);
                ArenaCylinder(root,"Wall torch bowl",bracket+Vector3.up*.38f,.26f,.16f,bronze);
                DestroyImmediateSafe(root.GetChild(root.childCount-1).GetComponent<Collider>());
                for(int j=0;j<3;j++)
                {
                    var g=GameObject.CreatePrimitive(PrimitiveType.Quad);g.name="Amber wall torch flame";
                    DestroyImmediateSafe(g.GetComponent<Collider>());g.transform.SetParent(root,false);
                    g.transform.SetPositionAndRotation(bracket+Vector3.up*.84f,Quaternion.Euler(0,j*60,0));g.transform.localScale=new Vector3(1f,1.53f,1);
                    g.GetComponent<Renderer>().sharedMaterial=torch;g.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
                PointLight(root,"Wall torch amber light",At(a,29.7f,4.3f),new Color(1,.52f,.21f),21,15);
            }
            foreach(float r in new[]{5.8f,6.05f,25.5f})
            for(int i=0;i<96;i++)
                Beam("Flush floor inlay",At(i*3.75f,r,.012f),At((i+1)*3.75f,r,.012f),.055f,.016f,bronze);

            var lamp=new GameObject("Soft moonlight through dome",typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(root,false);lamp.transform.position=center+new Vector3(24,35,3);
            lamp.transform.LookAt(center+new Vector3(2,0,0));lamp.type=LightType.Spot;lamp.range=58;
            lamp.spotAngle=58;lamp.innerSpotAngle=19;lamp.intensity=190;lamp.color=new Color(.58f,.91f,.79f);
            PointLight(root,"Moonlight reflected off paving",center+new Vector3(2,6,0),new Color(.46f,.76f,.68f),24,31);
            PointLight(root,"Moonlit dragon front fill",center+new Vector3(-10,7,1),new Color(.59f,.80f,.75f),18,24);

            var moonMaterial=GetMaterial("Dragon pale moon disk",new Color(.61f,1,.84f));
            moonMaterial.shader=Shader.Find("Universal Render Pipeline/Unlit");
            moonMaterial.SetColor("_BaseColor",new Color(1.45f,2.2f,1.92f));
            EditorUtility.SetDirty(moonMaterial);
            var moon=GameObject.CreatePrimitive(PrimitiveType.Sphere);moon.name="Moon seen through broken dome";
            moon.transform.SetParent(root,false);moon.transform.position=center+new Vector3(55,43,6);
            moon.transform.localScale=Vector3.one*6.4f;moon.GetComponent<Renderer>().sharedMaterial=moonMaterial;
            moon.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;DestroyImmediateSafe(moon.GetComponent<Collider>());

            // One monument at the left edge of the entrance, outside the combat disc.
            Vector3 foot=At(341,30.0f,0);
            var statue=new GameObject("The single Architect monument").transform;
            statue.position=foot;statue.rotation=Quaternion.LookRotation(foot-center);statue.SetParent(root,true);
            ArenaCylinder(root,"Architect pedestal base",foot+Vector3.up*.25f,1.45f,.50f,stone);
            ArenaCylinder(root,"Architect pedestal bronze lip",foot+Vector3.up*.53f,1.25f,.10f,bronze);
            var keeperModel=AssetDatabase.LoadAssetAtPath<GameObject>(AshArt+"/Dragon/Architect monument body.fbx");
            var body=Object.Instantiate(keeperModel,statue,false);body.name="Keeper body of the Architect monument";
            body.transform.localRotation=Quaternion.Euler(-90,0,0);
            foreach(var component in body.GetComponentsInChildren<Animator>(true))DestroyImmediateSafe(component);
            var armor=GetMaterial("Architect aged monument armor",new Color(.34f,.38f,.35f));
            var alloy=GetMaterial("Architect aged monument bronze",new Color(.53f,.36f,.21f));
            Bounds bodyBounds=default;
            bool bounded=false;
            foreach(var renderer in body.GetComponentsInChildren<Renderer>(true))
            {
                string n=renderer.name.ToLowerInvariant();
                if(n.Contains("cranium")||n.Contains("maxilla")||n.Contains("orbital")||n.Contains("iris")||
                   n.Contains("zygomatic")||n.Contains("jaw")||n.Contains("nasal")||n.Contains("tooth")||
                   n.Contains("cranial")||n.Contains("cowl")||n.Contains("hood")||n.Contains("skull")||n.Contains("key staff")||n.Contains("key crown")||n.Contains("key seal")||n.Contains("key wheel")||n.Contains("key bit"))
                {renderer.enabled=false;continue;}
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)materials[i]=n.Contains("trim")||n.Contains("chain")||n.Contains("lantern")?alloy:armor;
                renderer.sharedMaterials=materials;
                if(bounded)bodyBounds.Encapsulate(renderer.bounds);
                else {bodyBounds=renderer.bounds;bounded=true;}
            }
            float bodyScale=3.7f/Mathf.Max(.01f,bodyBounds.size.y);
            body.transform.localScale*=bodyScale;
            Vector3 boundsOffset = bodyBounds.center-foot;
            body.transform.position=foot+new Vector3(-boundsOffset.x*bodyScale,
                .58f-(bodyBounds.min.y-foot.y)*bodyScale,-boundsOffset.z*bodyScale);
            Vector3 head=foot+Vector3.up*4.58f;
            var cube=Detail("Architect emerald cube head",head,Vector3.one*.62f,jade);
            cube.transform.rotation=Quaternion.Euler(24,37,39);
            for(int ring=0;ring<3;ring++)
            {
                Quaternion tilt=statue.rotation*Quaternion.Euler(9+16*ring,0,-17+15*ring);
                float r=.76f+ring*.22f;
                Vector3 p=head-Vector3.up*(.25f+ring*.22f);
                for(int j=0;j<24;j++)
                {
                    Vector3 R(int k)=>p+tilt*(new Vector3(Mathf.Cos(k*Mathf.PI/12),0,Mathf.Sin(k*Mathf.PI/12))*r);
                    Beam("Architect runic ring",R(j),R(j+1),.11f,.14f,alloy);
                    Vector3 rune=(R(j)+R(j+1))*.5f;
                    Detail("Emerald ring engraving",rune+(rune-p).normalized*.064f,new Vector3(.044f,.071f,.044f),jade);
                }
            }
            PointLight(root,"Architect cube accent",head+Vector3.up*.4f,new Color(.30f,1,.65f),2.5f,5f);
            PointLight(root,"Architect monument warm key",foot+(center-foot).normalized*3+Vector3.up*4,new Color(1,.73f,.49f),9,10);
        }
    }
}
