using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LumenariArena
{
    internal static class LumenariSpearReviewBuilder
    {
        private const string Controller = LumenariCharacterPolishBuilder.Folder + "AC_Lumenari_AnimationPolish_Nova.controller";

        [MenuItem("Lumenari/Apply Glacial Spear Animation Review")]
        public static void Apply()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Controller);
            var clip = LumenariCharacterPolishBuilder.Clip("GlacialSpear_V2");
            if (controller.layers.Any(layer => layer.name == "Glacial Spear"))
                return;

            var source = controller.layers.Single(layer => layer.name == "Combat Action").avatarMask;
            var upper = Object.Instantiate(source);
            upper.name = "Spear Upper With Cape";
            var lower = Object.Instantiate(source);
            lower.name = "Spear Ground Support";
            for (int i = 0; i < upper.transformCount; i++)
            {
                string path = upper.GetTransformPath(i);
                if (path.Contains("/cape_root") || path.Contains("/mantle"))
                    upper.SetTransformActive(i, true);
                lower.SetTransformActive(i, path.EndsWith("/pelvis") ||
                    path.Contains("/thigh.") || path.Contains("/shin.") || path.Contains("/foot."));
            }

            controller.AddParameter("SpearVisualPhase", AnimatorControllerParameterType.Float);
            Add(controller, "Glacial Spear", "Cast", upper, clip);
            Add(controller, "Glacial Spear Support", "Brace", lower, clip);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();

            foreach (string scenePath in new[] { LumenariCharacterPolishBuilder.Lab, LumenariArenaBuilder.ScenePath })
            {
                EditorSceneManager.OpenScene(scenePath);
                var animator = Object.FindAnyObjectByType<LumenariPlayerController>().GetComponentInChildren<Animator>();
                if (animator.runtimeAnimatorController != controller)
                    throw new System.InvalidOperationException("Existing combat controller does not match " + scenePath);
            }
        }

        private static void Add(AnimatorController controller, string layerName, string stateName, AvatarMask mask, AnimationClip clip)
        {
            AssetDatabase.AddObjectToAsset(mask, controller);
            controller.AddLayer(layerName);
            var layers = controller.layers;
            var layer = layers[^1];
            layer.avatarMask = mask;
            layer.defaultWeight = 0f;
            var state = layer.stateMachine.AddState(stateName);
            state.motion = clip;
            state.timeParameter = "SpearVisualPhase";
            state.timeParameterActive = true;
            state.writeDefaultValues = false;
            controller.layers = layers;
        }
    }
}
