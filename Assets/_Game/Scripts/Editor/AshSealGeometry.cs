using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static Transform[] BuildSeal(Transform parent, Transform leaf, Vector3 center, Material rock, Material iron)
        {
            var ink = GetMaterial("Seal phosphor", new Color(.14f, .92f, .49f));
            ink.EnableKeyword("_EMISSION");
            ink.SetColor("_EmissionColor", new Color(.12f, 2.1f, .67f));
            EditorUtility.SetDirty(ink);
            var rim = GetMaterial("Seal selection rim", new Color(.06f,.22f,.15f));
            rim.shader = Shader.Find("Universal Render Pipeline/Unlit");
            EditorUtility.SetDirty(rim);
            var dials = new Transform[3];
            for (int ring = 0; ring < 3; ring++)
            {
                float r = 1.89f - .36f * ring;
                var vertices = new List<Vector3>();
                var uv = new List<Vector2>();
                var faces = new[] { new List<int>(), new List<int>(), new List<int>(), new List<int>() };
                Vector3 At(float radius, float a, float z) => new(Mathf.Sin(a)*radius, Mathf.Cos(a)*radius,z);
                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material)
                {
                    int n = vertices.Count;
                    vertices.AddRange(new[]{a,b,c,d});
                    uv.AddRange(new[]{Vector2.zero, Vector2.up, Vector2.one, Vector2.right});
                    faces[material].AddRange(new[]{n,n+1,n+2,n,n+2,n+3});
                }
                void Band(float inner, float outer, float z1, float z2, float a, float b, int m)
                    => Quad(At(inner,a,z1), At(outer,a,z2), At(outer,b,z2), At(inner,b,z1), m);
                for (int i = 0; i < 96; i++)
                {
                    float a = i * Mathf.PI / 48f + (i % 4 == 0 ? .006f : 0f);
                    float b = (i+1)*Mathf.PI / 48f;
                    Band(r-.27f,r-.23f,.04f,-.032f,a,b,1);
                    Band(r-.23f,r-.035f,-.032f,-.032f,a,b,0);
                    Band(r-.035f,r,-.032f,.03f,a,b,1);
                    Band(r-.066f,r-.018f,-.058f,-.058f,a,b,3);
                    Band(r-.253f,r-.217f,-.058f,-.058f,a,b,3);
                }
                for (int i=0; i<32; i++)
                {
                    float angle = i*360f/32;
                    Vector3 origin = At(r-.132f,angle*Mathf.Deg2Rad,-.042f);
                    Quaternion rotation = Quaternion.Euler(0,0,-angle);
                    void Stroke(float x,float y,float xx,float yy,float thickness=.018f)
                    {
                        Vector3 a = new(x,y), b = new(xx,yy);
                        Vector3 normal = Vector3.Cross(Vector3.forward,b-a).normalized*thickness*.5f;
                        Quad(origin+rotation*(a-normal), origin+rotation*(a+normal),
                            origin+rotation*(b+normal), origin+rotation*(b-normal),2);
                    }
                    if (i==0)
                    {
                        Stroke(0,-.105f,0,.104f,.033f);
                        Stroke(-.062f,.026f,0,.104f,.031f);
                        Stroke(0,.104f,.062f,.026f,.031f);
                    }
                    else
                    {
                        Stroke(0,-.064f,0,.065f);
                        Stroke(0,i%2==0?.058f:0f,.049f,i%3==0?.059f:-.001f);
                        Stroke(0,-.031f,-.041f,i%4==0?-.067f:.013f);
                    }
                }
                var mesh = new Mesh {name = $"Cut basalt ring {ring+1}"};
                mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.subMeshCount=faces.Length;
                for(int m=0;m<faces.Length;m++) mesh.SetTriangles(faces[m],m);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                string path = $"{AshArt}/Seal ring {ring+1}.asset";
                var saved = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(saved==null) AssetDatabase.CreateAsset(mesh,path);
                else { EditorUtility.CopySerialized(mesh,saved); Object.DestroyImmediate(mesh); mesh=saved; }
                var obj=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer));
                obj.GetComponent<MeshFilter>().sharedMesh=mesh;
                obj.GetComponent<MeshRenderer>().sharedMaterials=new[]{rock,iron,ink,rim};
                obj.transform.SetParent(parent,false);
                obj.transform.position=center;
                obj.transform.localRotation=Quaternion.Euler(0,0,AshFoundryGate.InitialAngle(ring));
                dials[ring]=obj.transform;
            }
            var pin=Block(parent,"Fixed meridian",center.x,center.y+2.03f,center.z,.09f,.22f,.09f,ink);
            pin.transform.Rotate(0,0,45);
            pin.isStatic=false;
            pin.transform.SetParent(leaf,true);
            var core=GameObject.CreatePrimitive(PrimitiveType.Quad);
            core.name="Spirit vortex";
            core.transform.SetParent(dials[2],false);
            core.transform.localPosition=Vector3.forward*.045f;
            core.transform.localScale=Vector3.one*1.86f;
            DestroyImmediateSafe(core.GetComponent<Collider>());
            var portal=GetMaterial("Foundry vortex",Color.white);
            portal.shader=Shader.Find("ForgottenKhan/SealVortex");
            EditorUtility.SetDirty(portal);
            core.GetComponent<Renderer>().sharedMaterial=portal;
            return dials;
        }
    }
}
