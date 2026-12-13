using System;
using UnityEngine;

namespace LumenariArena
{
    public sealed class GlacialSpearVfx : MonoBehaviour
    {
        [SerializeField] private bool useFrozenBeam = true;
        [SerializeField] private GameObject chargePrefab;
        [SerializeField] private GlacialSpearBeamVfx beamPrefab;
        [SerializeField] private GlacialSpearImpactVfx impactPrefab;
        [SerializeField] private bool useCinematicV3 = true;
        [SerializeField] private GameObject cinematicCharge;
        [SerializeField] private GlacialSpearBeamVfx cinematicBeam;
        [SerializeField] private GlacialSpearImpactVfx cinematicImpact;
        [SerializeField] private bool useAnimeStudy;
        [SerializeField] private GameObject animeCharge;
        [SerializeField] private GlacialSpearBeamVfx animeBeam;
        private GameObject charging, currentChargePrefab;
        private AnimeSpearCharge anime;
        private bool animeCast;

        public void ConfigureAnimeStudy(GameObject buildup,GlacialSpearBeamVfx beam)
        {
            animeCharge=buildup;animeBeam=beam;useAnimeStudy=true;
        }
        private CryoSubjectGlow subject;
        private bool cinematicCast;
        private Transform core;
        private Vector3 coreSize;
        public bool UsesFrozenBeam => isActiveAndEnabled && useFrozenBeam && chargePrefab && beamPrefab && impactPrefab;
        public event Action<Vector3> Released;
        public event Action<Vector3> Impacted;
        public event Action<Vector3> ImpactContact;
        public event Action<Vector3> Detonation;
        public event Action<Vector3> IceEruption;
        public event Action<Vector3> CinematicReleaseDirection;

        private void Awake()
        {
            subject=GetComponent<CryoSubjectGlow>();
            GetComponent<LumenariCombat>().CombatReset+=ClearSubject;
        }

        private void OnDestroy()
        {
            var combat=GetComponent<LumenariCombat>();
            if(combat) combat.CombatReset-=ClearSubject;
        }

        public void ConfigureCinematic(GameObject buildup,GlacialSpearBeamVfx beam,GlacialSpearImpactVfx impact)
        {
            cinematicCharge=buildup; cinematicBeam=beam; cinematicImpact=impact;
        }

        public void Configure(GameObject buildup, GlacialSpearBeamVfx beam, GlacialSpearImpactVfx impact)
        {
            chargePrefab = buildup;
            beamPrefab = beam;
            impactPrefab = impact;
        }

        internal void Begin(Transform socket)
        {
            cinematicCast=useCinematicV3 && cinematicCharge && cinematicBeam && cinematicImpact;
            animeCast=cinematicCast && useAnimeStudy && animeCharge && animeBeam;
            var prefab=animeCast ? animeCharge : cinematicCast ? cinematicCharge : chargePrefab;
            if(charging && currentChargePrefab!=prefab)
            {
                charging.SetActive(false);
                Destroy(charging);
                charging=null;
            }
            if(!charging)
            {
                currentChargePrefab=prefab;
                charging = Instantiate(prefab, socket, false);
                core = charging.transform.Find("EnergyCore");
                if(core) coreSize = core.localScale;
                anime=charging.GetComponent<AnimeSpearCharge>();
            }
            Progress(0f);
            charging.SetActive(true);
        }

        internal void Progress(float phase)
        {
            if(cinematicCast && subject)
                subject.Charge(phase/.55f);
            if(anime) anime.Progress(phase/.55f);
            if (core && !anime)
                core.localScale = coreSize * Mathf.Lerp(.18f, 1.22f, Mathf.SmoothStep(0f,1f,phase/.55f));
        }

        internal void StopCharge()
        {
            if (charging)
                charging.SetActive(false);
            if(subject) subject.Charge(0f);
        }

        internal GlacialSpearBeamVfx Launch(Transform container, Vector3 origin, Quaternion rotation)
        {
            var beam = Instantiate(animeCast ? animeBeam : cinematicCast ? cinematicBeam : beamPrefab, origin, rotation, container);
            if(cinematicCast)
            {
                if(subject) subject.Pulse(origin,.88f);
                CinematicReleaseDirection?.Invoke(rotation*Vector3.forward);
            }
            beam.Begin(origin);
            Released?.Invoke(origin);
            return beam;
        }

        internal void Impact(Transform container, Collider surface, Vector3 point, Vector3 normal,bool cinematic)
        {
            if (normal.sqrMagnitude < .01f)
                normal = Vector3.up;
            var effect = Instantiate(cinematic && cinematicImpact ? cinematicImpact : impactPrefab,
                point + normal*.06f, Quaternion.LookRotation(normal), container);
            ImpactContact?.Invoke(point);
            effect.Place(surface, point, normal, p=>
            {
                if(subject) subject.Pulse(p,1.15f);
                Detonation?.Invoke(p);
            }, p=>IceEruption?.Invoke(p));
            Impacted?.Invoke(point);
        }

        private void ClearSubject()
        {
            if(subject) subject.Clear();
        }

        private void OnDisable()
        {
            StopCharge();
            ClearSubject();
        }
    }
}
