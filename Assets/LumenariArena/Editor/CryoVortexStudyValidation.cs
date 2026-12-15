using System;
using System.Collections.Generic;
using System.Linq;
using LumenariArena.VisualDevelopment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    [InitializeOnLoad]
    internal static class CryoVortexStudyValidation
    {
        private const string Running="Lumenari.CryoVortexStudy.Running";
        private const string FinalBlast="Lumenari.CryoVortexStudy.FinalBlast";
        private const string GameFeel="Lumenari.CryoVortexStudy.GameFeel";
        private const string Failed="Lumenari.CryoVortexStudy.Failed";
        private static IEnumerator<float> steps;
        private static float next;
        private static string folder;

        static CryoVortexStudyValidation() => EditorApplication.playModeStateChanged+=Mode;

        public static void BuildAndTest()
        {
            CryoVortexStudyBuilder.Build();
            BeginTest(false);
        }

        public static void BuildAndTestDetonation()
        {
            CryoDetonationStudyBuilder.Build();
            BeginTest(true);
        }

        public static void BuildAndTestGameFeel()
        {
            GroundShatterStudyBuilder.Build();
            SessionState.SetBool(GameFeel,true);
            BeginTest(true);
        }

        private static void BeginTest(bool finalBlast)
        {
            SessionState.SetBool(FinalBlast,finalBlast);
            EditorSceneManager.OpenScene(AnimeSpearStudyBuilder.CombatScene);
            SessionState.SetBool(Running,true);
            SessionState.SetBool(Failed,false);
            EditorApplication.EnterPlaymode();
        }

        private static void Mode(PlayModeStateChange mode)
        {
            if(!SessionState.GetBool(Running,false)) return;
            if(mode==PlayModeStateChange.EnteredPlayMode)
            {
                folder=Environment.GetEnvironmentVariable("LUMENARI_CRYO_VORTEX_CAPTURE");
                Time.captureFramerate=60;
                steps=Verify().GetEnumerator();
                next=0;
                EditorApplication.update+=Step;
            }
            else if(mode==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Running);
                SessionState.EraseBool(FinalBlast);
                bool failed=SessionState.GetBool(Failed,false);
                bool gameFeel=SessionState.GetBool(GameFeel,false);
                SessionState.EraseBool(GameFeel);
                if(gameFeel && !failed)
                {
                    try {GroundShatterStudyBuilder.BindArena();}
                    catch(Exception failure){Debug.LogException(failure);failed=true;}
                }
                if(Application.isBatchMode) EditorApplication.Exit(failed?1:0);
            }
        }

        private static void Step()
        {
            if(Time.time<next) return;
            try
            {
                if(steps.MoveNext()) { next=Time.time+steps.Current;return; }
                Debug.Log("Glacial Spear URP PASSED: release and acceleration, short collision, front, ground/wall/air vortex, timing, damage, reset and Lock-on.");
            }
            catch(Exception e){Debug.LogException(e);SessionState.SetBool(Failed,true);}
            EditorApplication.update-=Step;
            steps.Dispose();
            Time.captureFramerate=0;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerable<float> Verify()
        {
            yield return .18f;
            bool r2d=SessionState.GetBool(FinalBlast,false);
            bool r2e=SessionState.GetBool(GameFeel,false);
            string firstWave=r2d?CryoDetonationStudyBuilder.First:CryoVortexStudyBuilder.First;
            string secondWave=r2d?CryoDetonationStudyBuilder.Second:CryoVortexStudyBuilder.Second;
            int peakParticles=0,peakRenderers=0,peakLights=0,peakObjects=0;
            long peakFractureBytes=0;
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            var motor=player.GetComponent<CharacterController>();
            var combat=player.GetComponent<LumenariCombat>();
            var fx=player.GetComponent<GlacialSpearVfx>();
            if(!r2e)
            {
                var selector=new SerializedObject(fx);
                selector.FindProperty("useGameFeelStudy").boolValue=false;
                selector.ApplyModifiedPropertiesWithoutUndo();
            }
            var orbit=Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var camera=Camera.main;
            var spawn=player.transform.position;
            var input=InputSystem.settings;
            var focus=input.editorInputBehaviorInPlayMode;
            var background=input.backgroundBehavior;
            input.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            var dummies=Object.FindObjectsByType<RagdollTarget>(FindObjectsSortMode.None);
            var elevated=dummies.First();
            var health=elevated.GetComponent<HealthComponent>();
            int damage=0;
            health.Damaged+=_=>damage++;
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name="Short wall test";
            wall.transform.localScale=new Vector3(4,3.7f,.22f);
            var releases=new List<float>();
            var contacts=new List<float>();
            var detonations=new List<float>();
            Vector3 impactPoint=default;
            fx.Released+=_=>releases.Add(Time.time);
            fx.ImpactContact+=at=>{ contacts.Add(Time.time);impactPoint=at; };
            fx.Detonation+=_=>detonations.Add(Time.time);
            try
            {
                string[] shots={"Ground","Wall","Flight","AirTarget"};
                for(int shot=0;shot<shots.Length;shot++)
                {
                    Keys(Key.R);yield return .24f;Keys();
                    Check(!Object.FindAnyObjectByType<SpearAccelerationWaves>() && !Object.FindAnyObjectByType<AnimeCryoVortex>() &&
                        !Object.FindAnyObjectByType<AnimeSpearFade>() && !GameObject.Find("ReleaseBurst"),"Reset clears R2C visuals");
                    foreach(var dummy in dummies) dummy.gameObject.SetActive(false);
                    wall.SetActive(shot==1);
                    wall.transform.position=spawn+new Vector3(.02f,1.7f,2.58f);
                    orbit.enabled=true;
                    if(shot>=2)
                    {
                        Keys(Key.Space);yield return .60f;Keys();
                        Teleport(motor,spawn+new Vector3(0,6,-2.4f));
                        yield return .16f;
                        Check(player.Mode==LumenariPlayerController.MovementMode.Flying,"Spear from flight");
                    }
                    orbit.ResetView(shot==2?339:357);
                    orbit.Orbit(new Vector2(0,shot==0?13:shot==2?-125:94),false);
                    yield return .15f;
                    if(shot==3)
                    {
                        elevated.gameObject.SetActive(true);
                        elevated.transform.position=player.transform.position+new Vector3(.15f,1.3f,8.2f);
                        health.Configure(40);
                        orbit.enabled=false;
                        camera.transform.LookAt(elevated.transform.position+Vector3.up);
                        Physics.SyncTransforms();
                    }
                    var recordedWaves=new Dictionary<int,(Vector3 position,Quaternion heading)>();
                    int first=0,second=0;
                    bool grew=false,collapsed=false,ring=false;
                    Vector3 priorFront=default;
                    float begin=Time.time;
                    Check(combat.TrySpear(),"Start shot "+shots[shot]);
                    bool longCapture=r2d && shot==0;
                    bool sawBlast=false,sawFractures=false,sawShatter=false;
                    var shake=player.GetComponent<SpearCameraShake>();
                    int impulseCount=shake?shake.AcceptedImpulses:0;
                    int frames=longCapture?342:139;
                    for(int i=0;i<frames;i++)
                    {
                        yield return .001f;
                        foreach(var wave in Object.FindObjectsByType<AnimeShockwave>(FindObjectsSortMode.None)
                            .Where(s=>s.name.StartsWith(firstWave) || s.name.StartsWith(secondWave)))
                        {
                            int id=wave.GetInstanceID();
                            if(!recordedWaves.TryGetValue(id,out var record))
                            {
                                recordedWaves.Add(id,(wave.transform.position,wave.transform.rotation));
                                bool release=wave.name.StartsWith(firstWave);
                                if(release) first++;else second++;
                                float travel=Vector3.Dot(wave.transform.position-combat.LastOrigin,combat.LastDirection);
                                Check(Quaternion.Angle(wave.transform.rotation,Quaternion.LookRotation(combat.LastDirection))<.25f
                                    && Mathf.Abs(travel-(release?0:3.25f))<.055f,"World-space axial wave");
                            }
                            else if((wave.transform.position-record.position).sqrMagnitude>.00001f ||
                                Quaternion.Angle(wave.transform.rotation,record.heading)>.10f)
                                throw new InvalidOperationException("Wave followed projectile or staff");
                        }
                        var span=Object.FindAnyObjectByType<AnimeSpearSpan>();
                        if(span)
                        {
                            priorFront=span.Front;
                            if(Vector3.Cross(span.Front-span.Start,combat.LastDirection).sqrMagnitude>.008f)
                                throw new InvalidOperationException("Projectile visual front diverged from original shot direction");
                        }
                        var vortex=Object.FindAnyObjectByType<AnimeCryoVortex>();
                        if(vortex)
                        {
                            grew|=vortex.Phase>.35f && vortex.Phase<.70f;
                            collapsed|=vortex.Phase>.86f;
                            ring|=vortex.SurfaceRingActive;
                        }
                        if(r2d)
                        {
                            var blast=Object.FindAnyObjectByType<CryoDetonationVfx>();
                            sawBlast|=blast!=null;
                            sawShatter|=Object.FindAnyObjectByType<GroundShatterVfx>()!=null;
                            sawFractures|=Object.FindAnyObjectByType<CryoGroundFracture>()!=null;
                            var active=GameObject.Find("Active Combat Effects").transform;
                            if(active.GetComponentInChildren<Collider>())
                                throw new InvalidOperationException("Detonation VFX contains a collider");
                            peakParticles=Mathf.Max(peakParticles,active.GetComponentsInChildren<ParticleSystem>().Sum(fx=>fx.particleCount));
                            peakRenderers=Mathf.Max(peakRenderers,active.GetComponentsInChildren<Renderer>().Count(fx=>fx.enabled));
                            peakLights=Mathf.Max(peakLights,active.GetComponentsInChildren<Light>().Count(fx=>fx.enabled&&fx.intensity>.01f));
                            peakObjects=Mathf.Max(peakObjects,active.GetComponentsInChildren<Transform>().Length-1);
                            if(r2e && blast && blast.GetComponentInChildren<AudioSource>() is AudioSource voice &&
                                (!voice.clip || voice.spatialBlend<.999f))
                                throw new InvalidOperationException("Detonation audio must be a spatial cue");
                            peakFractureBytes=Math.Max(peakFractureBytes,active.GetComponentsInChildren<CryoGroundFracture>()
                                .Sum(f=>UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(f.GetComponent<MeshFilter>().sharedMesh)));
                        }
                        if(i%2==0 && shot!=3)
                        {
                            Quaternion aim=camera.transform.rotation;
                            Vector3 look=orbit.ViewForward;
                            LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,shots[shot]);
                            if(r2e && (Quaternion.Angle(aim,camera.transform.rotation)>.001f ||
                                Vector3.Angle(look,orbit.ViewForward)>.001f))
                                throw new InvalidOperationException("Camera shake changed the aim transform");
                        }
                        if(longCapture && i%2==0 && i>=78 && i<158 && contacts.Count>0)
                        {
                            Vector3 original=camera.transform.position;
                            Quaternion direction=camera.transform.rotation;
                            camera.transform.position=impactPoint+new Vector3(5.8f,3.25f,-6.8f);
                            camera.transform.LookAt(impactPoint+Vector3.up*1.60f);
                            LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,"ThreeQuarter");
                            camera.transform.SetPositionAndRotation(original,direction);
                        }
                        if(i%2==0 && shot==0 && span && Vector3.Distance(span.Start,priorFront)>.18f)
                        {
                            Vector3 originalPosition=camera.transform.position;
                            Quaternion originalRotation=camera.transform.rotation;
                            Vector3 center=(span.Start+priorFront)*.5f;
                            camera.transform.position=center+Vector3.Cross(combat.LastDirection,Vector3.up).normalized*6.5f-combat.LastDirection*2.65f+Vector3.up*1.65f;
                            camera.transform.LookAt(center);
                            LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,"Profile");
                            camera.transform.SetPositionAndRotation(originalPosition,originalRotation);
                        }
                    }
                    Check(releases.Count==shot+1 && Mathf.Abs(releases[shot]-begin-.80f)<.055f,"Single release at original windup");
                    Check(first==1 && second==(shot==1?0:1),$"{shots[shot]} wave count {first}+{second} contact {impactPoint}");
                    Check(contacts.Count==shot+1 && detonations.Count==shot+1 &&
                        Mathf.Abs(detonations[shot]-contacts[shot]-.45f)<.04f,"One contact and one timed detonation");
                    Check(grew && collapsed && ring==(shot!=3),"Vortex formation, collapse and surface mode");
                    if(r2d) Check(sawBlast && sawFractures==(shot==0||shot==2),"Detonation and fractures match the surface");
                    if(r2e) Check(sawShatter==(shot==0||shot==2) && shake.AcceptedImpulses>=impulseCount+2,
                        "Ground-only shatter and camera impulses");
                    if(shot==1) Check(wall.GetComponent<Collider>().bounds.ClosestPoint(impactPoint)==impactPoint,"Actual short wall");
                    if(shot==0 || shot==2) Check(impactPoint.y<.30f,"Ground contact");
                    if(shot==3)
                    {
                        var effect=Object.FindAnyObjectByType<GlacialSpearImpactVfx>();
                        Check(damage==1 && health.IsDead && effect.VisibleFormationCount==0,"Single damage, no pillars in air");
                    }
                    Debug.Log($"R2C {shots[shot]}: {first}+{second} waves, contact {impactPoint}, detonation delay {detonations[shot]-contacts[shot]:F3}s");
                }

                if(r2d)
                {
                    Debug.Log($"Selected impact PEAK {peakParticles} particles, {peakRenderers} renderers, {peakLights} lights, {peakObjects} visual objects; fracture meshes {peakFractureBytes} bytes.");
                    Keys(Key.R);yield return .24f;Keys();
                    foreach(var dummy in dummies) dummy.gameObject.SetActive(false);
                    orbit.enabled=true;
                    orbit.ResetView(357);
                    orbit.Orbit(new Vector2(0,13),false);
                    var toggle=new SerializedObject(fx);
                    toggle.FindProperty("useVortexStudy").boolValue=false;
                    toggle.ApplyModifiedPropertiesWithoutUndo();
                    yield return .15f;
                    Check(combat.TrySpear(),"V3 comparison from the same angle");
                    for(int frame=0;frame<164;frame++)
                    {
                        yield return .001f;
                        if(frame%2==0) LumenariIceBoltVfxSmoke.Capture(camera,folder,frame/2,"CompareV3");
                    }
                    Check(!Object.FindAnyObjectByType<CryoDetonationVfx>(),"V3 can be recovered for comparison");
                }
                foreach(var shader in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                    .SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.shader).Distinct())
                    Check(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"URP material "+shader);
                Keys(Key.R);yield return .25f;Keys();
                Check(!Object.FindAnyObjectByType<AnimeCryoVortex>() && !Object.FindAnyObjectByType<GlacialSpearImpactVfx>(),
                    "Reset clears aftermath");
            }
            finally
            {
                Object.Destroy(wall);
                input.editorInputBehaviorInPlayMode=focus;
                input.backgroundBehavior=background;
                InputSystem.RemoveDevice(keyboard);
            }

            var arena=EditorSceneManager.LoadSceneAsyncInPlayMode(LumenariArenaBuilder.ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
            while(!arena.isDone) yield return .02f;
            yield return .15f;
            var locked=Object.FindAnyObjectByType<GlacialSpearVfx>();
            locked.ConfigureAnimeStudy(CryoVortexStudyBuilder.Prefab("VFX_GlacialSpear_Charge_V4"),
                CryoVortexStudyBuilder.Prefab("VFX_GlacialSpear_Beam_V4").GetComponent<GlacialSpearBeamVfx>());
            locked.ConfigureVortexStudy(CryoVortexStudyBuilder.Prefab(CryoVortexStudyBuilder.BeamName).GetComponent<GlacialSpearBeamVfx>(),
                CryoVortexStudyBuilder.Prefab(CryoVortexStudyBuilder.ImpactName).GetComponent<GlacialSpearImpactVfx>());
            if(r2d) locked.ConfigureDetonationStudy(CryoVortexStudyBuilder.Prefab(CryoDetonationStudyBuilder.Beam).GetComponent<GlacialSpearBeamVfx>(),
                CryoVortexStudyBuilder.Prefab(CryoDetonationStudyBuilder.Impact).GetComponent<GlacialSpearImpactVfx>());
            if(r2e) locked.ConfigureGameFeelStudy(GroundShatterStudyBuilder.Impact);
            using var lockTest=LumenariFrozenSpearVfxSmoke.Verify(true,true);
            while(lockTest.MoveNext()) yield return lockTest.Current;
            if(r2e)
            {
                var waves=Object.FindAnyObjectByType<ArenaWaveManager>();
                Check(waves && !waves.IsFinished,"Short arena wave, lock-on and reset");
                var visual=EditorSceneManager.LoadSceneAsyncInPlayMode(AnimeSpearStudyBuilder.VisualScene,
                    new LoadSceneParameters(LoadSceneMode.Single));
                while(!visual.isDone) yield return .02f;
                yield return .15f;
                var lab=Object.FindAnyObjectByType<VisualDevelopmentLab>();
                lab.Show(5);lab.SetAngle(-14,23);lab.SetLight(0);lab.SetBloom(false);
                var view=Object.FindAnyObjectByType<Camera>();
                bool shatter=false;
                for(int frame=0;frame<171;frame++)
                {
                    yield return .001f;
                    shatter |= Object.FindAnyObjectByType<GroundShatterVfx>()!=null;
                    if(frame==104) lab.SetBloom(true);
                    if(frame%2==0) LumenariIceBoltVfxSmoke.Capture(view,folder,frame/2,"Shatter");
                    if(frame==65)
                        foreach(var shader in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                            .SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.shader).Distinct())
                            Check(shader.isSupported && !ShaderUtil.ShaderHasError(shader),"Ground Shatter URP shader "+shader);
                }
                Check(shatter,"Ground Shatter station plays");
            }
        }
    }
}
