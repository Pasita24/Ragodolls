using UnityEngine;

namespace LumenariArena
{
    public sealed class GroundShatterVfx : MonoBehaviour
    {
        [SerializeField] private GroundShatterProfile profile;
        [SerializeField] private MeshFilter[] slabs;
        [SerializeField] private ParticleSystem rock, frosted, chips;
        [SerializeField] private AudioSource stoneCue;
        [SerializeField] private ParticleSystem landingVapor;
        private static readonly int SurfaceTint=Shader.PropertyToID("_SurfaceTint");
        private static readonly int Frost=Shader.PropertyToID("_Frost");
        private static readonly int Dissolve=Shader.PropertyToID("_Dissolve");
        private MaterialPropertyBlock properties;
        private Slab[] instances;
        private float start;
        private bool launched;
        private System.Random random;
        private Collider ground;
        private Vector3 tangentForward;
        public bool Active => instances!=null;

        private struct Slab
        {
            public Transform transform;
            public Renderer renderer;
            public Vector3 contact, normal, axis;
            public Quaternion rest;
            public float delay, height, tip;
        }

        public void Configure(GroundShatterProfile settings,MeshFilter[] pieces,ParticleSystem stones,
            ParticleSystem ice,ParticleSystem small,AudioSource cue,ParticleSystem dust)
        {
            profile=settings;slabs=pieces;rock=stones;frosted=ice;chips=small;stoneCue=cue;landingVapor=dust;
        }

        public void Play(Collider surface,Vector3 point,Vector3 normal,Vector3 attackDirection)
        {
            if(!surface || Vector3.Dot(normal,Vector3.up)<.66f) { Destroy(gameObject);return; }
            ground=surface;
            transform.SetPositionAndRotation(point,Quaternion.FromToRotation(Vector3.up,normal));
            tangentForward=Vector3.ProjectOnPlane(attackDirection,normal).normalized;
            if(tangentForward.sqrMagnitude<.01f) tangentForward=transform.forward;
            random=new System.Random(profile.randomSeed);
            properties=new MaterialPropertyBlock();
            Color tint=SurfaceColor(surface);
            instances=new Slab[Mathf.Min(slabs.Length,profile.slabCount)];
            for(int i=0;i<slabs.Length;i++)
            {
                var mesh=slabs[i];
                mesh.gameObject.SetActive(false);
                if(i>=instances.Length) continue;
                float angle=i*137.5f+Between(-15,15);
                Vector3 outward=Direction(angle);
                float radius=Mathf.Max(profile.clearCore,EffectiveRadius*Between(.56f,.89f));
                Vector3 sample=point+outward*radius;
                if(!surface.Raycast(new Ray(sample+normal*1.3f,-normal),out var hit,2.8f)
                    || Vector3.Dot(hit.normal,normal)<.61f) continue;
                var node=mesh.transform;
                var visual=mesh.GetComponent<Renderer>();
                PutColor(visual,tint,i%2==0?profile.frostAmount:0);
                node.localScale=new Vector3(Between(.64f,1.12f),Between(.75f,1.12f),Between(.66f,1.16f));
                instances[i]=new Slab{transform=node,renderer=visual,contact=hit.point,normal=hit.normal,
                    axis=Vector3.Cross(hit.normal,outward).normalized,
                    rest=Quaternion.FromToRotation(Vector3.up,hit.normal)*Quaternion.Euler(0,angle,0),
                    delay=profile.eruptionDelay+radius*profile.propagationDelayPerMeter+i*.014f,height=Between(.24f,.56f),tip=Between(26,54)};
            }
            foreach(var system in new[]{rock,frosted,chips})
            {
                var main=system.main;main.gravityModifier=profile.gravity;main.maxParticles=Mathf.Max(8,profile.debrisCount+9);
                var collision=system.collision;collision.enabled=profile.bounce>0;
                collision.bounce=profile.bounce;
                PutColor(system.GetComponent<Renderer>(),tint,system==frosted?profile.frostAmount:0);
            }
            start=Time.time;launched=false;
            Destroy(gameObject,profile.eruptionDelay+profile.lifetime+profile.dissolveDuration+.08f);
        }

