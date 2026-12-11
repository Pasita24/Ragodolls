using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    internal static class LumenariCombatSmoke
    {
        internal static IEnumerator<float> Verify()
        {
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat = player.GetComponent<LumenariCombat>();
            var motor = player.GetComponent<CharacterController>();
            var animator = player.GetComponentInChildren<Animator>();
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var camera = Camera.main;
            var targets = Object.FindObjectsByType<RagdollTarget>(FindObjectsSortMode.None).OrderBy(t => t.name).ToArray();
            var settings = InputSystem.settings;
            var focus = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            Time.captureFramerate = 60;

            void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            void Fire(bool down) => InputSystem.QueueStateEvent(mouse,
                down ? new MouseState().WithButton(MouseButton.Left) : new MouseState());
            HealthComponent Hp(int index) => targets[index].GetComponent<HealthComponent>();
            void AimAt(int index)
            {
                camera.transform.position = player.transform.position + new Vector3(0, 1.6f, -2.3f);
                camera.transform.LookAt(targets[index].transform.position + Vector3.up * 1.33f);
                Physics.SyncTransforms();
            }

            try
            {
                yield return .18f;
                Check(targets.Length == 8 && targets.All(t => !t.IsPhysical) && !Object.FindAnyObjectByType<Canvas>(),
                    "CombatLab targets start stable, no HUD");
                orbit.enabled = false;
                AimAt(0);
                Fire(true);
                yield return .25f;
                var spellOrigin = player.GetComponentsInChildren<Transform>(true).Single(t => t.name == "SpellOrigin");
                Check(combat.Releases == 1 && Vector3.Distance(combat.LastOrigin, spellOrigin.position) < .28f,
                    "Ice Bolt released from SpellOrigin");
                LumenariCombatEvidence.Capture(player.transform, "01_IceBolt", new Vector3(-4, 2.3f, 3), new Vector3(0, 1.1f, 1));
                var staff = spellOrigin;
                while (staff && staff.name != "staff")
                    staff = staff.parent;
                Check(staff && staff.parent.name == "hand.R" &&
                    animator.GetLayerWeight(animator.GetLayerIndex("Combat Action")) > .5f, "Cast layer and staff hierarchy");
                Fire(false);
                yield return .07f;
                Fire(true);
                yield return .09f;
                Check(combat.Releases == 1, "Ice Bolt cooldown blocks repeated click");
                Fire(false);
                yield return .36f;
                Check(Hp(0).Current == 45, $"One Ice Bolt applies exactly 15 damage, remaining {Hp(0).Current}");

                var spawn = player.transform.position;
                var perch = GameObject.CreatePrimitive(PrimitiveType.Cube);
                perch.transform.position = new Vector3(-4f, 2.95f, 5.2f);
                perch.transform.localScale = new Vector3(2.2f, .5f, 2.2f);
                Teleport(motor, new Vector3(-4f, 3.24f, 5.2f));
                yield return .16f;
                AimAt(4);
                Fire(true);
                yield return .30f;
                Check(combat.LastDirection.y > .12f && combat.Releases == 2, "Ice Bolt aims upward in 3D");
                Fire(false);
                yield return .66f;
                Check(Hp(4).Current == 45, $"Elevated target hit, health {Hp(4).Current}");
                Object.Destroy(perch);
                Teleport(motor, spawn);
                yield return .18f;
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = new Vector3(0, 1.3f, .15f);
                wall.transform.localScale = new Vector3(3, 2.6f, .26f);
                AimAt(0);
                Fire(true);
                yield return .58f;
                Check(Hp(0).Current == 45 && combat.Releases == 3, "Wall stops Ice Bolt");
                Fire(false);
                Object.Destroy(wall);
                yield return .16f;

                var victim = Hp(5);
                victim.Apply(new DamageInfo(40, victim.transform.position, Vector3.forward, 0, ImpactReaction.Light));
                Keys(Key.Q);
                yield return .62f;
                Check(Hp(6).Current == 35 && Hp(7).Current == 35 && Hp(0).Current == 45,
                    "Nova damages each nearby target once and leaves distant targets unchanged");
                Check(victim.IsDead && targets[5].IsPhysical &&
                    targets[5].GetComponentsInChildren<Rigidbody>().Any(b => !b.isKinematic && b.linearVelocity.magnitude > .35f),
                    "Nova lethal impact uses dynamic ragdoll");
                LumenariCombatEvidence.Capture(player.transform, "02_FrostNova", new Vector3(-5, 4.4f, 6), new Vector3(-.9f, .8f, 1.5f));
                Check(GameObject.Find("Impulse Cube 1").GetComponent<Rigidbody>().linearVelocity.magnitude > .15f,
                    "Nova pushes dynamic props");
                Keys();
                yield return .10f;
                Keys(Key.Q);
                yield return .51f;
                Check(Hp(7).Current == 35, "Nova cooldown");
                Keys();
                yield return .10f;

                var initialHealth = combat.Health.Current;
                Keys(Key.E);
                yield return .20f;
                Check(combat.InWindup, "Spear has distinct windup");
                Vector3 dodgeStart = player.transform.position;
                Keys(Key.D, Key.LeftAlt);
                yield return .065f;
                var trainingHit = new DamageInfo(20, player.transform.position, Vector3.back, 0, ImpactReaction.Light);
                Check(!combat.Health.Apply(trainingHit) && combat.Health.Current == initialHealth,
                    "Dodge invulnerability window blocks health damage");
                LumenariCombatEvidence.Capture(player.transform, "03_Dodge", new Vector3(-2.6f, 2.2f, 4.6f), new Vector3(.1f, 1, 0));
                Keys();
                yield return .30f;
                Check(combat.Health.Apply(trainingHit) && combat.Health.Current == initialHealth - 20,
                    "Damage resumes after dodge window");
                Check(player.transform.position.x > dodgeStart.x + 3.35f, "Dodge travels through CharacterController");
                yield return .37f;
                Check(combat.Releases == 4, "Dodge cancels spear release");

                orbit.enabled = true;
                Keys(Key.R);
                yield return .24f;
                Check(combat.Health.Current == 100 && targets.All(t => !t.IsPhysical && t.GetComponent<HealthComponent>().Current == 60),
                    "R restores health, cooldowns and ragdoll positions");
                orbit.enabled = false;
                AimAt(0);
                Keys(Key.E);
                yield return 1.55f;
                Check(Hp(0).Current == 20 && targets[0].IsPhysical && !combat.TrySpear(), "Spear applies 40 and a strong ragdoll reaction, then cooldown");
                Keys(Key.R);
                orbit.enabled = true;
                yield return .26f;
                Keys(Key.Space);
                yield return .75f;
                orbit.enabled = false;
                AimAt(1);
                Keys(Key.W);
                Fire(true);
                yield return .31f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Flying && combat.Releases == 1 &&
                    player.ActualVelocity.z > 2f && animator.GetCurrentAnimatorStateInfo(0).IsName("FlightLocomotion"),
                    "Ice Bolt casts while advancing in flight");
                Fire(false);
                Keys();
                yield return .60f;
                Check(Hp(1).Current == 45, "Airborne cast reaches ground target");
                Keys(Key.Q);
                yield return .62f;
                Check(combat.Releases == 2 && player.Mode == LumenariPlayerController.MovementMode.Flying, "Nova releases in flight");
                Keys();

                Teleport(motor, new Vector3(0,14.93f,0));
                Keys(Key.Space, Key.LeftAlt);
                yield return .32f;
                Check(player.transform.position.y < 15.11f, "Air dodge respects flight ceiling");
                Keys();
                yield return 1.16f;
                Teleport(motor, new Vector3(0,3f,23.25f));
                Keys(Key.W, Key.LeftAlt);
                yield return .30f;
                Check(player.transform.position.z < 24.42f, "Air dodge respects wall");
                Keys(Key.K);
                yield return .34f;
                Check(player.Mode == LumenariPlayerController.MovementMode.Dead &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName("Die"), "Death during combat flight");

                Keys(Key.R);
                yield return .23f;
                Keys(Key.T);
                yield return 2.05f;
                Check(combat.Health.Current <= 80, "Training emitter lands real damage");
                for (int i = 0; i < 5; i++)
                    combat.Health.Apply(trainingHit);
                yield return .32f;
                Check(combat.Health.IsDead && player.Mode == LumenariPlayerController.MovementMode.Dead, "Health triggers player death");
                Keys();
                Teleport(motor, new Vector3(0,-9,0));
                yield return .26f;
                Check(combat.Health.Current == 100 && combat.Releases == 0 && targets.All(t => !t.IsPhysical),
                    "Void reset restores combat state");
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
