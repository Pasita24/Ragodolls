using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static LumenariArena.LumenariGameplaySmoke;
using static LumenariArena.LumenariAnimationRevisionSmoke;

namespace LumenariArena
{
    internal static class LumenariNovaReviewSmoke
    {
        internal static IEnumerator<float> Verify()
        {
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat = player.GetComponent<LumenariCombat>();
            var controller = player.GetComponent<CharacterController>();
            var animator = player.GetComponentInChildren<Animator>();
            var rig = animator.GetComponentsInChildren<Transform>(true);
            var stave = rig.Single(t => t.name == "staff");
            var shaft = rig.Single(t => t.name.StartsWith("Part_062_Asta_facetada")).GetComponent<SkinnedMeshRenderer>();
            var layer = animator.GetLayerIndex("Frost Nova Body");
            var start = player.transform.position;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var settings = InputSystem.settings;
            var focus = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            float previousScale = Time.timeScale;
            Time.captureFramerate = 120;
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            var sheet = NewSheet(4);
            var side = new Vector3(-2.15f,1.38f,1.55f);
            var baked = new Mesh();
            GameObject near = null, far = null;
            try
            {
                yield return .25f;
                var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>("Assets/LumenariArena/Combat/Spell_FrostNova.asset");
                Check(spell.damage == 25 && spell.radius == 4.5f && spell.cooldown == 5 && Mathf.Approximately(spell.castTime,.72f), "Approved windup and original Frost Nova balance");
                Check(layer >= 0 && !animator.applyRootMotion && stave.parent.name == "hand.R", "Nova full body and original staff holder");
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/LumenariArena/Combat/Targets/PF_LumenariTrainingTarget.prefab");
                near = Object.Instantiate(prefab, start + new Vector3(2.1f,0,2.4f), Quaternion.identity);
                far = Object.Instantiate(prefab, start + new Vector3(2.1f,0,5.8f), Quaternion.identity);
                var inside = near.GetComponent<HealthComponent>();
                var outside = far.GetComponent<HealthComponent>();
                inside.Configure(25f);
                float farHealth = outside.Current;
                Capture(sheet,0,side);
                Check(combat.TryNova(), "Grounded Nova starts");
                var beats = new [] { .102f,.32f,.45f,.72f,.74f,.80f };
                float began = Time.time;
                int frame = 0;
                float contact = float.NaN;
                Vector3? gripPosition = null;
                float maximumGripChange = 0;
                var leftHand = rig.Single(t => t.name == "hand.L");
                var clip = LumenariCharacterPolishBuilder.Clip("FrostNova_V3");
                Check(clip != null && !clip.isLooping && Mathf.Abs(clip.length - 40f / 24f) < .025f,
                    "Nova V3 clip time and non-looping import");
                var ground = Physics.Raycast(start + Vector3.up,Vector3.down,out var floor,3f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore) ? floor.point.y : start.y;
                while (Time.time < began + .89f)
                {
                    yield return 0f;
                    float time = Time.time - began;
                    if (frame < beats.Length && time >= beats[frame])
                        Capture(sheet,++frame,side);
                    float phase = animator.GetFloat("NovaVisualPhase");
                    if (phase >= .16f && phase <= .75f)
                    {
                        Vector3 sample = stave.InverseTransformPoint(leftHand.position);
                        gripPosition ??= sample;
                        maximumGripChange = Mathf.Max(maximumGripChange, Vector3.Distance(sample, gripPosition.Value));
                    }
                    if (combat.Releases == 1 && float.IsNaN(contact))
                    {
                        Check(Mathf.Abs(time - spell.castTime) < .025f && Mathf.Abs(phase - .55f) < .011f, "Single release lands on the authored impact frame");
                        shaft.BakeMesh(baked);
                        contact = baked.vertices.Min(v => shaft.transform.TransformPoint(v).y) - ground;
                        Check(rig.Single(t => t.name == "staff_crystal_1").position.y > ground + .85f, "Shaft butt, not crystal, leads the impact");
                        Capture(sheet,7,Vector3.zero);
                    }
                }
                Save(sheet,"FrostNova_V3_Unity","AnimationNovaFinal");
                Check(gripPosition.HasValue && maximumGripChange < .045f, $"Baked grip stays attached ({maximumGripChange:F3} m)");
                Debug.Log($"Frost Nova ground clearance at release: {contact:F3} m.");
                Check(Mathf.Abs(contact) < .025f, $"Staff ground contact at release ({contact:F3} m)");
                Check(combat.Releases == 1 && inside.IsDead && outside.Current == farHealth &&
                    near.GetComponent<RagdollTarget>().IsPhysical, "One release, local damage/radius, physical target");
                Check(near.GetComponentsInChildren<Rigidbody>().Any(rb => !rb.isKinematic && rb.linearVelocity.sqrMagnitude > .15f),
                    "Nova imparts ragdoll velocity");
                yield return .18f;
                Check(animator.GetLayerWeight(layer) < .01f && animator.GetCurrentAnimatorStateInfo(0).IsName("GroundLocomotion"),
                    "Returns to ground locomotion");
                Keys(Key.R); yield return .25f; Keys();
                Check(combat.Releases == 0 && combat.TryNova(), "Reset clears Nova");
                Time.timeScale = .5f;
                yield return .77f;
                Check(combat.Releases == 1 && animator.GetFloat("NovaVisualPhase") > .55f,
                    "Half-speed playback preserves release and recovery");
                Time.timeScale = previousScale;
                Keys(Key.R); yield return .25f; Keys();
                Check(combat.TryNova(), "Nova starts after second reset");
                yield return .11f;
                Teleport(controller,player.transform.position+Vector3.up*2.6f);
                yield return .30f;
                Check(!combat.IsCasting && combat.Releases == 0, "Losing ground during windup cancels release");
                Keys(Key.R); yield return .25f; Keys();
                Keys(Key.Space); yield return .67f; Keys(); yield return .15f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying && !combat.TryNova(),"Flying rejects Nova");
                Teleport(controller,start+Vector3.up*5);
                Keys(Key.Space); yield return .055f; Keys(); yield return .065f; Keys(Key.Space); yield return .22f; Keys();
                Check(player.Mode == LumenariPlayerController.MovementMode.FastDescent && !combat.TryNova(),"Fast descent rejects Nova");
                yield return .81f;
                Check(combat.TryNova(),"Contact plus recovery permits Nova after fast descent");
                yield return .89f;
                Check(combat.Releases == 1,"Only one Nova after descent");
                Keys(Key.Space); yield return .63f; Keys();
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying,"Takeoff remains available after Nova");
            }
            finally
            {
                Time.timeScale = previousScale;
                Time.captureFramerate = 0;
                settings.editorInputBehaviorInPlayMode = focus;
                settings.backgroundBehavior = background;
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(baked);
                if (near) Object.Destroy(near);
                if (far) Object.Destroy(far);
            }
        }
    }
}
