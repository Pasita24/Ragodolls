using UnityEngine;

namespace LumenariArena
{
    [DefaultExecutionOrder(85)]
    public sealed class LumenariMotionReview : MonoBehaviour
    {
        private static readonly int FastBlend = Animator.StringToHash("FastFlightBlend");
        private static readonly int TurnLeft = Animator.StringToHash("Turn In Place.TurnLeft");
        private static readonly int TurnRight = Animator.StringToHash("Turn In Place.TurnRight");

        [SerializeField] private Animator animator;
        [SerializeField] private LumenariCombat combat;
        [SerializeField] private Transform chest, staffGrip, spellOrigin;
        [SerializeField, Min(.01f)] private float fastEntry = .24f, fastExit = .29f;
        [SerializeField, Min(0f)] private float fastSpeedThreshold = 7.2f;
        [SerializeField, Range(45, 75)] private float maximumFlightInclination = 65f;
        [SerializeField, Range(0, 1)] private float directionInfluence = .72f;
        [SerializeField, Range(25, 100)] private float turnThreshold = 53f;
        [SerializeField, Range(0, 70)] private float aimCorrectionLimit = 54f;
        private int turnLayer;
        private float turnTime, turnWeight, turnHeading, fastBlend, aimWeight, spearAimWeight;
        private bool airbornePose;
        private bool turning;
        private Quaternion animatedChest, appliedChest;
        private bool aimed;

        public void Configure(Animator rig, LumenariCombat spells, Transform torso, Transform grip, Transform origin)
        {
            animator = rig;
            combat = spells;
            chest = torso;
            staffGrip = grip;
            spellOrigin = origin;
        }

        private void Awake() => turnLayer = animator.GetLayerIndex("Turn In Place");
        private void OnEnable() => combat.CombatReset += ResetPose;
        private void OnDisable()
        {
            combat.CombatReset -= ResetPose;
            RestoreAim();
        }

        internal void ResetPose()
        {
            turnTime = turnWeight = fastBlend = aimWeight = spearAimWeight = 0f;
            turning = false;
            RestoreAim();
            animator.SetFloat(FastBlend, 0f);
            if (turnLayer >= 0)
                animator.SetLayerWeight(turnLayer, 0f);
        }

        public float Face(float cameraYaw, Vector3 velocity, bool ground, bool air, bool sprint, bool canTurn, float dt)
        {
            Vector3 planar = Vector3.ProjectOnPlane(velocity, Vector3.up);
            float current = transform.eulerAngles.y;
            airbornePose = air;
            bool bolt = combat.VisualCast == 1;
            bool idle = ground && canTurn && !combat.IsCasting && !combat.DodgePlaying && planar.sqrMagnitude < .045f;
            if (!idle)
                turning = false;
            if (turnLayer >= 0)
            {
                if (idle && !turning && turnWeight < .05f && Mathf.Abs(Mathf.DeltaAngle(current, cameraYaw)) >= turnThreshold)
                {
                    float step = Mathf.Clamp(Mathf.DeltaAngle(current, cameraYaw), -90f, 90f);
                    turnHeading = current + step;
                    turnTime = 0f;
                    turning = true;
                    animator.Play(step > 0f ? TurnRight : TurnLeft, turnLayer, 0f);
                }

                if (turning)
                {
                    turnTime += dt;
                    turning = turnTime < .54f;
                }
                turnWeight = Mathf.MoveTowards(turnWeight, turning ? 1f : 0f, dt * (turning ? 15f : 8f));
                animator.SetLayerWeight(turnLayer, turnWeight);
            }

            if ((bolt || combat.UsesSpearPose) && combat.TryGetAimPoint(out var point))
            {
                var aim = Vector3.ProjectOnPlane(point - staffGrip.position, Vector3.up);
                if (aim.sqrMagnitude > .16f)
                    return Heading(aim);
            }
            if (air && sprint && planar.sqrMagnitude > fastSpeedThreshold * fastSpeedThreshold * .45f && !combat.IsCasting)
                return Mathf.LerpAngle(cameraYaw, Heading(planar), directionInfluence);
            if (turning)
                return turnHeading;
            // Los ciclos terrestres solo tienen avance. R2B añadirá pasos direccionales.
            if (ground && planar.sqrMagnitude > .045f)
                return Heading(planar);
            return cameraYaw;
        }

