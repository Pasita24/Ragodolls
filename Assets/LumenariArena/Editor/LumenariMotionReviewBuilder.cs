using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LumenariArena
{
    internal static class LumenariMotionReviewBuilder
    {
        private const string Folder = LumenariCharacterPolishBuilder.Folder;
        private const string Previous = Folder + "AC_Lumenari_AnimationPolish_R1.controller";
        private const string Revised = Folder + "AC_Lumenari_AnimationPolish_R2A.controller";

        [MenuItem("Lumenari/Apply Animation Review R2A")]
        public static void Apply()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Revised);
            if (!controller)
            {
                if (!AssetDatabase.CopyAsset(Previous, Revised))
                    throw new IOException("Could not create R2A controller.");
                controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Revised);
                controller.AddParameter("FastFlightBlend", AnimatorControllerParameterType.Float);
                var flight = controller.layers[0].stateMachine.states.Single(x => x.state.name == "FlightLocomotion").state;
                var flightBlend = new BlendTree
                {
                    name = "Cruise and Compact Flight",
                    blendType = BlendTreeType.Simple1D,
                    blendParameter = "FastFlightBlend",
                    useAutomaticThresholds = false
                };
                AssetDatabase.AddObjectToAsset(flightBlend, controller);
                flightBlend.AddChild(flight.motion, 0f);
                flightBlend.AddChild(LumenariCharacterPolishBuilder.Clip("FastFlight_V3"), 1f);
                flight.motion = flightBlend;
                EditorUtility.SetDirty(flight);

                controller.AddLayer("Turn In Place");
                var turns = controller.layers[controller.layers.Length - 1].stateMachine;
                turns.AddState("TurnLeft").motion = LumenariCharacterPolishBuilder.Clip("TurnLeft_V3");
                turns.AddState("TurnRight").motion = LumenariCharacterPolishBuilder.Clip("TurnRight_V3");
                AssetDatabase.SaveAssets();
            }

            ApplyScene(LumenariCharacterPolishBuilder.Lab, controller);
            ApplyScene(LumenariArenaBuilder.ScenePath, controller);
        }

        private static void ApplyScene(string path, AnimatorController controller)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var animator = player.GetComponentInChildren<Animator>();
            var rig = animator.GetComponentsInChildren<Transform>(true);
            var review = player.GetComponent<LumenariMotionReview>();
            if (!review)
                review = player.gameObject.AddComponent<LumenariMotionReview>();

            review.Configure(animator, player.GetComponent<LumenariCombat>(), rig.Single(t => t.name == "chest"),
                rig.Single(t => t.name == "StaffGrip"), rig.Single(t => t.name == "SpellOrigin"));
            player.SetMotionReview(review);
            animator.runtimeAnimatorController = controller;
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save R2A scene " + path);
        }
    }
}
