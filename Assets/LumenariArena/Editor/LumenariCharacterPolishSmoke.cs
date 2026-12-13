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
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariCharacterPolishSmoke
    {
        internal static IEnumerator<float> Verify()
        {
            var motor = Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat = motor.GetComponent<LumenariCombat>();
            var animator = motor.GetComponentInChildren<Animator>();
            var cape = motor.GetComponent<LumenariCapeMotion>();
            var eyes = motor.GetComponent<LumenariAnimationPolish>();
            var input = InputSystem.settings;
            var focus = input.editorInputBehaviorInPlayMode;
            var background = input.backgroundBehavior;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Time.captureFramerate = 60;
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
            try
            {
                yield return .18f;
                Check(cape && eyes && !animator.applyRootMotion, "Polish installed and in place");
                string[] loops = { "Idle_Polish","Walk_Polish","Run_Polish","Hover_Polish","FlyForward_Polish",
                    "FlyBackward_Polish","FlyLeft_Polish","FlyRight_Polish","FlyUp_Polish","FlyDown_Polish","FastDescent" };
                Check(loops.All(name => LumenariCharacterPolishBuilder.Clip(name).isLooping), "All polished loops imported as cycles");
                int upper = animator.GetLayerIndex("Combat Action");
                var rig = animator.GetComponentsInChildren<Transform>(true);
                var staff = rig.Single(t => t.name == "staff");
                var cuff = rig.Single(t => t.name == "hand.R");
                var tip = rig.Single(t => t.name == "SpellOrigin");
                var cloak = rig.Single(t => t.name == "cape_02_04");
                Quaternion relaxed = cloak.localRotation;
                Keys(Key.W);
                yield return .72f;
                Check(motor.ActualSpeed > 2.35f && animator.GetCurrentAnimatorClipInfo(0).Any(
                    clip => AssetDatabase.GetAssetPath(clip.clip).Contains("Walk_Polish") && clip.weight > .65f), "Dedicated slow ground cycle");
                Keys(Key.W,Key.LeftShift);
                yield return .60f;
                Check(motor.ActualSpeed > 5.8f && cape.MaxAppliedAngle > 2f, "Run and cape response");
                Keys(Key.A);
                yield return .20f;
                Capture("01_Turn");
                cape.Procedural = false;
                yield return .07f;
                Check(cape.MaxAppliedAngle == 0, "Procedural cape can be disabled");
                cape.Procedural = true;

                Keys(Key.Space);
                yield return .21f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Takeoff") ||
                    animator.GetNextAnimatorStateInfo(0).IsName("Takeoff"), "Dedicated takeoff");
                Keys();
                yield return .47f;
                Keys(Key.W,Key.LeftShift);
                yield return .82f;
                Check(cape.MaxAppliedAngle > 3f && Quaternion.Angle(relaxed,cloak.localRotation) > 4f, "Forward flight and layered cloak");
                Capture("02_Forward");
                Keys(Key.D);
                yield return .94f;
                Check(motor.ActualVelocity.x > 2 && staff.parent == cuff, "Lateral flight preserves grip");
                Capture("03_Lateral");
                Keys(Key.D,Key.LeftAlt);
                yield return .14f;
                Check(animator.GetCurrentAnimatorStateInfo(upper).IsName("AirDodgePolish"), "Dedicated air dodge");
                Capture("08_AirDodge");

                Keys();
                yield return .42f;
                Teleport(motor.GetComponent<CharacterController>(),motor.transform.position + Vector3.up * 6);
                Keys(Key.Space); yield return .08f;
                Keys(); yield return .06f;
                Keys(Key.Space); yield return .36f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("FastDescent"), "Dedicated fast descent");
                Capture("04_FastDescent");
                Keys();
                for(int i=0;i<35 && motor.Mode != LumenariPlayerController.MovementMode.Grounded;i++)
                    yield return .04f;
                yield return .13f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Landing") ||
                    animator.GetNextAnimatorStateInfo(0).IsName("Landing"), "Contact-driven landing pose");
                Capture("05_Landing");
                yield return .19f;
                Keys(Key.Q);
                yield return .17f;
                Capture("06a_Nova_Anticipation");
                yield return .13f;
                Check(animator.GetCurrentAnimatorStateInfo(upper).IsName("NovaPolish") && eyes.CurrentEyeCell == 10,
                    "Nova distinct pose and atlas expression");
                Capture("06_Nova");
                Keys();
                yield return .20f;
                Capture("06b_Nova_Release");
                yield return .22f;
                int released = combat.Releases;
                Keys(Key.E);
                yield return .59f;
                Check(animator.GetCurrentAnimatorStateInfo(upper).IsName("SpearPolish") && eyes.CurrentEyeCell == 7 &&
                    staff.parent == cuff && tip.IsChildOf(staff), "Spear anticipation and original staff hierarchy");
                Capture("07_Spear");
                Keys();
                yield return .47f;
                Check(combat.Releases == released + 1, "Polished Spear releases exactly once");
                Keys(Key.R);
                yield return .27f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("GroundLocomotion") && eyes.CurrentEyeCell < 0,
                    "Reset clears action pose and expression");
                Check(combat.TryIceBolt(), "Ice Bolt can begin after reset");
                float blink = 0;
                for (int frame = 0; frame < 26; frame++)
                {
                    yield return .015f;
                    blink = Mathf.Max(blink,eyes.EyeClosure);
                }
                Check(blink > .74f && combat.Releases == 1, "Original Attack blink and single Ice Bolt release");
            }
            finally
            {
                Time.captureFramerate = 0;
                InputSystem.RemoveDevice(keyboard);
                input.editorInputBehaviorInPlayMode = focus;
                input.backgroundBehavior = background;
            }
        }

        private static void Capture(string name)
        {
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                return;
            var camera = Camera.main;
            Vector3 savedPosition = camera.transform.position;
            Quaternion savedRotation = camera.transform.rotation;
            var player = Object.FindAnyObjectByType<LumenariPlayerController>().transform;
            Vector3 offset = name.StartsWith("01_") || name.StartsWith("02_") || name.StartsWith("03_") ?
                new Vector3(2.55f, 2f, -3.45f) : new Vector3(-2.65f, 1.83f, 3.45f);
            camera.transform.position = player.TransformPoint(offset);
            camera.transform.LookAt(player.position + Vector3.up * 1.08f);
            var buffer = RenderTexture.GetTemporary(1280,720,24);
            var previous = RenderTexture.active;
            var pixels = new Texture2D(buffer.width,buffer.height,TextureFormat.RGB24,false);
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest { destination = buffer });
                RenderTexture.active = buffer;
                pixels.ReadPixels(new Rect(0,0,buffer.width,buffer.height),0,0);
                string folder = LumenariGameplayBuilder.Root + "/Documentation/AnimationPolishCaptures";
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(Path.Combine(folder,name + ".png"),pixels.EncodeToPNG());
            }
            finally
            {
                camera.transform.SetPositionAndRotation(savedPosition,savedRotation);
                RenderTexture.active = previous;
                RenderTexture.ReleaseTemporary(buffer);
                Object.Destroy(pixels);
            }
        }
    }
}
