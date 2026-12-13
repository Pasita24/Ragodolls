using System.Collections.Generic;
using UnityEngine;

namespace LumenariArena
{
    [DefaultExecutionOrder(160)]
    public sealed class CryoSubjectGlow : MonoBehaviour
    {
        [SerializeField,Range(0,1)] private float maximumFill=.30f;
        [SerializeField,Min(.1f)] private float impactRange=9f;
        private static readonly int Emission=Shader.PropertyToID("_Emission");
        private static readonly int ColorKey=Shader.PropertyToID("_EmissionColor");
        private static readonly int Eye=Shader.PropertyToID("_EyeMap");
        private readonly List<Slot> slots=new List<Slot>();
        private MaterialPropertyBlock block;
        private float charge, impulse, since;
        private bool applied;

        private struct Slot
        {
            public SkinnedMeshRenderer renderer;
            public int index;
            public float emission;
            public Color color;
        }

        private void Awake()
        {
            block=new MaterialPropertyBlock();
            foreach(var renderer in GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var mat=materials[i];
                    if(mat && mat.HasProperty(Emission) && mat.HasProperty(ColorKey) &&
                        (!mat.HasProperty(Eye) || mat.GetFloat(Eye)<.5f))
                        slots.Add(new Slot{renderer=renderer,index=i,emission=mat.GetFloat(Emission),color=mat.GetColor(ColorKey)});
                }
            }
        }

        internal void Charge(float progress) => charge=Mathf.Clamp01(progress)*.36f;

        internal void Pulse(Vector3 point,float strength)
        {
            impulse=Mathf.Max(impulse,strength*(1-Mathf.Clamp01(Vector3.Distance(point,transform.position)/impactRange)));
            since=Time.time;
        }

        internal void Clear()
        {
            charge=impulse=0f;
            if(applied)
                Apply(0f);
        }

        private void LateUpdate()
        {
            float residual=impulse*Mathf.Pow(Mathf.Clamp01(1-(Time.time-since)/.20f),2);
            if(residual<=0)
                impulse=0;
            float amount=Mathf.Clamp01(charge+residual)*maximumFill;
            if(amount>.001f || applied)
                Apply(amount);
        }

        private void Apply(float amount)
        {
            foreach(var slot in slots)
            {
                slot.renderer.GetPropertyBlock(block,slot.index);
                block.SetFloat(Emission,slot.emission+amount);
                block.SetColor(ColorKey,slot.color+new Color(.11f,.54f,.81f,0)*Mathf.Clamp01(amount*2.8f));
                slot.renderer.SetPropertyBlock(block,slot.index);
            }
            applied=amount>.001f;
        }

        private void OnDisable() => Clear();
    }
}
