using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    [InitializeOnLoad]
    internal static class LumenariGameplaySmoke
    {
        private const string Running = "Lumenari.GameplaySmoke";
        private const string AnimationReview = "Lumenari.ReviewR1";
        private const string CharacterPolish = "Lumenari.CharacterPolishSmoke";
        private const string Polish = "Lumenari.ArenaPolishSmoke";
        private const string Arena = "Lumenari.ArenaSmoke";
        private const string Enemies = "Lumenari.EnemySmoke";
        private const string Combat = "Lumenari.CombatSmoke";
        private const string Flight = "Lumenari.FlightSmoke";
        private const string Failed = "Lumenari.GameplaySmokeFailed";
        private static IEnumerator<float> steps;
        private static float continueAt;

        static LumenariGameplaySmoke()
        {
            EditorApplication.playModeStateChanged += OnPlayMode;
        }

        public static void BuildAndTest()
        {
            if (!System.IO.File.Exists(LumenariGameplayBuilder.ScenePath))
                LumenariGameplayBuilder.Build();
            Test();
        }

        public static void Test()
        {
            StartTest(LumenariGameplayBuilder.ScenePath, false);
        }

        public static void BuildFlightAndTest()
        {
            LumenariFlightLabBuilder.Build();
            StartTest(LumenariFlightLabBuilder.ScenePath, true);
        }

        public static void BuildCombatAndTest()
        {
            LumenariCombatLabBuilder.Build();
            StartTest(LumenariCombatLabBuilder.ScenePath, false, true);
        }

        public static void BuildEnemiesAndTest()
        {
            LumenariEnemyLabBuilder.Build();
            StartTest(LumenariEnemyLabBuilder.ScenePath, false, enemies: true);
        }

        public static void BuildArenaAndTest()
        {
            LumenariArenaBuilder.Build();
            StartTest(LumenariArenaBuilder.ScenePath, false, arena: true);
        }

        public static void BuildPolishAndTest()
        {
            LumenariArenaPolishBuilder.Apply();
            StartTest(LumenariArenaBuilder.ScenePath, false, polish: true);
        }

        public static void BuildCharacterPolishAndTest()
        {
            LumenariCharacterPolishBuilder.Build();
            StartTest(LumenariCharacterPolishBuilder.Lab, false, characterPolish: true);
        }

        public static void BuildAnimationReviewAndTest()
        {
            LumenariAnimationRevisionBuilder.Apply();
            StartTest(LumenariCharacterPolishBuilder.Lab, false, review: 1);
        }

        public static void BuildMotionReviewAndTest()
        {
            LumenariMotionReviewBuilder.Apply();
            StartTest(LumenariCharacterPolishBuilder.Lab, false, review: 3);
        }

        public static void BuildNovaReviewAndTest()
        {
            LumenariNovaReviewBuilder.Apply();
            StartTest(LumenariCharacterPolishBuilder.Lab, false, review: 4);
        }

        public static void BuildSpearReviewAndTest()
        {
            LumenariSpearReviewBuilder.Apply();
            StartTest(LumenariCharacterPolishBuilder.Lab, false, review: 5);
        }

        public static void BuildIceBoltVfxAndTest()
        {
            LumenariIceBoltVfxBuilder.Build();
            StartTest(LumenariIceBoltVfxBuilder.Lab, false, review: 7);
        }

        public static void BuildFrozenSpearVfxAndTest()
        {
            LumenariGlacialSpearVfxBuilder.Build();
            StartTest(LumenariIceBoltVfxBuilder.Lab, false, review: 9);
        }

        public static void BuildCinematicSpearAndTest()
        {
            LumenariCinematicSpearBuilder.Build();
            StartTest(LumenariIceBoltVfxBuilder.Lab, false, review: 11);
        }

        private static void StartTest(string scene, bool flight, bool combat = false, bool enemies = false, bool arena = false, bool polish = false, bool characterPolish = false, int review = 0)
        {
            EditorSceneManager.OpenScene(scene);
            SessionState.SetBool(Flight, flight);
            SessionState.SetBool(Combat, combat);
            SessionState.SetBool(Enemies, enemies);
            SessionState.SetBool(Arena, arena);
            SessionState.SetBool(Polish, polish);
            SessionState.SetBool(CharacterPolish, characterPolish);
            SessionState.SetInt(AnimationReview, review);
            SessionState.SetBool(Running, true);
            SessionState.SetBool(Failed, false);
            EditorApplication.EnterPlaymode();
        }

        private static void OnPlayMode(PlayModeStateChange state)
        {
            if (!SessionState.GetBool(Running, false))
                return;

            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                int review = SessionState.GetInt(AnimationReview, 0);
                steps = review >= 9 ? LumenariFrozenSpearVfxSmoke.Verify(review % 2 == 0, review >= 11) : review >= 7 ? LumenariIceBoltVfxSmoke.Verify(review == 8) : review >= 5 ? LumenariSpearReviewSmoke.Verify(review == 6) : review == 4 ? LumenariNovaReviewSmoke.Verify() : review == 3 ? LumenariMotionReviewSmoke.Verify() : review > 0 ? LumenariAnimationRevisionSmoke.Verify(review == 2) :
                    SessionState.GetBool(CharacterPolish, false) ? LumenariCharacterPolishSmoke.Verify() :
                    SessionState.GetBool(Polish, false) ? LumenariArenaPolishSmoke.Verify() :
                    SessionState.GetBool(Arena, false) ? LumenariArenaSmoke.Verify() :
                    SessionState.GetBool(Enemies, false) ? LumenariEnemySmoke.Verify() :
                    SessionState.GetBool(Combat, false) ? LumenariCombatSmoke.Verify() :
                    SessionState.GetBool(Flight, false) ? LumenariFlightSmoke.Verify() : Verify();
                continueAt = Time.time + .15f;
                EditorApplication.update += Tick;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseBool(Running);
                bool failure = SessionState.GetBool(Failed, false);
                if (Application.isBatchMode && (SessionState.GetInt(AnimationReview, 0) == 1 || SessionState.GetInt(AnimationReview, 0) == 3) && !failure)
                {
                    AssetDatabase.Refresh();
                    EditorApplication.delayCall += () => StartTest(LumenariArenaBuilder.ScenePath, false, review: 2);
                }
                else if (Application.isBatchMode && SessionState.GetInt(AnimationReview, 0) == 5 && !failure)
                    EditorApplication.delayCall += () => StartTest(LumenariArenaBuilder.ScenePath, false, review: 6);
                else if (Application.isBatchMode && SessionState.GetInt(AnimationReview, 0) == 7 && !failure)
                    EditorApplication.delayCall += () => StartTest(LumenariArenaBuilder.ScenePath, false, review: 8);
                else if (Application.isBatchMode && SessionState.GetInt(AnimationReview, 0) == 9 && !failure)
                    EditorApplication.delayCall += () => StartTest(LumenariArenaBuilder.ScenePath, false, review: 10);
                else if (Application.isBatchMode && SessionState.GetInt(AnimationReview, 0) == 11 && !failure)
                    EditorApplication.delayCall += () => StartTest(LumenariArenaBuilder.ScenePath, false, review: 12);
                else if (Application.isBatchMode && SessionState.GetBool(CharacterPolish, false) && !failure)
                {
                    AssetDatabase.Refresh();
                    EditorApplication.delayCall += () => StartTest(LumenariArenaBuilder.ScenePath, false, polish: true);
                }
                else if (Application.isBatchMode && SessionState.GetBool(Polish, false) && !failure)
                    EditorApplication.delayCall += () => StartTest(LumenariArenaBuilder.ScenePath, false, arena: true);
                else if (Application.isBatchMode && SessionState.GetBool(Arena, false) && !failure)
                    EditorApplication.delayCall += () => StartTest(LumenariEnemyLabBuilder.ScenePath, false, enemies: true);
                else if (Application.isBatchMode && SessionState.GetBool(Enemies, false) && !failure)
                    EditorApplication.delayCall += () => StartTest(LumenariCombatLabBuilder.ScenePath, false, true);
                else if (Application.isBatchMode && SessionState.GetBool(Combat, false) && !failure)
                    EditorApplication.delayCall += () => StartTest(LumenariFlightLabBuilder.ScenePath, true);
                else if (Application.isBatchMode && SessionState.GetBool(Flight, false) && !failure)
                {
                    AssetDatabase.Refresh();
                    EditorApplication.delayCall += Test;
                }
                else if (Application.isBatchMode)
                    EditorApplication.Exit(failure ? 1 : 0);
            }
        }

        private static void Tick()
        {
            if (Time.time < continueAt)
                return;

            try
            {
                if (steps.MoveNext())
                {
                    continueAt = Time.time + steps.Current;
                    return;
                }
                Debug.Log("Lumenari gameplay Play Mode smoke passed.");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                SessionState.SetBool(Failed, true);
            }

            steps.Dispose();
            EditorApplication.update -= Tick;
            EditorApplication.ExitPlaymode();
        }

        private static IEnumerator<float> Verify()
        {
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var motor = player.GetComponent<CharacterController>();
            var animator = player.GetComponentInChildren<Animator>();
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var settings = InputSystem.settings;
            var editorInput = settings.editorInputBehaviorInPlayMode;
            var background = settings.backgroundBehavior;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var keyboard = InputSystem.AddDevice<Keyboard>("LumenariSmokeKeyboard");
            var mouse = InputSystem.AddDevice<Mouse>("LumenariSmokeMouse");
            var spawn = player.transform.position;
            var rigStart = animator.transform.localPosition;
            var staff = Find(animator.transform, "staff");
            var origin = Find(animator.transform, "SpellOrigin");
            var bolt = Find(player.transform, "VFX_IceBolt").GetComponent<ParticleSystem>();
            var charge = Find(player.transform, "VFX_Lumenari_Charge").GetComponent<ParticleSystem>();
            var target = Find(player.transform, "CameraTarget");
            var sleeve = Find(animator.transform, "Part_083_Manga_articulada_L").GetComponent<SkinnedMeshRenderer>();
            var cape = Find(animator.transform, "cape_01_02");
            var initialCape = cape.localToWorldMatrix;
            try
            {
                Check(player.IsGrounded && !animator.applyRootMotion && !Object.FindAnyObjectByType<Canvas>(),
                    "Initial grounded state, root motion or HUD");
                Check(staff.parent.name == "hand.R" && !sleeve.enabled, "Staff and shirt binding");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return .42f;
                Check(Near(player.ActualSpeed, 2.5f) && player.transform.position.z > spawn.z + .45f,
                    $"W walk speed {player.ActualSpeed:F2}");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.D));
                yield return .45f;
                Check(Near(player.ActualSpeed, 2.5f) && player.transform.position.x > spawn.x + .35f,
                    $"Diagonal speed {player.ActualSpeed:F2}");
                Check(Mathf.Abs(Mathf.DeltaAngle(45, player.transform.eulerAngles.y)) < 8f, "Smoothed diagonal yaw");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
                yield return .65f;
                Check(Near(player.ActualSpeed, 6f) && animator.GetFloat("Speed") > 5.5f &&
                    animator.GetCurrentAnimatorClipInfo(0).Any(c => c.clip.name == "Run" && c.weight > .85f),
                    $"Run speed and blend {player.ActualSpeed:F2} / {animator.GetFloat("Speed"):F2}");
                Check(Vector3.Distance(animator.transform.localPosition, rigStart) < .015f, "Visual root drift in Run");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return .70f;
                Check(player.ActualSpeed < .05f && animator.GetFloat("Speed") < .2f, $"Idle after deceleration {player.ActualSpeed:F2} / {animator.GetFloat("Speed"):F2}");

                float yaw = orbit.Yaw;
                InputSystem.QueueStateEvent(mouse, new MouseState { delta = new Vector2(125, -70) }.WithButton(MouseButton.Right));
                yield return .40f;
                Check(Mathf.Abs(Mathf.DeltaAngle(yaw, orbit.Yaw)) > 10f &&
                    Mathf.Abs(Mathf.DeltaAngle(player.transform.eulerAngles.y, orbit.Yaw)) < 7f, "Orbit and aim yaw");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return .14f;
                Check(player.ActualSpeed < .05f, "Aim movement restriction");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                InputSystem.QueueStateEvent(mouse, new MouseState());

                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.position = target.position - orbit.HorizontalForward * 1.35f + Vector3.up * .3f;
                wall.transform.rotation = Quaternion.Euler(0, orbit.Yaw, 0);
                wall.transform.localScale = new Vector3(4, 3, .25f);
                yield return .10f;
                Check(Vector3.Distance(target.position, orbit.transform.position) < 1.6f, "Camera wall collision");
                Object.Destroy(wall);
                yield return .40f;
                Check(Vector3.Distance(target.position, orbit.transform.position) > 3f, "Camera arm recovery");

                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return .25f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Attack") && sleeve.enabled,
                    "Attack state and sleeve");
                var attackPosition = player.transform.position;
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return .12f;
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return .18f;
                Check(animator.GetCurrentAnimatorStateInfo(0).normalizedTime > .08f, "Attack click restarted state");
                InputSystem.QueueStateEvent(mouse, new MouseState());
                yield return 1.65f;
                Check(charge.isPlaying && !bolt.isPlaying, "Charge animation event");
                yield return .72f;
                Check(bolt.isPlaying && Vector3.Distance(bolt.transform.position, origin.position) < .68f &&
                    Vector3.Distance(player.transform.position, attackPosition) < .05f &&
                    cape.localToWorldMatrix != initialCape && staff.parent.name == "hand.R", "Release, root or rig");
                yield return 2.15f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("GroundLocomotion") && !sleeve.enabled,
                    "Attack return to locomotion");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.K));
                yield return .27f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Die"), "Die input");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                yield return 5.1f;
                Check(animator.GetCurrentAnimatorStateInfo(0).IsName("Die") &&
                    animator.GetCurrentAnimatorStateInfo(0).normalizedTime >= 1f &&
                    player.ActualSpeed < .05f && !bolt.isPlaying && !charge.isPlaying, "Death final pose and lock");

                InputSystem.QueueStateEvent(mouse, new MouseState());
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return .26f;
                Check(Vector3.Distance(spawn, player.transform.position) < .11f &&
                    animator.GetCurrentAnimatorStateInfo(0).IsName("GroundLocomotion") && !animator.GetBool("IsDead"),
                    "Manual reset");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Teleport(motor, new Vector3(0, .05f, 10.6f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.LeftShift));
                yield return .62f;
                Check(player.transform.position.z < 11.7f && player.ActualSpeed < .1f, "Character wall collision");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Teleport(motor, new Vector3(0, -9f, 0));
                yield return .24f;
                Check(Vector3.Distance(spawn, player.transform.position) < .11f && player.IsGrounded,
                    "Fall reset");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.RemoveDevice(mouse);
                settings.editorInputBehaviorInPlayMode = editorInput;
                settings.backgroundBehavior = background;
            }
        }

        internal static void Teleport(CharacterController motor, Vector3 position)
        {
            motor.enabled = false;
            motor.transform.position = position;
            motor.enabled = true;
            Physics.SyncTransforms();
        }

        private static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);

        private static bool Near(float value, float expected) => Mathf.Abs(value - expected) < .22f;

        internal static void Check(bool condition, string what)
        {
            if (!condition)
                throw new InvalidOperationException("Gameplay smoke: " + what);
            Debug.Log("Lumenari gameplay verified: " + what);
        }
    }
}
