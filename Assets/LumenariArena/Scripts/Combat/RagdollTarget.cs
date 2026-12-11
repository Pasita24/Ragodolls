using System.Collections.Generic;
using UnityEngine;

namespace LumenariArena
{
    [RequireComponent(typeof(HealthComponent))]
    public sealed class RagdollTarget : MonoBehaviour
    {
        [SerializeField] private Collider standingHull;
        [SerializeField] private bool mobileTarget;
        private HealthComponent health;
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

        private void OnDeath(DamageInfo hit) => Activate();

        private void OnDamage(DamageInfo hit)
        {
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
            foreach (var body in bodies)
            {
                body.isKinematic = false;
                body.useGravity = true;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                body.WakeUp();
            }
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
