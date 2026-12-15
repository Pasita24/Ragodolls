using UnityEngine;


namespace LumenariArena
{
    public sealed class FrostNovaVfx : MonoBehaviour
    {
        [SerializeField] private bool useNovaV2=true;
        [SerializeField] private GameObject chargePrefab;
        [SerializeField] private FrostNovaRadialImpact impactPrefab;
        [SerializeField] private SkinnedMeshRenderer shaft;
        [SerializeField] private Transform staff;
        [SerializeField] private SpearCameraShake cameraShake;
        private GameObject charge;
        private TrailRenderer trail;
        private Light light;
        private Transform orbitInk;
        private Mesh sample;
        private Transform anchor;
        public bool UsesNovaV2 => isActiveAndEnabled && useNovaV2 && impactPrefab && chargePrefab;
        public event System.Action<Vector3,float> Presented;

        public void Configure(GameObject buildup,FrostNovaRadialImpact impact,SkinnedMeshRenderer stave,
            Transform bone,SpearCameraShake shake)
        {
            chargePrefab=buildup;impactPrefab=impact;shaft=stave;staff=bone;cameraShake=shake;
        }

        private Vector3 SampleButt(Vector3 axis)
        {
            if(!shaft) return staff ? staff.position : transform.position;
            if(!sample) sample=new Mesh();
            shaft.BakeMesh(sample);
            float best=float.PositiveInfinity;
            Vector3 point=shaft.transform.position;
            foreach(Vector3 v in sample.vertices)
            {
                Vector3 p=shaft.transform.TransformPoint(v);
                float distance=Vector3.Dot(axis,p);
                if(distance<best){ best=distance;point=p; }
            }
            return point;
        }

        public void Begin(Transform socket)
        {
            if(!UsesNovaV2)return;
            if(!charge)
            {
                charge=Instantiate(chargePrefab,socket,false);
                light=charge.GetComponentInChildren<Light>();
                orbitInk=charge.transform.Find("Charge ink");
                anchor=new GameObject("Frost Nova staff trail anchor").transform;
                anchor.SetParent(staff,false);
                Vector3 axis=(socket.position-shaft.bounds.center).normalized;
                anchor.position=SampleButt(axis);
                trail=charge.GetComponentInChildren<TrailRenderer>();
                trail.transform.SetParent(anchor,false);
                trail.gameObject.SetActive(false);
            }
            charge.SetActive(true);
            trail.Clear();
            light.intensity=0;
            if(orbitInk)orbitInk.localScale=Vector3.one*.07f;
        }

        public void Progress(float t)
        {
            if(!charge || !charge.activeSelf)return;
            if(orbitInk)orbitInk.localScale=Vector3.one*Mathf.Lerp(.07f,.27f,Mathf.SmoothStep(0,1,t));
            if(light) light.intensity=Mathf.Pow(t,2.4f)*2.35f;
            bool descending=t>.76f;
            if(trail && trail.gameObject.activeSelf!=descending) trail.gameObject.SetActive(descending);
        }

        public void Stop()
        {
            if(charge)charge.SetActive(false);
            if(trail){trail.Clear();trail.gameObject.SetActive(false);}
        }

        public bool Release(Transform container,Vector3 damageCenter,float radius,LayerMask mask)
        {
            if(!UsesNovaV2)return false;
            Vector3 butt=SampleButt(Vector3.up);
            if(!Floor(butt,mask,out var contact) && !Floor(damageCenter,mask,out contact))return false;
            if(!Floor(damageCenter,mask,out var center))center=contact;
            var effect=Instantiate(impactPrefab,contact.point,Quaternion.LookRotation(contact.normal),container);
            effect.Play(contact,center,radius,mask);
            if(cameraShake)cameraShake.NovaImpact(contact.point);
            Presented?.Invoke(contact.point,Vector3.Distance(butt,contact.point));
            return true;
        }

        private bool Floor(Vector3 p,LayerMask mask,out RaycastHit floor)
        {
            if(MagicProjectile.Sweep(p+Vector3.up*.66f,0,Vector3.down,2.5f,mask,transform,out floor))
                return Vector3.Dot(floor.normal,Vector3.up)>=.62f;
            return false;
        }

        private void OnDisable()=>Stop();
        private void OnDestroy(){if(sample)Destroy(sample);}
    }
}
