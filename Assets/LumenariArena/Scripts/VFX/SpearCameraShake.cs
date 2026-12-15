using UnityEngine;
using UnityEngine.Rendering;

namespace LumenariArena
{
    public sealed class SpearCameraShake : MonoBehaviour
    {
        [System.Serializable]
        private struct Pulse
        {
            public float amplitude,duration,range;
            public Pulse(float gain,float time,float distance){amplitude=gain;duration=time;range=distance;}
        }
        [SerializeField] private GlacialSpearVfx spear;
        [SerializeField] private Camera target;
        [SerializeField,Range(0,2)] private float multiplier=1;
        [SerializeField] private Pulse release=new Pulse(.047f,.15f,12);
        [SerializeField] private Pulse detonation=new Pulse(.13f,.26f,26);
        [SerializeField] private Pulse eruption=new Pulse(.042f,.18f,19);
        [SerializeField] private AnimationCurve recovery=new AnimationCurve(new Keyframe(0,1),new Keyframe(.26f,.61f),new Keyframe(1,0));
        private struct Signal { public float time,duration,gain; }
        private Signal launch,blast,ice,nova;
        [SerializeField] private Pulse novaPulse=new Pulse(.076f,.19f,14);
        public void NovaImpact(Vector3 point)=>Add(ref nova,point,novaPulse,true);
        private Matrix4x4 unshaken;
        private bool applied;
        public int AcceptedImpulses { get; private set; }
        public void Configure(GlacialSpearVfx source,Camera camera) { spear=source;target=camera; }

        private void OnEnable()
        {
            if(!spear || !target) return;
            spear.Released+=Release;spear.Detonation+=Detonate;spear.IceEruption+=Erupt;
            spear.GetComponent<LumenariCombat>().CombatReset+=Clear;
            RenderPipelineManager.beginCameraRendering+=BeforeRender;
            RenderPipelineManager.endCameraRendering+=AfterRender;
        }

        private void OnDisable()
        {
            if(spear)
            {
                spear.Released-=Release;spear.Detonation-=Detonate;spear.IceEruption-=Erupt;
                var combat=spear.GetComponent<LumenariCombat>();
                if(combat) combat.CombatReset-=Clear;
            }
            RenderPipelineManager.beginCameraRendering-=BeforeRender;
            RenderPipelineManager.endCameraRendering-=AfterRender;
            Clear();
        }

        private void Release(Vector3 p)=>Add(ref launch,p,release);
        private void Detonate(Vector3 p)=>Add(ref blast,p,detonation);
        private void Erupt(Vector3 p)=>Add(ref ice,p,eruption);

        private void Add(ref Signal signal,Vector3 point,Pulse cue,bool standalone=false)
        {
            if((!standalone && !spear.UsesGameFeelStudy) || !target || cue.duration<=0 || cue.range<=0 || multiplier<=0) return;
            float gain=cue.amplitude*Mathf.Pow(Mathf.Clamp01(1-Vector3.Distance(point,target.transform.position)/cue.range),1.4f);
            if(gain<=.0001f) return;
            signal=new Signal{time=Time.time,duration=cue.duration,gain=gain};
            AcceptedImpulses++;
        }

        private Vector3 Displacement(Signal signal)
        {
            float t=Time.time-signal.time;
            if(signal.duration<=0 || t>=signal.duration) return Vector3.zero;
            float gain=signal.gain*recovery.Evaluate(t/signal.duration);
            return new Vector3(Mathf.Sin(t*123+1.2f)*.61f,Mathf.Cos(t*111)*.83f,Mathf.Sin(t*76)*.20f)*gain;
        }

        private void BeforeRender(ScriptableRenderContext context,Camera camera)
        {
            if(camera!=target || applied) return;
            Vector3 offset=(Displacement(launch)+Displacement(blast)+Displacement(ice)+Vector3.Scale(Displacement(nova),new Vector3(.20f,1,.12f)))*multiplier;
            if(offset.sqrMagnitude<=.00000001f) return;
            unshaken=camera.worldToCameraMatrix;
            camera.worldToCameraMatrix=Matrix4x4.Translate(offset)*unshaken;
            applied=true;
        }

        private void AfterRender(ScriptableRenderContext context,Camera camera)
        {
            if(camera==target && applied) { camera.ResetWorldToCameraMatrix();applied=false; }
        }

        private void Clear()
        {
            launch=blast=ice=nova=default;
            if(applied && target) target.ResetWorldToCameraMatrix();
            applied=false;
        }
    }
}
