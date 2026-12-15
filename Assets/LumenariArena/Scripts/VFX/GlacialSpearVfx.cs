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
        [SerializeField] private bool useVortexStudy;
        [SerializeField] private GlacialSpearBeamVfx accelerationBeam;
        [SerializeField] private GlacialSpearImpactVfx animeImpact;
        [SerializeField] private bool useCinematicDetonation;
        [SerializeField] private GlacialSpearBeamVfx detonationBeam;
        [SerializeField] private GlacialSpearImpactVfx detonationImpact;
        [SerializeField] private bool useGameFeelStudy;
        [SerializeField] private GlacialSpearImpactVfx gameFeelImpact;
        public bool UsesGameFeelStudy => useGameFeelStudy && useAnimeStudy && useVortexStudy &&
            useCinematicDetonation && gameFeelImpact;

        public void ConfigureGameFeelStudy(GlacialSpearImpactVfx effect)
        {
            gameFeelImpact=effect;useGameFeelStudy=true;
        }

        public void ConfigureDetonationStudy(GlacialSpearBeamVfx beam,GlacialSpearImpactVfx impact)
        {
            detonationBeam=beam;detonationImpact=impact;useCinematicDetonation=true;
        }

        public void ConfigureVortexStudy(GlacialSpearBeamVfx beam,GlacialSpearImpactVfx impact)
        {
            accelerationBeam=beam;animeImpact=impact;useVortexStudy=true;
        }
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
            if(UsesGameFeelStudy) MixStudyAudio(charging,true);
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
            var selected=animeCast ? (useVortexStudy && accelerationBeam && animeImpact ? accelerationBeam : animeBeam) :
                cinematicCast ? cinematicBeam : beamPrefab;
            if(animeCast && useVortexStudy && useCinematicDetonation && detonationBeam && detonationImpact)
                selected=detonationBeam;
            var beam = Instantiate(selected, origin, rotation, container);
            if(UsesGameFeelStudy) MixStudyAudio(beam.gameObject,false);
            if(cinematicCast)
            {
                if(subject) subject.Pulse(origin,.88f);
                CinematicReleaseDirection?.Invoke(rotation*Vector3.forward);
            }
            beam.Begin(origin);
            Released?.Invoke(origin);
            return beam;
        }

        internal void Impact(Transform container, Collider surface, Vector3 point, Vector3 normal,bool cinematic,bool revised=false,bool newDetonation=false)
        {
            if (normal.sqrMagnitude < .01f)
                normal = Vector3.up;
            var effect = Instantiate(newDetonation && UsesGameFeelStudy ? gameFeelImpact : newDetonation && detonationImpact ? detonationImpact : revised && animeImpact ? animeImpact : cinematic && cinematicImpact ? cinematicImpact : impactPrefab,
                point + normal*.06f, Quaternion.LookRotation(normal), container);
            ImpactContact?.Invoke(point);
            effect.Place(surface, point, normal, p=>
            {
                if(subject) subject.Pulse(p,1.15f);
                Detonation?.Invoke(p);
            }, p=>IceEruption?.Invoke(p));
            Impacted?.Invoke(point);
        }

        private static void MixStudyAudio(GameObject stage,bool windup)
        {
            foreach(var voice in stage.GetComponentsInChildren<AudioSource>(true))
            {
                bool travelling=voice.name.Contains("Travel");
                voice.volume=Mathf.Min(voice.volume,windup?.52f:travelling?.43f:.76f);
                voice.spatialBlend=1f;
                voice.minDistance=windup?2.35f:3f;
                voice.maxDistance=travelling?22f:windup?16f:28f;
                voice.priority=windup?114:travelling?128:88;
            }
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
