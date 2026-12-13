using UnityEngine;

namespace LumenariArena
{
    public sealed class CryoVortexVfx : MonoBehaviour
    {
        [SerializeField] private Transform sphere;
        [SerializeField] private Transform[] rotors;
        [SerializeField] private AnimationCurve compression=new AnimationCurve(new Keyframe(0,.26f),
            new Keyframe(.27f,1), new Keyframe(.77f,1.10f), new Keyframe(.92f,.48f),new Keyframe(1,.07f));
        [SerializeField] private AnimationCurve spinSpeed=new AnimationCurve(new Keyframe(0,.60f),new Keyframe(.76f,1.1f),new Keyframe(1,3.1f));
        [SerializeField, Min(.05f)] private float duration=.45f;
        private float since;

        public void Configure(Transform shape,Transform[] streamers)
        {
            sphere=shape;rotors=streamers;
        }

        public void Begin(float seconds)
        {
            duration=seconds;
            since=Time.time;
        }

        private void OnEnable() => since=Time.time;

        private void LateUpdate()
        {
            float t=Mathf.Clamp01((Time.time-since)/duration);
            sphere.localScale=Vector3.one*compression.Evaluate(t);
            for(int i=0;i<rotors.Length;i++)
            {
                float speed=spinSpeed.Evaluate(t)*(i%2==0 ? 270f : -190f)*(1f+i*.20f);
                rotors[i].Rotate(Vector3.forward,speed*Time.deltaTime,Space.Self);
            }
        }
    }
}
