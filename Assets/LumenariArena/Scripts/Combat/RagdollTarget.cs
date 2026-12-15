using System.Collections.Generic;
using UnityEngine;

namespace LumenariArena
{
    [RequireComponent(typeof(HealthComponent))]
    public sealed class RagdollTarget : MonoBehaviour
    {
        [SerializeField] private Collider standingHull;
        [SerializeField] private bool mobileTarget;
        public enum Technique { Standard, Breakable, Partial, Explosion }
        [SerializeField] private Technique technique;
        [SerializeField, Min(0.1f)] private float breakForce = 160;
        [SerializeField, Min(0.1f)] private float breakTorque = 23;
        [SerializeField, Min(.05f)] private float partialHold = .19f;
        [SerializeField, Min(.05f)] private float partialRecovery = .24f;
        [SerializeField, Min(.01f)] private float partialImpulse = 2.4f;
        [SerializeField, Min(0)] private float explosionLift = .75f;
        [SerializeField, Min(0)] private float explosionImpulseScale = 1.45f;
        [SerializeField, Min(0)] private float explosionLaunchSpeed = 4.3f;
        [SerializeField, Min(.25f)] private float spearForceRadius = 4;
        private HealthComponent health;
        private Rigidbody partialBody, partialAnchor;
        private Vector3 partialRestPosition, recoveryPosition;
        private Quaternion partialRestRotation, recoveryRotation;
        private float partialUntil, recoveryStart;
        private Animator animator;
        public Technique Method => technique;
        public bool HasPartialMotion => partialBody;
        public float RadialLift => technique == Technique.Explosion ? explosionLift : .25f;
        public float RadialImpulseScale => technique == Technique.Explosion ? explosionImpulseScale : 1;
        public void ConfigureTechnique(Technique value) => technique = value;
        private Collider[] limbs;
        private Rigidbody[] bodies;
        private Vector3[] positions;
        private Quaternion[] rotations;
        public bool IsPhysical { get; private set; }

        public void Configure(Collider hull) => standingHull = hull;

        public void ConfigureForMobile(Collider hull)
        {
            standingHull = hull;
            mobileTarget = true;
        }

        private void Awake()
        {
            health = GetComponent<HealthComponent>();
            animator = GetComponentInChildren<Animator>();
            bodies = GetComponentsInChildren<Rigidbody>();
            if (mobileTarget)
            {
                limbs = System.Array.ConvertAll(bodies, body => body.GetComponent<Collider>());
                SetLimbCollision(false);
            }
            positions = new Vector3[bodies.Length];
            rotations = new Quaternion[bodies.Length];
            for (int i = 0; i < bodies.Length; i++)
            {
                positions[i] = bodies[i].transform.localPosition;
                rotations[i] = bodies[i].transform.localRotation;
            }
            health.Died += OnDeath;
            health.Damaged += OnDamage;
        }

        private void OnDestroy()
        {
            health.Died -= OnDeath;
            health.Damaged -= OnDamage;
        }

        private void OnDeath(DamageInfo hit)
        {
            Activate();
            if (hit.Radial || hit.Reaction == ImpactReaction.Strong) ArmBreakable();
        }

        public void ArmBreakable()
        {
            if (technique != Technique.Breakable || !IsPhysical) return;
            foreach (var joint in GetComponentsInChildren<CharacterJoint>())
            {
                joint.breakForce = breakForce;
                joint.breakTorque = breakTorque;
            }
        }

        public void ReceiveCorpseImpact(Vector3 point,Vector3 impulse,bool strong)
        {
            if (!IsPhysical) return;
            if (strong) ArmBreakable();
            ClosestBody(point).AddForceAtPosition(impulse,point,ForceMode.Impulse);
        }

        public void ReceiveSpearBurst(Vector3 center,float impulse)
        {
            if (!IsPhysical) return;
            ArmBreakable();
            foreach (var body in bodies)
                ApplyRadialImpulse(body,center,spearForceRadius,impulse/bodies.Length);
        }

        public void ApplyRadialImpulse(Rigidbody body,Vector3 center,float radius,float impulse)
        {
            body.AddExplosionForce(impulse*RadialImpulseScale,center,radius,RadialLift,ForceMode.Impulse);
            if (technique != Technique.Explosion) return;
            Vector3 offset = body.worldCenterOfMass-center;
            float falloff = Mathf.Clamp01(1-offset.magnitude/radius);
            Vector3 planar = Vector3.ProjectOnPlane(offset,Vector3.up).normalized;
            body.AddForce((planar + Vector3.up*.82f)*explosionLaunchSpeed*falloff,ForceMode.VelocityChange);
        }

