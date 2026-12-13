using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariAnimationRevisionBuilder
    {
        private const string Original = LumenariCharacterPolishBuilder.Folder + "AC_Lumenari_AnimationPolish.controller";
        private const string Revision = LumenariCharacterPolishBuilder.Folder + "AC_Lumenari_AnimationPolish_R1.controller";

        [MenuItem("Lumenari/Apply Animation Review R1")]
        public static void Apply()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Revision);
            if (!controller)
            {
                if (!AssetDatabase.CopyAsset(Original, Revision))
                    throw new IOException("Could not create review controller.");
                controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(Revision);
                var layers = controller.layers;
                var flight = layers[0].stateMachine.states.Single(x => x.state.name == "FlightLocomotion").state;
                var vertical = (BlendTree)flight.motion;
                var horizontal = vertical.children.Select(x => x.motion).OfType<BlendTree>().Single();
                var entries = horizontal.children;
                for (int i = 0; i < entries.Length; i++)
                {
                    var position = entries[i].position;
                    string name = position == Vector2.up ? "FlyForward" : position == Vector2.left ? "FlyLeft" :
                        position == Vector2.right ? "FlyRight" : null;
                    if (name != null)
                        entries[i].motion = LumenariCharacterPolishBuilder.Clip(name + "_V2");
                }
                horizontal.children = entries;
                var bolt = layers[1].stateMachine.states.Single(x => x.state.name == "BoltPolish").state;
                bolt.motion = LumenariCharacterPolishBuilder.Clip("IceBolt_V2");
                EditorUtility.SetDirty(horizontal);
                EditorUtility.SetDirty(bolt);
                AssetDatabase.SaveAssets();
            }

            ApplyScene(LumenariCharacterPolishBuilder.Lab, controller);
            ApplyScene(LumenariArenaBuilder.ScenePath, controller);
        }

        private static void ApplyScene(string path, AnimatorController controller)
        {
            var scene = EditorSceneManager.OpenScene(path);
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat = player.GetComponent<LumenariCombat>();
            var animator = player.GetComponentInChildren<Animator>();
            var socket = animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == "SpellOrigin");
            if (animator.runtimeAnimatorController == controller && socket.Find("Ice Bolt Charge Gem"))
                return;

            animator.runtimeAnimatorController = controller;
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            var gem = socket.Find("Ice Bolt Charge Gem");
            if (!gem)
            {
                gem = new GameObject("Ice Bolt Charge Gem").transform;
                gem.SetParent(socket, false);
                gem.localPosition = new Vector3(.035f, .04f, .05f);
                gem.localRotation = Quaternion.Euler(19, 38, 16);
                string assets = LumenariGameplayBuilder.Root + "/VFX/Materials/";
                gem.gameObject.AddComponent<MeshFilter>().sharedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(assets + "FrostShard.asset");
                var renderer = gem.gameObject.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(assets + "M_FrostCrystal.mat");
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            gem.gameObject.SetActive(false);
            combat.SetIceBoltChargeGem(gem);
            PrefabUtility.RecordPrefabInstancePropertyModifications(combat);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException($"Failed to save {path}");
        }
    }
}