        private void Update()
        {
            if(instances==null) return;
            float age=Time.time-start;
            if(!launched && age>=profile.eruptionDelay)
            {
                launched=true;
                Emit(rock,Mathf.RoundToInt(profile.debrisCount*.62f),1);
                Emit(frosted,Mathf.RoundToInt(profile.debrisCount*.38f),.89f);
                Emit(chips,Mathf.Min(9,profile.debrisCount/2),.48f);
                if(stoneCue) stoneCue.Play();
                if(landingVapor) landingVapor.Play(false);
            }
            foreach(var slab in instances)
            {
                if(!slab.transform || age<slab.delay) continue;
                float t=age-slab.delay;
                float curve=profile.uplift.Evaluate(Mathf.Clamp01(t/profile.lifetime));
                slab.transform.SetPositionAndRotation(slab.contact+slab.normal*(-.095f+curve*slab.height),
                    Quaternion.AngleAxis(curve*slab.tip,slab.axis)*slab.rest);
                if(!slab.transform.gameObject.activeSelf) slab.transform.gameObject.SetActive(true);
                slab.renderer.GetPropertyBlock(properties);
                properties.SetFloat(Dissolve,Mathf.InverseLerp(profile.lifetime*.71f,profile.lifetime+profile.dissolveDuration,t));
                slab.renderer.SetPropertyBlock(properties);
            }
        }

        private void Emit(ParticleSystem system,int count,float scale)
        {
            system.Play(false);
            for(int i=0;i<count;i++)
            {
                Vector3 world=Direction(Between(0,360));
                float radius=Between(Mathf.Max(.12f,profile.clearCore),Mathf.Max(profile.clearCore,EffectiveRadius*(profile.clearCore>0?.88f:.74f)));
                Vector3 origin=transform.position+world*radius;
                if(!ground || !ground.Raycast(new Ray(origin+transform.up*1.08f,-transform.up),out var hit,2.56f))
                    continue;
                var particle=new ParticleSystem.EmitParams{
                    position=hit.point+hit.normal*Between(.065f,.18f),
                    velocity=world*(profile.radialForce*Between(.32f,1.07f))
                        +hit.normal*(profile.verticalForce*Between(.44f,1.13f)),
                    rotation3D=new Vector3(Between(0,360),Between(0,360),Between(0,360)),
                    angularVelocity3D=new Vector3(Between(-1,1),Between(-1,1),Between(-1,1))*profile.angularVelocity,
                    startSize=Between(profile.minimumSize,profile.maximumSize)*scale,
                    startLifetime=profile.lifetime*Between(.53f,.95f),
                    startColor=Color.white
                };
                system.Emit(particle,1);
            }
        }

        private void PutColor(Renderer renderer,Color color,float frost)
        {
            renderer.GetPropertyBlock(properties);
            properties.SetColor(SurfaceTint,color);
            properties.SetFloat(Frost,frost);
            renderer.SetPropertyBlock(properties);
        }

        private Color SurfaceColor(Collider surface)
        {
            var renderer=surface.GetComponent<Renderer>();
            Material material=renderer?renderer.sharedMaterial:null;
            if(material && material.HasProperty("_BaseColor")) return material.GetColor("_BaseColor");
            if(material && material.HasProperty("_Color")) return material.GetColor("_Color");
            return profile.groundMaterialProfile;
        }

        private float EffectiveRadius => profile.impactRadius*(profile.distribution==GroundShatterProfile.Distribution.Landing?.63f:1f);

        private Vector3 Direction(float angle)
        {
            return profile.distribution==GroundShatterProfile.Distribution.Directional ?
                Quaternion.AngleAxis(Mathf.DeltaAngle(0,angle)*.43f,transform.up)*tangentForward :
                Quaternion.AngleAxis(angle,transform.up)*transform.forward;
        }

        private float Between(float a,float b) => Mathf.LerpUnclamped(a,b,(float)random.NextDouble());
    }
}
