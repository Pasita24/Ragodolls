using System;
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
    internal static class LumenariAnimationRevisionSmoke
    {
        internal static IEnumerator<float> Verify(bool arena)
        {
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var controller = player.GetComponent<CharacterController>();
            var combat = player.GetComponent<LumenariCombat>();
            var cape = player.GetComponent<LumenariCapeMotion>();
            var animator = player.GetComponentInChildren<Animator>();
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var staff = animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == "staff");
            var gem = staff.GetComponentsInChildren<Transform>(true).Single(t => t.name == "Ice Bolt Charge Gem");
            var input = InputSystem.settings;
            var focus = input.editorInputBehaviorInPlayMode;
            var background = input.backgroundBehavior;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            Time.captureFramerate = 60;
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            void Mouse(MouseButton? button = null) => InputSystem.QueueStateEvent(mouse,
                button.HasValue ? new MouseState().WithButton(button.Value) : new MouseState());
            try
            {
                yield return .18f;
                Check(!animator.applyRootMotion && staff.parent.name == "hand.R", "Original grip hierarchy and motor-owned motion");

                if (arena)
                {
                    var waves = Object.FindAnyObjectByType<ArenaWaveManager>();
                    var serialized = new SerializedObject(waves);
                    serialized.FindProperty("preparation").floatValue = .12f;
                    serialized.FindProperty("telegraphTime").floatValue = .10f;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    Keys(Key.R); yield return .70f;
                    Keys();
                    var enemy = waves.LiveEnemies.First();
                    var enemyMotor = enemy.GetComponent<CharacterController>();
                    Teleport(enemyMotor, new Vector3(0,.05f,5f));
                    orbit.enabled = false;
                    var view = Camera.main.transform;
                    view.position = player.transform.position + new Vector3(0,1.55f,-2.4f);
                    view.LookAt(enemy.AimTarget.position);
                    Mouse(MouseButton.Right); yield return .08f;
                    var locked = player.GetComponent<LumenariLockOn>();
                    Check(locked.Selected == enemy, "Arena locks target");
                    Mouse(); yield return .05f;
                    Mouse(MouseButton.Left); yield return .11f;
                    Teleport(enemyMotor,new Vector3(1.6f,.05f,5f));
                    yield return .14f;
                    var bolt = Object.FindObjectsByType<MagicProjectile>(FindObjectsSortMode.None)
                        .Single(p => p.SourceTeam == CombatTeam.Player);
                    Vector3 heading = bolt.Direction;
                    Check(combat.Releases == 1 && Vector3.Angle(heading,enemy.AimTarget.position-combat.LastOrigin)<1.5f,
                        "R1 bolt tracks AimTarget until release");
                    Teleport(enemyMotor,new Vector3(-2.9f,.05f,5f));
                    yield return .10f;
                    Check(bolt && Vector3.Angle(bolt.Direction,heading)<.01f, "R1 bolt remains straight once emitted");
                    Keys(Key.R); yield return .14f;
                    Check(!locked.Selected && !gem.gameObject.activeSelf && combat.Releases == 0, "Arena reset clears revision presentation");
                    yield break;
                }

                string[] directions = { "FlyForward_V2","FlyLeft_V2","FlyRight_V2" };
                Check(directions.All(n => LumenariCharacterPolishBuilder.Clip(n).isLooping), "Only the three revised flight clips loop");
                var grip = staff.localPosition;
                var home = new Vector3(0,7,-6);
                Keys(Key.Space); yield return .69f;
                Keys(); yield return .26f;
                Teleport(controller,home);
                yield return .47f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying && cape.TipOffsetLocal.magnitude < .11f,
                    "Hover relaxes to the animated cape");
                var travelSheet = NewSheet();
                Capture(travelSheet,0,Vector3.zero);
                Keys(Key.D); yield return 1.13f;
                Vector3 rightHold = cape.TipOffsetLocal;
                Check(player.ActualVelocity.x > 6.1f && rightHold.x < -.10f,
                    $"Right holds cape left at stable speed ({rightHold.x:F2}m)");
                Capture(travelSheet,1,Vector3.zero);
                yield return .24f;
                Check(cape.TipOffsetLocal.x < -.09f, "Cape does not relax while lateral speed is constant");
                Keys(Key.A); yield return .10f;
                Check(cape.TipOffsetLocal.x < -.05f,"Reversal retains previous trailing motion");
                yield return 1.20f;
                Check(player.ActualVelocity.x < -6.1f && cape.TipOffsetLocal.x > .10f,
                    $"Left holds cape right at stable speed ({cape.TipOffsetLocal.x:F2}m)");
                Capture(travelSheet,2,Vector3.zero);
                Keys(); yield return .41f;
                Check(cape.TipOffsetLocal.x > .035f,"Braking leaves a residual tail");
                yield return .85f;
                Check(cape.TipOffsetLocal.magnitude < .085f,"Cape returns smoothly after braking");
                Teleport(controller,home);
                Keys(Key.W); yield return 1.06f;
                Check(cape.TipOffsetLocal.z < -.035f &&
                    animator.GetCurrentAnimatorClipInfo(0).Any(c => AssetDatabase.GetAssetPath(c.clip).Contains("FlyForward_V2")),
                    $"Forward holds cape back and plays new arm pose ({cape.TipOffsetLocal.z:F2}m)");
                Capture(travelSheet,3,Vector3.zero);
                Keys(Key.S); yield return 1.23f;
                Check(player.ActualVelocity.z < -6f && cape.TipOffsetLocal.z > .005f, $"Reverse moves cape forward within its guard ({cape.TipOffsetLocal.z:F2}m)");
                Keys(); yield return .75f;
                Teleport(controller,home);
                Keys(Key.Space); yield return .67f;
                Check(player.ActualVelocity.y > 3f, "Sustained ascent");
                Capture(travelSheet,4,Vector3.zero);
                Keys(Key.LeftCtrl); yield return .91f;
                Check(player.ActualVelocity.y < -3f && cape.TipOffsetLocal.z < -.035f,$"Sustained descent lifts cape rearward ({cape.TipOffsetLocal.z:F2}m)");
                Capture(travelSheet,5,Vector3.zero);
                Save(travelSheet,"Flight_Cape_R1");
                Check(Vector3.Distance(grip,staff.localPosition)<.035f, "Staff local grip remains within source range");
                Keys(); yield return .73f;
                Teleport(controller,home);
                var poseSheet = NewSheet();
                Vector3 front = new Vector3(-2.7f,1.63f,3.3f);
                Keys(Key.W);
                Mouse(MouseButton.Left);
                yield return .04f;
                Capture(poseSheet,0,front);
                yield return .035f;
                Capture(poseSheet,1,front);
                yield return .045f;
                Capture(poseSheet,2,front);
                Check(gem.gameObject.activeSelf && combat.InWindup && combat.Releases == 0, "Charge gem is visual during Ice Bolt windup");
                yield return .093f;
                Capture(poseSheet,3,front);
                Check(!gem.gameObject.activeSelf && combat.Releases == 1 && player.ActualVelocity.z > 1.5f,
                    "Ice Bolt releases once during flight movement and hides gem");
                yield return .056f;
                Capture(poseSheet,4,front);
                yield return .067f;
                Capture(poseSheet,5,front);
                Save(poseSheet,"IceBolt_R1_Beats");
                Mouse(); Keys(); yield return .62f;
                Mouse(MouseButton.Left); yield return .08f;
                Keys(Key.LeftAlt); yield return .31f;
                Check(combat.Releases == 1 && !gem.gameObject.activeSelf, "Dodge cancels pending cast and gem");
                Keys(Key.R); yield return .18f;
                Check(combat.Releases == 0 && player.Mode == LumenariPlayerController.MovementMode.Grounded &&
                    cape.MaxAppliedAngle < 1f,"R restores movement and cape");
            }
            finally
            {
                orbit.enabled = true;
                Time.captureFramerate = 0;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                input.editorInputBehaviorInPlayMode = focus;
                input.backgroundBehavior = background;
            }
        }

        private const int Width = 426, Height = 240;
        internal static Texture2D NewSheet(int columns = 3) => SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ? null :
            new Texture2D(Width * columns, Height * 2, TextureFormat.RGB24, false);

        internal static void Capture(Texture2D sheet, int index, Vector3 offset)
        {
            if (!sheet)
                return;
            var camera = Camera.main;
            var beforePosition = camera.transform.position;
            var beforeRotation = camera.transform.rotation;
            if (offset != Vector3.zero)
            {
                var actor = Object.FindAnyObjectByType<LumenariPlayerController>().transform;
                camera.transform.position = actor.TransformPoint(offset);
                camera.transform.LookAt(actor.position + Vector3.up * 1.05f);
            }
            var buffer = RenderTexture.GetTemporary(Width,Height,24);
            var before = RenderTexture.active;
            try
            {
                RenderPipeline.SubmitRenderRequest(camera,new UniversalRenderPipeline.SingleCameraRequest { destination = buffer });
                RenderTexture.active = buffer;
                sheet.ReadPixels(new Rect(0,0,Width,Height),index % (sheet.width / Width) * Width,(1-index/(sheet.width / Width))*Height,false);
            }
            finally
            {
                camera.transform.SetPositionAndRotation(beforePosition,beforeRotation);
                RenderTexture.active = before;
                RenderTexture.ReleaseTemporary(buffer);
            }
        }

        internal static void Save(Texture2D sheet,string name, string captureDirectory = "AnimationR1Captures")
        {
            if (!sheet)
                return;
            string folder = LumenariGameplayBuilder.Root + "/Documentation/" + captureDirectory;
            Directory.CreateDirectory(folder);
            sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder,name + ".png"),sheet.EncodeToPNG());
            Object.Destroy(sheet);
        }
    }
}
