using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private const string KurganArt = GameFolder + "/Art/Kurgan";

        private static void BuildKurganArt(Camera camera)
        {
            var outside = GameObject.Find("01 - Steppe and watch camp").transform;
            var art = new GameObject("Steppe artwork").transform;
            art.SetParent(outside, false);
            var sky = LoadArtMaterial("Storm Sky", "SteppeSky");
            sky.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>(KurganArt + "/Steppe-Storm.png");
            sky.SetColor("_Haze", new Color(.25f, .255f, .27f));
            RenderSettings.skybox = sky;
            camera.clearFlags = CameraClearFlags.Skybox;
            EditorUtility.SetDirty(sky);

            var basalt = GetMaterial("Kurgan basalt", new Color(.24f, .23f, .24f));
            var carved = GetMaterial("Balbal stone", new Color(.40f, .37f, .34f));
            carved.SetTexture("_BaseMap", basalt.GetTexture("_BaseMap"));
            carved.SetTextureScale("_BaseMap", new Vector2(.72f, .72f));
            EditorUtility.SetDirty(carved);
            var recess = GetMaterial("Balbal recess", new Color(.16f, .147f, .13f));
            var grass = GetMaterial("Steppe dry grass", new Color(.47f, .36f, .20f));
            var flame = LoadArtMaterial("Hearth fire", "HearthFlame");
            var seed = new System.Random(193);
            foreach (var body in outside.Cast<Transform>().Where(t => t.name == "Balbal body").ToArray())
            {
                Vector3 foot = new Vector3(body.position.x, 0, body.position.z);
                float facing = foot.x < 0f ? 120f : -120f;
                float yaw = facing + (float)(seed.NextDouble() - .5) * 17f;
                var statue = new GameObject("Carved balbal").transform;
                statue.SetParent(art, false);
                statue.SetPositionAndRotation(foot, Quaternion.Euler(0, yaw, 0));
                body.GetComponent<Renderer>().enabled = false;
                Transform head = outside.Cast<Transform>().First(t => t.name == "Balbal head" &&
                    Mathf.Abs(t.position.x - foot.x) < .01f && Mathf.Abs(t.position.z - foot.z) < .01f);
                head.GetComponent<Renderer>().enabled = false;

                StonePiece(statue, "Worn foot", new Vector3(0, .105f, 0), new Vector3(.66f, .23f, .61f), basalt);
                StonePiece(statue, "Carved body", new Vector3(0, .63f, 0), new Vector3(.46f, 1.10f, .43f), carved);
                StonePiece(statue, "Shoulders", new Vector3(0, 1.04f, 0), new Vector3(.52f, .32f, .44f), carved);
                StonePiece(statue, "Stone head", new Vector3(0, 1.39f, 0), new Vector3(.39f, .44f, .36f), carved);
                StonePiece(statue, "Brow", new Vector3(0, 1.42f, .17f), new Vector3(.31f, .074f, .085f), carved);
                StonePiece(statue, "Nose", new Vector3(0, 1.355f, .178f), new Vector3(.093f, .139f, .12f), carved);
                StonePiece(statue, "Mouth seam", new Vector3(0, 1.275f, .173f), new Vector3(.15f, .026f, .035f), recess);
                for (int side = -1; side <= 1; side += 2)
                {
                    StonePiece(statue, "Eye hollow", new Vector3(side * .092f, 1.368f, .175f), new Vector3(.079f, .029f, .044f), recess);
                    var arm = StonePiece(statue, "Carved hand", new Vector3(side * .13f, .74f, .189f),
                        new Vector3(.12f, .32f, .11f), carved);
                    arm.transform.localRotation = Quaternion.Euler(0, 0, side * 27f);
                }
                StonePiece(statue, "Offering cup", new Vector3(0, .75f, .238f), new Vector3(.124f, .15f, .10f), basalt);
            }

            BuildDryGrass(art, grass);
            DressSarcophagus(basalt);
            foreach (var fire in Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (!fire.name.EndsWith(" light") || fire.type != LightType.Point)
                    continue;
                var hearth = fire.transform.parent.Find(fire.name.Substring(0, fire.name.Length - 6));
                if (hearth == null)
                    continue;
                for (int panel = 0; panel < 3; panel++)
                {
                    var sprite = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Object.DestroyImmediate(sprite.GetComponent<Collider>());
                    sprite.name = "Animated hearth flame";
                    sprite.transform.SetParent(hearth.parent, false);
                    sprite.transform.position = hearth.position + Vector3.up * .50f;
                    sprite.transform.localScale = new Vector3(.65f, .98f, 1f);
                    sprite.transform.rotation = Quaternion.Euler(0, 60f * panel, 0);
                    sprite.GetComponent<MeshRenderer>().sharedMaterial = flame;
                    sprite.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void DressSarcophagus(Material basalt)
        {
            var hall = GameObject.Find("04 - Sarcophagus hall").transform;
            var trim = GetMaterial("Kurgan bronze", new Color(.62f, .36f, .16f));
            var ornament = GetMaterial("Kurgan ornament", Color.white);
            var details = new GameObject("Sarcophagus artwork").transform;
            details.SetParent(hall, false);
            for (int side = -1; side <= 1; side += 2)
            {
                RouteBlock(details, "Bronze side fillet", new Vector3(side * 1.92f, -1.99f, 42), new Vector3(.043f, .13f, 4.94f), trim, false);
                RouteBlock(details, "Carved stone corner", new Vector3(side * 1.88f, -2.45f, 39.53f), new Vector3(.29f, 1.04f, .33f), basalt, false);
                RouteBlock(details, "Carved stone corner", new Vector3(side * 1.88f, -2.45f, 44.47f), new Vector3(.29f, 1.04f, .33f), basalt, false);
                var disc = StonePiece(details, "Bronze corner seal", new Vector3(side * .99f, -2.28f, 39.385f),
                    new Vector3(.35f, .37f, .08f), trim);
                disc.transform.localRotation = Quaternion.Euler(0, 0, 45f);
            }
            RouteBlock(details, "Sarcophagus front inlay", new Vector3(0, -2.41f, 39.38f), new Vector3(1.44f, .44f, .055f), ornament, false);
            RouteBlock(details, "Sarcophagus lid inlay", new Vector3(0, -1.595f, 42.0f), new Vector3(.89f, .022f, 4.14f), ornament, false);
        }

        private static GameObject StonePiece(Transform parent, string name, Vector3 point, Vector3 size, Material material)
        {
            string path = KurganArt + "/Chamfered Stone.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                var ring = new Vector2[] { new(-.34f,-.5f), new(.34f,-.5f), new(.5f,-.34f), new(.5f,.34f),
                    new(.34f,.5f), new(-.34f,.5f), new(-.5f,.34f), new(-.5f,-.34f) };
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                var uv = new List<Vector2>();
                var layers = new Vector2[] { new(-.5f,.77f), new(-.38f,1f), new(.37f,1f), new(.5f,.77f) };
                for (int layer = 0; layer < layers.Length; layer++)
                for (int edge = 0; edge <= ring.Length; edge++)
                {
                    var point2 = ring[edge % ring.Length];
                    vertices.Add(new Vector3(point2.x * layers[layer].y, layers[layer].x, point2.y * layers[layer].y));
                    uv.Add(new Vector2(edge / (float)ring.Length, layers[layer].x + .5f));
                    if (layer == 0 || edge == ring.Length) continue;
                    int start = (layer - 1) * (ring.Length + 1) + edge;
                    int top = start + ring.Length + 1;
                    triangles.AddRange(new[] {start, top, start + 1, start + 1, top, top + 1});
                }
                int topRing = (layers.Length - 1) * (ring.Length + 1);
                for (int i = 1; i < ring.Length - 1; i++)
                    triangles.AddRange(new[] {0, i, i + 1, topRing, topRing + i + 1, topRing + i});
                mesh = new Mesh {name = "Chamfered weathered stone"};
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals();
                AssetDatabase.CreateAsset(mesh, path);
            }
            var shape = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            shape.transform.SetParent(parent, false);
            shape.transform.localPosition = point;
            shape.transform.localScale = size;
            shape.GetComponent<MeshFilter>().sharedMesh = mesh;
            shape.GetComponent<MeshRenderer>().sharedMaterial = material;
            return shape;
        }

        private static Material LoadArtMaterial(string label, string shaderFile)
        {
            string path = $"{KurganArt}/{label}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
                return material;

            var shader = AssetDatabase.LoadAssetAtPath<Shader>($"{KurganArt}/{shaderFile}.shader");
            material = new Material(shader);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void BuildDryGrass(Transform parent, Material material)
        {
            const string path = KurganArt + "/Steppe Grass Mesh.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                var vertices = new List<Vector3>();
                var triangles = new List<int>();
                var seed = new System.Random(7001);
                for (int i = 0; i < 510; i++)
                {
                    float x = (float)(seed.NextDouble() * 36 - 19);
                    float z = (float)(seed.NextDouble() * 26 - 22);
                    if (Mathf.Abs(x) < 2.9f || ((new Vector2(x, z) - new Vector2(-11.1f, -15.6f)).sqrMagnitude < 14f)
                        || ((new Vector2(x, z) - new Vector2(-6f, -10f)).sqrMagnitude < 1.5f))
                        continue;

                    for (int blade = 0; blade < 4; blade++)
                    {
                        float angle = (float)(seed.NextDouble() * Mathf.PI * 2);
                        var side = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                        var point = new Vector3(x, .009f, z) + side * .12f;
                        float height = (float)(.11 + seed.NextDouble() * .24);
                        int start = vertices.Count;
                        vertices.Add(point - side * .023f);
                        vertices.Add(point + side * .023f);
                        vertices.Add(point + Vector3.up * height + side * .091f);
                        triangles.AddRange(new[] { start, start + 1, start + 2, start + 2, start + 1, start });
                    }
                }
                mesh = new Mesh { name = "Dry steppe grass" };
                mesh.SetVertices(vertices);
                mesh.SetTriangles(triangles, 0);
                mesh.SetNormals(Enumerable.Repeat(new Vector3(.16f, .96f, .19f).normalized, vertices.Count).ToArray());
                AssetDatabase.CreateAsset(mesh, path);
            }

            var field = new GameObject("Dry grass clusters", typeof(MeshFilter), typeof(MeshRenderer));
            field.transform.SetParent(parent, false);
            field.GetComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = field.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
