using UnityEngine;

namespace LumenariArena.VisualDevelopment
{
    public sealed class LightningStudyPulse : MonoBehaviour
    {
        [SerializeField] private Mesh[] authoredStrokes;
        [SerializeField] private int seed=712;
        [SerializeField, Min(.09f)] private float interval=.47f;
        [SerializeField, Range(.024f,.24f)] private float duration=.114f;
        [SerializeField, Range(0,1)] private float variation=.30f;
        [SerializeField, Range(.5f,2f)] private float amplitude=1f;
        [SerializeField] private AnimationCurve envelope=new AnimationCurve(new Keyframe(0,.27f),
            new Keyframe(.14f,1f),new Keyframe(.38f,.72f),new Keyframe(.60f,.80f),new Keyframe(1,0));
        private static readonly int Pulse=Shader.PropertyToID("_Pulse");
        private MeshFilter shape;
        private Renderer surface;
        private MaterialPropertyBlock properties;
        private int previousTick=int.MinValue;
        private float since,pulseDuration,pulseIntensity;
        private Vector3 baseScale;

        public void Configure(Mesh[] strokes,int patternSeed,float rate,float persistence,float gain)
        {
            authoredStrokes=strokes;seed=patternSeed;interval=rate;duration=persistence;amplitude=gain;
        }

        private void Awake()
        {
            shape=GetComponent<MeshFilter>();
            surface=GetComponent<Renderer>();
            properties=new MaterialPropertyBlock();
            baseScale=transform.localScale;
        }

        private void OnEnable() => since=Time.time;
        private void Update() => Sample(Time.time-since);

        public void Sample(float time)
        {
            if(!shape || authoredStrokes.Length==0)
                return;
            int tick=Mathf.FloorToInt(time/interval);
            if(tick!=previousTick)
            {
                previousTick=tick;
                var random=new System.Random(seed+tick*7919);
                shape.sharedMesh=authoredStrokes[random.Next(authoredStrokes.Length)];
                float elongation=1+((float)random.NextDouble()*2-1)*variation*.42f;
                float width=1+((float)random.NextDouble()*2-1)*variation*.73f;
                transform.localScale=Vector3.Scale(baseScale,new Vector3(elongation,width,1));
                pulseDuration=duration*Mathf.Lerp(1-variation*.6f,1+variation*.6f,(float)random.NextDouble());
                pulseIntensity=amplitude*Mathf.Lerp(.66f,1,(float)random.NextDouble());
            }
            float phase=(time-tick*interval)/pulseDuration;
            surface.enabled=phase<1;
            properties.SetFloat(Pulse,Mathf.Clamp01(envelope.Evaluate(Mathf.Clamp01(phase))*pulseIntensity));
            surface.SetPropertyBlock(properties);
        }
    }
}
