using UnityEngine;

namespace LumenariArena
{
    [DefaultExecutionOrder(50)]
    public sealed class LumenariAnimationPolish : MonoBehaviour
    {
        [SerializeField] private LumenariPlayerController motor;
        [SerializeField] private LumenariCombat combat;
        [SerializeField] private Animator animator;
        [SerializeField] private Renderer face;
        [SerializeField] private int eyeSlot;
        [SerializeField] private Texture atlas;
        private Texture neutral;
        private MaterialPropertyBlock eyes;
        private HealthComponent health;
        private System.Random cadence;
        private float blinkAt, hitUntil, landUntil;
        private LumenariPlayerController.MovementMode prior;
        private static readonly int Pose = Animator.StringToHash("PolishMotion");
        private static readonly int Map = Shader.PropertyToID("_BaseMap");
        private static readonly int Rect = Shader.PropertyToID("_EyeAtlasRect");
        private static readonly int Blink = Shader.PropertyToID("_EyeBlink");
        // Attack material node Vector Math.020, convertido de escala a cierre.
        private static readonly AnimationCurve AttackBlink = new AnimationCurve(
            new Keyframe(61,0), new Keyframe(63,.2f), new Keyframe(64,.8f), new Keyframe(65,.965f),
            new Keyframe(66,.87f), new Keyframe(67,.46f), new Keyframe(70,0));
        public float EyeClosure { get; private set; }
        public int CurrentEyeCell { get; private set; } = -1;

        public void Configure(LumenariPlayerController player, LumenariCombat spells, Animator rig,
            Renderer head, int materialSlot, Texture expressions)
        {
            motor = player; combat = spells; animator = rig; face = head; eyeSlot = materialSlot; atlas = expressions;
        }

        private void Awake()
        {
            neutral = face.sharedMaterials[eyeSlot].GetTexture(Map);
            eyes = new MaterialPropertyBlock();
            health = GetComponent<HealthComponent>();
            cadence = new System.Random(614);
            ResetVisuals();
        }

        private void OnEnable()
        {
            combat.CombatReset += ResetVisuals;
            health.Damaged += OnDamage;
        }

        private void OnDisable()
        {
            combat.CombatReset -= ResetVisuals;
            health.Damaged -= OnDamage;
            face.SetPropertyBlock(null, eyeSlot);
        }

        private void ResetVisuals()
        {
            prior = motor.Mode;
            landUntil = hitUntil = 0;
            ScheduleBlink();
            animator.SetInteger(Pose, 0);
        }

        private void ScheduleBlink() => blinkAt = Time.time + 2.8f + (float)cadence.NextDouble() * 2.9f;
        private void OnDamage(DamageInfo hit) => hitUntil = Time.time + .21f;

        private void Update()
        {
            var mode = motor.Mode;
            if (mode == LumenariPlayerController.MovementMode.Grounded &&
                (prior == LumenariPlayerController.MovementMode.Landing || prior == LumenariPlayerController.MovementMode.FastDescent))
                landUntil = Time.time + .38f;
            prior = mode;
            int pose = mode switch
            {
                LumenariPlayerController.MovementMode.Takeoff => 1,
                LumenariPlayerController.MovementMode.FastDescent => 2,
                LumenariPlayerController.MovementMode.Grounded when Time.time < landUntil => 3,
                _ => 0
            };
            animator.SetInteger(Pose, pose);
        }

        private void LateUpdate()
        {
            float elapsed = Time.time - blinkAt;
            float blink = elapsed >= 0 ? Mathf.Sin(Mathf.Clamp01(elapsed / .16f) * Mathf.PI) * .97f : 0;
            if (elapsed > .16f)
                ScheduleBlink();
            int cell = Time.time < hitUntil ? 9 : combat.VisualCast switch
            {
                1 => 6, 2 => 10, 3 => 7,
                _ => motor.ActualVelocity.sqrMagnitude > 73 ? 4 : -1
            };
            if (combat.VisualCast == 1)
            {
                float phase = combat.VisualCastPhase;
                float frame = phase < .55f ? Mathf.Lerp(34,64,phase/.55f) : Mathf.Lerp(64,82,(phase-.55f)/.45f);
                blink = Mathf.Max(blink, AttackBlink.Evaluate(frame));
            }
            if (health.IsDead)
                blink = .96f;
            CurrentEyeCell = cell;
            EyeClosure = blink;
            face.GetPropertyBlock(eyes, eyeSlot);
            eyes.SetTexture(Map, cell < 0 ? neutral : atlas);
            eyes.SetVector(Rect, cell < 0 ? new Vector4(1,1,0,0) : cell == 6 ?
                new Vector4(.1248f,.203f,.0308f,.3964f) :
                new Vector4(.137f, .291f, cell % 6 / 6f + .0148f, (2 - cell / 6) / 3f + .005f));
            eyes.SetFloat(Blink, blink);
            face.SetPropertyBlock(eyes, eyeSlot);
        }
    }
}