        private void BeginPartial(DamageInfo hit)
        {
            if (hit.Impulse <= 0 || hit.Radial || hit.Reaction == ImpactReaction.Strong) return;
            Rigidbody selected = null;
            float distance = float.PositiveInfinity;
            foreach (var body in bodies)
            {
                if (!body.name.StartsWith("Antebrazo",System.StringComparison.Ordinal) ||
                    (body.worldCenterOfMass-hit.Point).sqrMagnitude >= distance) continue;
                selected = body;
                distance = (body.worldCenterOfMass-hit.Point).sqrMagnitude;
            }
            if (!selected || !selected.TryGetComponent<CharacterJoint>(out var joint) || !joint.connectedBody) return;
            if (partialBody != selected)
            {
                ClearPartial(true);
                partialBody = selected;
                partialAnchor = joint.connectedBody;
                partialRestPosition = partialAnchor.transform.InverseTransformPoint(selected.position);
                partialRestRotation = Quaternion.Inverse(partialAnchor.rotation)*selected.rotation;
            }
            recoveryStart = 0;
            partialUntil = Time.time + partialHold;
            SetDynamic(selected);
            selected.AddForceAtPosition(hit.Direction * Mathf.Min(hit.Impulse,partialImpulse),hit.Point,ForceMode.Impulse);
        }

        private void LateUpdate()
        {
            if (!partialBody || IsPhysical || Time.time < partialUntil) return;
            if (!partialBody.isKinematic)
            {
                recoveryPosition = partialAnchor.transform.InverseTransformPoint(partialBody.position);
                recoveryRotation = Quaternion.Inverse(partialAnchor.rotation)*partialBody.rotation;
                Freeze(partialBody);
                recoveryStart = Time.time;
            }
            float blend = Mathf.SmoothStep(0,1,(Time.time-recoveryStart)/partialRecovery);
            PositionPartial(Vector3.Lerp(recoveryPosition,partialRestPosition,blend),
                Quaternion.Slerp(recoveryRotation,partialRestRotation,blend));
            if (blend >= 1) ClearPartial(false);
        }

        private void PositionPartial(Vector3 local,Quaternion rotation)
        {
            partialBody.position = partialAnchor.transform.TransformPoint(local);
            partialBody.rotation = partialAnchor.rotation * rotation;
        }

        private void ClearPartial(bool restore)
        {
            if (partialBody && restore)
            {
                Freeze(partialBody);
                PositionPartial(partialRestPosition,partialRestRotation);
            }
            partialBody = partialAnchor = null;
        }

        private static void Freeze(Rigidbody body)
        {
            if (!body.isKinematic)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                body.isKinematic = true;
            }
            body.useGravity = false;
        }

        private static void SetDynamic(Rigidbody body)
        {
            if (!body.isKinematic) return;
            body.isKinematic = false;
            body.useGravity = true;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            body.WakeUp();
        }

        private void OnDamage(DamageInfo hit)
        {
            if (!IsPhysical && technique == Technique.Partial) BeginPartial(hit);
            if (!mobileTarget && hit.Reaction == ImpactReaction.Strong)
                Activate();

            if (IsPhysical && !hit.Radial)
            {
                var body = hit.Body && hit.Body.transform.IsChildOf(transform) ? hit.Body : ClosestBody(hit.Point);
                body.AddForceAtPosition(hit.Direction * hit.Impulse, hit.Point, ForceMode.Impulse);
            }
        }

        private Rigidbody ClosestBody(Vector3 point)
        {
            var closest = bodies[0];
            foreach (var body in bodies)
                if ((body.worldCenterOfMass - point).sqrMagnitude < (closest.worldCenterOfMass - point).sqrMagnitude)
                    closest = body;
            return closest;
        }

        private void Activate()
        {
            if (IsPhysical)
                return;
            IsPhysical = true;
            standingHull.enabled = false;
            SetLimbCollision(true);
            if (animator) animator.enabled = false;
            ClearPartial(false);
            foreach (var body in bodies) SetDynamic(body);
        }

        private void SetLimbCollision(bool enabled)
        {
            if (!mobileTarget)
                return;
            foreach (var limb in limbs)
                limb.enabled = enabled;
        }

        public void CollectDynamicBodies(HashSet<Rigidbody> output)
        {
            if (IsPhysical)
                foreach (var body in bodies)
                    output.Add(body);
        }

        public void ResetTarget()
        {
            ClearPartial(false);
            if (animator) animator.enabled = true;
            IsPhysical = false;
            SetLimbCollision(false);
            health.ResetHealth();
            for (int i = 0; i < bodies.Length; i++)
            {
                var body = bodies[i];
                if (!body.isKinematic)
                {
                    body.linearVelocity = Vector3.zero;
                    body.angularVelocity = Vector3.zero;
                }
                body.collisionDetectionMode = CollisionDetectionMode.Discrete;
                body.isKinematic = true;
                body.useGravity = false;
                body.transform.SetLocalPositionAndRotation(positions[i], rotations[i]);
                body.position = body.transform.position;
                body.rotation = body.transform.rotation;
            }
            standingHull.enabled = true;
        }
    }
}
