using UnityEngine;

namespace LumenariArena
{
    public sealed class AnimeSpearSpan : MonoBehaviour
    {
        [SerializeField] private bool connectToRelease=true;
        [SerializeField,Range(.2f,1f)] private float axialWidth=.55f;
        [SerializeField,Min(.1f)] private float trailingLength=8.8f;
        [SerializeField,Range(0,.35f)] private float impactPersistence=.15f;
        [SerializeField] private AnimationCurve dissipation=AnimationCurve.EaseInOut(0,1,1,.035f);
        private static readonly int Dissolve=Shader.PropertyToID("_Dissolve");
        private static readonly int Opacity=Shader.PropertyToID("_Opacity");
        private Transform view;

        public void Begin()
        {
            var camera=Camera.main;
            view=camera ? camera.transform : null;
        }

        public float OpticalWidth(Vector3 origin,Vector3 heading,float width)
        {
            if(!view) return width;
            float axial=Mathf.Abs(Vector3.Dot(heading,(origin-view.position).normalized));
            return width*Mathf.Lerp(1f,axialWidth,Mathf.SmoothStep(0,1,Mathf.InverseLerp(.72f,.995f,axial)));
        }

        public Vector3 Start { get; private set; }
        public Vector3 Front { get; private set; }
        public bool ConnectToRelease => connectToRelease;

        public float Length(Vector3 start,Vector3 front,Vector3 heading)
        {
            Start=start;Front=front;
            float travelled=Mathf.Max(0,Vector3.Dot(front-start,heading));
            return connectToRelease?travelled:Mathf.Min(travelled,trailingLength);
        }

        public void Persist(Transform body,Vector3 front,Vector3 origin,Vector3 heading,float width)
        {
            float length=Length(origin,front,heading);
            if(impactPersistence<=0 || length<=.025f) return;
            Transform container=transform.parent;
            Vector3 scale=new Vector3(width,width,length);
            body.SetParent(container,true);
            body.position=front;
            body.rotation=transform.rotation;
            body.localScale=scale;
            foreach(AudioSource source in body.GetComponentsInChildren<AudioSource>())
                source.Stop();
            foreach(var arc in body.GetComponentsInChildren<VisualDevelopment.LightningPropagation>())
                arc.gameObject.SetActive(false);
            var tail=body.gameObject.AddComponent<AnimeSpearFade>();
            tail.Configure(impactPersistence,scale,dissipation);
        }
    }
}

