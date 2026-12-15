using UnityEngine;

namespace LumenariArena
{
    public sealed class MagicProjectile : MonoBehaviour
    {
        private SpellDefinition spell;
        private Transform owner;
        private LumenariCombat lab;
        private Vector3 direction;
        private float expires;
        private LayerMask mask;
        private bool spent;
        private IceBoltTravelVfx layered;
        private GlacialSpearBeamVfx frozenBeam;
        private CombatTeam team;
        public Vector3 Direction => direction;
        public CombatTeam SourceTeam => team;
        private float damage, speed;

        public void Launch(SpellDefinition definition, Transform source, LumenariCombat combat,
            Vector3 heading, LayerMask collisionMask, float? damageOverride = null, float? speedOverride = null)
        {
            layered = GetComponent<IceBoltTravelVfx>();
            frozenBeam = GetComponent<GlacialSpearBeamVfx>();
            spell = definition; owner = source; lab = combat; direction = heading;
            var sourceHealth = source ? source.GetComponentInParent<HealthComponent>() : null;
            team = sourceHealth ? sourceHealth.Team : CombatTeam.Neutral;
            damage = damageOverride ?? spell.damage;
            speed = speedOverride ?? spell.projectileSpeed;
            mask = collisionMask; expires = Time.time + spell.lifetime;
        }

        private void FixedUpdate()
        {
            if (spent)
                return;
            if (Time.time >= expires)
            {
                spent = true;
                if (layered)
                    layered.Finish();
                Destroy(gameObject);
                return;
            }

            Vector3 before = transform.position;
            float step = speed * Time.fixedDeltaTime;
            if (Sweep(before, spell.radius, direction, step, mask, owner, out var hit, team))
            {
                Resolve(hit.collider, hit.point, hit.normal, before + direction * hit.distance);
                return;
            }
            transform.position = before + direction * step;
        }

        internal void CheckSpawn()
        {
            foreach (var hit in Physics.OverlapSphere(transform.position, spell.radius, mask, QueryTriggerInteraction.Ignore))
            {
                if (!Valid(hit, owner, team))
                    continue;
                Resolve(hit, hit.ClosestPoint(transform.position), -direction, transform.position);
                return;
            }
        }

        private void Resolve(Collider collider, Vector3 point, Vector3 normal, Vector3 projectileFront)
        {
            spent = true;
            var body = collider.attachedRigidbody;
            var health = collider.GetComponentInParent<HealthComponent>();
            if (health)
            {
                var ragdoll = health.GetComponent<RagdollTarget>();
                bool spearBurst = ragdoll && lab.IsGlacialSpear(spell) &&
                    ragdoll.Method == RagdollTarget.Technique.Explosion && (health.IsDead || damage >= health.Current);
                if (health.IsDead && ragdoll)
                {
                    if (spearBurst) ragdoll.ReceiveSpearBurst(point+normal*.3f,spell.impulse);
                    else ragdoll.ReceiveCorpseImpact(point,direction*spell.impulse,spell.reaction==ImpactReaction.Strong);
                }
                else if (health.Apply(new DamageInfo(damage,point,direction,spell.impulse,spell.reaction,body,spearBurst)) && spearBurst)
                    ragdoll.ReceiveSpearBurst(point+normal*.3f,spell.impulse);
            }
            else if (body && !body.isKinematic)
                body.AddForceAtPosition(direction * spell.impulse, point, ForceMode.Impulse);
            if (frozenBeam) frozenBeam.FinishVisual(projectileFront);
            lab.ShowProjectileImpact(spell, collider, point, normal, layered, frozenBeam);
            if (layered)
                layered.Finish();
            Destroy(gameObject);
        }

        private static bool Valid(Collider collider, Transform ignored, CombatTeam source)
        {
            if (!collider || (ignored && collider.transform.IsChildOf(ignored)))
                return false;
            if (source == CombatTeam.Neutral)
                return true;
            var health = collider.GetComponentInParent<HealthComponent>();
            return !health || health.CanBeHitBy(source);
        }

        internal static bool Sweep(Vector3 origin, float radius, Vector3 heading, float distance, LayerMask mask,
            Transform ignored, out RaycastHit nearest, CombatTeam source = CombatTeam.Neutral)
        {
            var hits = radius > 0
                ? Physics.SphereCastAll(origin, radius, heading, distance, mask, QueryTriggerInteraction.Ignore)
                : Physics.RaycastAll(origin, heading, distance, mask, QueryTriggerInteraction.Ignore);
            nearest = default;
            float best = float.PositiveInfinity;
            foreach (var hit in hits)
            {
                if (!Valid(hit.collider, ignored, source) || hit.distance >= best)
                    continue;
                best = hit.distance;
                nearest = hit;
            }
            return nearest.collider;
        }
    }
}
