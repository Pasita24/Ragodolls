using UnityEngine;

namespace LumenariArena.VisualDevelopment
{
    public sealed class ShockwaveExhibit : MonoBehaviour
    {
        [SerializeField, Min(.2f)] private float repeatSeconds=2.35f;
        [SerializeField] private GameObject[] waves;
        private float next;

        public void Configure(GameObject[] examples) => waves=examples;

        private void OnEnable() => next=Time.time;

        private void Update()
        {
            if(Time.time<next) return;
            next=Time.time+repeatSeconds;
            foreach(var wave in waves)
            {
                wave.SetActive(false);
                wave.SetActive(true);
            }
        }
    }
}
