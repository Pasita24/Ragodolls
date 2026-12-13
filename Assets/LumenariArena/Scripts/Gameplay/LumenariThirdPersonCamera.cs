using UnityEngine;

namespace LumenariArena
{
    [DisallowMultipleComponent]
    public sealed class LumenariThirdPersonCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Transform player;
        [SerializeField] private float distance = 4.4f;
        [SerializeField] private float shoulderOffset = .62f;
        [SerializeField] private float aimDistance = 3.15f;
        [SerializeField] private float aimShoulderOffset = .85f;
        [SerializeField] private float sensitivity = .15f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 55f;
        [SerializeField] private float followTime = .08f;
        [SerializeField] private float collisionRadius = .24f;
        [SerializeField] private LayerMask obstacleMask = Physics.DefaultRaycastLayers;

        private readonly RaycastHit[] hits = new RaycastHit[24];
        private Vector3 pivot;
        private Vector3 followVelocity;
        private float yaw;
        private float pitch;
        private float armLength;
        private float framing;
        private bool aiming;
        [SerializeField] private LumenariLockOn lockOn;
        [SerializeField, Range(0, 30)] private float lockYawAssist = 16f;
        [SerializeField, Range(0, 30)] private float lockPitchAssist = 14f;
        [SerializeField, Min(.01f)] private float lockSmoothTime = .20f;
        private Vector2 lookBias, biasVelocity;

        public void SetLockOn(LumenariLockOn targetLock) => lockOn = targetLock;

        public float Yaw => yaw;
        public Vector3 ViewForward => ViewRotation * Vector3.forward;
        private Quaternion ViewRotation => Quaternion.Euler(pitch, yaw, 0);
        public Vector3 HorizontalForward => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        public void Configure(Transform cameraTarget, Transform playerRoot)
        {
            target = cameraTarget;
            player = playerRoot;
            ResetView(player.eulerAngles.y);
        }

        public void Orbit(Vector2 mouseDelta, bool isAiming)
        {
            yaw = Mathf.Repeat(yaw + mouseDelta.x * sensitivity, 360f);
            pitch = Mathf.Clamp(pitch - mouseDelta.y * sensitivity, minPitch, maxPitch);
            aiming = isAiming;
        }

        public void ResetView(float heading)
        {
            yaw = heading;
            pitch = 12f;
            aiming = false;
            lookBias = biasVelocity = Vector2.zero;
            framing = 0f;
            pivot = target.position;
            followVelocity = Vector3.zero;
            armLength = Mathf.Infinity;
            PlaceCamera(0f);
        }

        private void LateUpdate()
        {
            if (!target)
                return;

            float dt = Time.deltaTime;
            pivot = Vector3.SmoothDamp(pivot, target.position, ref followVelocity, followTime, Mathf.Infinity, dt);
            framing = Mathf.MoveTowards(framing, aiming ? 1f : 0f, dt * 5f);
            PlaceCamera(dt);
        }

        private void PlaceCamera(float dt)
        {
            var rotation = ViewRotation;
            float back = Mathf.Lerp(distance, aimDistance, framing);
            float side = Mathf.Lerp(shoulderOffset, aimShoulderOffset, framing);
            Vector3 offset = rotation * new Vector3(side, 0, -back);
            Vector3 ray = offset.normalized;
            float allowed = offset.magnitude;
            int count = Physics.SphereCastNonAlloc(pivot, collisionRadius, ray, hits, allowed, obstacleMask,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (hits[i].collider.transform.IsChildOf(player))
                    continue;
                allowed = Mathf.Min(allowed, Mathf.Max(0f, hits[i].distance - .06f));
            }

            // Entra de inmediato y suaviza la salida de la colisión.
            armLength = armLength >= allowed ? allowed : Mathf.MoveTowards(armLength, allowed, dt * 8f);
            Vector3 position = pivot + ray * armLength;
            Vector2 requestedBias = Vector2.zero;
            if (lockOn && lockOn.TryGetTarget(out var aim))
            {
                Vector3 towards = Vector3.Lerp(pivot, aim.position, .60f) - position;
                float horizontal = new Vector2(towards.x, towards.z).magnitude;
                if (horizontal > .25f)
                    requestedBias.x = Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(towards.x, towards.z) * Mathf.Rad2Deg),
                        -lockYawAssist, lockYawAssist);
                requestedBias.y = Mathf.Clamp(-Mathf.Atan2(towards.y, horizontal) * Mathf.Rad2Deg - pitch,
                    -lockPitchAssist, lockPitchAssist);
            }
            if (dt > 0)
                lookBias = Vector2.SmoothDamp(lookBias, requestedBias, ref biasVelocity, lockSmoothTime, Mathf.Infinity, dt);
            transform.SetPositionAndRotation(position, Quaternion.Euler(pitch + lookBias.y, yaw + lookBias.x, 0));
        }
    }
}
