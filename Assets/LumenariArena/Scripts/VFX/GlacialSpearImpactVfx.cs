using System.Collections.Generic;
using UnityEngine;

namespace LumenariArena
{
    public sealed class GlacialSpearImpactVfx : MonoBehaviour
    {
        [SerializeField] private Transform giantIcePillars, secondaryCrystals;
        [SerializeField] private GameObject eruptionSound, iceFragments;
        [SerializeField, Min(0f)] private float growthDelay = .18f, stagger = .018f;
        [SerializeField, Min(.01f)] private float growthDuration = .27f;
        [SerializeField] private AnimationCurve growth = new AnimationCurve(new Keyframe(0,0),new Keyframe(.42f,.82f),new Keyframe(1,1));
        [SerializeField, Min(0f)] private float dissolveStart = 1.9f, dissolveEnd = 2.82f;
        [SerializeField, Min(.1f)] private float duration = 3.3f;
        [SerializeField,Min(0)] private float riseDepth;
        [SerializeField,Min(0)] private float secondaryDelay=.065f;
        [SerializeField,Min(0)] private float emissionAfterGrowth;
        private static readonly int Emission = Shader.PropertyToID("_Emission");
        private static readonly int Dissolve = Shader.PropertyToID("_Dissolve");
        private readonly List<Formation> formations = new List<Formation>(24);
        private MaterialPropertyBlock properties;
        private float started;

        public int VisibleFormationCount => formations.Count;

        private struct Formation
        {
            public Transform mesh;
            public Renderer renderer;
            public Vector3 scale, root, normal;
            public float delay;
        }

        public void Configure(Transform pillars,Transform secondary,GameObject eruption,GameObject fragments)
        {
            giantIcePillars=pillars; secondaryCrystals=secondary; eruptionSound=eruption; iceFragments=fragments;
        }

        internal void Place(Collider surface, Vector3 point, Vector3 normal,
            System.Action<Vector3> detonation = null, System.Action<Vector3> eruption = null)
        {
            properties = new MaterialPropertyBlock();
            started = Time.time;
            var sequence=GetComponent<CryoImpactSequence>();
            float delay=sequence ? sequence.EruptionDelay : growthDelay;
            bool staticSurface = surface && !surface.GetComponentInParent<HealthComponent>() &&
                (!surface.attachedRigidbody || surface.attachedRigidbody.isKinematic);
            if (staticSurface)
            {
                bool ground = Vector3.Dot(normal,Vector3.up) >= .66f;
                Anchor(giantIcePillars, surface, point, normal, ground ? giantIcePillars.childCount : 3, ground ? 1f : .43f,delay);
                Anchor(secondaryCrystals, surface, point, normal, ground ? secondaryCrystals.childCount : 5, ground ? 1f : .58f,delay);
            }
            giantIcePillars.gameObject.SetActive(formations.Count>0);
            secondaryCrystals.gameObject.SetActive(formations.Count>0);
            if (sequence)
                started += sequence.Begin(surface,point,normal,staticSurface,formations.Count>0,eruptionSound,detonation,eruption);
            else if (eruptionSound)
                eruptionSound.SetActive(formations.Count>0);
            if (iceFragments)
                iceFragments.transform.localPosition = Vector3.forward*.07f;
            Destroy(gameObject,duration+Mathf.Max(0,started-Time.time));
        }

        private void Anchor(Transform group, Collider surface, Vector3 point, Vector3 normal, int count, float scale,float delay)
        {
            for (int i=0; i<group.childCount; i++)
            {
                var bone=group.GetChild(i);
                if (!bone.gameObject.activeSelf)
                    continue;
                Vector3 local=bone.localPosition;
                Vector3 sample=point+(transform.right*local.x+transform.up*local.y)*scale;
                if (i>=count || !surface.Raycast(new Ray(sample+normal*.90f,-normal),out var contact,1.85f) ||
                    Vector3.Dot(contact.normal,normal)<.72f)
                {
                    bone.gameObject.SetActive(false);
                    continue;
                }

                var size=bone.localScale*scale;
                Quaternion rotation=Quaternion.FromToRotation(Vector3.up,contact.normal)*bone.localRotation;
                bone.SetPositionAndRotation(contact.point-contact.normal*.025f,rotation);
                bone.localScale = new Vector3(size.x*.66f,.001f,size.z*.66f);
                formations.Add(new Formation {mesh=bone,renderer=bone.GetComponent<Renderer>(),scale=size,
                    root=bone.position, normal=contact.normal,
                    delay=delay+i*stagger+(group==secondaryCrystals ? secondaryDelay : 0f)});
            }
        }

        private void LateUpdate()
        {
            float age=Time.time-started;
            for (int i=0;i<formations.Count;i++)
            {
                var form=formations[i];
                float grown=growth.Evaluate(Mathf.Clamp01((age-form.delay)/growthDuration));
                form.mesh.localScale=new Vector3(form.scale.x*Mathf.Lerp(.66f,1f,grown),
                    Mathf.Max(.001f,form.scale.y*grown), form.scale.z*Mathf.Lerp(.66f,1f,grown));
                float fade=Mathf.InverseLerp(dissolveStart+i*.008f,dissolveEnd+i*.008f,age);
                if(riseDepth>0)
                    form.mesh.position=form.root-form.normal*(riseDepth*(1-grown));
                if(emissionAfterGrowth>0)
                    properties.SetFloat(Emission,emissionAfterGrowth*(1-fade)*Mathf.Lerp(.66f,1f,grown));
                properties.SetFloat(Dissolve,fade);
                form.renderer.SetPropertyBlock(properties);
            }
        }
    }
}
