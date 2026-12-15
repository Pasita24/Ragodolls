using UnityEngine;

namespace LumenariArena
{
    [DefaultExecutionOrder(150)]
    public sealed class LumenariCapeMotion : MonoBehaviour
    {
        [SerializeField] private LumenariPlayerController motor;
        [SerializeField] private LumenariCombat combat;
        [SerializeField] private Transform[] capeBones;
        [SerializeField] private bool procedural = true;
        [SerializeField] private bool sustainedDrag = true;
        [SerializeField] private bool residualMotion = true;
        [SerializeField, Range(0, 1.6f)] private float windDrag = 1.21f;
        [SerializeField, Range(0, .06f)] private float accelerationInfluence = .021f;
        [SerializeField, Range(0, .004f)] private float turnInfluence = .0013f;
        [SerializeField, Range(0, 2f)] private float verticalInfluence = .9f;
        [SerializeField, Range(.1f, 1.2f)] private float stylizedGravity = .34f;
        [SerializeField, Range(0, 1f)] private float rootInfluence = .25f;
        [SerializeField, Range(0, 1.25f)] private float tipInfluence = 1f;
        [SerializeField, Range(20, 180)] private float stiffness = 87f;
        [SerializeField, Range(5, 30)] private float damping = 14f;
        [SerializeField, Range(0, .12f)] private float segmentDelay = .043f;
        [SerializeField, Range(5, 55)] private float maximumBendAngle = 45f;

        [SerializeField, Min(0f)] private float spearRecoilStrength=1.30f;
        [SerializeField, Min(.01f)] private float spearRecoilDuration=.31f;
        [SerializeField, Min(.1f)] private float spearRecoilDamping=2.4f;
        private GlacialSpearVfx spearVfx;
        private Vector3 spearRecoilWorld;
        private float spearReleasedAt;
        public float SpearRecoilWeight { get; private set; }

        private Vector3 previousVelocity;
        private float previousYaw, impact, castDrag;
        private LumenariPlayerController.MovementMode lastMode;
        private bool wasWindup, applied;
        private Quaternion[] animatedWorld, before, after;
        private Vector3[] tangents, angles, rates, inputs;
        public bool Procedural { get => procedural; set => procedural = value; }
        public float MaxAppliedAngle { get; private set; }
        public Vector3 TipOffsetLocal { get; private set; }

        public void Configure(LumenariPlayerController player, LumenariCombat spells, Transform[] bones)
        {
            motor = player; combat = spells; capeBones = bones;
        }

        private LumenariFastFlightVfx fastFlightVfx;

        private void Start() => fastFlightVfx = motor ? motor.GetComponentInChildren<LumenariFastFlightVfx>(true) : null;

        private void Awake()
        {
            int count = capeBones.Length;
            animatedWorld = new Quaternion[count]; before = new Quaternion[count]; after = new Quaternion[count];
            tangents = new Vector3[count]; angles = new Vector3[count]; rates = new Vector3[count]; inputs = new Vector3[count];
            previousYaw = transform.eulerAngles.y;
        }

        private void OnEnable()
        {
            combat.CombatReset+=ResetMotion;
            spearVfx=GetComponent<GlacialSpearVfx>();
            if(spearVfx) spearVfx.CinematicReleaseDirection+=RecoilFromSpear;
        }

        private void RecoilFromSpear(Vector3 heading)
        {
            spearRecoilWorld=-heading;
            spearReleasedAt=Time.time;
            SpearRecoilWeight=1;
        }
        private void OnDisable()
        {
            combat.CombatReset -= ResetMotion;
            if(spearVfx) spearVfx.CinematicReleaseDirection-=RecoilFromSpear;
            ResetMotion();
        }

        private void Update() => RestoreAnimatedPose();

        private void RestoreAnimatedPose()
        {
            if (!applied)
                return;
            for (int i = 0; i < capeBones.Length; i++)
                if (Quaternion.Angle(capeBones[i].localRotation, after[i]) < .08f)
                    capeBones[i].localRotation = before[i];
            applied = false;
            MaxAppliedAngle = 0;
            TipOffsetLocal = Vector3.zero;
        }

