using UnityEngine;

namespace LumenariArena
{
    public sealed class GlacialSpearBeamVfx : MonoBehaviour
    {
        [SerializeField] private Transform body;
        [SerializeField] private Transform releaseBurst;
        [SerializeField, Min(.1f)] private float maximumLength = 5.8f;
        [SerializeField] private AnimationCurve thickness = new AnimationCurve(
            new Keyframe(0,.7f), new Keyframe(.075f,1.25f), new Keyframe(.21f,1), new Keyframe(1,.76f));
        public bool Cinematic => cinematic;
        [SerializeField] private bool cinematic;
        [SerializeField] private bool cinematicDetonation;
        public bool CinematicDetonation => cinematicDetonation;
        private AnimeSpearSpan span;
        private SpearAccelerationWaves waves;
        public bool HasAccelerationWaves => waves;
        private Vector3 origin;
        private float launched;

        public void Configure(Transform geometry, Transform release)
        {
            body = geometry;
            releaseBurst = release;
        }

        internal void Begin(Vector3 start)
        {
            span = GetComponent<AnimeSpearSpan>();
            origin = start;
            waves=GetComponent<SpearAccelerationWaves>();
            if(waves) waves.Begin(start,transform.rotation,transform.parent);
            launched = Time.time;
            body.localScale = new Vector3(1f,1f,0f);
            if(span)
            {
                span.Begin();
                span.Length(start,start,transform.forward);
            }
            releaseBurst.SetParent(transform.parent, true);
            Destroy(releaseBurst.gameObject, .85f);
        }

        internal void FinishVisual(Vector3 front)
        {
            if(waves) waves.Advance(front);
            if(!span || !body) return;
            span.Persist(body,front,origin,transform.forward,VisualWidth());
            body=null;
        }

        private float VisualWidth()
        {
            float width = thickness.Evaluate(Mathf.Clamp01(Time.time-launched));
            return span ? span.OpticalWidth(origin,transform.forward,width) : width;
        }

        private void LateUpdate()
        {
            if(!body) return;
            if(waves) waves.Advance(transform.position);
            float length = span ? span.Length(origin,transform.position,transform.forward) :
                Mathf.Clamp(Vector3.Dot(transform.position-origin,transform.forward), 0, maximumLength);
            float width = VisualWidth();
            body.localScale = new Vector3(width,width,length);
        }
    }
}
