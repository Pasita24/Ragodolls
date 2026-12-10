using UnityEngine;

namespace LumenariArena
{
    [DisallowMultipleComponent]
    public sealed class LumenariAttackPreview : MonoBehaviour
    {
        [SerializeField] private Transform spellOrigin;
        [SerializeField] private ParticleSystem charge;
        [SerializeField] private ParticleSystem bolt;
        [SerializeField] private ParticleSystem ambient;
        private bool playingAttack;

        public void Configure(Transform origin, ParticleSystem chargeEffect, ParticleSystem boltEffect,
            ParticleSystem ambientEffect)
        {
            spellOrigin = origin;
            charge = chargeEffect;
            bolt = boltEffect;
            ambient = ambientEffect;
        }

        public void Arm()
        {
            playingAttack = true;
        }

        // Los llama el clip de Attack en el mismo objeto que el Animator.
        public void BeginFrostCharge()
        {
            if (playingAttack)
                Restart(charge);
        }

        public void ReleaseFrostBolt()
        {
            if (!playingAttack)
                return;

            charge.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            // El eje del báculo en esta pose va desde el agarre al cristal.
            bolt.transform.SetPositionAndRotation(spellOrigin.position,
                Quaternion.LookRotation((spellOrigin.position - staffGrip.position).normalized, Vector3.up));
            Restart(bolt);
        }

        [SerializeField] private Transform staffGrip;

        public void SetGrip(Transform grip)
        {
            staffGrip = grip;
        }

        public void Finish()
        {
            playingAttack = false;
        }

        public void ResetEffects(bool showAmbient)
        {
            playingAttack = false;
            charge.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            bolt.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (showAmbient)
                Restart(ambient);
            else
                ambient.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private static void Restart(ParticleSystem effect)
        {
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            effect.Play(true);
        }
    }
}
