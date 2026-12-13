using UnityEngine;

namespace LumenariArena.VisualDevelopment
{
    public sealed class EnergyStudyRotation : MonoBehaviour
    {
        [SerializeField] private Vector3 axis=new Vector3(.28f,1f,.12f);
        [SerializeField] private float degreesPerSecond=82;
        public void Configure(Vector3 spin,float speed) {axis=spin; degreesPerSecond=speed;}
        private void Update() => transform.Rotate(axis,degreesPerSecond*Time.deltaTime,Space.Self);
    }
}
