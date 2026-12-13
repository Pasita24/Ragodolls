using UnityEngine;

namespace LumenariArena
{
    public sealed partial class LumenariPlayerController
    {
        [Header("Fast descent")]
        [SerializeField] private bool enableFastDescent;
        [SerializeField, Min(.05f)] private float doubleTapWindow = .28f;
        [SerializeField, Min(1f)] private float fastDescentSpeed = 18f;
        [SerializeField, Min(1f)] private float fastDescentAcceleration = 35f;
        [SerializeField, Min(0f)] private float landingRecovery = .25f;
        [SerializeField, Range(0, 1)] private float fastDescentHorizontalControl = .2f;
        [SerializeField] private LayerMask descentGroundMask = Physics.DefaultRaycastLayers;
        [SerializeField] private ParticleSystem descentTouchdownEffect;
        private float lastAscendTap = float.NegativeInfinity;
        private float recoveredAt;

        public bool CanCastGroundNova => Mode == MovementMode.Grounded && IsGrounded &&
            controller.enabled && controller.isGrounded && !IsRecovering;
        private bool IsRecovering => Time.time < recoveredAt;

        public void ConfigureFastDescent(ParticleSystem touchdown)
        {
            enableFastDescent = true;
            descentTouchdownEffect = touchdown;
        }

        private bool ReadFastDescent()
        {
            if (!enableFastDescent || Mode != MovementMode.Flying)
            {
                lastAscendTap = float.NegativeInfinity;
                return false;
            }
            if (!ascend.WasPressedThisFrame())
                return false;

            if (Time.time - lastAscendTap > doubleTapWindow)
            {
                lastAscendTap = Time.time;
                return false;
            }

            lastAscendTap = float.NegativeInfinity;
            Mode = MovementMode.FastDescent;
            if (combat && combat.InWindup)
                combat.Interrupt();
            return true;
        }

        private void MoveFastDescent(Vector3 horizontal, float dt)
        {
            var planar = Vector3.ProjectOnPlane(requestedVelocity, Vector3.up);
            planar = Vector3.MoveTowards(planar, horizontal * fastDescentHorizontalControl, fastDescentAcceleration * dt);
            requestedVelocity = planar + Vector3.up *
                Mathf.MoveTowards(requestedVelocity.y, -fastDescentSpeed, fastDescentAcceleration * dt);
            Vector3 displacement = requestedVelocity * dt;
            if (displacement.y < 0)
            {
                float radius = controller.radius * .85f;
                Vector3 sole = transform.TransformPoint(controller.center) -
                    Vector3.up * Mathf.Max(0, controller.height * .5f - controller.radius);
                if (MagicProjectile.Sweep(sole, radius, Vector3.down, -displacement.y + controller.skinWidth,
                    descentGroundMask, transform, out var surface) &&
                    Vector3.Angle(surface.normal, Vector3.up) <= controller.slopeLimit)
                    displacement.y = -Mathf.Min(-displacement.y, Mathf.Max(.04f, surface.distance + controller.skinWidth));
            }

            MoveController(displacement, dt);
            if (!IsGrounded || requestedVelocity.y >= 0)
                return;

            Mode = MovementMode.Grounded;
            controller.stepOffset = groundStepOffset;
            requestedVelocity = Vector3.zero;
            verticalVelocity = -2f;
            recoveredAt = Time.time + landingRecovery;
            if (combat && descentTouchdownEffect)
                combat.ShowEffect(descentTouchdownEffect, transform.position + Vector3.up * .04f,
                    Quaternion.identity, 1f, Vector3.one * .55f);
        }

        private void ClearDescent()
        {
            lastAscendTap = float.NegativeInfinity;
            recoveredAt = 0;
        }
    }
}
