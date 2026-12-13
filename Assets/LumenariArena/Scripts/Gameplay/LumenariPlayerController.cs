using UnityEngine;
using UnityEngine.InputSystem;

namespace LumenariArena
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterController))]
    public sealed partial class LumenariPlayerController : MonoBehaviour
    {
        [SerializeField] private CharacterController controller;
        [SerializeField] private Animator animator;
        [SerializeField] private LumenariAttackPreview attackPreview;
        [SerializeField] private Transform cameraTarget;
        [SerializeField] private LumenariThirdPersonCamera orbitCamera;

        [Header("Ground locomotion")]
        [SerializeField, Min(0)] private float walkSpeed = 2.5f;
        [SerializeField, Min(0)] private float runSpeed = 6f;
        [SerializeField, Min(.01f)] private float acceleration = 18f;
        [SerializeField, Min(.01f)] private float deceleration = 22f;
        [SerializeField, Min(.01f)] private float rotationSmoothTime = .12f;
        [SerializeField, Min(.01f)] private float gravity = 24f;
        [SerializeField] private float fallResetHeight = -7f;
        [SerializeField, Min(.01f)] private float speedDampTime = .10f;

        private static readonly int Speed = Animator.StringToHash("Speed");
        private static readonly int Attack = Animator.StringToHash("Attack");
        private static readonly int IsDead = Animator.StringToHash("IsDead");
        private static readonly int AttackState = Animator.StringToHash("Base Layer.Attack");
        private static readonly int GroundState = Animator.StringToHash("Base Layer.GroundLocomotion");

        [SerializeField] private LumenariMotionReview motionReview;
        public void SetMotionReview(LumenariMotionReview review) => motionReview = review;

        private LumenariLockOn lockOn;
        private InputActionMap input;
        private InputAction move, look, run, attack, aim, die, reset, releaseCursor;
        private Vector3 spawnPosition, requestedVelocity;
        private Quaternion spawnRotation;
        private float verticalVelocity, yawVelocity, attackYaw;
        private bool captured, attacking, attackEntered, dead;

        public float ActualSpeed { get; private set; }
        public bool IsGrounded { get; private set; }

        public void Configure(CharacterController motor, Animator visualAnimator, LumenariAttackPreview visualAttack,
            Transform target)
        {
            controller = motor;
            animator = visualAnimator;
            attackPreview = visualAttack;
            cameraTarget = target;
        }

        public void SetCamera(LumenariThirdPersonCamera camera)
        {
            orbitCamera = camera;
        }

        private void Awake()
        {
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            input = new InputActionMap("Lumenari Ground");
            move = input.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            look = input.AddAction("Look", InputActionType.PassThrough, "<Mouse>/delta");
            run = input.AddAction("Run", InputActionType.Button, "<Keyboard>/leftShift");
            run.AddBinding("<Keyboard>/rightShift");
            attack = input.AddAction("Attack", InputActionType.Button, "<Mouse>/leftButton");
            aim = input.AddAction("Aim", InputActionType.Button, "<Mouse>/rightButton");
            die = input.AddAction("Die", InputActionType.Button, "<Keyboard>/k");
            reset = input.AddAction("Reset", InputActionType.Button, "<Keyboard>/r");
            releaseCursor = input.AddAction("ReleaseCursor", InputActionType.Button, "<Keyboard>/escape");
            lockOn = GetComponent<LumenariLockOn>();
            BindFlight();
            BindCombat();
        }

        private void OnEnable()
        {
            input.Enable();
            SetCursor(true);
        }

        private void Start()
        {
            if (!orbitCamera)
                orbitCamera = Camera.main ? Camera.main.GetComponent<LumenariThirdPersonCamera>() : null;
            if (orbitCamera)
                orbitCamera.Configure(cameraTarget, transform);
            ResetPlayer();
        }

        private void OnDisable()
        {
            input.Disable();
            SetCursor(false);
        }

        private void OnDestroy()
        {
            if (combatHealth)
                combatHealth.Died -= OnCombatDeath;
            input.Dispose();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !Application.isBatchMode)
                SetCursor(false);
        }

        private void Update()
        {
            if (reset.WasPressedThisFrame() || transform.position.y < fallResetHeight)
            {
                ResetPlayer();
                return;
            }

            if (releaseCursor.WasPressedThisFrame())
                SetCursor(false);

            bool attackPressed = attack.WasPressedThisFrame();
            if (!captured && attackPressed)
            {
                SetCursor(true);
                attackPressed = false;
            }

            if (lockOn && captured && !dead && aim.WasPressedThisFrame())
                lockOn.Toggle();
            bool aiming = !lockOn && captured && aim.IsPressed() && !dead && !attacking;
            if (orbitCamera)
                orbitCamera.Orbit(captured ? look.ReadValue<Vector2>() : Vector2.zero, aiming);
            float cameraYaw = orbitCamera ? orbitCamera.Yaw : transform.eulerAngles.y;

            if (die.WasPressedThisFrame() && !dead)
            {
                if (combatHealth)
                    combatHealth.Defeat();
                else
                    Die();
            }

            UpdateAttackState();
            ReadFlightMode();
            bool mayAttack = (Mode == MovementMode.Grounded && IsGrounded && !IsRecovering) ||
                (Mode == MovementMode.Flying && flightPresentation);
            if (!combat && attackPressed && !dead && !attacking && mayAttack)
                StartAttack(cameraYaw);

            Vector2 direction = captured && (!aiming || Airborne || combat) && !attacking && !dead && !IsRecovering
                ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1f)
                : Vector2.zero;
            ReadCombat(attackPressed, mayAttack, direction, cameraYaw);
            float dt = Time.deltaTime;
            if (combat && combat.DodgePlaying)
                MoveDodge(dt);
            else if (Airborne)
                MoveAir(direction, cameraYaw, run.IsPressed(), dt);
            else
                MoveGround(direction, cameraYaw, run.IsPressed(), dt);
            if (attacking)
                Face(attackYaw, dt);
            else if (!dead && combat && combat.IsCasting && (!motionReview || (combat.VisualCast != 1 && !combat.UsesSpearPose)) && lockOn && lockOn.Selected)
            {
                Vector3 flat = Vector3.ProjectOnPlane(lockOn.Selected.AimTarget.position - transform.position, Vector3.up);
                if (flat.sqrMagnitude > .09f)
                    Face(Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg, dt);
            }
            else if (motionReview && !dead)
                Face(motionReview.Face(cameraYaw, ActualVelocity, !Airborne && IsGrounded, Airborne,
                    run.IsPressed(), direction.sqrMagnitude < .02f, dt), dt);
            else if ((aiming || Airborne) && !dead)
                Face(cameraYaw, dt);
            else if (!dead && requestedVelocity.sqrMagnitude > .025f)
                Face(Mathf.Atan2(requestedVelocity.x, requestedVelocity.z) * Mathf.Rad2Deg, dt);

            animator.SetFloat(Speed, dead || attacking || Airborne ? 0f : ActualSpeed, speedDampTime, dt);
            PresentFlight(dt);
            if (transform.position.y < fallResetHeight)
                ResetPlayer();
        }

        private void MoveGround(Vector2 inputDirection, float cameraYaw, bool sprinting, float dt)
        {
            var inputVector = new Vector3(inputDirection.x, 0, inputDirection.y);
            Vector3 target = Quaternion.Euler(0, cameraYaw, 0) * inputVector * ((sprinting ? runSpeed : walkSpeed) * CombatSpeedScale);
            float change = target.sqrMagnitude < requestedVelocity.sqrMagnitude ? deceleration : acceleration;
            requestedVelocity = Vector3.MoveTowards(requestedVelocity, target, change * dt);
            verticalVelocity = IsGrounded && verticalVelocity <= 0f ? -2f : verticalVelocity - gravity * dt;

            MoveController((requestedVelocity + Vector3.up * verticalVelocity) * dt, dt);
        }

        private void Face(float heading, float dt)
        {
            float yaw = Mathf.SmoothDampAngle(transform.eulerAngles.y, heading, ref yawVelocity,
                rotationSmoothTime, Mathf.Infinity, dt);
            transform.rotation = Quaternion.Euler(0, yaw, 0);
        }

        private void StartAttack(float heading)
        {
            attacking = true;
            attackEntered = false;
            attackYaw = heading;
            requestedVelocity = Vector3.zero;
            attackPreview.Arm();
            animator.SetTrigger(Attack);
        }

        private void UpdateAttackState()
        {
            if (!attacking)
                return;

            bool inAttack = animator.GetCurrentAnimatorStateInfo(0).fullPathHash == AttackState;
            bool entering = animator.IsInTransition(0) &&
                animator.GetNextAnimatorStateInfo(0).fullPathHash == AttackState;
            attackEntered |= inAttack || entering;
            if (attackEntered && !inAttack && !entering)
            {
                attacking = false;
                attackPreview.Finish();
            }
        }

        private void Die()
        {
            dead = true;
            if (motionReview)
                motionReview.ResetPose();
            if (lockOn)
                lockOn.Clear();
            Mode = MovementMode.Dead;
            ClearDescent();
            if (combat)
                combat.CancelMovementAction();
            attacking = false;
            attackEntered = false;
            requestedVelocity = Vector3.zero;
            yawVelocity = 0;
            animator.ResetTrigger(Attack);
            animator.SetBool(IsDead, true);
            attackPreview.ResetEffects(false);
        }

        private void ResetPlayer()
        {
            if (lockOn)
                lockOn.Clear();
            controller.enabled = false;
            transform.SetPositionAndRotation(spawnPosition, spawnRotation);
            controller.enabled = true;
            ResetFlight();
            requestedVelocity = Vector3.zero;
            verticalVelocity = 0f;
            yawVelocity = 0f;
            attackYaw = spawnRotation.eulerAngles.y;
            ActualSpeed = 0f;
            IsGrounded = false;
            dead = false;
            attacking = false;
            attackEntered = false;
            animator.Rebind();
            animator.ResetTrigger(Attack);
            animator.SetBool(IsDead, false);
            animator.SetFloat(Speed, 0);
            PresentFlight(0f);
            animator.Play(GroundState, 0, 0f);
            animator.Update(0f);
            attackPreview.ResetEffects(true);
            if (combat)
                combat.ResetCombat();
            if (orbitCamera)
                orbitCamera.ResetView(spawnRotation.eulerAngles.y);
        }

        private void SetCursor(bool locked)
        {
            captured = locked;
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
