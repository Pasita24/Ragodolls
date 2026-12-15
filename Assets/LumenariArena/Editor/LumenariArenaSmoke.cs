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
    internal static class LumenariArenaSmoke
    {
        internal static IEnumerator<float> Verify()
        {
            var arena = Object.FindAnyObjectByType<ArenaWaveManager>();
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var health = player.GetComponent<HealthComponent>();
            var motor = player.GetComponent<CharacterController>();
            var settings = InputSystem.settings;
            var editorInput = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            Time.captureFramerate = 60;
            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            EnemyAI[] Alive() => Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None).Where(enemy => enemy.IsAlive).ToArray();
            bool Hostile() => Object.FindObjectsByType<MagicProjectile>(FindObjectsSortMode.None)
                .Any(projectile => projectile.SourceTeam == CombatTeam.Enemy);
            int[] totals = { 3, 5, 7, 9, 12 };
            int[] caps = { 3, 4, 5, 6, 8 };
            int[] strengths = { 45, 50, 55, 60, 60 };
            var config = new SerializedObject(arena);
            config.FindProperty("preparation").floatValue = .18f;
            config.FindProperty("telegraphTime").floatValue = .18f;
            config.FindProperty("corpseLifetime").floatValue = 2.8f;
            config.FindProperty("minimumCorpseAge").floatValue = 1.2f;
            var waves = config.FindProperty("waves");
            for (int i = 0; i < waves.arraySize; i++)
            {
                var wave = waves.GetArrayElementAtIndex(i);
                wave.FindPropertyRelative("spawnInterval").floatValue = .13f;
                wave.FindPropertyRelative("intermission").floatValue = .65f;
            }
            config.ApplyModifiedPropertiesWithoutUndo();

            try
            {
                yield return .12f;
                Keys(Key.R);
                yield return .84f;
                Check(arena.CurrentWave == 1 && arena.WaveTotal == 3 && arena.Alive == 2 &&
                    arena.Pending == 1, $"Wave 1 progressively spawns ({arena.Alive} alive, {arena.Pending} pending)");
                Keys();
                yield return .43f;
                Check(arena.Alive == 3 && Alive().Length == 3 && arena.TotalSpawned == 3, "Three enemies in Wave 1");
                var first = Alive()[0];
                Vector3 near = player.transform.position + new Vector3(0, .05f, 8);
                Teleport(first.GetComponent<CharacterController>(), near);
                var lockOn = player.GetComponent<LumenariLockOn>();
                var view = Camera.main.transform;
                var viewPosition = view.position;
                var viewRotation = view.rotation;
                view.position = player.transform.position + new Vector3(.65f,1.6f,-3f);
                view.LookAt(first.AimTarget.position);
                Physics.SyncTransforms();
                lockOn.Toggle();
                Check(lockOn.Selected && lockOn.Selected.GetComponent<RagdollTarget>().Method == RagdollTarget.Technique.Standard,
                    "Lock-on selects the Standard variant");
                lockOn.Clear();
                view.SetPositionAndRotation(viewPosition,viewRotation);
                for (int i = 0; i < 20 && health.Current == 100; i++)
                    yield return .14f;
                Check(health.Current < 100 && first.ShotsFired > 0, "Arena enemy fires and deals configured damage on ground");

                Keys(Key.Space);
                yield return .67f;
                Keys();
                Teleport(motor, new Vector3(0, 14.55f, -4.2f));
                Teleport(first.GetComponent<CharacterController>(), near);
                for (int i = 0; i < 30 && first.LastShotDirection.y < .70f; i++)
                    yield return .14f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying && first.LastShotDirection.y > .70f,
                    "Enemy targets player near the 15 m ceiling");
                foreach (var maneuver in new[] { Key.Space, Key.LeftCtrl, Key.D })
                {
                    Keys();
                    Teleport(motor, new Vector3(0, 8f, -4.2f));
                    Teleport(first.GetComponent<CharacterController>(), near);
                    for (int i = 0; i < 42 && !first.IsTelegraphing; i++)
                        yield return .10f;
                    Check(first.IsTelegraphing, $"Windup while preparing {maneuver}");
                    int shots = first.ShotsFired;
                    Keys(maneuver);
                    yield return .83f;
                    var speed = player.ActualVelocity;
                    bool moving = maneuver == Key.Space ? speed.y > 2f : maneuver == Key.LeftCtrl ? speed.y < -2f : speed.x > 2f;
                    Check(first.ShotsFired > shots && moving && first.LastShotDirection.y > .2f,
                        $"Enemy fires while player maneuvers with {maneuver}");
                }
                Keys(Key.R);
                yield return .10f;
                Check(arena.CurrentWave == 1 && arena.TotalSpawned == 0 && arena.Alive == 0 &&
                    arena.State == ArenaWaveManager.EncounterState.Preparing && !Hostile(), "R resets a live wave and clears hostile bolts");

                Keys();
                yield return .31f;
                Keys(Key.R);
                yield return .10f;
                Check(arena.Alive == 0 && arena.TotalSpawned == 0, "R cancels pending appearance");
                Keys();
                yield return 1.12f;
                health.Apply(new DamageInfo(22, player.transform.position, Vector3.zero, 0, ImpactReaction.Light));
                foreach (var enemy in Alive())
                {
                    enemy.Health.Defeat();
                    enemy.Health.Defeat();
                }
                yield return .14f;
                Check(arena.Eliminated == 3 && arena.State == ArenaWaveManager.EncounterState.Intermission &&
                    health.Current == 93 && arena.Corpses == 3 && !Hostile(), "Unique deaths, protected corpses and partial healing");
                Keys(Key.R);
                yield return .11f;
                Check(arena.CurrentWave == 1 && arena.Alive == 0 && arena.Corpses == 0 && health.Current == 100,
                    "R resets intermission and deletes old corpses");
                Keys();

                int cumulative = 0;
                int[][] lineup = { new[] {3,0,0,0}, new[] {3,2,0,0}, new[] {3,2,2,0},
                    new[] {3,2,2,2}, new[] {3,3,3,3} };
                for (int wave = 1; wave <= totals.Length; wave++)
                {
                    for (int i = 0; i < 50 && (arena.CurrentWave != wave || arena.Alive < caps[wave - 1]); i++)
                        yield return .11f;
                    Check(arena.CurrentWave == wave && arena.Alive == caps[wave - 1] &&
                        arena.Pending == totals[wave - 1] - caps[wave - 1] &&
                        Alive().All(enemy => enemy.Health.Current == strengths[wave - 1]), $"Wave {wave} cap and instance health");
                    int before = arena.TotalSpawned;
                    yield return .32f;
                    Check(arena.TotalSpawned == before && arena.CurrentWave == wave, $"Wave {wave} waits at the live cap");
                    int quota = totals[wave - 1];
                    var observed = new int[4];
                    for (int step = 0; step < 80 && arena.Eliminated < quota; step++)
                    {
                        var victims = Alive();
                        Check(arena.Alive <= caps[wave - 1] && arena.CurrentWave == wave, $"Wave {wave} stays in bounds");
                        foreach (var enemy in victims)
                        {
                            observed[(int)enemy.GetComponent<RagdollTarget>().Method]++;
                            enemy.Health.Defeat();
                        }
                        if (arena.Eliminated < quota)
                            yield return .22f;
                    }
                    cumulative += quota;
                    Check(observed.SequenceEqual(lineup[wave-1]),$"Wave {wave} spawns its configured physical variants");
                    yield return .06f;
                    Check(arena.Pending == 0 && arena.Alive == 0 && arena.TotalSpawned == cumulative &&
                        arena.State == (wave == 5 ? ArenaWaveManager.EncounterState.Victory :
                            ArenaWaveManager.EncounterState.Intermission), $"Wave {wave} clears at cumulative {cumulative}");
                    if (wave == 1)
                        Check(health.Current == 100, "Healing is clamped to maximum health");
                }

                int bodiesBefore = arena.Corpses;
                yield return 3.6f;
                Check(arena.State == ArenaWaveManager.EncounterState.Victory && arena.TotalSpawned == 36 &&
                    !Hostile() && arena.Corpses < bodiesBefore && player.Mode != LumenariPlayerController.MovementMode.Dead,
                    "36 spawns, stable victory and eventual corpse cleanup");
                Keys(Key.R);
                yield return 1.20f;
                Keys(Key.K);
                yield return .10f;
                int atDefeat = arena.TotalSpawned;
                yield return .80f;
                Check(arena.State == ArenaWaveManager.EncounterState.Defeat && arena.TotalSpawned == atDefeat &&
                    !Hostile() && health.IsDead && Time.timeScale == 1f, "Defeat stops encounter without freezing physics");
                Keys(Key.R);
                yield return .105f;
                Check(arena.State == ArenaWaveManager.EncounterState.Preparing && arena.TotalSpawned == 0 && !health.IsDead,
                    "R resets defeat");
                Keys();
                yield return .06f;
                Teleport(motor, new Vector3(0,-9,0));
                yield return .11f;
                Check(arena.State == ArenaWaveManager.EncounterState.Preparing && arena.CurrentWave == 1 &&
                    Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length == 1 &&
                    Object.FindObjectsByType<LumenariPlayerController>(FindObjectsSortMode.None).Length == 1 &&
                    Object.FindObjectsByType<ArenaWaveManager>(FindObjectsSortMode.None).Length == 1 &&
                    !Object.FindAnyObjectByType<Canvas>(), "Void reset leaves one player, camera and manager, without HUD");
            }
            finally
            {
                Time.captureFramerate = 0;
                InputSystem.RemoveDevice(keyboard);
                settings.editorInputBehaviorInPlayMode = editorInput;
                settings.backgroundBehavior = background;
            }
        }
    }
}
