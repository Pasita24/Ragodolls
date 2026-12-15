using System.Collections.Generic;
using UnityEngine;

namespace LumenariArena
{
    public sealed class LumenariMaterialEnergy : MonoBehaviour
    {
        [SerializeField] private LumenariCombat combat;
        [SerializeField] private float idle = .04f;
        [SerializeField] private float charge = .62f;
        [SerializeField] private float release = 1.15f;
        [SerializeField] private float releaseDecay = 9f;
        [SerializeField] private Renderer model;
        private static readonly int Energy = Shader.PropertyToID("_MagicEnergy");
        private static readonly int Crystal = Shader.PropertyToID("_Crystal");
        private static readonly int EyeMap = Shader.PropertyToID("_EyeMap");
        private readonly List<(Renderer renderer,int index,float factor)> slots = new();
        private MaterialPropertyBlock block;
        private int lastRelease;
        private float pulse;
        public float CurrentEnergy { get; private set; }

        private void OnEnable()
        {
            block ??= new MaterialPropertyBlock();
            slots.Clear();
            var renderers = model ? new[] { model } : GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (var renderer in renderers)
            {
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var material = materials[i];
                    if (!material || !material.HasProperty(Energy)) continue;
                    if (material.GetFloat(Crystal) > .01f) slots.Add((renderer,i,1));
                    else if (material.GetFloat(EyeMap) > .5f) slots.Add((renderer,i,.45f));
                }
            }
            if (combat) combat.CombatReset += ResetPulse;
            ResetPulse();
        }

        private void OnDisable()
        {
            if (combat) combat.CombatReset -= ResetPulse;
            Apply(idle);
        }

        private void LateUpdate()
        {
            if (!combat) return;
            bool released = combat.Releases != lastRelease;
            if (released)
            {
                lastRelease = combat.Releases;
                pulse = release;
            }
            else pulse = Mathf.MoveTowards(pulse,0,Time.deltaTime*releaseDecay);
            float buildup = combat.InWindup ? charge * Mathf.SmoothStep(0,1,combat.VisualCastPhase/.55f) : 0;
            Apply(idle + Mathf.Max(buildup,pulse));
        }

        private void ResetPulse()
        {
            lastRelease = combat ? combat.Releases : 0;
            pulse = 0;
            Apply(idle);
        }

        private void Apply(float value)
        {
            CurrentEnergy = value;
            foreach (var slot in slots)
            {
                if (!slot.renderer) continue;
                slot.renderer.GetPropertyBlock(block,slot.index);
                block.SetFloat(Energy,value*slot.factor);
                slot.renderer.SetPropertyBlock(block,slot.index);
            }
        }
    }
}