        private void ResetMotion()
        {
            RestoreAnimatedPose();
            if (angles == null)
                return;
            System.Array.Clear(angles, 0, angles.Length);
            System.Array.Clear(rates, 0, rates.Length);
            System.Array.Clear(inputs, 0, inputs.Length);
            previousVelocity = motor.ActualVelocity;
            previousYaw = transform.eulerAngles.y;
            castDrag = impact = 0;
            SpearRecoilWeight=0;
            wasWindup = false;
            lastMode = motor.Mode;
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (dt <= 0)
                return;

            Vector3 velocity = motor.ActualVelocity;
            Vector3 local = transform.InverseTransformDirection(velocity);
            Vector3 acceleration = transform.InverseTransformDirection((velocity - previousVelocity) / dt);
            float yaw = transform.eulerAngles.y;
            float turn = Mathf.Clamp(Mathf.DeltaAngle(previousYaw, yaw) / dt, -450, 450);
            var mode = motor.Mode;
            if (mode == LumenariPlayerController.MovementMode.Grounded &&
                (lastMode == LumenariPlayerController.MovementMode.FastDescent || lastMode == LumenariPlayerController.MovementMode.Landing))
                impact = lastMode == LumenariPlayerController.MovementMode.FastDescent ? .44f : .24f;
            if (wasWindup && !combat.InWindup && combat.IsCasting && SpearRecoilWeight<=0)
                castDrag = .46f;

            wasWindup = combat.InWindup;
            lastMode = mode;
            previousVelocity = velocity;
            previousYaw = yaw;
            impact = Mathf.MoveTowards(impact, 0, dt * 1.65f);
            castDrag = Mathf.MoveTowards(castDrag, 0, dt * 1.55f);
            if (!procedural || mode == LumenariPlayerController.MovementMode.Dead)
                return;

            Vector3 wind = sustainedDrag ? SustainedWind(local, mode) : Vector3.zero;
            Vector3 inertia = residualMotion ? -Vector3.ClampMagnitude(acceleration, 32f) * accelerationInfluence : Vector3.zero;
            if (residualMotion)
            {
                inertia.x -= turn * turnInfluence;
                var dash = combat.GetComponent<LumenariDashPresentation>();
                inertia.z -= impact + castDrag;
                if (dash && dash.UsesV2)
                    inertia += transform.InverseTransformDirection(dash.CapeFlow);
                else if (combat.DodgePlaying)
                    inertia.z -= .35f;
            }
            // Un empuje frontal pequeño expresa el retroceso sin llevar el faldón al torso.
            float recoilTime=(Time.time-spearReleasedAt)/spearRecoilDuration;
            if(SpearRecoilWeight>0)
                SpearRecoilWeight=Mathf.Pow(Mathf.Clamp01(1-recoilTime),spearRecoilDamping);
            Vector3 spearFlow=residualMotion ? transform.InverseTransformDirection(spearRecoilWorld) *
                (spearRecoilStrength*SpearRecoilWeight) : Vector3.zero;
            var flow = wind + inertia + spearFlow;
            if (sustainedDrag && fastFlightVfx) flow += transform.InverseTransformDirection(fastFlightVfx.CapeFlow);
            flow.z = Mathf.Min(.19f, flow.z);
            float strength = Mathf.Clamp01(flow.magnitude * 1.4f);
            flow.y -= stylizedGravity * strength;
            var centralTip = capeBones[11];
            var tipExtension = (centralTip.position - capeBones[10].position) * .85f;
            Vector3 tipLocal = centralTip.InverseTransformDirection(tipExtension);
            Vector3 beforeHem = centralTip.position + tipExtension;
            for (int i = 0; i < capeBones.Length; i++)
            {
                var bone = capeBones[i];
                animatedWorld[i] = bone.rotation;
                before[i] = bone.localRotation;
                tangents[i] = (i % 4 < 3 ? capeBones[i + 1].position - bone.position :
                    bone.position - capeBones[i - 1].position).normalized;
            }

            for (int i = 0; i < capeBones.Length; i++)
            {
                float link = (i % 4) / 3f;
                float influence = Mathf.Lerp(rootInfluence, tipInfluence, link);
                float cross = Mathf.Abs(i / 4 - 2) * .047f;
                Vector3 windWorld = transform.TransformDirection(flow * influence * (1f - cross));
                Vector3 tangent = tangents[i];
                Vector3 target = tangent + windWorld;
                // Mantiene una componente descendente para que la elevación no invierta la tela.
                float up = Vector3.Dot(target, transform.up);
                if (strength > .001f && up > -.12f)
                    target -= transform.up * (up + .12f);
                var bend = Quaternion.FromToRotation(tangent, target);
                bend.ToAngleAxis(out float degrees, out var axis);
                var desired = degrees < .001f ? Vector3.zero :
                    transform.InverseTransformDirection(axis) * Mathf.Min(degrees, maximumBendAngle);
                Step(i, desired, link, dt);
                var offset = angles[i];
                float magnitude = offset.magnitude;
                MaxAppliedAngle = Mathf.Max(MaxAppliedAngle, magnitude);
                var worldBend = magnitude > .001f
                    ? Quaternion.AngleAxis(magnitude, transform.TransformDirection(offset / magnitude))
                    : Quaternion.identity;
                // Cada objetivo parte de la rotación mundial animada. El hijo no hereda dos veces el giro procedural.
                capeBones[i].rotation = worldBend * animatedWorld[i];
                after[i] = capeBones[i].localRotation;
            }
            TipOffsetLocal = transform.InverseTransformDirection(centralTip.position +
                centralTip.TransformDirection(tipLocal) - beforeHem);
            applied = true;
        }

        private Vector3 SustainedWind(Vector3 velocity, LumenariPlayerController.MovementMode mode)
        {
            float down = Mathf.Max(0, -velocity.y) / 11f;
            float up = Mathf.Max(0, velocity.y) / 6f;
            float lateral = -velocity.x / 7f;
            float rear = -velocity.z / (velocity.z >= 0 ? 5.5f : 34f);
            rear -= down * (mode == LumenariPlayerController.MovementMode.FastDescent ? .92f : .49f) * verticalInfluence;
            return new Vector3(lateral * windDrag, (down * .8f - up * .68f) * verticalInfluence, rear * windDrag);
        }

        private void Step(int index, Vector3 desired, float link, float dt)
        {
            if (!residualMotion)
            {
                angles[index] = inputs[index] = desired;
                rates[index] = Vector3.zero;
                return;
            }

            float delay = Mathf.Max(.006f, segmentDelay * Mathf.Lerp(.50f, 3.2f, link));
            inputs[index] = Vector3.Lerp(inputs[index], desired, 1f - Mathf.Exp(-dt / delay));
            int steps = Mathf.Max(1, Mathf.CeilToInt(dt / .012f));
            float step = dt / steps;
            for (int sub = 0; sub < steps; sub++)
            {
                rates[index] += ((inputs[index] - angles[index]) * stiffness - rates[index] * damping) * step;
                angles[index] = Vector3.ClampMagnitude(angles[index] + rates[index] * step, maximumBendAngle);
            }
        }
    }
}
