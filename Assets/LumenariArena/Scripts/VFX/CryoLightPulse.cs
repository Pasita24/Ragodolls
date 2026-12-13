using UnityEngine;

namespace LumenariArena
{
    [RequireComponent(typeof(Light))]
    public sealed class CryoLightPulse : MonoBehaviour
    {
        [SerializeField, Min(.01f)] private float duration=.35f;
        [SerializeField, Min(0f)] private float intensity=5f;
        [SerializeField] private AnimationCurve envelope=AnimationCurve.EaseInOut(0,1,1,0);
        private Light source;
        private float since;

        public void Configure(float seconds,float peak,AnimationCurve curve)
        {
            duration=seconds;intensity=peak;envelope=curve;
        }

        private void OnEnable()
        {
            source=GetComponent<Light>();
            since=Time.time;
            source.enabled=true;
            source.intensity=intensity*envelope.Evaluate(0);
        }

        private void LateUpdate()
        {
            float progress=Mathf.Clamp01((Time.time-since)/duration);
            source.intensity=intensity*envelope.Evaluate(progress);
            source.enabled=progress<1f && source.intensity>.001f;
        }
    }
}
