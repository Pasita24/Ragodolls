using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LumenariArena
{
    internal static class LumenariNovaReviewBuilder
    {
        private const string Folder = LumenariCharacterPolishBuilder.Folder;
        private const string Previous = Folder + "AC_Lumenari_AnimationPolish_R2A.controller";
        private const string Revised = Folder + "AC_Lumenari_AnimationPolish_Nova.controller";

        [MenuItem("Lumenari/Apply Frost Nova Animation Review")]
        public static void Apply()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Revised);
            if (!controller)
            {
                if (!AssetDatabase.CopyAsset(Previous, Revised))
                    throw new IOException("Could not create Nova review controller.");
                controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Revised);
                controller.AddParameter("NovaVisualPhase", AnimatorControllerParameterType.Float);
                controller.AddLayer("Frost Nova Body");
                var layer = controller.layers.Last();
                var plant = layer.stateMachine.AddState("PlantStaff");
                plant.timeParameter = "NovaVisualPhase";
                plant.timeParameterActive = true;
                AssetDatabase.SaveAssets();
            }

            var nova = controller.layers.Single(x => x.name == "Frost Nova Body").stateMachine.states
                .Single(x => x.state.name == "PlantStaff").state;
            var clip = LumenariCharacterPolishBuilder.Clip("FrostNova_V3");
            if (nova.motion != clip)
            {
                nova.motion = clip;
                EditorUtility.SetDirty(nova);
                AssetDatabase.SaveAssets();
            }

            Assign(LumenariCharacterPolishBuilder.Lab, controller);
            Assign(LumenariArenaBuilder.ScenePath, controller);
        }

        private static void Assign(string path, AnimatorController controller)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var animator = Object.FindAnyObjectByType<LumenariPlayerController>().GetComponentInChildren<Animator>();
            if (animator.runtimeAnimatorController == controller)
                return;
            animator.runtimeAnimatorController = controller;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save " + path);
        }
    }
}
