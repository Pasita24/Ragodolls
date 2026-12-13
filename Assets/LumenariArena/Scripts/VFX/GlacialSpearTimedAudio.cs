using UnityEngine;

namespace LumenariArena
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class GlacialSpearTimedAudio : MonoBehaviour
    {
        [SerializeField, Range(0f,.2f)] private float pitchVariation=.045f;
        [SerializeField, Min(0f)] private float delay;

        [SerializeField, Range(.45f,2f)] private float basePitch=1f;

        public void Configure(float startDelay,float initialPitch=1f)
        {
            delay=startDelay;basePitch=initialPitch;
        }

        private void OnEnable()
        {
            var source=GetComponent<AudioSource>();
            source.pitch=basePitch*Random.Range(1f-pitchVariation,1f+pitchVariation);
            source.PlayDelayed(delay);
        }

        private void OnDisable() => GetComponent<AudioSource>().Stop();
    }
}
