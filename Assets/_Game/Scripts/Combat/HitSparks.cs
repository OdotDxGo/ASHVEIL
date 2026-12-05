using UnityEngine;

namespace ForgottenKhan
{
    public sealed class HitSparks : MonoBehaviour
    {
        private LineRenderer[] lines;
        private Vector3[] directions;
        private Material material;
        private float started;

        public static void Spawn(Transform target, Vector3 incoming, int damage)
        {
            Vector3 point = target.position + Vector3.up * .85f;
            var bounds = target.GetComponent<CharacterController>();
            if (bounds) point = bounds.bounds.center;
            var sparks = new GameObject("Impact sparks").AddComponent<HitSparks>();
            sparks.transform.position = point - incoming * .2f;
            sparks.Initialize(incoming, damage);
        }

        private void Initialize(Vector3 direction, int damage)
        {
            started = Time.unscaledTime;
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) { Destroy(gameObject); return; }
            material = new Material(shader);
            material.SetColor("_BaseColor", new Color(1f,.72f,.25f));
            int count = Mathf.Clamp(5 + damage / 5, 6, 12);
            lines = new LineRenderer[count];
            directions = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                var line = new GameObject("Spark").AddComponent<LineRenderer>();
                line.transform.SetParent(transform,false);
                line.useWorldSpace = false;
                line.positionCount = 2;
                line.startWidth = .035f;
                line.endWidth = .004f;
                line.sharedMaterial = material;
                lines[i] = line;
                directions[i] = (-direction*.5f + Random.onUnitSphere).normalized * Random.Range(.5f,1.6f);
            }
        }

        private void Update()
        {
            if (lines == null) return;
            float age = (Time.unscaledTime - started) / .22f;
            if (age >= 1f) { Destroy(gameObject); return; }
            for (int i = 0; i < lines.Length; i++)
            {
                Vector3 head = directions[i] * age * .6f + Vector3.down * age * age * .12f;
                lines[i].SetPosition(0,head);
                lines[i].SetPosition(1,head - directions[i] * .14f * (1-age));
                lines[i].startWidth = .035f * (1-age);
            }
        }

        private void OnDestroy() { if (material) Destroy(material); }
    }
}
