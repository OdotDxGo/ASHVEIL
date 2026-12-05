using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ForgottenKhan.Editor
{
    public static partial class TestArenaSetup
    {
        private static ArchitectGuide BuildArchitect(Transform player)
        {
            var guide = new GameObject("Architect guide",typeof(ArchitectGuide)).GetComponent<ArchitectGuide>();
            var projection = new GameObject("Architect projection").transform;
            projection.SetParent(guide.transform,false);
            var path = AshArt + "/Architect.fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var art = (GameObject)PrefabUtility.InstantiatePrefab(model,projection);
            var renderers = art.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            float scale = 1f / Mathf.Max(bounds.size.x,bounds.size.y,bounds.size.z);
            art.transform.localScale *= scale;
            art.transform.localPosition -= bounds.center * scale;
            var ink = GetMaterial("Architect jade light",new Color(.16f,1f,.60f));
            ink.shader = Shader.Find("Universal Render Pipeline/Unlit");
            ink.SetColor("_BaseColor",new Color(.19f,1.6f,.88f));
            EditorUtility.SetDirty(ink);
            Material bronze = GetMaterial("Architect dim bronze", new Color(.22f,.15f,.07f));
            Material stone = GetMaterial("Architect black stone", new Color(.066f,.09f,.083f));
            foreach (var renderer in renderers)
            {
                string label = renderer.name;
                renderer.sharedMaterial =
                    label.StartsWith("Emerald") || label.StartsWith("Circuit") || label.StartsWith("Schematic") ||
                    label.StartsWith("Etched") || label.StartsWith("Inlaid") || label.StartsWith("Main circuit")
                    || label.StartsWith("Calibration") ? ink :
                    label.Contains("stone") || label.Contains("Basalt") || label.Contains("Iron") ? stone : bronze;
            }
            var rings = art.GetComponentsInChildren<Transform>().Where(item => item.name.StartsWith("Runic ring ")).ToArray();
            guide.Configure(player,projection,rings,ink);
            return guide;
        }
    }
}
