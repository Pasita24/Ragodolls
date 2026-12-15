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
    internal static class DashV2Validation
    {
        private const string Key = "Lumenari.DashV2Validation";
        private static IEnumerator<float> steps;
        private static float resume;
        private static bool failed;

        static DashV2Validation() => EditorApplication.playModeStateChanged += OnMode;

        public static void Lab() => Start("Lumenari_VFXLab");
        public static void Arena() => Start("Lumenari_Arena");

        private static void Start(string scene)
        {
            EditorSceneManager.OpenScene("Assets/LumenariArena/Scenes/" + scene + ".unity");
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
                Debug.Log("DASH V2 DIRECTED VALIDATION PASSED");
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
            if (arena)
            {
                var nova = player.GetComponent<FrostNovaVfx>();
                Check(nova && nova.UsesNovaV2, "Arena selects the approved Nova");
                Check(!player.GetComponent<LumenariDashPresentation>(), "Arena keeps legacy Dash");
                int impacts = 0;
                nova.Presented += (_, _) => impacts++;
                Check(combat.TryNova(), "Arena accepts grounded Nova");
                yield return .84f;
                Check(impacts == 1 && combat.Releases == 1, "Arena emits and presents Nova once");
                var targetLock = UnityEngine.Object.FindAnyObjectByType<LumenariLockOn>();
                var waves = UnityEngine.Object.FindAnyObjectByType<ArenaWaveManager>();
                var timing = new SerializedObject(waves);
                timing.FindProperty("preparation").floatValue = .12f;
                timing.FindProperty("telegraphTime").floatValue = .09f;
                timing.ApplyModifiedPropertiesWithoutUndo();
                combat.ResetCombat();
                yield return .72f;
                var enemy = waves.LiveEnemies.First();
                Teleport(enemy.GetComponent<CharacterController>(), player.transform.position + Vector3.forward * 8);
                UnityEngine.Object.FindAnyObjectByType<LumenariThirdPersonCamera>().enabled = false;
                var view = Camera.main.transform;
                view.position = player.transform.position + new Vector3(.65f, 1.6f, -3f);
                view.LookAt(enemy.AimTarget.position);
                Physics.SyncTransforms();
                targetLock.Toggle();
                var selected = targetLock.Selected;
                Check(selected == enemy, "Arena target acquired");
                Check(combat.TryDodge(Vector3.left), "Arena can Dodge during Lock-on");
                yield return .20f;
                Check(targetLock.Selected == selected, "Dodge preserves selected target");
                yield break;
            }

            var obstacle = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Vector3 start = player.transform.position;
            obstacle.transform.position = start + Vector3.right * 1.65f + Vector3.up * .85f;
            obstacle.transform.localScale = new Vector3(.35f, 2.5f, 4);
            Physics.SyncTransforms();
            Check(combat.TryDodge(Vector3.right), "Dodge starts toward obstacle");
            yield return .32f;
            Check(player.transform.position.x - start.x < 1.65f, "CharacterController stops at obstacle");
            UnityEngine.Object.Destroy(obstacle);
            combat.ResetCombat();
            Teleport(player.GetComponent<CharacterController>(), start);
            yield return .2f;

            var dash = player.GetComponent<LumenariDashPresentation>();
            var rig = player.GetComponentInChildren<Animator>();
            int layer = rig.GetLayerIndex("Directional Dash V2");
            var state = new SerializedObject(dash);
            var folder = Environment.GetEnvironmentVariable("LUMENARI_DASH_CAPTURE");
            var camera = Camera.main;
            for (int pass = 0; pass < 2; pass++)
            {
                state.FindProperty("useDashV2").boolValue = pass == 1;
                state.ApplyModifiedPropertiesWithoutUndo();
                Vector3 origin = player.transform.position;
                Check(combat.TrySpear(), "Spell begins before Dodge");
                Check(combat.TryDodge(Vector3.right), "Ground Dodge accepted");
                Check(!combat.IsCasting, "Dodge cancels spell windup");
                var hit = new DamageInfo(.1f,origin,Vector3.right,0,ImpactReaction.Light);
                Check(!combat.Health.Apply(hit), "Initial invulnerability");
                for (int frame = 0; frame < 30; frame++)
                {
                    yield return .001f;
                    LumenariIceBoltVfxSmoke.Capture(camera, folder, frame, pass == 0 ? "Legacy" : "Ground");
                    if (frame == 4 && pass == 1)
                        Check(rig.GetCurrentAnimatorStateInfo(layer).IsName("Ground") && rig.GetLayerWeight(layer) > .9f, "Ground overlay is active");
                    if (frame == 10)
                        Check(combat.Health.Apply(hit), "Invulnerability expires during the original window");
                }
                Check(!combat.DodgePlaying && !combat.TryDodge(Vector3.left), "Dodge ends and cooldown rejects new input");
                Check(Vector3.Dot(player.transform.position-origin, Vector3.right)>1, "Original directional displacement");
                combat.ResetCombat();
                Teleport(player.GetComponent<CharacterController>(), origin);
                yield return .4f;
            }

            var settings = InputSystem.settings;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(UnityEngine.InputSystem.Key.Space));
                yield return .21f;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return .48f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying, "Airborne before air Dodge");
                var direction = (Vector3.left + Vector3.up * .5f).normalized;
                Check(combat.TryDodge(direction), "Diagonal aerial Dodge");
                for (int frame = 0; frame < 30; frame++)
                {
                    yield return .001f;
                    LumenariIceBoltVfxSmoke.Capture(camera, folder, frame, "Air");
                    if (frame == 4) Check(rig.GetCurrentAnimatorStateInfo(layer).IsName("Air"), "Air overlay is active");
                }
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying && !combat.DodgePlaying, "Returns to flight");
                combat.ResetCombat();
                yield return .1f;
                Check(rig.GetLayerWeight(layer) == 0 && !GameObject.Find("VFX_Lumenari_Dash_Air_V2(Clone)"), "Reset clears overlay and effects");
            }
            finally { InputSystem.RemoveDevice(keyboard); }
        }
    }
}
