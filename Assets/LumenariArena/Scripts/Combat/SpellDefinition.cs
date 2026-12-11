using UnityEngine;

namespace LumenariArena
{
    [CreateAssetMenu(menuName = "Lumenari/Spell")]
    public sealed class SpellDefinition : ScriptableObject
    {
        [Min(0)] public float damage = 15f;
        [Min(0)] public float cooldown = .6f;
        [Min(.05f)] public float castTime = .20f;
        [Min(0)] public float recovery = .14f;
        [Min(0)] public float projectileSpeed = 25f;
        [Min(.05f)] public float lifetime = 4f;
        [Min(.01f)] public float radius = .13f;
        [Min(0)] public float impulse = 2f;
        [Min(.05f)] public float effectDuration = 1.7f;
        [Range(0, 1)] public float movement = 1f;
        public ImpactReaction reaction;
        public ParticleSystem visual, impact;
        public Vector3 visualScale = Vector3.one;
    }
}
