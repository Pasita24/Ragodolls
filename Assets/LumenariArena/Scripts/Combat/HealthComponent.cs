using System;
using UnityEngine;

namespace LumenariArena
{
    public enum CombatTeam { Neutral, Player, Enemy }
    public enum ImpactReaction { Light, Strong }

    public readonly struct DamageInfo
    {
        public readonly float Amount;
        public readonly Vector3 Point, Direction;
        public readonly float Impulse;
        public readonly ImpactReaction Reaction;
        public readonly Rigidbody Body;
        public readonly bool Radial;

        public DamageInfo(float amount, Vector3 point, Vector3 direction, float impulse,
            ImpactReaction reaction, Rigidbody body = null, bool radial = false)
        {
            Amount = amount; Point = point; Direction = direction; Impulse = impulse;
            Reaction = reaction; Body = body; Radial = radial;
        }
    }

    public sealed class HealthComponent : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private CombatTeam team;
        private float immuneUntil;
        public CombatTeam Team => team;
        public void SetTeam(CombatTeam value) => team = value;
        public bool CanBeHitBy(CombatTeam source) => source switch
        {
            CombatTeam.Enemy => team == CombatTeam.Player,
            CombatTeam.Player => team != CombatTeam.Player,
            _ => true
        };
        public float Current { get; private set; }
        public bool IsDead => Current <= 0;
        public void Heal(float amount)
        {
            if (!IsDead && amount > 0)
                Current = Mathf.Min(maxHealth, Current + amount);
        }
        public event Action<DamageInfo> Damaged, Died;

        private void Awake() => ResetHealth();
        public void Configure(float maximum) { maxHealth = maximum; ResetHealth(); }
        public void Protect(float duration) => immuneUntil = Time.time + duration;
        public void ClearProtection() => immuneUntil = 0;
        public void ResetHealth() { Current = maxHealth; ClearProtection(); }

        public void Defeat()
        {
            if (IsDead)
                return;
            Current = 0;
            Died?.Invoke(default);
        }

        public bool Apply(DamageInfo hit)
        {
            if (IsDead || Time.time < immuneUntil || hit.Amount <= 0)
                return false;

            Current = Mathf.Max(0, Current - hit.Amount);
            if (IsDead)
                Died?.Invoke(hit);
            Damaged?.Invoke(hit);
            return true;
        }
    }
}
