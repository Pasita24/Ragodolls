using UnityEngine;

namespace LumenariArena
{
    [DefaultExecutionOrder(100)]
    public sealed partial class LumenariCombat : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform spellOrigin;
        [SerializeField] private ParticleSystem charge;
        [SerializeField] private SpellDefinition iceBolt;
        [SerializeField] private RagdollTarget[] targets;
        [SerializeField] private LayerMask hitMask = Physics.DefaultRaycastLayers;
        [SerializeField, Min(5)] private float aimDistance = 80f;

        private static readonly int CastRate = Animator.StringToHash("CombatCastRate");
        private static readonly int CastPose = Animator.StringToHash("Combat Action.Cast");
        [SerializeField] private Camera view;
        private Transform transient;
        private SpellDefinition active;
        private float releaseAt, endAt, iceReady, layerWeight;
        private bool released;
        private int actionLayer;
        public bool IsCasting => active;
        public bool InWindup => active && !released;
        public float MovementScale => InWindup ? active.movement : 1f;
        public Vector3 LastOrigin { get; private set; }
        public Vector3 LastDirection { get; private set; }
        public int Releases { get; private set; }
        public event System.Action CombatReset;

        public void UseEnemyEncounter()
        {
            targets = System.Array.Empty<RagdollTarget>();
            emitter = null;
            trainingEnabledOnStart = false;
        }

        public void Configure(Animator rig, Transform origin, ParticleSystem chargeEffect,
            Camera camera, SpellDefinition bolt, RagdollTarget[] trainingTargets)
        {
            animator = rig; spellOrigin = origin; charge = chargeEffect; view = camera;
            iceBolt = bolt; targets = trainingTargets;
        }

        private void Awake()
        {
            actionLayer = animator.GetLayerIndex("Combat Action");
            var runtime = new GameObject("Active Combat Effects");
            transient = runtime.transform;
            transient.SetParent(transform.root.parent, false);
            InitializeTraining();
        }

        private Camera AimCamera => view ? view : Camera.main;

        private void OnDestroy()
        {
            if (transient)
                Destroy(transient.gameObject);
            if (castSound)
                Destroy(castSound);
            if (impactSound)
                Destroy(impactSound);
        }

        public bool TryIceBolt() => !DodgePlaying && TryCast(iceBolt, ref iceReady);

        private bool TryCast(SpellDefinition spell, ref float readyAt)
        {
            if (!spell || active || Time.time < readyAt)
                return false;

            active = spell;
            readyAt = Time.time + spell.cooldown;
            releaseAt = Time.time + spell.castTime;
            endAt = releaseAt + spell.recovery;
            released = false;
            var main = charge.main;
            main.startSizeMultiplier = spell == iceBolt ? .055f : .095f;
            charge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            charge.Play(true);
            if (actionLayer >= 0)
            {
                animator.SetFloat(CastRate, .55f / spell.castTime);
                animator.Play(CastPose, actionLayer, 0);
            }
            return true;
        }

        private void LateUpdate()
        {
            TickTraining();
            if (active && !released && Time.time >= releaseAt)
            {
                released = true;
                Releases++;
                charge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                Release(active);
            }

            if (active && released && Time.time >= endAt)
                active = null;

            float desiredWeight = active || DodgePlaying ? 1f : 0f;
            layerWeight = Mathf.MoveTowards(layerWeight, desiredWeight, Time.deltaTime * 13f);
            if (actionLayer >= 0)
                animator.SetLayerWeight(actionLayer, layerWeight);
        }

        private void Release(SpellDefinition spell)
        {
            if (spell == frostNova)
            {
                Explode(spell);
                return;
            }

            var camera = AimCamera;
            Vector3 cameraPosition = camera.transform.position;
            Vector3 forward = camera.transform.forward;
            Vector3 target = MagicProjectile.Sweep(cameraPosition, 0, forward, aimDistance, hitMask, transform, out var hit)
                ? hit.point : cameraPosition + forward * aimDistance;
            LastOrigin = spellOrigin.position;
            Vector3 delta = target - LastOrigin;
            LastDirection = delta.sqrMagnitude > .001f ? delta.normalized : forward;
            // También detecta una pared si la animación deja el cristal del otro lado.
            Vector3 hand = spellOrigin.position - grip.position;
            if (MagicProjectile.Sweep(grip.position, spell.radius, hand.normalized, hand.magnitude, hitMask,
                transform, out var blocked))
            {
                LastOrigin = blocked.point - hand.normalized * (.02f + spell.radius);
                SpawnProjectile(spell, LastOrigin, hand.normalized, transform);
            }
            else
                SpawnProjectile(spell, LastOrigin, LastDirection, transform);
            PlayCast(LastOrigin, spell == iceBolt ? 470f : 240f);
        }

        [SerializeField] private Transform grip;
        public void SetGrip(Transform staffGrip) => grip = staffGrip;

        internal void SpawnProjectile(SpellDefinition spell, Vector3 position, Vector3 heading, Transform owner,
            float? damageOverride = null, float? speedOverride = null)
        {
            var effect = Instantiate(spell.visual, position, Quaternion.LookRotation(heading), transient);
            effect.transform.localScale = spell.visualScale;
            var main = effect.main;
            main.startLifetime = spell.lifetime;
            var size = effect.sizeOverLifetime;
            size.enabled = false;
            for (int i = 0; i < effect.transform.childCount; i++)
            {
                var trail = effect.transform.GetChild(i).GetComponent<ParticleSystem>();
                if (!trail)
                    continue;
                var trailMain = trail.main;
                trailMain.loop = true;
            }
            var projectile = effect.gameObject.AddComponent<MagicProjectile>();
            projectile.Launch(spell, owner, this, heading, hitMask, damageOverride, speedOverride);
            effect.Play(true);
            projectile.CheckSpawn();
        }

        internal ParticleSystem ShowEffect(ParticleSystem prefab, Vector3 position, Quaternion rotation, float lifetime, Vector3 scale)
        {
            if (!prefab)
                return null;
            var effect = Instantiate(prefab, position, rotation, transient);
            effect.transform.localScale = scale;
            effect.Play(true);
            Destroy(effect.gameObject, lifetime);
            return effect;
        }

        internal void ClearHostileProjectiles()
        {
            foreach (var projectile in transient.GetComponentsInChildren<MagicProjectile>())
            {
                if (projectile.SourceTeam != CombatTeam.Enemy)
                    continue;
                projectile.gameObject.SetActive(false);
                Destroy(projectile.gameObject);
            }
        }

        public void Interrupt()
        {
            active = null;
            released = false;
            charge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void ResetCombat()
        {
            Interrupt();
            iceReady = 0;
            Releases = 0;
            layerWeight = 0;
            ResetTraining();
            if (actionLayer >= 0)
                animator.SetLayerWeight(actionLayer, 0);
            for (int i = transient.childCount - 1; i >= 0; i--)
            {
                var child = transient.GetChild(i).gameObject;
                child.SetActive(false);
                Destroy(child);
            }
            foreach (var target in targets)
                target.ResetTarget();
            CombatReset?.Invoke();
            Physics.SyncTransforms();
        }
    }
}
