using System.Collections.Generic;
using UnityEngine;

namespace LumenariArena
{
    public sealed partial class LumenariCombat
    {
        [SerializeField] private SpellDefinition frostNova, glacialSpear, trainingBolt;
        [SerializeField] private ParticleSystem dodgeTrail;
        [Header("Directional dodge")]
        [SerializeField, Min(.01f)] private float dodgeDuration = .25f;
        [SerializeField, Min(.01f)] private float dodgeDistance = 4f;
        [SerializeField, Min(0)] private float dodgeCooldown = 1.2f;
        [SerializeField, Min(0)] private float invulnerabilityDuration = .12f;
        [SerializeField] private Vector3 dodgeFallback = Vector3.back;
        [Header("Training emitter")]
        [SerializeField] private Transform emitter;
        [SerializeField] private bool trainingEnabledOnStart;
        [SerializeField, Min(.5f)] private float trainingInterval = 3f;
        [SerializeField, Min(.05f)] private float trainingWindup = .55f;

        private static readonly int DodgePose = Animator.StringToHash("Combat Action.Dodge");
        private HealthComponent playerHealth;
        private AudioClip castSound, impactSound;
        private Vector3 dodgeDirection;
        private float novaReady, spearReady, dodgeReady, dodgeElapsed, trainingTime;
        private bool trainingEnabled, chargingEmitter;
        private ParticleSystem emitterCharge;
        [SerializeField] private Rigidbody[] props;
        private Vector3[] propPositions;
        private Quaternion[] propRotations;

        public void ConfigureProps(Rigidbody[] bodies) => props = bodies;

        public bool DodgePlaying { get; private set; }
        public HealthComponent Health => playerHealth;
        internal bool IsGlacialSpear(SpellDefinition spell) => spell == glacialSpear;
        [SerializeField] private LumenariPlayerController groundedNovaMotor;
        private bool NovaGroundAllowed => !groundedNovaMotor || groundedNovaMotor.CanCastGroundNova;
        public void RequireGroundForNova(LumenariPlayerController motor) => groundedNovaMotor = motor;
        public bool TryNova() => NovaGroundAllowed && !DodgePlaying && TryCast(frostNova, ref novaReady);
        public bool TrySpear() => !DodgePlaying && TryCast(glacialSpear, ref spearReady);

        public void ConfigureActions(SpellDefinition nova, SpellDefinition spear, SpellDefinition trainer,
            ParticleSystem dodge, Transform trainingEmitter)
        {
            frostNova = nova; glacialSpear = spear; trainingBolt = trainer;
            dodgeTrail = dodge; emitter = trainingEmitter;
        }

        private void InitializeTraining()
        {
            playerHealth = GetComponent<HealthComponent>();
            playerHealth.SetTeam(CombatTeam.Player);
            castSound = Synthesize("Ice release", 480, .19f, .25f);
            impactSound = Synthesize("Ice impact", 195, .23f, .4f);
            propPositions = new Vector3[props.Length];
            propRotations = new Quaternion[props.Length];
            for (int i = 0; i < props.Length; i++)
            {
                propPositions[i] = props[i].position;
                propRotations[i] = props[i].rotation;
            }
            ResetTraining();
        }

        public bool TryDodge(Vector3 direction)
        {
            if (DodgePlaying || playerHealth.IsDead || Time.time < dodgeReady)
                return false;
            Interrupt();
            DodgePlaying = true;
            dodgeDirection = (direction.sqrMagnitude > .001f ? direction :
                transform.TransformDirection(dodgeFallback.sqrMagnitude > .001f ? dodgeFallback : Vector3.back)).normalized;
            dodgeReady = Time.time + dodgeCooldown;
            dodgeElapsed = 0;
            playerHealth.Protect(Mathf.Min(invulnerabilityDuration, dodgeDuration));
            var dash = GetComponent<LumenariDashPresentation>();
            var particles = dash && dash.UsesEffects ? null : ShowEffect(dodgeTrail, transform.position + Vector3.up * .65f,
                Quaternion.LookRotation(dodgeDirection), .9f, Vector3.one);
            if (particles)
            {
                var main = particles.main;
                main.startColor = new Color(.37f, .77f, 1, .7f);
            }
            if (actionLayer >= 0)
            {
                var motor = GetComponent<LumenariPlayerController>();
                bool airborne = motor && motor.Mode == LumenariPlayerController.MovementMode.Flying;
                int pose = Animator.StringToHash(airborne ? "Combat Action.AirDodgePolish" : "Combat Action.GroundDodgePolish");
                animator.Play(animator.HasState(actionLayer, pose) ? pose : DodgePose, actionLayer, 0);
            }
            if (dash && dash.UsesV2)
            {
                var motor = GetComponent<LumenariPlayerController>();
                dash.Begin(transient, dodgeDirection, motor && motor.Mode == LumenariPlayerController.MovementMode.Flying);
            }
            return true;
        }

        public Vector3 DodgeStep(float dt)
        {
            float before = dodgeElapsed / dodgeDuration;
            dodgeElapsed = Mathf.Min(dodgeDuration, dodgeElapsed + dt);
            float now = dodgeElapsed / dodgeDuration;
            if (now >= 1f)
                DodgePlaying = false;
            float distance = (Ease(now) - Ease(before)) * dodgeDistance;
            return dodgeDirection * distance;
        }

        private static float Ease(float t) => t * t * (3f - 2f * t);

