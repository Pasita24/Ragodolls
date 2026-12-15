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
        private IceBoltVfx iceBoltVfx;
        private GlacialSpearVfx glacialSpearVfx;
        private FrostNovaVfx novaVfx;
        private SpellDefinition active;
        private float releaseAt, endAt, iceReady, layerWeight;
        private bool released;
        private static readonly int NovaPhase = Animator.StringToHash("NovaVisualPhase");
        private static readonly int NovaPose = Animator.StringToHash("Frost Nova Body.PlantStaff");
        private int actionLayer, novaLayer;
        private float novaWeight;
        private static readonly int SpearPhase = Animator.StringToHash("SpearVisualPhase");
        private static readonly int SpearPose = Animator.StringToHash("Glacial Spear.Cast");
        private static readonly int SpearSupport = Animator.StringToHash("Glacial Spear Support.Brace");
        private int spearLayer, spearSupportLayer;
        private float spearWeight, spearSupportWeight;
        private LumenariPlayerController spearMotor;
        internal bool UsesSpearPose => spearLayer >= 0 && active && active == glacialSpear;
        private bool UsesNovaBody => novaLayer >= 0 && active && active == frostNova;
        public bool IsCasting => active;
        public int VisualCast => !active ? 0 : active == frostNova ? 2 : active == glacialSpear ? 3 : 1;
        public float VisualCastPhase => !active ? 0 : !released ?
            .55f * Mathf.Clamp01(1f - (releaseAt - Time.time) / active.castTime) :
            .55f + .45f * Mathf.Clamp01((Time.time - releaseAt) / Mathf.Max(.01f, active.recovery));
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
            novaLayer = animator.GetLayerIndex("Frost Nova Body");
            spearLayer = animator.GetLayerIndex("Glacial Spear");
            spearSupportLayer = animator.GetLayerIndex("Glacial Spear Support");
            spearMotor = GetComponent<LumenariPlayerController>();
            var runtime = new GameObject("Active Combat Effects");
            transient = runtime.transform;
            transient.SetParent(transform.root.parent, false);
            iceBoltVfx = GetComponent<IceBoltVfx>();
            glacialSpearVfx = GetComponent<GlacialSpearVfx>();
            novaVfx=GetComponent<FrostNovaVfx>();
            InitializeTraining();
        }

        [SerializeField] private LumenariLockOn lockOn;
        public void SetLockOn(LumenariLockOn targetLock) => lockOn = targetLock;

        [SerializeField] private Transform iceBoltChargeGem;
        public void SetIceBoltChargeGem(Transform gem) => iceBoltChargeGem = gem;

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
            if (UsesLayeredIceBolt(spell))
                iceBoltVfx.Begin(spellOrigin);
            else if (spell==frostNova && novaVfx && novaVfx.UsesNovaV2)
                novaVfx.Begin(spellOrigin);
            else if (UsesFrozenSpear(spell))
                glacialSpearVfx.Begin(spellOrigin);
            else
                charge.Play(true);
            if (UsesNovaBody)
            {
                animator.SetFloat(NovaPhase, 0f);
                animator.Play(NovaPose, novaLayer, 0f);
            }
            else if (UsesSpearPose)
            {
                animator.SetFloat(SpearPhase, 0f);
                animator.Play(SpearPose, spearLayer, 0f);
                if (spearSupportLayer >= 0)
                    animator.Play(SpearSupport, spearSupportLayer, 0f);
            }
            else if (actionLayer >= 0)
            {
                animator.SetFloat(CastRate, .55f / spell.castTime);
                int polished = Animator.StringToHash(VisualCast == 2 ? "Combat Action.NovaPolish" :
                    VisualCast == 3 ? "Combat Action.SpearPolish" : "Combat Action.BoltPolish");
                animator.Play(animator.HasState(actionLayer, polished) ? polished : CastPose, actionLayer, 0);
            }
            return true;
        }

        private void Update()
        {
            PresentSpear();
            if (novaLayer < 0)
                return;

            // Evaluado antes del Animator; en el primer frame de emisión la pose está en .55.
            if (UsesNovaBody)
                animator.SetFloat(NovaPhase, VisualCastPhase);
            float phase = UsesNovaBody ? VisualCastPhase : 0f;
            float target = UsesNovaBody ? 1f - Mathf.InverseLerp(.90f, 1f, phase) : 0f;
            novaWeight = Mathf.MoveTowards(novaWeight, target, Time.deltaTime * 23f);
            animator.SetLayerWeight(novaLayer, novaWeight);
        }

        private void PresentSpear()
        {
            if (spearLayer < 0)
                return;

            float phase = UsesSpearPose ? VisualCastPhase : 0f;
            if (UsesSpearPose)
                animator.SetFloat(SpearPhase, phase);
            float target = UsesSpearPose ? 1f - Mathf.InverseLerp(.89f, 1f, phase) : 0f;
            spearWeight = Mathf.MoveTowards(spearWeight, target, Time.deltaTime * 22f);
            animator.SetLayerWeight(spearLayer, spearWeight);
            if (spearSupportLayer < 0)
                return;

            bool braced = spearMotor && spearMotor.IsGrounded &&
                spearMotor.Mode == LumenariPlayerController.MovementMode.Grounded;
            float support = braced ? spearWeight : 0f;
            spearSupportWeight = Mathf.MoveTowards(spearSupportWeight, support, Time.deltaTime * 14f);
            animator.SetLayerWeight(spearSupportLayer, spearSupportWeight);
        }

        private void LateUpdate()
        {
            TickTraining();
            if (active && active == frostNova && !released && !NovaGroundAllowed)
            {
                novaReady = 0;
                Interrupt();
            }
            if (active && !released && Time.time >= releaseAt)
            {
                released = true;
                Releases++;
                charge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (iceBoltVfx)
                    iceBoltVfx.StopCharge();
                if (glacialSpearVfx)
                    glacialSpearVfx.StopCharge();
                if(novaVfx)novaVfx.Stop();
                Release(active);
            }

            if (active && released && Time.time >= endAt)
                active = null;

            if(InWindup && active==frostNova && novaVfx)novaVfx.Progress(VisualCastPhase/.55f);
            if (InWindup && UsesLayeredIceBolt(active))
                iceBoltVfx.SetFormation(VisualCastPhase);
            if (InWindup && UsesFrozenSpear(active))
                glacialSpearVfx.Progress(VisualCastPhase);

            if (iceBoltChargeGem)
            {
                float formation = Mathf.InverseLerp(.13f, .55f, VisualCastPhase);
                bool forming = InWindup && active == iceBolt && formation > 0f && !UsesLayeredIceBolt(active);
                iceBoltChargeGem.gameObject.SetActive(forming);
                if (forming)
                    iceBoltChargeGem.localScale = Vector3.one * Mathf.SmoothStep(.055f, .28f, formation);
            }
            float desiredWeight = (active && !UsesNovaBody && !UsesSpearPose) || DodgePlaying ? 1f : 0f;
            layerWeight = Mathf.MoveTowards(layerWeight, desiredWeight, Time.deltaTime * 13f);
            if (actionLayer >= 0)
                animator.SetLayerWeight(actionLayer, layerWeight);
        }

        public bool TryGetAimPoint(out Vector3 target)
        {
            if (lockOn && lockOn.TryGetTarget(out var aim))
            {
                target = aim.position;
                return true;
            }
            var camera = AimCamera;
            if (!camera)
            {
                target = Vector3.zero;
                return false;
            }
            Vector3 position = camera.transform.position;
            Vector3 forward = camera.transform.forward;
            target = MagicProjectile.Sweep(position, 0, forward, aimDistance, hitMask, transform, out var hit)
                ? hit.point : position + forward * aimDistance;
            return true;
        }

        private void Release(SpellDefinition spell)
        {
            if (spell == frostNova)
            {
                Explode(spell);
                return;
            }

            TryGetAimPoint(out Vector3 target);
            Vector3 forward = AimCamera.transform.forward;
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
            if (!UsesFrozenSpear(spell))
                PlayCast(LastOrigin, spell == iceBolt ? 470f : 240f);
        }

        [SerializeField] private Transform grip;
        public void SetGrip(Transform staffGrip) => grip = staffGrip;

        private bool UsesLayeredIceBolt(SpellDefinition spell) =>
            spell == iceBolt && iceBoltVfx && iceBoltVfx.UsesLayeredEffects;

        private bool UsesFrozenSpear(SpellDefinition spell) =>
            spell == glacialSpear && glacialSpearVfx && glacialSpearVfx.UsesFrozenBeam;

        internal void ShowProjectileImpact(SpellDefinition spell, Collider surface, Vector3 point, Vector3 normal,
            bool layered, GlacialSpearBeamVfx frozenBeam)
        {
            if (frozenBeam && glacialSpearVfx)
            {
                glacialSpearVfx.Impact(transient, surface, point, normal, frozenBeam.Cinematic,frozenBeam.HasAccelerationWaves,frozenBeam.CinematicDetonation);
                return;
            }

            if (layered && iceBoltVfx)
                iceBoltVfx.Impact(transient, point, normal);
            else
                ShowEffect(spell.impact, point, Quaternion.identity, spell.effectDuration, Vector3.one);
            PlayImpact(point);
        }

        internal void SpawnProjectile(SpellDefinition spell, Vector3 position, Vector3 heading, Transform owner,
            float? damageOverride = null, float? speedOverride = null)
        {
            if (owner == transform && UsesFrozenSpear(spell))
            {
                var beam = glacialSpearVfx.Launch(transient, position, Quaternion.LookRotation(heading));
                var spear = beam.gameObject.AddComponent<MagicProjectile>();
                spear.Launch(spell, owner, this, heading, hitMask, damageOverride, speedOverride);
                spear.CheckSpawn();
                return;
            }

            if (owner == transform && UsesLayeredIceBolt(spell))
            {
                var layered = iceBoltVfx.Travel(transient, position, Quaternion.LookRotation(heading));
                var bolt = layered.gameObject.AddComponent<MagicProjectile>();
                bolt.Launch(spell, owner, this, heading, hitMask, damageOverride, speedOverride);
                bolt.CheckSpawn();
                return;
            }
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
            if (iceBoltVfx)
                iceBoltVfx.StopCharge();
            if (glacialSpearVfx)
                glacialSpearVfx.StopCharge();
            if(novaVfx)novaVfx.Stop();
            if (iceBoltChargeGem)
                iceBoltChargeGem.gameObject.SetActive(false);
            charge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        public void ResetCombat()
        {
            Interrupt();
            iceReady = 0;
            Releases = 0;
            layerWeight = 0;
            novaWeight = 0;
            if (novaLayer >= 0)
            {
                animator.SetLayerWeight(novaLayer, 0);
                animator.SetFloat(NovaPhase, 0);
            }
            spearWeight = spearSupportWeight = 0f;
            if (spearLayer >= 0)
            {
                animator.SetLayerWeight(spearLayer, 0f);
                animator.SetFloat(SpearPhase, 0f);
            }
            if (spearSupportLayer >= 0)
                animator.SetLayerWeight(spearSupportLayer, 0f);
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
