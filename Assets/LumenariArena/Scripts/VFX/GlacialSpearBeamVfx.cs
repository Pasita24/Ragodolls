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
        private Vector3 origin;
        private float launched;

        public void Configure(Transform geometry, Transform release)
        {
            body = geometry;
            releaseBurst = release;
        }

        internal void Begin(Vector3 start)
        {
            origin = start;
            launched = Time.time;
            body.localScale = new Vector3(1f,1f,0f);
            releaseBurst.SetParent(transform.parent, true);
            Destroy(releaseBurst.gameObject, .85f);
        }

        private void LateUpdate()
        {
            float length = Mathf.Clamp(Vector3.Dot(transform.position-origin,transform.forward), 0, maximumLength);
            float width = thickness.Evaluate(Mathf.Clamp01(Time.time-launched));
            body.localScale = new Vector3(width,width,length);
        }
    }
}