        private void Explode(SpellDefinition spell)
        {
            Vector3 center = transform.position + Vector3.up * .7f;
            bool radialStudy=novaVfx && novaVfx.Release(transient,center,spell.radius,hitMask);
            if(!radialStudy)
                ShowEffect(spell.visual, center, Quaternion.identity, spell.effectDuration, spell.visualScale);
            var victims = new Dictionary<HealthComponent, Collider>();
            var bodies = new HashSet<Rigidbody>();
            var partitions = new Dictionary<RagdollTarget, int>();
            var owner = transform.root;
            foreach (var collider in Physics.OverlapSphere(center, spell.radius, hitMask, QueryTriggerInteraction.Ignore))
            {
                if (collider.transform.IsChildOf(owner))
                    continue;
                var health = collider.GetComponentInParent<HealthComponent>();
                if (health && !health.CanBeHitBy(playerHealth.Team))
                    continue;
                if (health)
                    victims.TryAdd(health, collider);
                if (collider.attachedRigidbody)
                    bodies.Add(collider.attachedRigidbody);
            }

            foreach (var pair in victims)
            {
                var point = pair.Value.ClosestPoint(center);
                pair.Key.Apply(new DamageInfo(spell.damage, point, (point - center).normalized,
                    spell.impulse, spell.reaction, radial: true));
                if (pair.Key.TryGetComponent<RagdollTarget>(out var ragdoll))
                {
                    ragdoll.ArmBreakable();
                    ragdoll.CollectDynamicBodies(bodies);
                }
            }

            foreach (var body in bodies)
            {
                if (body.isKinematic)
                    continue;
                var target = body.GetComponentInParent<RagdollTarget>();
                if (target)
                    partitions[target] = partitions.GetValueOrDefault(target) + 1;
            }

            foreach (var body in bodies)
            {
                if (body.isKinematic)
                    continue;
                var target = body.GetComponentInParent<RagdollTarget>();
                float share = target ? partitions[target] : 1;
                if (target) target.ApplyRadialImpulse(body,center,spell.radius,spell.impulse/share);
                else body.AddExplosionForce(spell.impulse,center,spell.radius,.25f,ForceMode.Impulse);
            }
            if(!radialStudy) PlayCast(center, 190f);
        }

        public void ToggleTraining()
        {
            if (!emitter)
                return;
            trainingEnabled = !trainingEnabled;
            chargingEmitter = false;
            trainingTime = Time.time + .35f;
            if (emitterCharge)
                Destroy(emitterCharge.gameObject);
        }

        private void TickTraining()
        {
            if (!trainingEnabled || !emitter || playerHealth.IsDead || Time.time < trainingTime)
                return;
            if (!chargingEmitter)
            {
                chargingEmitter = true;
                trainingTime = Time.time + trainingWindup;
                emitterCharge = ShowEffect(trainingBolt.impact, emitter.position, Quaternion.identity,
                    trainingWindup, Vector3.one * .55f);
                return;
            }
            chargingEmitter = false;
            trainingTime = Time.time + trainingInterval;
            var heading = (transform.position + Vector3.up * .9f - emitter.position).normalized;
            SpawnProjectile(trainingBolt, emitter.position, heading, emitter.root);
        }

        private void ResetTraining()
        {
            novaReady = spearReady = dodgeReady = 0;
            DodgePlaying = false;
            GetComponent<LumenariDashPresentation>()?.ResetVisuals();
            chargingEmitter = false;
            trainingEnabled = trainingEnabledOnStart;
            trainingTime = Time.time + trainingInterval;
            playerHealth.ResetHealth();
            for (int i = 0; i < props.Length; i++)
            {
                props[i].linearVelocity = Vector3.zero;
                props[i].angularVelocity = Vector3.zero;
                props[i].position = propPositions[i];
                props[i].rotation = propRotations[i];
            }
        }

        public void CancelMovementAction()
        {
            DodgePlaying = false;
            GetComponent<LumenariDashPresentation>()?.ResetVisuals();
            playerHealth.ClearProtection();
            Interrupt();
        }

        private static AudioClip Synthesize(string label, float frequency, float duration, float noise)
        {
            const int sampleRate = 22050;
            var values = new float[Mathf.CeilToInt(duration * sampleRate)];
            var rng = new System.Random(71);
            float phase = 0;
            for (int i = 0; i < values.Length; i++)
            {
                float t = (float)i / values.Length;
                phase += 2f * Mathf.PI * frequency * (1f - .42f * t) / sampleRate;
                values[i] = (Mathf.Sin(phase) + .28f * Mathf.Sin(2.14f * phase) +
                    noise * (2f * (float)rng.NextDouble() - 1f)) * Mathf.Sin(Mathf.PI * Mathf.Pow(t, .42f)) * .24f;
            }
            var clip = AudioClip.Create(label, values.Length, 1, sampleRate, false);
            clip.SetData(values, 0);
            return clip;
        }

        private void Sound(AudioClip clip, Vector3 point, float pitch)
        {
            var source = new GameObject(clip.name).AddComponent<AudioSource>();
            source.transform.SetParent(transient, false);
            source.transform.position = point;
            source.spatialBlend = 1;
            source.maxDistance = 21;
            source.pitch = pitch;
            source.volume = .34f;
            source.PlayOneShot(clip);
            Destroy(source.gameObject, .5f);
        }

        private void PlayCast(Vector3 point, float tone) => Sound(castSound, point, tone / 470f);
        internal void PlayEnemyCharge(Vector3 point) => Sound(castSound, point, .45f);
        internal void PlayEnemyRelease(Vector3 point) => Sound(impactSound, point, 1.3f);
        internal void PlayImpact(Vector3 point) => Sound(impactSound, point, 1);
    }
}
