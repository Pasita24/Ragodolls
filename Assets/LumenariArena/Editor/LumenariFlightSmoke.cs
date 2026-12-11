using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    internal static class LumenariFlightSmoke
    {
        internal static IEnumerator<float> Verify()
        {
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var motor = player.GetComponent<CharacterController>();
            var animator = player.GetComponentInChildren<Animator>();
            var visual = player.transform.Find("VisualRoot");
            var bones = animator.GetComponentsInChildren<Transform>(true);
            var root = bones.Single(t => t.name == "root");
            var staff = bones.Single(t => t.name == "staff");
            var cape = bones.Single(t => t.name == "cape_01_02");
            var sleeve = bones.Single(t => t.name.StartsWith("Part_083_")).GetComponent<SkinnedMeshRenderer>();
            var hands = bones.Single(t => t.name.StartsWith("Part_004_")).GetComponent<SkinnedMeshRenderer>();
            var bolt = player.GetComponentsInChildren<ParticleSystem>(true).Single(p => p.name == "VFX_IceBolt");
            var settings = InputSystem.settings;
            var focus = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            var spawn = player.transform.position;
            Vector3 rootPosition = root.localPosition;
            Time.captureFramerate = 60;

            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            void Pitch(float pitch)
            {
                float current = -Mathf.Asin(orbit.ViewForward.y) * Mathf.Rad2Deg;
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(0, (current - pitch) / .15f) });
            }

            try
            {
                Check(player.GetComponent<LumenariFlightPresentation>() && !animator.applyRootMotion, "Flight presentation configured");
                yield return .18f;
                Keys(Key.Space);
                yield return .65f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying && player.transform.position.y > spawn.y + .6f, "Space takeoff");
                Keys();
                yield return .36f;
                var hover = player.transform.position;
                Pitch(-26);
                yield return .45f;
                Check(Vector3.Distance(hover, player.transform.position) < .05f && player.ActualVelocity.magnitude < .05f,
                    "Mouse-only hover without gravity");
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("FlightLocomotion") && Plays(animator, "Hover") &&
                    staff.parent.name == "hand.R" && !sleeve.enabled && hands.GetBlendShapeWeight(0) > 95,
                    $"Hover blend, shirt and grip: flight {animator.GetCurrentAnimatorStateInfo(0).IsName("FlightLocomotion")}, clips {string.Join(",", animator.GetCurrentAnimatorClipInfo(0).Select(c => c.clip.name + "/" + c.weight))}, sleeve {sleeve.enabled}, grip {hands.GetBlendShapeWeight(0)}");
                Capture(player.transform, "01_Hover");

                Keys(Key.W);
                yield return .68f;
                Check(player.transform.position.y > hover.y + .9f && animator.GetFloat("FlightVertical") > .45f &&
                    Plays(animator, "FlyUp"), "W follows camera upward with ascent blend");
                Capture(player.transform, "05_Ascend");
                Keys();
                yield return .52f;
                float start = player.transform.position.y;
                Pitch(25);
                Keys(Key.W);
                yield return .65f;
                Check(player.transform.position.y < start - .85f && animator.GetFloat("FlightVertical") < -.4f &&
                    Plays(animator, "FlyDown"), "W follows camera downward with descent blend");
                Capture(player.transform, "06_Descend");
                Keys();
                yield return .55f;
                start = player.transform.position.y;
                Pitch(0);
                Keys(Key.W);
                yield return .68f;
                Check(Mathf.Abs(player.transform.position.y - start) < .12f && player.ActualVelocity.z > 6.5f &&
                    animator.GetFloat("FlightZ") > .4f && Plays(animator, "FlyForward"), "Horizontal W holds altitude with forward blend");
                Capture(player.transform, "02_Forward");

                Keys(Key.A);
                yield return 1.12f;
                Check(player.ActualVelocity.x < -6.5f && Plays(animator, "FlyLeft") &&
                    Mathf.DeltaAngle(0, visual.localEulerAngles.z) > 8f, "Flight left and bank");
                Capture(player.transform, "03_Left");
                Keys(Key.D);
                yield return 1.32f;
                Check(player.ActualVelocity.x > 6.5f && Plays(animator, "FlyRight") &&
                    Mathf.DeltaAngle(0, visual.localEulerAngles.z) < -8f, "Flight right and bank");
                Capture(player.transform, "04_Right");
                Keys(Key.S);
                yield return 1.12f;
                Check(player.ActualVelocity.z < -6.5f && Plays(animator, "FlyBackward"), "Flight reverse");
                Check(Vector3.Distance(rootPosition, root.localPosition) < .015f &&
                    Vector3.Angle(player.transform.up, Vector3.up) < .01f && Mathf.Abs(orbit.transform.right.y) < .001f,
                    "In-place rig and independent camera/collider");

                Keys(Key.W, Key.D, Key.Space, Key.LeftShift);
                yield return 1.32f;
                Check(player.ActualVelocity.magnitude <= 11.12f && player.ActualVelocity.y > .5f, "Sprint diagonal and lift capped at 11 m/s");
                Keys(Key.LeftCtrl);
                yield return .95f;
                Check(player.ActualVelocity.y < -2f, "Ctrl dedicated descent");
                Keys();
                yield return .68f;

                float attackHeight = player.transform.position.y;
                var capeBefore = cape.localRotation;
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return .28f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Attack") && sleeve.enabled, "Air attack and sleeve");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return 2.52f;
                Check(bolt.isPlaying && Mathf.Abs(player.transform.position.y - attackHeight) < .04f &&
                    Quaternion.Angle(capeBefore, cape.localRotation) > .1f && staff.parent.name == "hand.R",
                    "Air attack emission, hover height and cape");
                Capture(player.transform, "07_AirAttack");
                yield return 2.35f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("FlightLocomotion") && !sleeve.enabled, "Attack returns to flying");

                Teleport(motor, new Vector3(0, spawn.y + 14.8f, 0));
                Keys(Key.Space);
                yield return .65f;
                Check(Mathf.Abs(player.transform.position.y - spawn.y - 15f) < .08f, "Flight ceiling");
                Keys();
                Teleport(motor, new Vector3(0, 3.2f, 23.1f));
                yield return .35f;
                Keys(Key.W);
                yield return .65f;
                Check(player.transform.position.z < 24.45f && player.ActualVelocity.z < .12f, "Flight wall collision");
                Keys(Key.F);
                yield return 1.35f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Grounded && player.IsGrounded &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName("GroundLocomotion"), "F controlled landing");

                Keys(Key.Space);
                yield return .66f;
                Keys(Key.K);
                yield return .32f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Dead &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName("Die"), "Death in flight");
                Keys(Key.R);
                yield return .25f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Grounded &&
                    Vector3.Distance(player.transform.position, spawn) < .12f, "Reset after flight");
            }
            finally
            {
                Time.captureFramerate = 0;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                settings.editorInputBehaviorInPlayMode = focus;
                settings.backgroundBehavior = background;
            }
        }

        private static bool Plays(Animator animator, string name) =>
            animator.GetCurrentAnimatorClipInfo(0).Any(info => AssetDatabase.GetAssetPath(info.clip).EndsWith("/" + name + ".fbx") && info.weight > .12f);

        private static void Capture(Transform player, string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;

            string folder = LumenariGameplayBuilder.Root + "/Documentation/FlightCaptures";
            Directory.CreateDirectory(folder);
            var camera = new GameObject("Flight Evidence Camera").AddComponent<Camera>();
            camera.CopyFrom(Camera.main);
            camera.enabled = false;
            var offset = name == "07_AirAttack" ? new Vector3(-3.9f, 1.9f, 2.6f) : new Vector3(-2.4f, 1.9f, 3.5f);
            camera.transform.position = player.position + player.rotation * offset;
            camera.transform.LookAt(player.position + Vector3.up * 1.03f);
            camera.fieldOfView = 42f;
            var buffer = RenderTexture.GetTemporary(1280, 720, 24);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(buffer.width, buffer.height, TextureFormat.RGB24, false);
            try
            {
                var request = new UniversalRenderPipeline.SingleCameraRequest { destination = buffer };
                RenderPipeline.SubmitRenderRequest(camera, request);
                RenderTexture.active = buffer;
                pixels.ReadPixels(new Rect(0, 0, buffer.width, buffer.height), 0, 0);
                File.WriteAllBytes(Path.Combine(folder, name + ".png"), pixels.EncodeToPNG());
            }
            finally
            {
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(buffer);
                Object.Destroy(pixels);
                Object.Destroy(camera.gameObject);
            }
        }
    }
}
