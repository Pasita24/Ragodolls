using UnityEngine;
namespace LumenariArena
{
    public sealed class GroundShatterExhibit : MonoBehaviour
    {
        [SerializeField] private GroundShatterVfx prefab;
        [SerializeField] private Collider floor;
        [SerializeField] private CryoGroundFracture fractureTemplate;
        private GroundShatterVfx current;
        private CryoGroundFracture fracture;
        private float next;
        public void Configure(GroundShatterVfx effect,Collider surface,CryoGroundFracture fracture)
        {
            prefab=effect;floor=surface;fractureTemplate=fracture;
        }
        private void OnEnable()=>next=Time.time+.17f;
        private void OnDisable()
        {
            if(current)Destroy(current.gameObject);
            if(fracture)Destroy(fracture.gameObject);
        }
        private void Update()
        {
            if(Time.time<next) return;
            next=Time.time+3.4f;
            if(current)Destroy(current.gameObject);
            current=Instantiate(prefab,transform);
            Vector3 point=floor.bounds.center+Vector3.up*floor.bounds.extents.y;
            current.Play(floor,point,Vector3.up,Vector3.forward);
            if(fracture)Destroy(fracture.gameObject);
            if(fractureTemplate)
            {
                fracture=Instantiate(fractureTemplate,point,Quaternion.LookRotation(Vector3.up),transform);
                fracture.gameObject.SetActive(true);
                fracture.Begin(floor,Vector3.up);
            }
        }
    }
}
