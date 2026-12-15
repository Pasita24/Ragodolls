using UnityEngine;
using UnityEngine.Rendering;

namespace LumenariArena
{
    [DefaultExecutionOrder(60)]
    public sealed class LumenariFastFlightVfx : MonoBehaviour
    {
        [SerializeField] private bool useFlightVfx = true;
        [SerializeField, Min(0)] private float enterSpeed = 8.65f;
        [SerializeField, Min(0)] private float exitSpeed = 7.75f;
        [SerializeField, Min(0)] private float fullSpeed = 11;
        [SerializeField] private AnimationCurve intensity = AnimationCurve.EaseInOut(0,.28f,1,1);
        [SerializeField, Min(0)] private float minimumRingInterval = .65f;
        [SerializeField, Min(0)] private float entryRate = 4;
        [SerializeField, Min(0)] private float exitRate = 5.5f;
        [SerializeField, Range(0,1)] private float attackVisibility = .24f;
        [SerializeField] private GameObject accelerationRing;
        [SerializeField] private bool useRing = true;
        [SerializeField] private ParticleSystem airResistance, frozenVapor;
        [SerializeField] private TrailRenderer[] energyTrails;
        [SerializeField, Min(0)] private float lineRate = 31;
        [SerializeField, Min(0)] private float vaporRate = 6;
        [SerializeField, Range(0,1)] private float trailOpacity = .55f;
        [SerializeField] private AudioSource windAudio;
        [SerializeField, Range(0,1)] private float windVolume = .19f;
        [SerializeField] private Vector2 windPitch = new Vector2(.83f,1.12f);
        [SerializeField] private bool useFov = true;
        [SerializeField, Range(0,12)] private float fovDegrees = 6;
        [SerializeField, Range(0,2)] private float fovMultiplier = 1;
        [SerializeField, Range(0,.32f)] private float capeImpulse = .10f;

        private LumenariPlayerController motor;
        private LumenariCombat combat;
        private Camera view;
        private GameObject ring;
        private Vector3 heading;
        private float nextRing, currentFov, baseFov;
        private bool fovApplied;
        public bool Fast { get; private set; }
        public float Weight { get; private set; }
        public float FovOffset => currentFov;
        public int RingCount { get; private set; }
        public Vector3 CapeFlow => Fast && motor && motor.Mode == LumenariPlayerController.MovementMode.Flying
            ? -heading * (capeImpulse * Weight) : Vector3.zero;

        private void Awake()
        {
            motor = GetComponentInParent<LumenariPlayerController>();
            combat = GetComponentInParent<LumenariCombat>();
            view = Camera.main;
        }

        private void OnEnable()
        {
            if (combat) combat.CombatReset += Clear;
            RenderPipelineManager.beginCameraRendering += BeforeRender;
            RenderPipelineManager.endCameraRendering += AfterRender;
        }

        private void OnDisable()
        {
            if (combat) combat.CombatReset -= Clear;
            RenderPipelineManager.beginCameraRendering -= BeforeRender;
            RenderPipelineManager.endCameraRendering -= AfterRender;
            Clear();
        }

        private void LateUpdate()
        {
            if (!motor || !combat) return;
            Vector3 velocity = motor.ActualVelocity;
            float speed = velocity.magnitude;
            bool flying = useFlightVfx && motor.Mode == LumenariPlayerController.MovementMode.Flying && !combat.DodgePlaying;
            bool cast = combat.IsCasting;
            bool wasFast = Fast;
            Fast = flying && speed >= (wasFast ? Mathf.Min(exitSpeed,enterSpeed) : enterSpeed);
            if (speed > .1f && flying)
            {
                heading = velocity / speed;
                transform.rotation = Along(heading);
            }
            if (Fast && !wasFast && !cast && useRing && accelerationRing && Time.time >= nextRing)
            {
                if (ring) Destroy(ring);
                ring = Instantiate(accelerationRing, transform.position, Along(heading));
                Destroy(ring, 1.1f);
                nextRing = Time.time + minimumRingInterval;
                RingCount++;
            }

            float normalized = Mathf.InverseLerp(exitSpeed,Mathf.Max(enterSpeed+.01f,fullSpeed),speed);
            float target = Fast ? Mathf.Clamp01(intensity.Evaluate(normalized)) : 0;
            Weight = Mathf.MoveTowards(Weight,target * (cast ? attackVisibility : 1),
                Time.deltaTime * (target > Weight && !cast ? entryRate : exitRate));
            SetEmission(airResistance,lineRate * Weight);
            SetEmission(frozenVapor,vaporRate * Weight);
            foreach (var trail in energyTrails)
            {
                if (!trail || !trail.enabled || !trail.gameObject.activeInHierarchy) continue;
                trail.emitting = Fast && !cast && Weight > .12f;
                trail.startColor = new Color(.68f,.90f,1,trailOpacity * Weight);
            }

            if (windAudio && windAudio.isActiveAndEnabled)
            {
                windAudio.volume = windVolume * Weight * (cast ? .45f : 1);
                windAudio.pitch = Mathf.Lerp(windPitch.x,windPitch.y,normalized);
                if (Weight > .02f && !windAudio.isPlaying) windAudio.Play();
                else if (Weight <= .001f && windAudio.isPlaying) windAudio.Stop();
            }
            currentFov = Mathf.MoveTowards(currentFov,useFov && !cast && Fast ? Weight*fovDegrees*fovMultiplier : 0,
                Time.deltaTime * Mathf.Max(1,fovDegrees) * (Fast && !cast ? entryRate : exitRate));
        }

        private static Quaternion Along(Vector3 direction) => Quaternion.LookRotation(direction,
            Mathf.Abs(Vector3.Dot(direction,Vector3.up)) > .95f ? Vector3.forward : Vector3.up);

        private static void SetEmission(ParticleSystem system,float rate)
        {
            if (!system || !system.gameObject.activeInHierarchy) return;
            var emission = system.emission;
            emission.rateOverTime = rate;
            if (rate > .01f && !system.isPlaying) system.Play();
            else if (rate <= .01f && system.isPlaying) system.Stop(false,ParticleSystemStopBehavior.StopEmitting);
        }

        private void BeforeRender(ScriptableRenderContext context,Camera camera)
        {
            if (!view) view = Camera.main;
            if (camera != view || fovApplied || currentFov <= .001f || camera.orthographic) return;
            baseFov = camera.fieldOfView;
            camera.fieldOfView = Mathf.Min(120,baseFov + currentFov);
            fovApplied = true;
        }

        private void AfterRender(ScriptableRenderContext context,Camera camera)
        {
            if (camera == view) RestoreFov();
        }

        private void RestoreFov()
        {
            if (fovApplied && view) view.fieldOfView = baseFov;
            fovApplied = false;
        }

        private void Clear()
        {
            Fast = false;
            Weight = currentFov = nextRing = 0;
            RingCount = 0;
            RestoreFov();
            if (ring) { ring.SetActive(false); Destroy(ring); }
            if (airResistance) airResistance.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            if (frozenVapor) frozenVapor.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            foreach (var trail in energyTrails)
                if (trail) { trail.emitting = false; trail.Clear(); }
            if (windAudio) windAudio.Stop();
        }
    }
}
