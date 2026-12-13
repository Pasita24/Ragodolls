using UnityEngine;

namespace LumenariArena
{
    [RequireComponent(typeof(LineRenderer))]
    public sealed class GlacialSpearArcVfx : MonoBehaviour
    {
        [SerializeField] private float cadence=24f;
        [SerializeField, Range(0,1)] private float visibility=.55f;
        [SerializeField] private LineRenderer halo;
        [SerializeField] private bool uneven;
        private Vector3[] anchor;
        private LineRenderer line;
        private int last=-1;
        private float authoredWidth;
        private float began;
        [SerializeField] private Vector2 timeWindow=new Vector2(0,1.3f);

        public void Configure(float starts,float ends,float duty)
        {
            timeWindow=new Vector2(starts,ends);
            visibility=duty;
        }

        public void ConfigureCinematic(LineRenderer fringe)
        {
            halo=fringe; uneven=true;
        }

        private void OnEnable()
        {
            line=GetComponent<LineRenderer>();
            if (anchor==null)
            {
                anchor=new Vector3[line.positionCount];
                line.GetPositions(anchor);
                authoredWidth=line.widthMultiplier;
            }
            began=Time.time;
            last=-1;
        }

        private void LateUpdate()
        {
            float age=Time.time-began;
            if (age<timeWindow.x || age>timeWindow.y)
            {
                line.enabled=false;
                if(halo) halo.enabled=false;
                return;
            }
            int tick=Mathf.FloorToInt(age*cadence);
            if (tick==last)
                return;
            last=tick;
            float noise=Mathf.PerlinNoise(tick*.41f,transform.localPosition.x*1.73f+transform.GetSiblingIndex()*2.97f);
            line.enabled=noise<visibility;
            if(halo) halo.enabled=line.enabled;
            if(uneven) line.widthMultiplier=authoredWidth*Mathf.Lerp(.52f,1.45f,noise);
            if (!line.enabled)
                return;
            for(int i=0;i<anchor.Length;i++)
            {
                var point=anchor[i];
                float kink=(Mathf.PerlinNoise(tick*.53f,i*2.51f+transform.GetSiblingIndex())-.5f)*.17f;
                Vector3 jitter=point+new Vector3(kink,-kink*.84f,uneven ? kink*.44f : 0);
                line.SetPosition(i,jitter);
                if(halo) halo.SetPosition(i,jitter);
            }
        }
    }
}
