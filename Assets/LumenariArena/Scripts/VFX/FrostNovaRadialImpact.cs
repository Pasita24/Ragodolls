using UnityEngine;
using LumenariArena.VisualDevelopment;

namespace LumenariArena
{
    public sealed class FrostNovaRadialImpact : MonoBehaviour
    {
        [SerializeField] private CryoDetonationVfx timeline;
        [SerializeField] private Transform radialRoot;
        [SerializeField] private GroundShatterVfx shatter;
        [SerializeField] private CryoGroundFracture[] seams;
        [SerializeField] private Transform[] crystals;
        [SerializeField] private float fractureAt=.034f, crystalAt=.085f, lifetime=3.12f;
        [SerializeField] private AnimationCurve growth=AnimationCurve.EaseInOut(0,0,1,1);
        private struct Piece {public Transform visual;public Renderer renderer;public Vector3 point,scale,normal;public float delay;}
        private Piece[] poses;
        private RaycastHit ground;
        private float since;
        private bool cracked;
        private MaterialPropertyBlock ink;
        public float VisualRadius { get; private set; }

        public void Configure(CryoDetonationVfx stages,Transform disc,GroundShatterVfx stones,CryoGroundFracture[] cracks,Transform[] spikes)
        {
            timeline=stages;radialRoot=disc;shatter=stones;seams=cracks;crystals=spikes;
        }

        public void Play(RaycastHit contact,RaycastHit center,float radius,LayerMask mask)
        {
            ink=new MaterialPropertyBlock();
            VisualRadius=radius;
            ground=contact;
            radialRoot.SetPositionAndRotation(center.point,Quaternion.LookRotation(center.normal));
            timeline.SetSurface(true,true);
            timeline.gameObject.SetActive(true);
            if(shatter)Instantiate(shatter,transform).Play(center.collider,center.point,center.normal,transform.forward);
            poses=new Piece[crystals.Length];
            for(int i=0;i<crystals.Length;i++)
            {
                var crystal=crystals[i];
                Vector3 probe=crystal.position;
                if(!Physics.Raycast(probe+center.normal*1.1f,-center.normal,out var hit,2.28f,mask,QueryTriggerInteraction.Ignore)
                    || hit.collider.GetComponentInParent<HealthComponent>() || Vector3.Dot(hit.normal,center.normal)<.7f)
                {crystal.gameObject.SetActive(false);continue;}
                Vector3 outward=Vector3.ProjectOnPlane(hit.point-center.point,hit.normal).normalized;
                crystal.rotation=Quaternion.FromToRotation(Vector3.up,(hit.normal+outward*.33f).normalized)*Quaternion.Euler(0,i*61,0);
                poses[i]=new Piece{visual=crystal,renderer=crystal.GetComponent<Renderer>(),point=hit.point,normal=hit.normal,
                    scale=crystal.localScale,delay=crystalAt+Vector3.Distance(center.point,hit.point)/33f+i*.007f};
                crystal.gameObject.SetActive(false);
            }
            since=Time.time;
            Destroy(gameObject,lifetime);
        }

        private void LateUpdate()
        {
            if(poses==null)return;
            float age=Time.time-since;
            if(!cracked && age>=fractureAt)
            {
                cracked=true;
                foreach(var seam in seams){if(!seam)continue;seam.gameObject.SetActive(true);seam.Begin(ground.collider,ground.normal);}
            }
            foreach(var p in poses)
            {
                if(!p.visual || age<p.delay) continue;
                if(!p.visual.gameObject.activeSelf)p.visual.gameObject.SetActive(true);
                float lift=growth.Evaluate(Mathf.Clamp01((age-p.delay)/.21f));
                p.visual.position=p.point+p.normal*((lift-1)*.28f-.015f);
                p.visual.localScale=Vector3.Scale(p.scale,new Vector3(.82f+.18f*lift,Mathf.Max(.01f,lift),.82f+.18f*lift));
                ink.SetFloat("_Dissolve",Mathf.InverseLerp(1.16f+p.delay,2.12f+p.delay,age));
                p.renderer.SetPropertyBlock(ink);
            }
        }
    }
}
