using LumenariArena.VisualDevelopment;
using UnityEngine;

namespace LumenariArena
{
    public sealed class AnimeSpearCharge : MonoBehaviour
    {
        [SerializeField] private Transform ink;
        [SerializeField] private Light point;
        [SerializeField] private LightningPropagation[] arcs;
        [SerializeField] private AnimeShockwave[] compression;
        [SerializeField, Min(0)] private float lightIntensity=3.15f;
        [SerializeField] private AnimationCurve mass=new AnimationCurve(
            new Keyframe(0,.16f),new Keyframe(.44f,.49f),new Keyframe(.77f,1.02f),
            new Keyframe(.91f,1.15f),new Keyframe(1,.77f));
        private Vector3 rest;
        private float phase;
        private float arcTime;

        public void Configure(Transform surfaces,Light flash,LightningPropagation[] forks,AnimeShockwave[] pull)
        {
            ink=surfaces;point=flash;arcs=forks;compression=pull;
        }

        private void Awake() => rest=ink.localScale;
        private void OnEnable() { phase=0;arcTime=0; }
        public void Progress(float windup) => phase=Mathf.Clamp01(windup);

        private void LateUpdate()
        {
            ink.localScale=rest*mass.Evaluate(phase);
            if(point) point.intensity=lightIntensity*Mathf.Pow(phase,2.4f);
            arcTime+=Time.deltaTime*Mathf.Lerp(.45f,2.7f,phase*phase);
            for(int i=0;i<arcs.Length;i++)
            {
                var arc=arcs[i];
                if(!arc || !arc.gameObject.activeInHierarchy) continue;
                arc.Sample(phase<.22f+i*.07f ? .36f : arcTime+i*.17f);
            }
            for(int i=0;i<compression.Length;i++)
                if(compression[i] && compression[i].gameObject.activeInHierarchy)
                    compression[i].Sample((phase-(.68f+i*.095f))*.80f);
        }
    }
}
