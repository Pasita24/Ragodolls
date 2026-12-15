using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    [InitializeOnLoad]
    internal static class FastFlightVfxValidation
    {
        private const string Key = "Lumenari.FastFlightVfxValidation";
        private static IEnumerator<float> steps;
        private static float resume;
        private static bool failed;

        static FastFlightVfxValidation() => EditorApplication.playModeStateChanged += OnMode;

        public static void Lab() => Start("Lumenari_VFXLab");
        public static void Arena() => Start("Lumenari_Arena");

        private static void Start(string scene)
        {
            if (scene == "Lumenari_Arena") StageDash();
            else EditorSceneManager.OpenScene("Assets/LumenariArena/Scenes/" + scene + ".unity");
            SessionState.SetString(Key, scene);
            EditorApplication.EnterPlaymode();
        }

        private static void OnMode(PlayModeStateChange mode)
        {
            string scene = SessionState.GetString(Key, "");
            if (scene.Length == 0) return;
            if (mode == PlayModeStateChange.EnteredPlayMode)
            {
                steps = Verify(scene == "Lumenari_Arena").GetEnumerator();
                EditorApplication.update += Step;
            }
            else if (mode == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseString(Key);
                if (Application.isBatchMode) EditorApplication.Exit(failed ? 1 : 0);
            }
        }

        private static void Step()
        {
            if (Time.time < resume) return;
            try
            {
                if (steps.MoveNext()) { resume = Time.time + steps.Current; return; }
                Debug.Log("FAST FLIGHT DIRECTED VALIDATION PASSED");
            }
            catch (Exception error) { failed = true; Debug.LogException(error); }
            steps.Dispose();
            EditorApplication.update -= Step;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerable<float> Verify(bool arena)
        {
            Time.captureFramerate = 60;
            yield return .35f;
            var player = UnityEngine.Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat = player.GetComponent<LumenariCombat>();
            var settings = InputSystem.settings;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var camera = Camera.main;
            var folder = Environment.GetEnvironmentVariable("LUMENARI_FLIGHT_CAPTURE");
            void Keys(params UnityEngine.InputSystem.Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            var controller = player.GetComponent<CharacterController>();
            try
            {
                if (arena)
                {
                    var waves = UnityEngine.Object.FindAnyObjectByType<ArenaWaveManager>();
                    var timing = new SerializedObject(waves);
                    timing.FindProperty("preparation").floatValue = .12f;
                    timing.FindProperty("telegraphTime").floatValue = .09f;
                    timing.ApplyModifiedPropertiesWithoutUndo();
                    combat.ResetCombat();
                    yield return .72f;
                    var enemy = waves.LiveEnemies.First();
                    var targetLock = player.GetComponent<LumenariLockOn>();
                    var dash = player.GetComponent<LumenariDashPresentation>();
                    Check(dash && dash.UsesV2,"Candidate Dash V2 active in Arena");
                    Check(!player.GetComponentInChildren<LumenariFastFlightVfx>(),"Arena retains existing Fast Flight");
                    var origin = player.transform.position;
                    Teleport(enemy.GetComponent<CharacterController>(), origin + Vector3.forward * 9);
                    UnityEngine.Object.FindAnyObjectByType<LumenariThirdPersonCamera>().enabled = false;
                    camera.transform.position = origin + new Vector3(.65f,1.6f,-3f);
                    camera.transform.LookAt(enemy.AimTarget.position);
                    Physics.SyncTransforms();
                    targetLock.Toggle();
                    Check(targetLock.Selected == enemy,"Acquire target from Arena camera");
                    Check(combat.TryDodge(Vector3.left),"Ground Dash V2 while locked");
                    for (int frame=0;frame<20;frame++)
                    {
                        yield return .001f;
                        if (frame == 3 || frame == 7 || frame == 12)
                            CaptureAngles(camera,folder,player.transform.position,"GroundDash",frame);
                    }
                    Check(targetLock.Selected == enemy,"Ground Dash V2 keeps Lock-on");
                    yield return 1.05f;
                    Keys(UnityEngine.InputSystem.Key.Space);
                    yield return .22f;
                    Keys();
                    yield return .45f;
                    Check(player.Mode == LumenariPlayerController.MovementMode.Flying,"Air Dash test airborne");
                    Check(combat.TryDodge((Vector3.right + Vector3.up*.38f).normalized),"Diagonal Air Dash V2 while locked");
                    for (int frame=0;frame<20;frame++)
                    {
                        yield return .001f;
                        if (frame == 3 || frame == 7 || frame == 12)
                            CaptureAngles(camera,folder,player.transform.position,"AirDash",frame);
                    }
                    Check(targetLock.Selected == enemy,"Air Dash V2 keeps Lock-on");
                    var study = AssetDatabase.LoadAssetAtPath<GameObject>(
                        "Assets/LumenariArena/VFX/Prefabs/VFX_Lumenari_FastFlight.prefab");
                    var effect = UnityEngine.Object.Instantiate(study,player.transform);
                    effect.transform.localPosition = Vector3.up * .8f;
                    var flight = effect.GetComponent<LumenariFastFlightVfx>();
                    Keys(UnityEngine.InputSystem.Key.LeftShift,UnityEngine.InputSystem.Key.D);
                    yield return 1.12f;
                    Check(flight.Fast && targetLock.Selected == enemy,"Fast Flight VFX and Lock-on coexist in the Arena candidate");
                    UnityEngine.Object.Destroy(effect);
                    yield break;
                }

                var fx = player.GetComponentInChildren<LumenariFastFlightVfx>();
                var wind = fx.GetComponentInChildren<AudioSource>();
                float baseFov = camera.fieldOfView;
                Keys(UnityEngine.InputSystem.Key.Space);
                yield return .22f;
                Keys(UnityEngine.InputSystem.Key.LeftShift);
                yield return .52f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying,"Hover after takeoff");
                Check(!fx.Fast && fx.RingCount==0 && fx.FovOffset==0 && !wind.isPlaying,"Shift-hover leaves presentation idle");
                var originLab = player.transform.position;
                Keys(UnityEngine.InputSystem.Key.LeftShift,UnityEngine.InputSystem.Key.D,UnityEngine.InputSystem.Key.Space);
                bool seenFast = false;
                for (int i=0;i<64;i++)
                {
                    yield return .001f;
                    if (i%2==0) LumenariIceBoltVfxSmoke.Capture(camera,folder,i/2,"Accelerate");
                    seenFast |= fx.Fast;
                }
                Check(seenFast && fx.Fast && fx.RingCount==1,"One ring after crossing actual speed threshold");
                Check(player.transform.position.y>originLab.y+.7f && player.ActualVelocity.y>1,"Fast diagonal ascent uses real 3D motion");
                Check(fx.FovOffset>3 && wind.isPlaying && Mathf.Approximately(camera.fieldOfView,baseFov),"Wind and render-only FOV active");
                Keys(UnityEngine.InputSystem.Key.LeftShift,UnityEngine.InputSystem.Key.D,UnityEngine.InputSystem.Key.LeftCtrl);
                for(int i=0;i<31;i++)
                {
                    yield return .001f;
                    LumenariIceBoltVfxSmoke.Capture(camera,folder,i,"Descend");
                }
                Check(fx.RingCount==1 && player.ActualVelocity.y<-.3f,"No repeated ring during sustained flight and descent");
                Check(combat.TryIceBolt(),"Airborne Ice Bolt accepted");
                yield return .20f;
                Check(fx.FovOffset<1 && wind.volume<.08f,"Ice Bolt ducks flight presentation");
                Keys();
                yield return .85f;
                Check(fx.Weight<.01f && fx.FovOffset==0 && !wind.isPlaying,"Hover restores FOV and stops wind");
                Teleport(controller,originLab);
                Keys(UnityEngine.InputSystem.Key.LeftShift,UnityEngine.InputSystem.Key.A);
                yield return 1.05f;
                Check(fx.Fast && fx.RingCount==2,"A new valid transition can emit one ring");
                Check(combat.TrySpear(),"Airborne Glacial Spear accepted");
                yield return .13f;
                Check(combat.TryDodge(Vector3.right),"Aerial Dash cancels Spear");
                Keys();
                yield return .22f;
                Check(!fx.Fast && fx.RingCount==2 && fx.FovOffset<1,"Dash cannot create a Fast Flight ring");
                combat.ResetCombat();
                yield return .08f;
                Check(fx.RingCount==0 && fx.FovOffset==0 && !wind.isPlaying && fx.GetComponentsInChildren<ParticleSystem>().All(p=>p.particleCount==0),
                    "Reset clears rings, particles, sound and FOV");
                var clearance = originLab + Vector3.up*3;
                Teleport(controller,clearance);
                var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obstacle.transform.position = clearance + Vector3.right*1.8f;
                obstacle.transform.localScale = new Vector3(.5f,6,6);
                Physics.SyncTransforms();
                Keys(UnityEngine.InputSystem.Key.LeftShift,UnityEngine.InputSystem.Key.D);
                yield return .95f;
                Check(player.transform.position.x-clearance.x<1.8f && !fx.Fast && fx.RingCount==0,
                    "Blocked movement cannot trigger the acceleration ring");
                UnityEngine.Object.Destroy(obstacle);
                Keys();
                yield return .49f;
                Keys(UnityEngine.InputSystem.Key.Space);
                yield return .07f;
                Keys();
                yield return .06f;
                Keys(UnityEngine.InputSystem.Key.LeftShift,UnityEngine.InputSystem.Key.Space);
                yield return .09f;
                Check(player.Mode == LumenariPlayerController.MovementMode.FastDescent && !fx.Fast && fx.RingCount==0,
                    "Existing Fast Descent does not trigger Fast Flight effects");
                Keys();
                Debug.Log("Fast Flight prefab: " + fx.GetComponentsInChildren<Renderer>().Length + " persistent renderers, " +
                    fx.GetComponentsInChildren<Light>().Length + " added lights");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }

        private static void CaptureAngles(Camera camera,string folder,Vector3 position,string name,int frame)
        {
            Vector3 previous = camera.transform.position;
            Quaternion rotation = camera.transform.rotation;
            foreach (var offset in new[] { new Vector3(2.5f,1.15f,2.7f), new Vector3(-3,1.15f,0) })
            {
                camera.transform.position = position + offset;
                camera.transform.LookAt(position + Vector3.up*.75f);
                LumenariIceBoltVfxSmoke.Capture(camera,folder,frame,name+(offset.x>0?"Front":"Side"));
            }
            camera.transform.SetPositionAndRotation(previous,rotation);
        }

        public static void SaveApprovedDash()
        {
            StageDash();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();
        }

        private static void StageDash()
        {
            const string root = "Assets/LumenariArena/";
            EditorSceneManager.OpenScene(root + "Scenes/Lumenari_Arena.unity");
            var actor = UnityEngine.Object.FindAnyObjectByType<LumenariPlayerController>();
            var renderer = actor.GetComponentInChildren<Animator>();
            renderer.runtimeAnimatorController = EditorTools.DashV2Builder.Controller(renderer,"Lumenari_Arena");
            var dash = actor.GetComponent<LumenariDashPresentation>();
            if (!dash) dash = actor.gameObject.AddComponent<LumenariDashPresentation>();
            var data = new SerializedObject(dash);
            data.FindProperty("animator").objectReferenceValue = renderer;
            data.FindProperty("upperBody").objectReferenceValue = renderer.GetComponentsInChildren<Transform>(true)
                .First(t => t.name == "spine_02" || t.name == "chest");
            data.FindProperty("ground").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(root+"VFX/Prefabs/VFX_Lumenari_Dash_Ground_V2.prefab");
            data.FindProperty("air").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(root+"VFX/Prefabs/VFX_Lumenari_Dash_Air_V2.prefab");
            data.FindProperty("accelerationRing").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(root+"VFX/Prefabs/VFX_Lumenari_Dash_Acceleration.prefab");
            data.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
