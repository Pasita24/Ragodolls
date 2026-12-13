using UnityEngine;
using UnityEngine.InputSystem;

namespace LumenariArena
{
    public sealed partial class LumenariPlayerController
    {
        public enum MovementMode { Grounded, Takeoff, Flying, Landing, Dead, FastDescent }

        [Header("Flight")]
        [SerializeField] private bool enableFlight;
        [SerializeField, Min(.1f)] private float flightSpeed = 7f;
        [SerializeField, Min(.1f)] private float fastFlightSpeed = 11f;
        [SerializeField, Min(.1f)] private float ascendSpeed = 4f;
        [SerializeField, Min(.1f)] private float descendSpeed = 5f;
        [SerializeField, Min(.1f)] private float flightAcceleration = 12f;
        [SerializeField, Min(.1f)] private float flightDeceleration = 16f;
        [SerializeField] private bool limitFlightHeight = true;
        [SerializeField, Min(1f)] private float maximumFlightHeight = 15f;

        private InputAction toggleFlight, ascend, descend;
        private LumenariFlightPresentation flightPresentation;
        private float takeoffTime, groundStepOffset;
        public MovementMode Mode { get; private set; }
        public Vector3 ActualVelocity { get; private set; }
        private bool Airborne => Mode == MovementMode.Takeoff || Mode == MovementMode.Flying || Mode == MovementMode.Landing || Mode == MovementMode.FastDescent;

        public void EnableFlight(bool enabled)
        {
            enableFlight = enabled;
        }

        private void BindFlight()
        {
            groundStepOffset = controller.stepOffset;
            flightPresentation = GetComponent<LumenariFlightPresentation>();
            toggleFlight = input.AddAction("ToggleFlight", InputActionType.Button, "<Keyboard>/f");
            ascend = input.AddAction("Ascend", InputActionType.Button, "<Keyboard>/space");
            descend = input.AddAction("Descend", InputActionType.Button, "<Keyboard>/leftCtrl");
            descend.AddBinding("<Keyboard>/rightCtrl");
        }

        private void ReadFlightMode()
        {
            if (!enableFlight || !captured || Mode == MovementMode.Dead || Mode == MovementMode.FastDescent ||
                IsRecovering || attacking || (combat && combat.DodgePlaying))
                return;

            if (ReadFastDescent())
                return;
            bool toggle = toggleFlight.WasPressedThisFrame();
            if ((toggle || ascend.WasPressedThisFrame()) && Mode == MovementMode.Grounded && IsGrounded)
            {
                ClearDescent();
                Mode = MovementMode.Takeoff;
                controller.stepOffset = 0;
                takeoffTime = 0f;
                verticalVelocity = 0f;
                return;
            }
            if (toggle && (Mode == MovementMode.Flying || Mode == MovementMode.Takeoff))
            {
                ClearDescent();
                Mode = MovementMode.Landing;
            }
            else if (toggle && Mode == MovementMode.Landing)
                Mode = MovementMode.Flying;
        }

        private void MoveAir(Vector2 direction, float cameraYaw, bool sprinting, float dt)
        {
            var orientation = Quaternion.Euler(0, cameraYaw, 0);
            Vector3 forward = orbitCamera ? orbitCamera.ViewForward : orientation * Vector3.forward;
            var right = orientation * Vector3.right;
            float speed = sprinting ? fastFlightSpeed : flightSpeed;
            if (Mode == MovementMode.FastDescent)
            {
                MoveFastDescent(orientation * new Vector3(direction.x, 0, direction.y) * speed, dt);
                return;
            }
            float vertical = captured && !attacking ? (ascend.IsPressed() ? 1f : 0f) - (descend.IsPressed() ? 1f : 0f) : 0f;
            Vector3 target = Vector3.ClampMagnitude((forward * direction.y + right * direction.x) * speed +
                Vector3.up * (vertical * (vertical < 0 ? descendSpeed : ascendSpeed)), speed) * CombatSpeedScale;

            if (Mode == MovementMode.Takeoff)
            {
                takeoffTime += dt;
                target = Vector3.up * (ascendSpeed * .75f);
                if (takeoffTime >= .48f && !IsGrounded)
                    Mode = MovementMode.Flying;
            }
            else if (Mode == MovementMode.Landing)
                target = Vector3.down * descendSpeed;
            else if (attacking)
            {
                // Suspensión durante el ataque, con frenado horizontal.
                requestedVelocity.y = 0f;
                target = Vector3.zero;
            }

            float rate = target.sqrMagnitude < requestedVelocity.sqrMagnitude ? flightDeceleration : flightAcceleration;
            requestedVelocity = Vector3.MoveTowards(requestedVelocity, target, rate * dt);
            Vector3 displacement = requestedVelocity * dt;
            bool hitsHeightLimit = LimitFlightDisplacement(ref displacement);
            CollisionFlags flags = MoveController(displacement, dt);
            if (((flags & CollisionFlags.Above) != 0 || hitsHeightLimit) && requestedVelocity.y > 0)
            {
                requestedVelocity.y = 0;
                if (Mode == MovementMode.Takeoff)
                    Mode = MovementMode.Flying;
            }

            if (!IsGrounded)
                return;

            requestedVelocity.y = Mathf.Max(0, requestedVelocity.y);
            if (Mode == MovementMode.Landing)
            {
                Mode = MovementMode.Grounded;
                controller.stepOffset = groundStepOffset;
                verticalVelocity = -2f;
            }
        }

        private bool LimitFlightDisplacement(ref Vector3 displacement)
        {
            float clearance = spawnPosition.y + maximumFlightHeight - transform.position.y;
            if (!limitFlightHeight || displacement.y <= 0 || displacement.y < clearance)
                return false;
            displacement.y = Mathf.Max(0, clearance);
            return true;
        }

        private CollisionFlags MoveController(Vector3 displacement, float dt)
        {
            Vector3 before = transform.position;
            var flags = controller.Move(displacement);
            IsGrounded = (flags & CollisionFlags.Below) != 0;
            ActualVelocity = dt > 0f ? (transform.position - before) / dt : Vector3.zero;
            ActualSpeed = Vector3.ProjectOnPlane(ActualVelocity, Vector3.up).magnitude;
            return flags;
        }

        private void PresentFlight(float dt)
        {
            if (flightPresentation)
                flightPresentation.Present(animator, Airborne, Airborne && !attacking,
                    transform.InverseTransformDirection(ActualVelocity), transform.InverseTransformDirection(requestedVelocity),
                    flightSpeed, fastFlightSpeed, ascendSpeed, descendSpeed, dt, motionReview, Mode == MovementMode.Flying && run.IsPressed());
        }

        private void ResetFlight()
        {
            Mode = MovementMode.Grounded;
            ClearDescent();
            takeoffTime = 0f;
            ActualVelocity = Vector3.zero;
            if (flightPresentation)
                flightPresentation.ResetPresentation();
            controller.stepOffset = groundStepOffset;
        }
    }
}
