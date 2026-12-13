using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    internal static class LumenariSpearReviewSmoke
    {
        internal static IEnumerator<float> Verify(bool arena)
        {
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var controller = player.GetComponent<CharacterController>();
            var animator = player.GetComponentInChildren<Animator>();
            var combat = player.GetComponent<LumenariCombat>();
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var rig = animator.GetComponentsInChildren<Transform>(true);
            var grip = rig.Single(t => t.name == "StaffGrip");
            var staff = rig.Single(t => t.name == "staff");
            var left = rig.Single(t => t.name == "hand.L");
            var origin = rig.Single(t => t.name == "SpellOrigin");
            var aim = Camera.main.transform;
            int upper = animator.GetLayerIndex("Glacial Spear");
            int support = animator.GetLayerIndex("Glacial Spear Support");
            var input = InputSystem.settings;
            var focus = input.editorInputBehaviorInPlayMode;
            var background = input.backgroundBehavior;
            input.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            input.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keys = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            Time.captureFramerate = 120;
            void Keys(params Key[] buttons) => InputSystem.QueueStateEvent(keys,new KeyboardState(buttons));
            try
            {
                yield return .20f;
                Check(upper >= 0 && support >= 0 && staff.parent.name == "hand.R" && !animator.applyRootMotion,
                    "Spear layers preserve grip hierarchy and motor ownership");
                var clip = LumenariCharacterPolishBuilder.Clip("GlacialSpear_V2");
                Check(!clip.isLooping && Mathf.Abs(clip.length - 40f/24f) < .025f, "Spear clip and authored impact frame");
                var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>("Assets/LumenariArena/Combat/Spell_GlacialSpear.asset");
                Check(Mathf.Approximately(spell.castTime,.8f), "Approved spear windup");

                if (arena)
                {
                    var waves = Object.FindAnyObjectByType<ArenaWaveManager>();
                    var wave = new SerializedObject(waves);
                    wave.FindProperty("preparation").floatValue = .1f;
                    wave.FindProperty("telegraphTime").floatValue = .08f;
                    wave.ApplyModifiedPropertiesWithoutUndo();
                    Keys(Key.R); yield return .65f; Keys();
                    var target = waves.LiveEnemies.First();
                    var enemyMotor = target.GetComponent<CharacterController>();
                    Teleport(enemyMotor,player.transform.position + Vector3.forward*6);
                    orbit.enabled = false;
                    aim.position = player.transform.position + new Vector3(0,1.55f,-2.4f);
                    aim.LookAt(target.AimTarget.position);
                    InputSystem.QueueStateEvent(mouse,new MouseState().WithButton(MouseButton.Right));
                    yield return .08f;
                    Check(player.GetComponent<LumenariLockOn>().Selected == target,"Spear arena lock-on");
                    Check(combat.TrySpear(),"Locked Spear starts");
                    yield return .75f;
                    Teleport(enemyMotor,enemyMotor.transform.position + Vector3.right*1.8f);
                    yield return .09f;
                    var projectile = Object.FindObjectsByType<MagicProjectile>(FindObjectsSortMode.None)
                        .Single(p => p.SourceTeam == CombatTeam.Player);
                    var heading = projectile.Direction;
                    Check(combat.Releases == 1 && Vector3.Angle(heading,target.AimTarget.position-combat.LastOrigin) < 4,
                        "Spear samples Lock-on at release");
                    Teleport(enemyMotor,enemyMotor.transform.position + Vector3.left*3f);
                    yield return .09f;
                    Check(projectile && Vector3.Angle(projectile.Direction,heading) < .05f,"Spear remains straight");
                    Keys(Key.R); yield return .20f; Keys();
                    Check(combat.Releases == 0 && animator.GetLayerWeight(upper) == 0,"Arena reset clears Spear");
                    yield break;
                }

                var spawn = player.transform.position;
                var air = spawn + new Vector3(0,6,-5);
                for (int pass=0;pass<3;pass++)
                {
                    Keys(Key.R); yield return .24f; Keys();
                    if (pass > 0)
                    {
                        orbit.enabled = true;
                        Keys(Key.Space); yield return .66f; Keys();
                        Teleport(controller,air);
                        yield return .13f;
                    }
                    orbit.enabled = false;
                    aim.position = player.transform.position + new Vector3(0,1.7f,-1.9f);
                    aim.rotation = Quaternion.Euler(pass==0 ? 0 : pass==1 ? -39 : 37, pass==2 ? 27 : 0, 0);
                    if (pass==2)
                        Keys(Key.W);
                    float time = Time.time;
                    Check(combat.TrySpear(),"Spear starts in test stance");
                    Vector3? attached=null;
                    float drift=0, maxAimError=0;
                    while (combat.Releases==0 && Time.time < time+1f)
                    {
                        yield return 0f;
                        float phase = animator.GetFloat("SpearVisualPhase");
                        if (phase>=.2f && phase<=.55f)
                        {
                            Vector3 local = staff.InverseTransformPoint(left.position);
                            attached ??= local;
                            drift = Mathf.Max(drift, Vector3.Distance(local,attached.Value));
                        }
                        if (phase>=.52f && combat.TryGetAimPoint(out var point))
                            maxAimError = Mathf.Max(maxAimError,Vector3.Angle(origin.position-grip.position,point-origin.position));
                    }
                    Check(combat.Releases==1 && Mathf.Abs(Time.time-time-.80f)<.025f &&
                        Mathf.Abs(animator.GetFloat("SpearVisualPhase")-.55f)<.01f,"Spear releases once at the authored phase");
                    Check(attached.HasValue && drift<.04f && maxAimError<28f,
                        $"Spear preserves grip and aiming in stance {pass}: drift {drift:F3}, aim {maxAimError:F1}");
                    Check(pass==0 ? animator.GetLayerWeight(support)>.9f :
                        animator.GetLayerWeight(support)<.02f && player.Mode==LumenariPlayerController.MovementMode.Flying,
                        "Ground support is isolated from airborne legs");
                    if (pass==2)
                        Check(player.ActualSpeed>.2f,"Spear casts while flying");
                    Keys(); yield return .23f;
                    Check(!combat.IsCasting && animator.GetLayerWeight(upper)<.01f && combat.Releases==1,
                        "Spear recovers without a second release");
                }

                Keys(Key.R); yield return .25f; Keys();
                Check(combat.TrySpear(),"Reset restores spear availability");
                yield return .37f;
                Check(combat.TryDodge(Vector3.right),"Dodge cancels the prepared spear");
                yield return .54f;
                Check(combat.Releases==0 && animator.GetLayerWeight(upper)<.01f,"Cancelled Spear never releases");
            }
            finally
            {
                Time.captureFramerate=0;
                input.editorInputBehaviorInPlayMode=focus;
                input.backgroundBehavior=background;
                InputSystem.RemoveDevice(keys);
                InputSystem.RemoveDevice(mouse);
            }
        }
    }
}
