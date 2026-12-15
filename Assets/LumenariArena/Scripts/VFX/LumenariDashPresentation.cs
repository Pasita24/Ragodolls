using UnityEngine;

namespace LumenariArena
{
    [DefaultExecutionOrder(20)]
    public sealed class LumenariDashPresentation : MonoBehaviour
    {
        [SerializeField] private bool useDashV2 = true;
        [SerializeField] private bool useEffects = true;
        [SerializeField] private GameObject ground, air, accelerationRing;
        [SerializeField] private Animator animator;
        [SerializeField] private Transform upperBody;
        [SerializeField, Min(0)] private float capeStrength = .38f;
        [SerializeField, Min(.01f)] private float capeRecovery = .34f;
        [SerializeField, Range(0, 30)] private float directionalLean = 15;
        private LumenariCombat combat;
        private TrailRenderer trail;
        private int layer;
        private float started, weight;
        private Vector3 heading;
        private bool active, adjusted;
        private Quaternion unadjusted;

        public bool UsesV2 => isActiveAndEnabled && useDashV2;
        public bool UsesEffects => UsesV2 && useEffects;
        public Vector3 CapeFlow => active ? -heading * (capeStrength *
            Mathf.Pow(Mathf.Clamp01(1 - (Time.time - started) / capeRecovery), 1.6f)) : Vector3.zero;

        private void Awake()
        {
            combat = GetComponent<LumenariCombat>();
            layer = animator ? animator.GetLayerIndex("Directional Dash V2") : -1;
        }

        public void Begin(Transform effectsParent, Vector3 direction, bool airborne)
        {
            heading = direction;
            started = Time.time;
            active = true;
            if (layer >= 0)
            {
                animator.Play(airborne ? "Directional Dash V2.Air" : "Directional Dash V2.Ground", layer, 0);
                animator.SetLayerWeight(layer, weight = .7f);
            }
            if (!UsesEffects)
                return;

            Vector3 up = Mathf.Abs(Vector3.Dot(direction, Vector3.up)) > .95f ? Vector3.forward : Vector3.up;
            Quaternion rotation = Quaternion.LookRotation(direction, up);
            GameObject effect = Instantiate(airborne ? air : ground, EmitterPosition, rotation, effectsParent);
            Destroy(effect, 1.35f);
            trail = effect.GetComponentInChildren<TrailRenderer>();
            if (accelerationRing)
                Destroy(Instantiate(accelerationRing, EmitterPosition, rotation, effectsParent), 1.2f);
        }

        private Vector3 EmitterPosition => transform.position + Vector3.up * .67f - heading * .18f;

        private void Update()
        {
            if (adjusted && upperBody)
                upperBody.localRotation = unadjusted;
            adjusted = false;
        }

        private void LateUpdate()
        {
            if (!active)
                return;
            bool travelling = combat.DodgePlaying && UsesV2;
            if (trail && trail.emitting)
            {
                trail.transform.position = EmitterPosition;
                trail.emitting = travelling;
            }
            weight = Mathf.MoveTowards(weight, travelling ? 1 : 0, Time.deltaTime * (travelling ? 24 : 7));
            if (layer >= 0)
                animator.SetLayerWeight(layer, weight);
            if (upperBody && weight > 0)
            {
                Vector3 local = transform.InverseTransformDirection(heading);
                unadjusted = upperBody.localRotation;
                upperBody.rotation = Quaternion.AngleAxis(-local.x * directionalLean * weight, transform.forward)
                    * Quaternion.AngleAxis(-local.y * directionalLean * weight, transform.right) * upperBody.rotation;
                adjusted = true;
            }
            if (!travelling && weight == 0)
                active = false;
        }

        public void ResetVisuals()
        {
            if (adjusted && upperBody)
                upperBody.localRotation = unadjusted;
            adjusted = active = false;
            if (trail)
                trail.emitting = false;
            weight = 0;
            if (layer >= 0)
                animator.SetLayerWeight(layer, 0);
        }

        private void OnDisable()
        {
            if (combat)
                ResetVisuals();
        }
    }
}
