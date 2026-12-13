using UnityEngine;

namespace LumenariArena
{
    [DisallowMultipleComponent]
    public sealed class LumenariLockOn : MonoBehaviour
    {
        [SerializeField] private ArenaWaveManager arena;
        [SerializeField] private Camera view;
        [SerializeField] private Renderer marker;
        [SerializeField, Min(1f)] private float selectionDistance = 25f;
        [SerializeField, Range(1f, 89f)] private float selectionAngle = 35f;
        [SerializeField, Min(1f)] private float retentionDistance = 32f;
        [SerializeField, Min(0f)] private float visibilityGrace = .8f;
        [SerializeField] private LayerMask occlusionLayers = Physics.DefaultRaycastLayers;

        private EnemyAI selected;
        private float lastVisible;
        public EnemyAI Selected => selected;

        public void Configure(ArenaWaveManager encounter, Camera camera, Renderer indicator)
        {
            arena = encounter;
            view = camera;
            marker = indicator;
        }

        private void Awake() => Clear();
        private void OnDisable() => Clear();
        private void Update() => Refresh();

        public void Toggle()
        {
            Refresh();
            if (selected)
            {
                Clear();
                return;
            }
            if (arena.IsFinished)
                return;

            var camera = view.transform;
            float minimumDot = Mathf.Cos(selectionAngle * Mathf.Deg2Rad);
            float best = float.PositiveInfinity;
            foreach (var enemy in arena.LiveEnemies)
            {
                if (!enemy || !enemy.IsSelectable || !enemy.AimTarget)
                    continue;
                Vector3 position = enemy.AimTarget.position;
                float range = Vector3.Distance(position, transform.position);
                if (range > selectionDistance)
                    continue;
                float dot = Vector3.Dot(camera.forward, (position - camera.position).normalized);
                if (dot < minimumDot || Vector3.Dot(camera.forward, position - transform.position) < -.01f)
                    continue;
                Vector3 screen = view.WorldToViewportPoint(position);
                if (screen.z <= 0 || screen.x < 0 || screen.x > 1 || screen.y < 0 || screen.y > 1 ||
                    !HasSight(enemy))
                    continue;

                float score = Mathf.Acos(Mathf.Clamp(dot, -1, 1)) + .12f * (range / selectionDistance);
                if (score < best)
                {
                    best = score;
                    selected = enemy;
                }
            }
            lastVisible = Time.time;
            Refresh();
        }

        public void Clear()
        {
            selected = null;
            if (marker)
                marker.enabled = false;
        }

        public bool TryGetTarget(out Transform aim)
        {
            Refresh();
            aim = selected ? selected.AimTarget : null;
            return aim;
        }

        private void Refresh()
        {
            if (!selected || !selected.IsSelectable || !selected.AimTarget || arena.IsFinished ||
                (selected.AimTarget.position - transform.position).sqrMagnitude > retentionDistance * retentionDistance)
            {
                Clear();
                return;
            }

            bool visible = HasSight(selected);
            if (visible)
                lastVisible = Time.time;
            else if (Time.time - lastVisible > visibilityGrace)
            {
                Clear();
                return;
            }

            marker.enabled = visible;
            if (visible)
            {
                Vector3 chest = selected.AimTarget.position + Vector3.up * .15f;
                marker.transform.position = chest + (view.transform.position - chest).normalized * .39f;
            }
        }

        private bool HasSight(EnemyAI enemy)
        {
            Vector3 origin = view.transform.position;
            Vector3 ray = enemy.AimTarget.position - origin;
            return !MagicProjectile.Sweep(origin, 0, ray.normalized, ray.magnitude, occlusionLayers,
                transform, out var hit) || hit.collider.GetComponentInParent<EnemyAI>() == enemy;
        }
    }
}
