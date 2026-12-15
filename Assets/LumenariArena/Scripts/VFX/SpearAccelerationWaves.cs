using LumenariArena.VisualDevelopment;
using UnityEngine;

namespace LumenariArena
{
    public sealed class SpearAccelerationWaves : MonoBehaviour
    {
        [SerializeField] private AnimeShockwave releaseWave, secondaryWave;
        [SerializeField, Min(.05f)] private float secondaryWaveDistance=3.25f;
        [SerializeField, Min(0)] private float secondaryWaveDelay=.12f;
        private Vector3 origin;
        private Quaternion heading;
        private Transform container;
        private float began;
        private bool emitted;
        public bool SecondaryEmitted => emitted;
        public float SecondaryDistance => secondaryWaveDistance;

        public void Configure(AnimeShockwave release,AnimeShockwave secondary)
        {
            releaseWave=release;secondaryWave=secondary;
        }

        public void Begin(Vector3 point,Quaternion orientation,Transform effects)
        {
            origin=point;heading=orientation;container=effects;
            began=Time.time;emitted=false;
            Emit(releaseWave,origin);
        }

        public void Advance(Vector3 front)
        {
            if(emitted || !secondaryWave || Time.time-began<secondaryWaveDelay) return;
            Vector3 direction=heading*Vector3.forward;
            if(Vector3.Dot(front-origin,direction)<secondaryWaveDistance) return;
            emitted=true;
            Emit(secondaryWave,origin+direction*secondaryWaveDistance);
        }

        private void Emit(AnimeShockwave prefab,Vector3 point)
        {
            if(!prefab) return;
            var wave=Instantiate(prefab,point,heading,container);
            Destroy(wave.gameObject,wave.TotalLifetime);
        }
    }
}
