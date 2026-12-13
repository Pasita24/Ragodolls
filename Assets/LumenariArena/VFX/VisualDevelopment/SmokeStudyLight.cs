using UnityEngine;

namespace LumenariArena.VisualDevelopment
{
    public sealed class SmokeStudyLight : MonoBehaviour
    {
        [SerializeField] private Light cyanLight;
        [SerializeField] private Renderer[] smokeLayers;
        [SerializeField, Min(.2f)] private float cycle=3.25f;
        [SerializeField, Min(0)] private float brightness=2.1f;
        [SerializeField] private AnimationCurve envelope=new AnimationCurve(
            new Keyframe(0,0),new Keyframe(.08f,.23f),new Keyframe(.35f,1f),
            new Keyframe(.83f,.43f),new Keyframe(1.42f,0));

        private static readonly int Source=Shader.PropertyToID("_CyanSource");
        private static readonly int Strength=Shader.PropertyToID("_CyanStrength");
        private MaterialPropertyBlock properties;
        private float start;

        public void Configure(Light source,Renderer[] layers)
        {
            cyanLight=source;smokeLayers=layers;
        }

        private void OnEnable() => start=Time.time;
        private void Update() => Sample(Time.time-start);

        public void Sample(float time)
        {
            if (!cyanLight) return;
            float glow=Mathf.Max(0,envelope.Evaluate(Mathf.Repeat(time,cycle)))*brightness;
            cyanLight.intensity=glow;
            properties ??=new MaterialPropertyBlock();
            Vector3 point=cyanLight.transform.position;
            foreach (Renderer layer in smokeLayers)
            {
                if (!layer) continue;
                layer.GetPropertyBlock(properties);
                properties.SetVector(Source,new Vector4(point.x,point.y,point.z,cyanLight.range));
                properties.SetFloat(Strength,glow);
                layer.SetPropertyBlock(properties);
            }
        }
    }
}
