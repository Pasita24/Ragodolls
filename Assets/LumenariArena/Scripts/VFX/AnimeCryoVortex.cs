using LumenariArena.VisualDevelopment;
using UnityEngine;

namespace LumenariArena
{
    public sealed class AnimeCryoVortex : MonoBehaviour
    {
        [SerializeField] private Transform mass,sharedSpin,surfaceRing;
        [SerializeField] private Transform[] ribbons;
        [SerializeField] private LightningPropagation[] arcs;
        [SerializeField] private ParticleSystem inward;
        [SerializeField] private Light point;
        [SerializeField] private Renderer[] ink;
        [SerializeField, Range(.1f,.4f)] private float formationEnd=.18f;
        [SerializeField, Range(.45f,.95f)] private float compressionStart=.71f;
        [SerializeField, Min(0)] private float peakLight=4.2f;
        [SerializeField, Range(.2f,1)] private float wallScale=.57f, airScale=.76f;
        [SerializeField] private AnimationCurve formation=AnimationCurve.EaseInOut(0,.14f,1,1);
        [SerializeField] private AnimationCurve accumulation=AnimationCurve.EaseInOut(0,1,1,1.15f);
        [SerializeField] private AnimationCurve implosion=new AnimationCurve(
            new Keyframe(0,1.15f,0,0),new Keyframe(.45f,.82f,-1.25f,-1.25f),new Keyframe(1,.07f,-1.4f,-1.4f));
        [SerializeField] private AnimationCurve angularGain=new AnimationCurve(
            new Keyframe(0,.45f),new Keyframe(.68f,1.02f),new Keyframe(.83f,2.25f),new Keyframe(1,4.1f));
        [SerializeField] private AnimationCurve lightGain=new AnimationCurve(
            new Keyframe(0,.02f),new Keyframe(.17f,.24f),new Keyframe(.68f,.58f),
            new Keyframe(.91f,1),new Keyframe(1,.40f));
        private static readonly int Core=Shader.PropertyToID("_CoreIntensity");
        private static readonly int Edge=Shader.PropertyToID("_EdgeIntensity");
        private static readonly int Opacity=Shader.PropertyToID("_Opacity");
        private MaterialPropertyBlock block;
        private float since,duration,scale,rotatedTime,depth;
        private bool supported;
        public float Phase { get; private set; }
        public bool SurfaceRingActive => surfaceRing.gameObject.activeInHierarchy;

        public void Configure(Transform volume,Transform gyre,Transform ring,Transform[] layers,
            LightningPropagation[] forks,ParticleSystem particles,Light light,Renderer[] surfaces)
        {
            mass=volume;sharedSpin=gyre;surfaceRing=ring;ribbons=layers;arcs=forks;inward=particles;point=light;ink=surfaces;
        }

        public void Begin(float seconds,bool stationary,bool ground)
        {
            since=Time.time;duration=Mathf.Max(.01f,seconds);supported=stationary;
            rotatedTime=0;scale=ground?1f:stationary?wallScale:airScale;
            depth=ground?.89f:stationary?.68f:.96f;
            surfaceRing.gameObject.SetActive(stationary);
            transform.localScale=Vector3.one*scale;
            block ??=new MaterialPropertyBlock();
            Sample(0);
        }

        private void LateUpdate()
        {
            if(duration<=0) return;
            Phase=Mathf.Clamp01((Time.time-since)/duration);
            rotatedTime+=Time.deltaTime*angularGain.Evaluate(Phase);
            Sample(Phase);
        }

        private void Sample(float phase)
        {
            Phase=phase;
            float size=phase<formationEnd ? formation.Evaluate(phase/formationEnd) :
                phase<compressionStart ? accumulation.Evaluate(Mathf.InverseLerp(formationEnd,compressionStart,phase)) :
                implosion.Evaluate(Mathf.InverseLerp(compressionStart,1,phase));
            // The tilted bands stay outside the collision plane. Air hits wrap the contact itself.
            mass.localPosition=Vector3.forward*(supported ? .19f+size*(depth+.16f) : .08f);
            mass.localScale=new Vector3(1,1,depth)*Mathf.Max(.015f,size);
            sharedSpin.localRotation=Quaternion.Euler(11,19,rotatedTime*435);
            for(int i=0;i<ribbons.Length;i++)
                ribbons[i].localRotation=Quaternion.Euler(21+i*46,27+i*59,rotatedTime*(i%2==0?216f:-163f));
            surfaceRing.localRotation=Quaternion.Euler(0,0,-rotatedTime*325);
            surfaceRing.localScale=Vector3.one*Mathf.Max(.03f,size*1.18f);
            if(point) point.intensity=peakLight*scale*lightGain.Evaluate(phase);
            if(inward)
            {
                var velocity=inward.velocityOverLifetime;
                velocity.speedModifier=angularGain.Evaluate(phase);
            }
            foreach(var layer in ink)
            {
                if(!layer || !layer.gameObject.activeInHierarchy) continue;
                var baseInk=layer.sharedMaterial;
                layer.GetPropertyBlock(block);
                float energy=Mathf.Lerp(.48f,1.44f,lightGain.Evaluate(phase));
                block.SetFloat(Core,baseInk.GetFloat(Core)*energy);
                block.SetFloat(Edge,baseInk.GetFloat(Edge)*Mathf.Lerp(.68f,1.18f,phase));
                block.SetFloat(Opacity,baseInk.GetFloat(Opacity)*Mathf.SmoothStep(0,1,phase/.10f));
                layer.SetPropertyBlock(block);
            }
            for(int i=0;i<arcs.Length;i++)
                if(arcs[i] && arcs[i].gameObject.activeInHierarchy)
                    arcs[i].Sample(Mathf.Max(0,rotatedTime-.035f*i)*(1.65f+phase)+i*.14f);
        }
    }
}
