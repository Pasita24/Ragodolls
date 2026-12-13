using UnityEngine;

namespace LumenariArena
{
    public sealed class AnimeSpearFade : MonoBehaviour
    {
        private float beginning, duration;
        private Vector3 initialSize;
        private AnimationCurve envelope;
        private Renderer[] layers;
        private MaterialPropertyBlock properties;
        private static readonly int Dissolve=Shader.PropertyToID("_Dissolve");
        private static readonly int Opacity=Shader.PropertyToID("_Opacity");

        public void Configure(float lifetime,Vector3 size,AnimationCurve curve)
        {
            beginning=Time.time;duration=lifetime;initialSize=size;envelope=curve;
            layers=GetComponentsInChildren<Renderer>();
            properties=new MaterialPropertyBlock();
            Destroy(gameObject,duration);
        }

        private void LateUpdate()
        {
            float age=Mathf.Clamp01((Time.time-beginning)/duration);
            float gain=envelope.Evaluate(age);
            transform.localScale=new Vector3(initialSize.x*gain,initialSize.y*gain,initialSize.z);
            foreach(var layer in layers)
            {
                if(!layer) continue;
                layer.GetPropertyBlock(properties);
                if(layer.sharedMaterial.HasProperty(Dissolve)) properties.SetFloat(Dissolve,age*.8f);
                if(layer.sharedMaterial.HasProperty(Opacity))
                    properties.SetFloat(Opacity,layer.sharedMaterial.GetFloat(Opacity)*gain);
                layer.SetPropertyBlock(properties);
            }
        }
    }
}
