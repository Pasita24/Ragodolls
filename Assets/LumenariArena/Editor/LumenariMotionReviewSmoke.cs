using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static LumenariArena.LumenariGameplaySmoke;
using static LumenariArena.LumenariAnimationRevisionSmoke;

namespace LumenariArena
{
    internal static class LumenariMotionReviewSmoke
    {
        internal static IEnumerator<float> Verify()
        {
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var controller = player.GetComponent<CharacterController>();
            var combat = player.GetComponent<LumenariCombat>();
            var animator = player.GetComponentInChildren<Animator>();
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var cape = player.GetComponent<LumenariCapeMotion>();
            var rig = animator.GetComponentsInChildren<Transform>(true);
            var staff = rig.Single(t => t.name == "staff");
            var grip = rig.Single(t => t.name == "StaffGrip");
            var origin = rig.Single(t => t.name == "SpellOrigin");
            var chest = rig.Single(t => t.name == "chest");
            var head = rig.Single(t => t.name == "head");
            var turnLayer = animator.GetLayerIndex("Turn In Place");
            var input = InputSystem.settings;
            var focus = input.editorInputBehaviorInPlayMode;
            var background = input.backgroundBehavior;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            Time.captureFramerate = 60;
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            void Click() => InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
            float Fast() => animator.GetFloat("FastFlightBlend");
            var poses = NewSheet();
            var side = new Vector3(3.8f,1.5f,2.0f);
            try
            {
                yield return .15f;
                Check(turnLayer >= 0 && staff.parent.name == "hand.R", "R2A controller and staff grip");
                var spawn = player.transform.position;
                orbit.ResetView(86f);
                yield return .21f;
                Check(animator.GetLayerWeight(turnLayer) > .8f &&
                    animator.GetCurrentAnimatorStateInfo(turnLayer).IsName("TurnRight"), "Right turn uses stepping clip");
                Capture(poses,0,side);
                yield return .57f;
                Check(Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y,86)) < 5f &&
                    Vector3.Distance(spawn,player.transform.position) < .06f, "Turn rotates without translating the controller");
                orbit.ResetView(0);
                yield return .32f;
                Check(animator.GetCurrentAnimatorStateInfo(turnLayer).IsName("TurnLeft") &&
                    animator.GetLayerWeight(turnLayer) > .8f, "Left turn uses stepping clip");
                Capture(poses,1,side);
                yield return .48f;
                Keys(Key.Space); yield return .69f;
                Keys(); yield return .26f;
                var home = new Vector3(0,7,-6);
                Teleport(controller, home);
                Keys(Key.LeftShift); yield return .48f;
                Check(Fast() < .01f && animator.GetLayerWeight(turnLayer) < .01f, "Shift in hover keeps neutral flight pose");

                Keys(Key.W); yield return .69f;
                float cruise = Vector3.Angle(head.position - chest.position, Vector3.up);
                Check(Fast() < .01f && player.ActualVelocity.magnitude > 6f, "Cruise keeps normal flight");
                Capture(poses,2,side);
                Keys(Key.W, Key.LeftShift); yield return .54f;
                float compact = Vector3.Angle(head.position - chest.position, Vector3.up);
                Check(Fast() > .90f && player.ActualVelocity.magnitude > 10f && compact > cruise + 16f &&
                    cape.TipOffsetLocal.z < -.02f, $"Fast silhouette differs from cruise ({cruise:F1} to {compact:F1} deg), with trailing cape");
                Capture(poses,3,side);
                Keys(); yield return .74f;
                Check(Fast() < .01f && player.ActualVelocity.magnitude < .15f, "Release returns progressively to hover");

                Teleport(controller, home);
                Keys(Key.W, Key.LeftShift, Key.Space); yield return .94f;
                Check(Fast() > .8f && player.ActualVelocity.y > 1.5f && player.ActualVelocity.z > 7f &&
                    player.ActualVelocity.magnitude < 11.2f, "Compact flight responds to upward diagonal without extra speed");
                var barrier = new GameObject("R2A collision test");
                barrier.transform.position = player.transform.position + Vector3.forward * 2.3f;
                barrier.AddComponent<BoxCollider>().size = new Vector3(7, 14, .35f);
                Keys(Key.W, Key.LeftShift); yield return .61f;
                Check(player.transform.position.z < barrier.transform.position.z && Fast() < .2f,
                    "Collision stops flight and drops compact blend");
                Object.Destroy(barrier);
                Keys(); yield return .66f;

                // Same camera and aim resolver used by the released projectile.
                orbit.enabled = false;
                for (int i = 0; i < 3; i++)
                {
                    Teleport(controller, home);
                    Camera.main.transform.position = home + new Vector3(0,2f,-2f);
                    Camera.main.transform.rotation = Quaternion.Euler(i == 0 ? -26 : i == 1 ? 33 : 0, i == 2 ? 68 : 0, 0);
                    Click(); yield return .19f;
                    combat.TryGetAimPoint(out var point);
                    float error = Vector3.Angle(origin.position - grip.position, point - origin.position);
                    Check(error < 39f && combat.VisualCast == 1, $"Ice Bolt visual aim {i} ({error:F1} deg)");
                    if (i == 0 || i == 2)
                        Capture(poses, i == 0 ? 4 : 5, side);
                    InputSystem.QueueStateEvent(mouse,new MouseState());
                    yield return .83f;
                    Check(combat.Releases == i + 1, "Aim correction keeps single emission");
                }
                Save(poses,"DirectedPoses_R2A","AnimationR2ACaptures");
                Keys(Key.R); yield return .24f;
                Check(Fast() < .01f && combat.Releases == 0, "Reset clears high speed pose and cast");
            }
            finally
            {
                Time.captureFramerate = 0;
                input.editorInputBehaviorInPlayMode = focus;
                input.backgroundBehavior = background;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
            }
        }
    }
}
