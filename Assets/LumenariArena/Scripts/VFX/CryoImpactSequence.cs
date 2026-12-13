using System;
using UnityEngine;

namespace LumenariArena
{
    public sealed class CryoImpactSequence : MonoBehaviour
    {
        [SerializeField] private CryoVortexVfx vortex;
        [SerializeField] private GameObject detonation;
        [SerializeField] private CryoGroundFracture fractures;
        [SerializeField,Min(0f)] private float detonationAt=.45f, wallDetonationAt=.22f, airDetonationAt=.12f;
        [SerializeField,Min(0f)] private float fractureAfter=.04f, eruptionAfter=.07f;
        private Collider surface;
        private Vector3 point, normal;
        private float since, delay;
        private Action<Vector3> onDetonation,onEruption;
        private GameObject eruptionAudio;
        private bool started, ground, hasPillars, fired, cracked, erupting;

        public float EruptionDelay => eruptionAfter;

        public void Configure(CryoVortexVfx buildup,GameObject blast,CryoGroundFracture groundFractures)
        {
            vortex=buildup;detonation=blast;fractures=groundFractures;
        }

        internal float Begin(Collider hit,Vector3 p,Vector3 n,bool stationary,bool pillars,GameObject sound,
            Action<Vector3> blast,Action<Vector3> eruption)
        {
            surface=hit; point=p; normal=n;
            since=Time.time; ground=stationary && Vector3.Dot(n,Vector3.up)>=.66f;
            delay=ground ? detonationAt : stationary ? wallDetonationAt : airDetonationAt;
            hasPillars=pillars; eruptionAudio=sound;
            onDetonation=blast; onEruption=eruption;
            if(vortex && vortex.isActiveAndEnabled)
                vortex.Begin(delay);
            started=true;
            return delay;
        }

        private void Update()
        {
            if(!started)
                return;
            float age=Time.time-since;
            if(!fired && age>=delay)
            {
                fired=true;
                if(vortex)
                    vortex.gameObject.SetActive(false);
                if(detonation)
                    detonation.SetActive(true);
                onDetonation?.Invoke(point);
            }
            if(ground && !cracked && age>=delay+fractureAfter)
            {
                cracked=true;
                if(fractures && surface)
                {
                    fractures.gameObject.SetActive(true);
                    fractures.Begin(surface,normal);
                }
            }
            if(hasPillars && !erupting && age>=delay+eruptionAfter)
            {
                erupting=true;
                if(eruptionAudio)
                    eruptionAudio.SetActive(true);
                onEruption?.Invoke(point);
            }
        }
    }
}
