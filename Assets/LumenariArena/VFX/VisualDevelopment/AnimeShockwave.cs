using UnityEngine;

namespace LumenariArena.VisualDevelopment
{
    public sealed class AnimeShockwave : MonoBehaviour
    {
        [SerializeField] private Transform geometry;
        [SerializeField] private Renderer[] layers;
        [SerializeField, Min(.01f)] private float radius=1.65f;
        [SerializeField, Min(0)] private float initialRadius;
        [SerializeField, Min(.01f)] private float expansionSpeed=1f;
        [SerializeField, Min(0)] private float residualLifetime;
        public float Duration => duration;
        public float TotalLifetime => Mathf.Max(duration,residualLifetime);
        [SerializeField, Min(.01f)] private float duration=.28f;
        [SerializeField, Range(.1f,2f)] private float width=1;
        [SerializeField, Range(0,3)] private float intensity=1;
        [SerializeField, ColorUsage(false,true)] private Color color=Color.white;
        [SerializeField] private float surfaceOffset=.025f;
        [SerializeField] private bool contracting;
        [SerializeField] private AnimationCurve expansion=Curve(.10f,.76f,1);
        [SerializeField] private AnimationCurve widthOverLifetime=Curve(1,.63f,.17f);
        [SerializeField] private AnimationCurve alphaOverLifetime=Curve(.95f,.66f,0);
        [SerializeField] private AnimationCurve emissionOverLifetime=Curve(1,.49f,.12f);
        [SerializeField] private AnimationCurve dissolve=Curve(0,.13f,.95f);
        private static readonly int Opacity=Shader.PropertyToID("_Opacity");
        private static readonly int Dissolve=Shader.PropertyToID("_Dissolve");
        private static readonly int Core=Shader.PropertyToID("_CoreIntensity");
        private static readonly int Edge=Shader.PropertyToID("_EdgeIntensity");
        private static readonly int Threshold=Shader.PropertyToID("_MaskThreshold");
        private static readonly int CoreColor=Shader.PropertyToID("_CoreColor");
        private static readonly int Secondary=Shader.PropertyToID("_SecondaryColor");
        private MaterialPropertyBlock block;
        private Vector3 restScale,restPosition;
        private float began;

        public void Configure(Transform shape,Renderer[] ink,float size,float seconds,float gain,bool inward=false)
        {
            geometry=shape;layers=ink;radius=size;duration=seconds;intensity=gain;contracting=inward;
        }

        private static AnimationCurve Curve(float start,float early,float end) => new AnimationCurve(
            new Keyframe(0,start),new Keyframe(.26f,early),new Keyframe(1,end));

        private void Awake()
        {
            if (!geometry) return;
            restScale=geometry.localScale;restPosition=geometry.localPosition;
            block=new MaterialPropertyBlock();
        }

        private void OnEnable() { began=Time.time;Sample(0); }
        private void Update() => Sample(Time.time-began);

        public void Sample(float age)
        {
            if(!geometry || block==null) return;
            float t=Mathf.Clamp01(age/duration);
            geometry.localPosition=restPosition+Vector3.forward*surfaceOffset;
            float phase=contracting?1-t:t;
            float clock=1-Mathf.Pow(1-phase,Mathf.Max(.01f,expansionSpeed));
            float radial=Mathf.LerpUnclamped(initialRadius,radius,expansion.Evaluate(clock));
            geometry.localScale=restScale*Mathf.Max(.02f,radial);
            float w=Mathf.Clamp01(width*widthOverLifetime.Evaluate(t));
            foreach(Renderer layer in layers)
            {
                if(!layer) continue;
                layer.enabled=age>=0 && age<duration;
                if(!layer.enabled) continue;
                var material=layer.sharedMaterial;
                float glow=intensity*emissionOverLifetime.Evaluate(t);
                layer.GetPropertyBlock(block);
                block.SetFloat(Opacity,material.GetFloat(Opacity)*alphaOverLifetime.Evaluate(t));
                block.SetFloat(Threshold,Mathf.Min(.88f,material.GetFloat(Threshold)+(1-w)*.35f));
                block.SetFloat(Core,material.GetFloat(Core)*glow);
                block.SetFloat(Edge,material.GetFloat(Edge)*glow);
                block.SetFloat(Dissolve,dissolve.Evaluate(t));
                block.SetColor(CoreColor,material.GetColor(CoreColor)*color);
                block.SetColor(Secondary,material.GetColor(Secondary)*color);
                layer.SetPropertyBlock(block);
            }
        }
    }
}
