using UnityEngine;

namespace LumenariArena
{
    public sealed class IceBoltTravelVfx : MonoBehaviour
    {
        [SerializeField] private Transform[] lingeringLayers;
        [SerializeField, Min(.05f)] private float lingerDuration = .68f;

        public void Configure(Transform[] layers) => lingeringLayers = layers;

        internal void Finish()
        {
            foreach (var layer in lingeringLayers)
            {
                if (!layer || !layer.gameObject.activeSelf)
                    continue;

                if (layer.TryGetComponent<TrailRenderer>(out var trail))
                    trail.emitting = false;
                if (layer.TryGetComponent<ParticleSystem>(out var particles))
                    particles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                layer.SetParent(transform.parent, true);
                Destroy(layer.gameObject, lingerDuration);
            }
        }
    }
}
