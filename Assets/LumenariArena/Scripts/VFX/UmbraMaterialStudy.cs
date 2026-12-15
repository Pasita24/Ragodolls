using UnityEngine;

namespace LumenariArena
{
    public sealed class UmbraMaterialStudy : MonoBehaviour
    {
        [SerializeField] private Material body, joints;
        [SerializeField, Min(.05f)] private float dissolveDuration = 1.1f;
        private static readonly int Dissolve = Shader.PropertyToID("_Dissolve");
        private MaterialPropertyBlock block;

        public void Paint(Transform actor)
        {
            foreach (var renderer in actor.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.sharedMaterial && renderer.sharedMaterial.name == "M_UmbraBody") renderer.sharedMaterial = body;
                else if (renderer.sharedMaterial && renderer.sharedMaterial.name == "M_UmbraJoints") renderer.sharedMaterial = joints;
            }
        }

        public void PreviewCleanup(Transform actor,float remaining)
        {
            float value = Mathf.Clamp(1-remaining/dissolveDuration,0,.96f);
            if (value > 0) SetDissolve(actor,value);
        }

        public void SetDissolve(Transform actor,float amount)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var renderer in actor.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.sharedMaterial != body && renderer.sharedMaterial != joints) continue;
                renderer.GetPropertyBlock(block);
                block.SetFloat(Dissolve,amount);
                renderer.SetPropertyBlock(block);
            }
        }

        public void Configure(Material main,Material detail) { body=main; joints=detail; }
    }
}
