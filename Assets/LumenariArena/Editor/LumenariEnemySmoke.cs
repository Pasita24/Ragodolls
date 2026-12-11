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
    internal static class LumenariEnemySmoke
    {
        internal static IEnumerator<float> Verify()
        {
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat = player.GetComponent<LumenariCombat>();
            var motor = player.GetComponent<CharacterController>();
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var camera = Camera.main;
            var enemies = Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None).OrderBy(e => e.name).ToArray();
            var settings = InputSystem.settings;
            var editorInput = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            Time.captureFramerate = 60;
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            void Fire(bool down) => InputSystem.QueueStateEvent(mouse,
                down ? new MouseState().WithButton(MouseButton.Left) : new MouseState());

            try
            {
                Check(enemies.Length == 3 && enemies.All(e => e.IsSelectable && e.AimTarget.name == "AimTarget") &&
                    !Object.FindAnyObjectByType<Canvas>(), "Three selectable targets without HUD");
                var start = enemies.Select(e => e.Position).ToArray();
                yield return .54f;
                Check(enemies.All(e => e.State == EnemyAI.EnemyState.Chase) &&
                    enemies[0].Position.z < start[0].z - .35f, "Detection and grounded pursuit");

                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = new Vector3(0, 2.5f, 5.7f);
                wall.transform.localScale = new Vector3(26, 5, .4f);
                Physics.SyncTransforms();
                yield return 1.25f;
                Check(enemies.All(e => e.Position.z > 5.9f && e.ShotsFired == 0 && !e.IsTelegraphing),
                    "Wall blocks pursuit and Umbra Bolt line of sight");
                Object.Destroy(wall);
                for (int i = 0; i < 16 && !enemies.Any(e => e.IsTelegraphing); i++)
                    yield return .10f;
                Check(enemies.Any(e => e.IsTelegraphing && e.State == EnemyAI.EnemyState.Windup), "Visible charge precedes emission");
                yield return 1.60f;
                Check(enemies.Any(e => e.ShotsFired > 0) && combat.Health.Current < 100 &&
                    enemies.All(e => e.Health.Current == 60), "Umbra Bolt damages player without friendly damage");
                Check(combat.Health.Team == CombatTeam.Player && !enemies[0].Health.CanBeHitBy(CombatTeam.Enemy),
                    "Enemy team rejects Umbra damage");

                Keys(Key.R);
                yield return .23f;
                Keys(Key.Space);
                yield return .70f;
                Keys();
                Teleport(motor, new Vector3(0, 6f, -4.2f));
                MagicProjectile incoming = null;
                for (int i = 0; i < 35 && !incoming; i++)
                {
                    yield return .10f;
                    incoming = Object.FindObjectsByType<MagicProjectile>(FindObjectsSortMode.None)
                        .FirstOrDefault(p => p.Direction.y > .12f);
                }

                Check(player.Mode == LumenariPlayerController.MovementMode.Flying && incoming &&
                    enemies.Any(e => e.LastShotDirection.y > .12f), "Umbra Bolt aims upward at hovering player");
                var direction = incoming.Direction;
                var before = incoming.transform.position;
                Keys(Key.D, Key.LeftAlt);
                yield return .065f;
                var testHit = new DamageInfo(10, player.transform.position, Vector3.zero, 0, ImpactReaction.Light);
                Check(!combat.Health.Apply(testHit), "Air dodge preserves health invulnerability");
                Keys();
                yield return .22f;
                Check(incoming && Vector3.Angle(incoming.Direction, direction) < .01f &&
                    Vector3.Angle(incoming.transform.position - before, direction) < .15f,
                    "Umbra Bolt continues straight after player dodges");
                float shifted = player.transform.position.x;
                yield return .35f;
                Check(shifted > 3.3f && combat.Health.Current == 100, "Air dodge evades real Umbra fire");

                Keys(Key.K);
                yield return .29f;
                int shotsAtDeath = enemies.Sum(e => e.ShotsFired);
                yield return 1.05f;
                Check(combat.Health.IsDead && enemies.Sum(e => e.ShotsFired) == shotsAtDeath &&
                    enemies.All(e => e.State == EnemyAI.EnemyState.Idle && !e.IsTelegraphing), "Player death cancels enemy charges");
                Keys(Key.R);
                yield return .20f;
                Check(enemies.All(e => e.Health.Current == 60 && e.ShotsFired == 0 && e.IsSelectable) &&
                    combat.Health.Current == 100, "Reset restores three enemies and player");

                var victim = enemies[0];
                enemies[1].gameObject.SetActive(false);
                enemies[2].gameObject.SetActive(false);
                orbit.enabled = false;
                Teleport(victim.GetComponent<CharacterController>(), new Vector3(0, .04f, .65f));
                camera.transform.position = player.transform.position + new Vector3(0, 1.56f, -2f);
                camera.transform.LookAt(victim.AimTarget.position);
                Keys(Key.E);
                yield return 1.19f;
                var ragdoll = victim.GetComponent<RagdollTarget>();
                Check(victim.Health.Current == 20 && !ragdoll.IsPhysical && victim.State == EnemyAI.EnemyState.Stagger,
                    "Spear staggers living enemy without passive ragdoll");
                Keys();
                yield return .68f;
                Check(victim.IsAlive && victim.State != EnemyAI.EnemyState.Stagger, "Stagger recovers to AI");

                Keys(Key.R);
                yield return .21f;
                Teleport(victim.GetComponent<CharacterController>(), new Vector3(0, .04f, -1.55f));
                Keys(Key.Q);
                yield return .53f;
                Check(victim.Health.Current == 35 && victim.State == EnemyAI.EnemyState.Stagger && !ragdoll.IsPhysical,
                    "Nova applies one hit and pushes living enemy through controller");
                Keys();
                yield return .44f;
                camera.transform.position = player.transform.position + new Vector3(0, 1.56f, -2f);
                camera.transform.LookAt(victim.AimTarget.position);
                Fire(true);
                yield return .58f;
                Fire(false);
                Check(victim.Health.Current == 20, "Ice Bolt hits enemy once");
                camera.transform.LookAt(victim.AimTarget.position);
                Keys(Key.E);
                yield return 1.24f;
                Check(victim.State == EnemyAI.EnemyState.Dead && ragdoll.IsPhysical && !victim.IsSelectable &&
                    victim.GetComponentsInChildren<Rigidbody>().Any(body => !body.isKinematic && body.linearVelocity.magnitude > .2f),
                    "Lethal blow activates passive ragdoll and physical impulse");
                int corpseShots = victim.ShotsFired;
                Keys();
                yield return 1.15f;
                Check(victim.ShotsFired == corpseShots && !victim.IsTelegraphing, "Corpse cannot attack");
                enemies[1].gameObject.SetActive(true);
                enemies[2].gameObject.SetActive(true);
                Keys(Key.R);
                yield return .20f;
                Check(enemies.Select((enemy, i) => Vector3.Distance(enemy.Position, start[i]) < .55f &&
                    enemy.Health.Current == 60 && !enemy.GetComponent<RagdollTarget>().IsPhysical).All(ok => ok),
                    "Encounter reset restores initial positions, health and ragdoll");
                Keys();
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LumenariEnemyLabBuilder.PrefabPath);
                var spawned = Object.Instantiate(prefab, new Vector3(0, .04f, -1.65f), Quaternion.identity).GetComponent<EnemyAI>();
                spawned.Initialize(combat.Health, player.transform.Find("CameraTarget"), combat);
                spawned.Health.Apply(new DamageInfo(40, spawned.Position, Vector3.forward, 0, ImpactReaction.Light));
                yield return .10f;
                Keys(Key.Q);
                yield return .62f;
                Check(spawned.State == EnemyAI.EnemyState.Dead && spawned.GetComponent<RagdollTarget>().IsPhysical &&
                    spawned.GetComponentsInChildren<Rigidbody>().Any(body => !body.isKinematic && body.linearVelocity.magnitude > .2f),
                    "Runtime enemy initialization and lethal Nova impulse");
                Object.Destroy(spawned.gameObject);
            }
            finally
            {
                orbit.enabled = true;
                Time.captureFramerate = 0;
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                settings.editorInputBehaviorInPlayMode = editorInput;
                settings.backgroundBehavior = background;
            }
        }
    }
}
