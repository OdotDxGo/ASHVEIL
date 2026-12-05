using System.Collections.Generic;
using UnityEngine;

namespace ForgottenKhan
{
    [DefaultExecutionOrder(10000)]
    public sealed class EnemyHitReaction : MonoBehaviour
    {
        [SerializeField, Min(.05f)] private float duration = .28f;
        [SerializeField, Min(0f)] private float distance = .12f;
        private readonly List<Transform> visuals = new();
        private readonly List<Vector3> offsets = new();
        private readonly List<Vector3> appliedPositions = new();
        private float started = float.NegativeInfinity;
        private float strength;
        private Vector3 direction;

        public static void Play(Transform enemy, int damage)
        {
            if (!enemy || damage <= 0 || !enemy.gameObject.activeInHierarchy) return;
            var reaction = enemy.GetComponent<EnemyHitReaction>();
            if (!reaction) reaction = enemy.gameObject.AddComponent<EnemyHitReaction>();
            reaction.Restore();
            reaction.started = Time.time;
            reaction.strength = Mathf.Clamp(damage / 25f, .5f, 1.5f);
            var camera = Camera.main;
            Vector3 away = camera ? enemy.position - camera.transform.position : enemy.forward;
            reaction.direction = Vector3.ProjectOnPlane(away, Vector3.up).normalized;
            HitSparks.Spawn(enemy, reaction.direction, damage);
        }

        private void Awake()
        {
            var candidates = new HashSet<Transform>();
            foreach (var renderer in GetComponentsInChildren<Renderer>(true))
            {
                if (!(renderer is MeshRenderer) && !(renderer is SkinnedMeshRenderer) && !(renderer is SpriteRenderer)) continue;
                var visual = renderer is SkinnedMeshRenderer skin && skin.rootBone ? skin.rootBone : renderer.transform;
                if (visual != transform && visual.IsChildOf(transform)) candidates.Add(visual);
            }
            foreach (var visual in candidates)
            {
                bool nested = false;
                for (var parent = visual.parent; parent && parent != transform; parent = parent.parent)
                    if (candidates.Contains(parent)) { nested = true; break; }
                if (nested) continue;
                visuals.Add(visual);
                offsets.Add(Vector3.zero);
                appliedPositions.Add(Vector3.zero);
            }
        }

        private void Update() => Restore();

        private void LateUpdate()
        {
            float phase = (Time.time - started) / duration;
            if (phase < 0f || phase >= 1f) return;
            float recoil = Mathf.Sin(phase * Mathf.PI) * (1f - phase);
            Vector3 displacement = direction * (distance * strength * recoil);
            for (int i = 0; i < visuals.Count; i++)
            {
                var visual = visuals[i];
                if (!visual || !visual.gameObject.activeInHierarchy) continue;
                offsets[i] = visual.parent.InverseTransformVector(displacement);
                visual.localPosition += offsets[i];
                appliedPositions[i] = visual.localPosition;
            }
        }

        private void Restore()
        {
            for (int i = 0; i < visuals.Count; i++)
            {
                if (visuals[i] && (visuals[i].localPosition - appliedPositions[i]).sqrMagnitude < .0000001f)
                    visuals[i].localPosition -= offsets[i];
                offsets[i] = Vector3.zero;
            }
        }

        private void OnDisable() { Restore(); started = float.NegativeInfinity; }
    }
}
