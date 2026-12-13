using UnityEngine;

namespace LumenariArena
{
    [DisallowMultipleComponent]
    public sealed class LumenariFlightPresentation : MonoBehaviour
    {
        [SerializeField] private Transform visualRoot;
        [SerializeField] private ParticleSystem hover;
        [SerializeField, Range(0, 45)] private float maximumBankAngle = 30f;
        [SerializeField, Range(0, 45)] private float maximumPitchAngle = 25f;
        [SerializeField, Min(.01f)] private float animationDampTime = .15f;
        [SerializeField, Min(.01f)] private float leanResponse = 5f;

        private static readonly int IsFlying = Animator.StringToHash("IsFlying");
        private static readonly int FlightX = Animator.StringToHash("FlightX");
        private static readonly int FlightZ = Animator.StringToHash("FlightZ");
        private static readonly int FlightVertical = Animator.StringToHash("FlightVertical");
        private Vector3 previousVelocity;
        private Quaternion neutral;
        private float bank, pitch;
        private bool effectsPlaying;

        public void Configure(Transform visual, ParticleSystem particles)
        {
            visualRoot = visual;
            hover = particles;
        }

        private void Awake()
        {
            neutral = visualRoot.localRotation;
        }

        public void Present(Animator animator, bool airborne, bool lean, Vector3 localVelocity, Vector3 desired,
            float cruise, float sprint, float ascent, float descent, float dt, LumenariMotionReview review = null, bool fast = false)
        {
            animator.SetBool(IsFlying, airborne);
            var planar = Vector2.ClampMagnitude(new Vector2(localVelocity.x, localVelocity.z) / cruise, 1f);
            float elevation = Mathf.Clamp(localVelocity.y / (localVelocity.y >= 0 ? ascent : descent), -1f, 1f);
            animator.SetFloat(FlightX, airborne ? planar.x : 0, animationDampTime, dt);
            animator.SetFloat(FlightZ, airborne ? planar.y : 0, animationDampTime, dt);
            animator.SetFloat(FlightVertical, airborne ? elevation : 0, animationDampTime, dt);

            Vector3 acceleration = dt > .0001f ? Vector3.ClampMagnitude((localVelocity - previousVelocity) / dt, 20f) : Vector3.zero;
            previousVelocity = localVelocity;
            Vector3 intent = desired / cruise;
            float lateral = .78f * planar.x + .15f * intent.x + .07f * acceleration.x / 20f;
            float longitudinal = .68f * planar.y - .34f * elevation + .13f * intent.z + .05f * acceleration.z / 20f;
            float response = 1f - Mathf.Exp(-leanResponse * dt);
            bank = Mathf.Lerp(bank, lean ? -maximumBankAngle * Mathf.Clamp(lateral, -1f, 1f) : 0, response);
            pitch = Mathf.Lerp(pitch, lean ? maximumPitchAngle * Mathf.Clamp(longitudinal, -1f, 1f) : 0, response);
            float visualPitch = pitch, visualBank = bank;
            if (review)
                review.PresentFast(fast, localVelocity, dt, ref visualPitch, ref visualBank);
            visualRoot.localRotation = neutral * Quaternion.Euler(visualPitch, 0, visualBank);

            if (airborne != effectsPlaying)
            {
                effectsPlaying = airborne;
                if (airborne)
                    hover.Play(true);
                else
                    hover.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
            var emission = hover.emission;
            emission.rateOverTimeMultiplier = Mathf.Lerp(9f, 23f, Mathf.Clamp01(localVelocity.magnitude / sprint));
        }

        public void ResetPresentation()
        {
            previousVelocity = Vector3.zero;
            bank = 0;
            pitch = 0;
            visualRoot.localRotation = neutral;
            effectsPlaying = false;
            hover.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }
}