        public void PresentFast(bool fastRequested, Vector3 localVelocity, float dt, ref float pitch, ref float bank)
        {
            float target = fastRequested && !combat.DodgePlaying
                ? Mathf.InverseLerp(fastSpeedThreshold, fastSpeedThreshold + 2.4f, localVelocity.magnitude) : 0f;
            if (combat.IsCasting)
                target *= .45f;
            fastBlend = Mathf.MoveTowards(fastBlend, target, dt / (target > fastBlend ? fastEntry : fastExit));
            animator.SetFloat(FastBlend, fastBlend);
            // El clip ya incluye aproximadamente 54 grados de inclinación, repartidos por el torso.
            float trajectory = Mathf.Atan2(-localVelocity.y, Mathf.Max(.05f, new Vector2(localVelocity.x, localVelocity.z).magnitude)) * Mathf.Rad2Deg;
            float compactPitch = Mathf.Clamp(54f + trajectory * directionInfluence, 20f, maximumFlightInclination) - 54f;
            pitch = Mathf.Lerp(pitch, compactPitch, fastBlend);
            bank *= 1f - .72f * fastBlend;
        }

        private void Update() => RestoreAim();

        private void LateUpdate()
        {
            if (combat.UsesSpearPose)
            {
                PresentSpearAim();
                return;
            }
            spearAimWeight = 0f;
            float phase = combat.VisualCast == 1 ? combat.VisualCastPhase : 0f;
            float timing = Mathf.InverseLerp(.28f, .50f, phase) * (1f - Mathf.InverseLerp(.65f, .93f, phase));
            aimWeight = Mathf.MoveTowards(aimWeight, timing, Time.deltaTime * 20f);
            if (aimWeight < .001f || !combat.TryGetAimPoint(out var point))
                return;

            var ray = spellOrigin.position - staffGrip.position;
            var direction = point - spellOrigin.position;
            if (ray.sqrMagnitude < .0001f || direction.sqrMagnitude < .0001f)
                return;
            animatedChest = chest.localRotation;
            var correction = Quaternion.FromToRotation(ray, direction);
            chest.rotation = Quaternion.RotateTowards(Quaternion.identity, correction, aimCorrectionLimit * aimWeight) * chest.rotation;
            appliedChest = chest.localRotation;
            aimed = true;
        }

        private void PresentSpearAim()
        {
            float phase = combat.VisualCastPhase;
            float target = Mathf.InverseLerp(.23f, .46f, phase) * (1f - Mathf.InverseLerp(.58f, .90f, phase));
            spearAimWeight = Mathf.MoveTowards(spearAimWeight, target, Time.deltaTime * 18f);
            if (spearAimWeight < .001f || !combat.TryGetAimPoint(out var point))
                return;

            animatedChest = chest.localRotation;
            Quaternion initial = chest.rotation;
            // Both clavicles and wrists inherit this motion from the same torso.
            for (int step = 0; step < 2; step++)
            {
                Vector3 shaft = spellOrigin.position - staffGrip.position;
                Vector3 goal = point - spellOrigin.position;
                if (shaft.sqrMagnitude < .001f || goal.sqrMagnitude < .001f)
                    break;
                Quaternion correction = Quaternion.FromToRotation(shaft, goal) * chest.rotation;
                chest.rotation = Quaternion.RotateTowards(initial, correction, 67f * spearAimWeight);
            }
            if (airbornePose)
            {
                float recoil = Mathf.InverseLerp(.59f, .67f, phase) * (1f - Mathf.InverseLerp(.68f, .91f, phase));
                chest.rotation = Quaternion.AngleAxis(-7f * recoil, transform.right) * chest.rotation;
            }
            appliedChest = chest.localRotation;
            aimed = true;
        }

        private void RestoreAim()
        {
            if (aimed && Quaternion.Angle(chest.localRotation, appliedChest) < .05f)
                chest.localRotation = animatedChest;
            aimed = false;
        }

        private static float Heading(Vector3 direction) => Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
    }
}
