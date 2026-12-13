using UnityEngine;

namespace LumenariArena
{
    public sealed class IceBoltVfx : MonoBehaviour
    {
        [SerializeField] private bool useLayeredEffects = true;
        [SerializeField] private GameObject chargePrefab;
        [SerializeField] private IceBoltTravelVfx travelPrefab;
        [SerializeField] private GameObject impactPrefab;
        [SerializeField, Min(.1f)] private float impactDuration = 1.15f;
        private GameObject charging;
        private Transform crystal;
        private Vector3 maximumScale;

        public bool UsesLayeredEffects => isActiveAndEnabled && useLayeredEffects && chargePrefab && travelPrefab && impactPrefab;

        public void Configure(GameObject formation, IceBoltTravelVfx travel, GameObject impact)
        {
            chargePrefab = formation;
            travelPrefab = travel;
            impactPrefab = impact;
        }

        internal void Begin(Transform origin)
        {
            if (!charging)
            {
                charging = Instantiate(chargePrefab, origin, false);
                crystal = charging.transform.Find("CrystalFormation");
                maximumScale = crystal.localScale;
            }
            SetFormation(0);
            charging.SetActive(true);
            foreach (var particles in charging.GetComponentsInChildren<ParticleSystem>())
                particles.Play();
        }

        internal void SetFormation(float phase)
        {
            if (!crystal)
                return;
            float progress = Mathf.InverseLerp(.09f,.55f,phase);
            crystal.gameObject.SetActive(progress > 0);
            crystal.localScale = maximumScale * Mathf.SmoothStep(.05f, 1f, progress);
        }

        internal void StopCharge()
        {
            if (charging)
                charging.SetActive(false);
        }

        internal IceBoltTravelVfx Travel(Transform parent, Vector3 position, Quaternion rotation) =>
            Instantiate(travelPrefab, position, rotation, parent);

        internal void Impact(Transform parent, Vector3 point, Vector3 normal)
        {
            Quaternion rotation = Quaternion.FromToRotation(Vector3.forward, normal);
            var impact = Instantiate(impactPrefab, point + normal * .025f, rotation, parent);
            Destroy(impact, impactDuration);
        }

        private void OnDisable() => StopCharge();
    }
}
