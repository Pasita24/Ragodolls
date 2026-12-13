using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariCharacterPolishBuilder
    {
        internal const string Folder = LumenariFlightImporter.Character + "/Animations/Polish/";
        internal const string Lab = LumenariGameplayBuilder.Root + "/Scenes/Lumenari_AnimationPolishLab.unity";
        private const string ControllerPath = Folder + "AC_Lumenari_AnimationPolish.controller";

        [MenuItem("Lumenari/Integrate Character Polish")]
        public static void Build()
        {
            var controller = Controller();
            if (!File.Exists(Lab))
            {
                var source = EditorSceneManager.OpenScene(LumenariArenaBuilder.ScenePath);
                if (!EditorSceneManager.SaveScene(source, Lab, true))
                    throw new IOException("Cannot create animation polish lab.");
            }
            Apply(Lab, controller, true);
            Apply(LumenariArenaBuilder.ScenePath, controller, false);
        }

        private static void Apply(string path, AnimatorController controller, bool lab)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var animator = player.GetComponentInChildren<Animator>();
            if (player.TryGetComponent<LumenariAnimationPolish>(out _) && animator.runtimeAnimatorController == controller)
                return;

            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);

            var rig = animator.GetComponentsInChildren<Transform>(true);
            var cape = (from chain in Enumerable.Range(1,5)
                        from segment in Enumerable.Range(1,4)
                        select rig.Single(t => t.name == $"cape_{chain:00}_{segment:00}")).ToArray();
            var face = animator.GetComponentsInChildren<SkinnedMeshRenderer>().Single(r => r.name.StartsWith("Part_000_"));
            int index = Array.FindIndex(face.sharedMaterials, m => m.name.StartsWith("LM_02_", StringComparison.Ordinal));
            if (index < 0)
                throw new InvalidOperationException("Missing crystal eye material.");

            var combat = player.GetComponent<LumenariCombat>();
            player.gameObject.AddComponent<LumenariCapeMotion>().Configure(player, combat, cape);
            var atlas = AssetDatabase.LoadAssetAtPath<Texture>(LumenariFlightImporter.Character + "/Textures/Ojos lumenari.png");
            player.gameObject.AddComponent<LumenariAnimationPolish>().Configure(player, combat, animator, face, index, atlas);

            if (lab)
            {
                Object.FindAnyObjectByType<ArenaWaveManager>().enabled = false;
                var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
                var serialized = new SerializedObject(orbit);
                serialized.FindProperty("distance").floatValue = 3.45f;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.RecordPrefabInstancePropertyModifications(orbit);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Cannot save character polish in " + path);
        }

        private static AnimatorController Controller()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller)
                return controller;
            string source = LumenariGameplayBuilder.Root + "/Combat/AC_Lumenari_Combat.controller";
            if (!AssetDatabase.CopyAsset(source, ControllerPath))
                throw new IOException("Cannot copy gameplay animation controller.");
            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            var baseLayer = controller.layers[0].stateMachine;
            var ground = State(baseLayer,"GroundLocomotion");
            var flight = State(baseLayer,"FlightLocomotion");
            var groundTree = (BlendTree)ground.motion;
            groundTree.useAutomaticThresholds = false;
            groundTree.children = new[] { Child("Idle_Polish",0), Child("Walk_Polish",2.5f), Child("Run_Polish",6) };
            var vertical = (BlendTree)flight.motion;
            var verticalChildren = vertical.children;
            var horizontal = (BlendTree)verticalChildren[1].motion;
            var directions = horizontal.children;
            string[] names = { "Hover", "FlyForward", "FlyBackward", "FlyLeft", "FlyRight" };
            for (int i = 0; i < directions.Length; i++)
                directions[i].motion = Clip(names[i] + "_Polish");
            horizontal.children = directions;
            verticalChildren[0].motion = Clip("FlyDown_Polish");
            verticalChildren[2].motion = Clip("FlyUp_Polish");
            vertical.children = verticalChildren;

            controller.AddParameter("PolishMotion",AnimatorControllerParameterType.Int);
            AddSpecial(baseLayer,ground,flight,"Takeoff",1,1.17f);
            AddSpecial(baseLayer,ground,flight,"FastDescent",2,1f);
            AddSpecial(baseLayer,ground,flight,"Landing",3,1.13f);

            var upper = controller.layers[1].stateMachine;
            Upper(upper,"BoltPolish","IceBolt",true);
            Upper(upper,"NovaPolish","FrostNova",true);
            Upper(upper,"SpearPolish","GlacialSpear",true);
            Upper(upper,"GroundDodgePolish","GroundDodge",false);
            Upper(upper,"AirDodgePolish","AirDodge",false);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static ChildMotion Child(string clip,float threshold) =>
            new ChildMotion { motion = Clip(clip), threshold = threshold, timeScale = 1 };

        internal static AnimationClip Clip(string key) => AssetDatabase.LoadAllAssetsAtPath(
            Folder + "AN_Lumenari_" + key + ".fbx").OfType<AnimationClip>().Single(c => !c.name.StartsWith("__preview__"));

        private static AnimatorState State(AnimatorStateMachine machine,string key) =>
            machine.states.Single(s => s.state.name == key).state;

        private static void AddSpecial(AnimatorStateMachine machine, AnimatorState ground, AnimatorState flight,
            string name, int id, float speed)
        {
            var state = machine.AddState(name, new Vector3(500,id * 76 + 300));
            state.motion = Clip(name);
            state.speed = speed;
            var begin = machine.AddAnyStateTransition(state);
            Configure(begin, .09f);
            begin.canTransitionToSelf = false;
            begin.AddCondition(AnimatorConditionMode.Equals,id,"PolishMotion");
            begin.AddCondition(AnimatorConditionMode.IfNot,0,"IsDead");
            // Pone Die por delante de cualquier pose de locomoción especial.
            var toGround = state.AddTransition(ground);
            Configure(toGround,.14f);
            toGround.AddCondition(AnimatorConditionMode.Equals,0,"PolishMotion");
            toGround.AddCondition(AnimatorConditionMode.IfNot,0,"IsFlying");
            var toAir = state.AddTransition(flight);
            Configure(toAir,.12f);
            toAir.AddCondition(AnimatorConditionMode.Equals,0,"PolishMotion");
            toAir.AddCondition(AnimatorConditionMode.If,0,"IsFlying");
        }

        private static void Configure(AnimatorStateTransition transition, float duration)
        {
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
        }

        private static void Upper(AnimatorStateMachine machine,string state,string motion,bool timed)
        {
            var node = machine.AddState(state);
            node.motion = Clip(motion);
            node.writeDefaultValues = false;
            node.speedParameterActive = timed;
            if (timed)
                node.speedParameter = "CombatCastRate";
        }
    }
}
