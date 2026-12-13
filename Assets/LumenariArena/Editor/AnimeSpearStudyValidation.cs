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
    internal static class AnimeSpearStudyValidation
    {
        private const string Running="Lumenari.AnimeSpearStudy.Running";
        private const string Failed="Lumenari.AnimeSpearStudy.Failed";
        private static IEnumerator<float> steps;
        private static float next;
        private static string folder;

        static AnimeSpearStudyValidation() => EditorApplication.playModeStateChanged+=Mode;

        public static void BuildAndTest()
        {
            AnimeSpearStudyBuilder.Build();
            Test();
        }

        public static void Test()
        {
            EditorSceneManager.OpenScene(AnimeSpearStudyBuilder.VisualScene);
            SessionState.SetBool(Running,true);
            SessionState.SetBool(Failed,false);
            EditorApplication.EnterPlaymode();
        }

        private static void Mode(PlayModeStateChange mode)
        {
            if(!SessionState.GetBool(Running,false)) return;
            if(mode==PlayModeStateChange.EnteredPlayMode)
            {
                folder=Environment.GetEnvironmentVariable("LUMENARI_ANIME_SPEAR_CAPTURE");
                Time.captureFramerate=60;
                steps=Verify().GetEnumerator();
                next=0;
                EditorApplication.update+=Step;
            }
            else if(mode==PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Running);
                if(Application.isBatchMode) EditorApplication.Exit(SessionState.GetBool(Failed,false)?1:0);
            }
        }

        private static void Step()
        {
            if(Time.time<next) return;
            try
            {
                if(steps.MoveNext()) {next=Time.time+steps.Current;return;}
                Debug.Log("Anime spear study passed in URP: shockwaves, original windup, ground and air, span, real collision, cancel, reset and lock-on.");
            }
            catch(Exception e){Debug.LogException(e);SessionState.SetBool(Failed,true);}
            EditorApplication.update-=Step;
            steps.Dispose();
            Time.captureFramerate=0;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerable<float> Verify()
        {
            yield return .12f;
            var lab=Object.FindAnyObjectByType<VisualDevelopmentLab>();
            lab.Show(4);lab.SetAngle(-13,26);lab.SetLight(0);lab.SetBloom(false);
            Check(lab.ActiveStation==4,"Fifth study station");
            var exhibit=Object.FindAnyObjectByType<ShockwaveExhibit>();
            exhibit.enabled=false;
            var waves=Object.FindObjectsByType<AnimeShockwave>(FindObjectsSortMode.None);
            Check(waves.Length==3,"Three independent shockwaves");
            var waveCamera=Object.FindAnyObjectByType<Camera>();
            for(int i=0;i<39;i++)
            {
                yield return .001f;
                foreach(var wave in waves) wave.Sample(i/120f);
                LumenariIceBoltVfxSmoke.Capture(waveCamera,folder,i,"Waves");
            }
            CheckShaders();

            // Load the lab without altering its actual in-game camera or its lighting.
            var scene=EditorSceneManager.LoadSceneAsyncInPlayMode(AnimeSpearStudyBuilder.CombatScene,new LoadSceneParameters(LoadSceneMode.Single));
            while(!scene.isDone) yield return .02f;
            yield return .20f;
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat=player.GetComponent<LumenariCombat>();
            var spear=player.GetComponent<GlacialSpearVfx>();
            var orbit=Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var camera=Camera.main;
            var motor=player.GetComponent<CharacterController>();
            var definition=AssetDatabase.LoadAssetAtPath<SpellDefinition>("Assets/LumenariArena/Combat/Spell_GlacialSpear.asset");
            Check(definition.castTime==.8f && definition.projectileSpeed==18 && definition.damage==40 &&
                definition.radius==.23f && definition.cooldown==3,"Original spell parameters");
            var input=InputSystem.settings;
            var editorFocus=input.editorInputBehaviorInPlayMode;
            var background=input.backgroundBehavior;
            input.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name="Temporary validation wall";
            var spawn=player.transform.position;
            wall.transform.position=spawn+new Vector3(0,2.0f,10.5f);
            wall.transform.localScale=new Vector3(7,5,.28f);
            int releases=0, impacts=0, peakParticles=0, peakRenderers=0, peakLights=0;
            int releaseCount=0;
            Vector3 impact=default;
            spear.Released+=_=>releases++;
            spear.Impacted+=p=>{impacts++;impact=p;};
            try
            {
                for(int variant=0;variant<3;variant++)
                {
                    Keys(Key.R);yield return .23f;Keys();
                    var settings=new SerializedObject(spear);
                    settings.FindProperty("useAnimeStudy").boolValue=variant>0;
                    settings.ApplyModifiedPropertiesWithoutUndo();
                    if(variant==2)
                    {
                        wall.SetActive(false);
                        Keys(Key.Space);yield return .58f;Keys();
                        Teleport(motor,spawn+new Vector3(0,6,-2));
                        yield return .18f;
                        Check(player.Mode==LumenariPlayerController.MovementMode.Flying,"Hover before downward release");
                    }
                    foreach(var target in Object.FindObjectsByType<RagdollTarget>(FindObjectsSortMode.None))
                        target.gameObject.SetActive(false);
                    orbit.ResetView(variant==2?333:357);
                    orbit.Orbit(new Vector2(0,variant==2?-125:91),false);
                    yield return .14f;
                    string label=variant==0?"GroundV3":variant==1?"GroundV4":"AirV4";
                    Debug.Log($"Anime Spear {label} pose {player.transform.position}, aim {camera.transform.forward}, wall {wall.transform.position}");
                    Check(combat.TrySpear(),"Start "+label);
                    float started=Time.time;
                    bool sawGrowth=false, sawFade=false;
                    float previous=-1,firstRelease=-1;
                    for(int i=0;i<128;i++)
                    {
                        yield return .001f;
                        if(firstRelease<0 && releases>releaseCount) firstRelease=Time.time-started;
                        var beam=Object.FindAnyObjectByType<AnimeSpearSpan>();
                        if(beam && variant>0)
                        {
                            Transform geometry=beam.transform.Find("BeamGeometry");
                            float projected=Vector3.Dot(beam.Front-beam.Start,beam.transform.forward);
                            if(geometry)
                            {
                                Check(Mathf.Abs(geometry.localScale.z-projected)<.37f &&
                                    Vector3.Cross(beam.Front-beam.Start,combat.LastDirection).magnitude<.1f,
                                    "Beam tracks the real rectilinear front");
                                sawGrowth |= projected>2 && projected>previous;
                                previous=projected;
                            }
                        }
                        var fade=Object.FindAnyObjectByType<AnimeSpearFade>();
                        if(fade && variant>0)
                        {
                            sawFade=true;
                            Check(Vector3.Dot(fade.transform.position-impact,combat.LastDirection)<.09f,
                                "Persisted geometry ends at spherecast contact, before surface");
                        }
                        if(i%2==0) LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,label);
                        if(variant==1 && i%2==0 && i>=48 && i<91 && beam && previous>2)
                        {
                            Vector3 oldPosition=camera.transform.position;
                            Quaternion oldRotation=camera.transform.rotation;
                            Vector3 center=Vector3.Lerp(beam.Start,beam.Front,.51f);
                            Vector3 side=Vector3.Cross(Vector3.up,combat.LastDirection).normalized;
                            camera.transform.position=center+side*7.1f+Vector3.up*1.65f;
                            camera.transform.LookAt(center);
                            LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,"Profile");
                            camera.transform.SetPositionAndRotation(oldPosition,oldRotation);
                        }
                        if(variant>0 && !Object.FindAnyObjectByType<GlacialSpearImpactVfx>())
                        {
                            var active=GameObject.Find("Active Combat Effects").transform;
                            var charge=Object.FindAnyObjectByType<AnimeSpearCharge>();
                            peakParticles=Mathf.Max(peakParticles,active.GetComponentsInChildren<ParticleSystem>().Sum(x=>x.particleCount)+
                                (charge?charge.GetComponentsInChildren<ParticleSystem>().Sum(x=>x.particleCount):0));
                            peakRenderers=Mathf.Max(peakRenderers,active.GetComponentsInChildren<Renderer>().Count(x=>x.enabled)+
                                (charge?charge.GetComponentsInChildren<Renderer>().Count(x=>x.enabled):0));
                            peakLights=Mathf.Max(peakLights,active.GetComponentsInChildren<Light>().Count(x=>x.enabled && x.intensity>.01f)+
                                (charge?charge.GetComponentsInChildren<Light>().Count(x=>x.enabled && x.intensity>.01f):0));
                        }
                    }
                    Check(releases==++releaseCount && Mathf.Abs(firstRelease-.80f)<.05f,"Only one release on original frame "+label);
                    Check(impacts==variant+1,"Exactly one impact "+label);
                    if(variant>0) Check(sawGrowth && sawFade,"Connection and brief visual persistence "+label);
                    if(variant==1) Check(wall.GetComponent<Collider>().bounds.ClosestPoint(impact)==impact,
                        $"World wall contact point {impact}, wall {wall.transform.position}");
                    if(variant==2) Check(impact.y<.28f && combat.LastDirection.y<-.18f,"Downward air shot on floor");
                }
                CheckShaders();

                Keys(Key.R);yield return .23f;Keys();
                Check(!Object.FindAnyObjectByType<AnimeSpearSpan>() && !Object.FindAnyObjectByType<AnimeSpearFade>() &&
                    !GameObject.Find("ReleaseBurst"),"Reset clears beam, persisted geometry and audio");
                Check(combat.TrySpear(),"Begin interruptible charge");
                yield return .35f;
                Check(combat.TryDodge(Vector3.right),"Cancel charge through dodge");
                yield return .62f;
                Check(releases==releaseCount && !Object.FindAnyObjectByType<AnimeSpearCharge>(),
                    "Cancel releases no projectile and deactivates charge particles, light and audio");
                Debug.Log($"V4 pre-impact peak: {peakParticles} particles, {peakRenderers} renderers, {peakLights} temporary lights.");
            }
            finally
            {
                Object.Destroy(wall);
                input.editorInputBehaviorInPlayMode=editorFocus;
                input.backgroundBehavior=background;
                InputSystem.RemoveDevice(keyboard);
            }
            var arena=EditorSceneManager.LoadSceneAsyncInPlayMode(LumenariArenaBuilder.ScenePath,new LoadSceneParameters(LoadSceneMode.Single));
            while(!arena.isDone) yield return .02f;
            yield return .15f;
            var locked=Object.FindAnyObjectByType<GlacialSpearVfx>();
            const string prefabs="Assets/LumenariArena/VFX/Prefabs/";
            locked.ConfigureAnimeStudy(AssetDatabase.LoadAssetAtPath<GameObject>(prefabs+"VFX_GlacialSpear_Charge_V4.prefab"),
                AssetDatabase.LoadAssetAtPath<GameObject>(prefabs+"VFX_GlacialSpear_Beam_V4.prefab").GetComponent<GlacialSpearBeamVfx>());
            using var lockTest=LumenariFrozenSpearVfxSmoke.Verify(true,true);
            while(lockTest.MoveNext()) yield return lockTest.Current;
        }

        private static void CheckShaders()
        {
            foreach(var shader in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)
                .SelectMany(renderer=>renderer.sharedMaterials).Where(m=>m).Select(m=>m.shader).Distinct())
                Check(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader),"URP shader "+shader);
        }
    }
}

