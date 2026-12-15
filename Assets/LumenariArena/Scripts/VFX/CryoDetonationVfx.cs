using UnityEngine;

namespace LumenariArena
{
    // Only the presence of a surface changes this composition. Collision and damage are upstream.
    public sealed class CryoDetonationVfx : MonoBehaviour
    {
        [System.Serializable]
        public struct Layer
        {
            public GameObject visual;
            [Min(0)] public float delay;
            [Min(0)] public float lifetime;
            public bool groundOnly;
        }
        [SerializeField] private Layer[] layers;
        [SerializeField,Range(.2f,1)] private float wallScale=.62f, airScale=.75f;
        private bool ground;
        private float began;

        public void Configure(Layer[] sequence) => layers=sequence;

        public void SetSurface(bool stationary,bool floor)
        {
            ground=floor;
            transform.localScale=Vector3.one*(floor?1:stationary?wallScale:airScale);
        }

        private void OnEnable() { began=Time.time;Tick(0); }
        private void Update() => Tick(Time.time-began);

        private void Tick(float age)
        {
            foreach(var layer in layers)
            {
                if(!layer.visual) continue;
                bool visible=(!layer.groundOnly || ground) && age>=layer.delay &&
                    (layer.lifetime<=0 || age<layer.delay+layer.lifetime);
                if(layer.visual.activeSelf!=visible) layer.visual.SetActive(visible);
            }
        }
    }
}
