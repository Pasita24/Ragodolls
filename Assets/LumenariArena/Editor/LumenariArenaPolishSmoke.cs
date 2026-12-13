using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static LumenariArena.LumenariGameplaySmoke;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariArenaPolishSmoke
    {
        internal static IEnumerator<float> Verify()
        {
            var arena = Object.FindAnyObjectByType<ArenaWaveManager>();
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var motor = player.GetComponent<CharacterController>();
            var combat = player.GetComponent<LumenariCombat>();
            var lockOn = player.GetComponent<LumenariLockOn>();
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var camera = Camera.main;
            var settings = InputSystem.settings;
            var focus = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            Time.captureFramerate = 60;
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            void Mouse(MouseButton? button = null, Vector2 delta = default)
            {
                var state = new MouseState { delta = delta };
                InputSystem.QueueStateEvent(mouse, button.HasValue ? state.WithButton(button.Value) : state);
            }
            void Place(EnemyAI enemy, Vector3 position) => Teleport(enemy.GetComponent<CharacterController>(), position);
            void Aim(Vector3 point)
            {
                camera.transform.position = player.transform.position + new Vector3(0, 1.55f, -2.4f);
                camera.transform.LookAt(point);
                Physics.SyncTransforms();
            }

            var config = new SerializedObject(arena);
            config.FindProperty("preparation").floatValue = .1f;
            config.FindProperty("telegraphTime").floatValue = .1f;
            config.FindProperty("waves").GetArrayElementAtIndex(0).FindPropertyRelative("spawnInterval").floatValue = .08f;
            config.ApplyModifiedPropertiesWithoutUndo();

            try
            {
                yield return .12f;
                Keys(Key.R);
                yield return .90f;
                Keys();
                var enemies = arena.LiveEnemies.ToArray();
                Check(enemies.Length == 3 && lockOn, "Arena lock-on is configured");
                foreach (var enemy in enemies)
                {
                    var tuning = new SerializedObject(enemy);
                    tuning.FindProperty("movementSpeed").floatValue = 0;
                    tuning.ApplyModifiedPropertiesWithoutUndo();
                }
                var center = enemies[0];
                var closer = enemies[1];
                var rear = enemies[2];
                var marker = player.transform.Find("Lock-on Crystal").GetComponent<Renderer>();
                var spawn = player.transform.position;
                orbit.enabled = false;
                Place(center, new Vector3(0,.04f,5f));
                Place(closer, new Vector3(2.4f,.04f,.8f));
                Place(rear, new Vector3(0,.04f,-12f));
                Aim(center.AimTarget.position);
                Mouse(MouseButton.Right);
                yield return .09f;
                Check(lockOn.Selected == center && marker.enabled, "Ground selects centered target over closer target");
                Mouse();
                yield return .05f;
                Mouse(MouseButton.Right);
                yield return .08f;
                Check(!lockOn.Selected && !marker.enabled, "Right click unlocks");

                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = new Vector3(0,1.8f,-.65f);
                wall.transform.localScale = new Vector3(7f,3.6f,.3f);
                Mouse();
                yield return .08f;
                Mouse(MouseButton.Right);
                yield return .09f;
                Check(!lockOn.Selected, "Covered and rear targets are not acquired");
                Object.Destroy(wall);
                Mouse();
                yield return .1f;
                Mouse(MouseButton.Right);
                yield return .08f;
                Check(lockOn.Selected == center, "Visible target is acquired again");

                Mouse();
                yield return .06f;
                Mouse(MouseButton.Left);
                yield return .10f;
                Place(center, new Vector3(1.55f,.04f,5));
                yield return .15f;
                var origin = player.GetComponentsInChildren<Transform>().Single(t => t.name == "SpellOrigin");
                var bolt = Object.FindObjectsByType<MagicProjectile>(FindObjectsSortMode.None)
                    .FirstOrDefault(p => p.SourceTeam == CombatTeam.Player);
                Check(combat.Releases == 1 && bolt && Vector3.Distance(combat.LastOrigin, origin.position) < .28f &&
                    Vector3.Angle(combat.LastDirection, center.AimTarget.position - combat.LastOrigin) < 1.5f,
                    "Ice Bolt samples moved AimTarget at release from staff");
                var fixedDirection = bolt.Direction;
                Place(center, new Vector3(-3.1f,.04f,5f));
                Mouse();
                yield return .13f;
                Check(bolt && Vector3.Angle(fixedDirection, bolt.Direction) < .01f, "Locked projectile retains its initial direction");
                yield return .48f;
                Check(center.Health.Current == 45, "Moving target can evade locked projectile");

                var cover = GameObject.CreatePrimitive(PrimitiveType.Cube);
                cover.transform.position = new Vector3(-1,1.8f,-.65f);
                cover.transform.localScale = new Vector3(5f,3.6f,.3f);
                Physics.SyncTransforms();
                yield return .21f;
                Check(lockOn.Selected == center && !marker.enabled, "Brief cover retains lock and hides marker");
                yield return .70f;
                Check(!lockOn.Selected, "Long cover releases lock");
                Object.Destroy(cover);
                yield return .08f;
                Aim(center.AimTarget.position);
                Mouse(MouseButton.Right);
                yield return .08f;
                Check(lockOn.Selected == center, "Target selected before exceeding range");
                Place(center, new Vector3(-25,.04f,24f));
                Mouse();
                yield return .08f;
                Check(!lockOn.Selected, "Distance releases lock");

                Place(center, new Vector3(0,.04f,5f));
                Aim(center.AimTarget.position);
                Mouse(MouseButton.Right);
                yield return .08f;
                Check(lockOn.Selected == center, "Target selected before death");
                center.Health.Defeat();
                Mouse();
                yield return .10f;
                Check(!lockOn.Selected && !marker.enabled, "Death releases lock and removes marker");
                Place(closer, new Vector3(15,.04f,5f));
                Aim(new Vector3(0,1.6f,5f));
                Mouse(MouseButton.Right);
                yield return .08f;
                Check(!lockOn.Selected, "Ragdoll is not selectable");
                Mouse();

                Keys(Key.Space);
                yield return .75f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying && player.transform.position.y > spawn.y + .8f,
                    "Holding takeoff Space keeps ascent without fast descent");
                Keys();
                yield return .25f;
                Teleport(motor, new Vector3(0,6f,-4.2f));
                Place(closer, new Vector3(0,.04f,6f));
                Aim(closer.AimTarget.position);
                Mouse(MouseButton.Right);
                yield return .11f;
                Check(lockOn.Selected == closer && !combat.TryNova(), "Airborne lock and Nova rejected in hover");
                Mouse();
                orbit.enabled = true;
                orbit.ResetView(0);
                yield return .15f;
                var hovering = player.transform.position;
                Mouse(delta: new Vector2(0, 220));
                yield return .16f;
                Check(Vector3.Distance(player.transform.position, hovering) < .05f && orbit.ViewForward.y > .25f,
                    "Camera input with lock preserves hover and control pitch");
                Keys(Key.W);
                yield return .33f;
                Check(player.ActualVelocity.y > .6f && !combat.TryNova(), "W ascends following camera input during lock");
                Keys();
                yield return .22f;

                Keys(Key.Space);
                yield return .085f;
                Keys();
                yield return .06f;
                Mouse(MouseButton.Left);
                yield return .035f;
                int prior = combat.Releases;
                Keys(Key.Space);
                yield return .10f;
                Check(player.Mode == LumenariPlayerController.MovementMode.FastDescent && !combat.InWindup &&
                    !combat.TryNova(), "Double Space cancels pending cast and prevents Nova during descent");
                Mouse();
                Keys();
                for (int i = 0; i < 28 && !player.CanCastGroundNova; i++)
                    yield return .08f;
                Check(player.CanCastGroundNova && player.transform.position.y >= -.06f && combat.Releases == prior,
                    "Fast descent contacts floor with no delayed release");
                Keys(Key.Q);
                yield return .56f;
                Check(combat.Releases == prior + 1, "Invalid attempts do not spend Nova cooldown after landing");
                Keys(Key.Space);
                yield return .68f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying, "Can take off again after Nova");
                Keys(Key.R);
                yield return .17f;
                Check(!lockOn.Selected && player.Mode == LumenariPlayerController.MovementMode.Grounded,
                    "Reset clears lock and restores ground mode");

                Keys(Key.Q);
                yield return .14f;
                Check(combat.InWindup, "Nova starts on real ground");
                Keys(Key.Space);
                yield return .67f;
                Check(!combat.InWindup && combat.Releases == 0, "Leaving ground cancels Nova before release");
                Keys();
                yield return .16f;
                Teleport(motor, new Vector3(0,9f,-4.2f));
                Keys(Key.Space);
                yield return .07f;
                Keys();
                yield return .06f;
                Keys(Key.Space);
                yield return .08f;
                Check(player.Mode == LumenariPlayerController.MovementMode.FastDescent, "Independent taps enter descent from altitude");
                Keys(Key.K);
                yield return .12f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Dead && !lockOn.Selected,
                    "Death interrupts descent and lock");
                Keys(Key.R);
                yield return .14f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Grounded &&
                    arena.CurrentWave == 1 && arena.Alive == 0, "Reset restores movement and encounter");
            }
            finally
            {
                orbit.enabled = true;
                Time.captureFramerate = 0;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                settings.editorInputBehaviorInPlayMode = focus;
                settings.backgroundBehavior = background;
            }
        }
    }
}
