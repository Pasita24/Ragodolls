using UnityEngine;

namespace LumenariArena.VisualDevelopment
{
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class LightningPropagation : MonoBehaviour
    {
        [SerializeField] private Mesh[] strokes;
        [SerializeField] private Transform origin, target;
        [SerializeField] private int randomSeed = 712;
        [SerializeField, Min(.35f)] private float interval = .58f;
        [SerializeField, Range(.08f,.16f)] private float propagationDuration = .12f;
        [SerializeField] private AnimationCurve propagationCurve = new AnimationCurve(
            new Keyframe(0,0,.25f,.25f), new Keyframe(.28f,.17f,1.14f,1.14f), new Keyframe(1,1,1.15f,1.15f));
        [SerializeField, Range(.7f,2f)] private float branchPropagationSpeed = 1;
        [SerializeField, Range(.025f,.05f)] private float peakDuration = .035f;
        [SerializeField, Range(.5f,1.8f)] private float peakIntensity = 1.08f;
        [SerializeField, Range(.06f,.15f)] private float afterglowDuration = .10f;
        [SerializeField, Range(0,.5f)] private float returnPulseInfluence = .22f;
        [SerializeField] private AnimationCurve widthCurve = AnimationCurve.Linear(0,.46f,1,1);
        [SerializeField, Range(.05f,1)] private float playbackSpeed = 1;

        private static readonly int Travel = Shader.PropertyToID("_Travel");
        private static readonly int Decay = Shader.PropertyToID("_Decay");
        private static readonly int Pulse = Shader.PropertyToID("_Pulse");
        private MeshFilter filter;
        private Renderer surface;
        private MaterialPropertyBlock properties;
        private int previousTick = int.MinValue;
        private float elapsed;
        private Vector3 baseScale;
        private Vector3 startPoint, endPoint;

        public void Configure(Mesh[] meshes,int seed,float cadence,float gain)
        {
            strokes=meshes; randomSeed=seed; interval=cadence; peakIntensity=gain;
        }

        private void Awake()
        {
            filter=GetComponent<MeshFilter>();
            surface=GetComponent<Renderer>();
            properties=new MaterialPropertyBlock();
            baseScale=transform.localScale;
        }

        private void OnEnable() { elapsed=0; previousTick=int.MinValue; }
        private void Update()
        {
            elapsed+=Time.deltaTime*playbackSpeed;
            Sample(elapsed);
        }

        public void Sample(float time)
        {
            if (!filter || strokes == null || strokes.Length == 0) return;
            int tick=Mathf.FloorToInt(time/interval);
            if (tick!=previousTick)
            {
                previousTick=tick;
                var random=new System.Random(unchecked(randomSeed+tick*7919));
                Mesh stroke=strokes[random.Next(strokes.Length)];
                filter.sharedMesh=stroke;
                transform.localScale=Vector3.Scale(baseScale,new Vector3(.84f+.31f*(float)random.NextDouble(),1,1));
                if (origin && target)
                {
                    var vertices=stroke.vertices;
                    var uv=stroke.uv;
                    startPoint=Center(0);
                    endPoint=Center(1);

                    Vector3 Center(float x)
                    {
                        Vector3 sum=Vector3.zero;
                        int count=0;
                        for (int i=0;i<uv.Length;i++)
                        {
                            if (!Mathf.Approximately(uv[i].x,x) || uv[i].y>1.01f) continue;
                            sum+=vertices[i]; count++;
                        }
                        return count==0 ? Vector3.zero : sum/count;
                    }
                }
            }
            if (origin && target)
            {
                Vector3 authored=endPoint-startPoint;
                Transform parent=transform.parent;
                Vector3 localOrigin=parent ? parent.InverseTransformPoint(origin.position) : origin.position;
                Vector3 localTarget=parent ? parent.InverseTransformPoint(target.position) : target.position;
                Vector3 direction=localTarget-localOrigin;
                if (authored.sqrMagnitude>.0001f && direction.sqrMagnitude>.0001f)
                {
                    Quaternion rotation=Quaternion.FromToRotation(authored,direction);
                    transform.localRotation=rotation;
                    float scale=direction.magnitude/authored.magnitude;
                    transform.localScale=Vector3.one*scale;
                    transform.localPosition=localOrigin-rotation*(startPoint*scale);
                }
            }
            float age=time-tick*interval;
            float after=Mathf.Max(0,age-propagationDuration-peakDuration);
            surface.enabled=age<propagationDuration+peakDuration+afterglowDuration;
            if (!surface.enabled) return;

            float phase=Mathf.Clamp01(age/propagationDuration);
            float progress=Mathf.Clamp01(propagationCurve.Evaluate(phase));
            float glow=age<propagationDuration ? Mathf.Lerp(.22f,.66f,phase*phase) :
                peakIntensity*Mathf.Pow(1-Mathf.Clamp01(after/afterglowDuration),1.65f);
            float returnGlow=after>0 ? returnPulseInfluence*(1-after/afterglowDuration) : 0;
            properties.SetVector(Travel,new Vector4(progress,propagationDuration,.045f/branchPropagationSpeed,
                Mathf.Max(0,age-propagationDuration)));
            properties.SetVector(Decay,new Vector4(after,afterglowDuration,returnGlow,
                Mathf.Max(.3f,widthCurve.Evaluate(phase))));
            properties.SetFloat(Pulse,glow);
            surface.SetPropertyBlock(properties);
        }
    }
}
