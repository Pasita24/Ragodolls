using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LumenariArena
{
    internal static class LumenariCombatAnimation
    {
        private const string Source = LumenariGameplayBuilder.Root + "/Characters/Lumenari/Animations/";
        private const string Folder = LumenariGameplayBuilder.Root + "/Combat/";

        internal static AnimatorController Build(Animator animator)
        {
            string controllerPath = Folder + "AC_Lumenari_Combat.controller";
            var result = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            if (result)
                return result;

            if (!AssetDatabase.CopyAsset(Source + "AC_Lumenari_Gameplay.controller", controllerPath))
                throw new InvalidOperationException("Could not copy gameplay controller");
            result = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            var source = AssetDatabase.LoadAssetAtPath<AnimationClip>(Source + "Attack_Gameplay.anim");
            var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(Source + "Idle.anim");
            var keys = AnimationUtility.GetCurveBindings(source).Where(binding =>
                binding.type == typeof(Transform) && UpperBody(binding.path)).ToArray();
            if (!keys.Any(binding => binding.path.EndsWith("/staff")))
                throw new InvalidOperationException("Staff tracks missing from combat mask");

            var cast = new AnimationClip { name = "Combat_Cast_Upper", frameRate = 32 };
            foreach (var binding in keys)
            {
                var curve = AnimationUtility.GetEditorCurve(source, binding);
                if (curve == null)
                    continue;
                var retimed = new Keyframe[33];
                for (int i = 0; i < retimed.Length; i++)
                {
                    float t = i / 32f;
                    float originalFrame = t < .55f ? Mathf.Lerp(34, 64, t / .55f) : Mathf.Lerp(64, 81, (t - .55f) / .45f);
                    retimed[i] = new Keyframe(t, curve.Evaluate(originalFrame / 24f));
                }
                AnimationUtility.SetEditorCurve(cast, binding, new AnimationCurve(retimed));
            }
            cast.EnsureQuaternionContinuity();
            AssetDatabase.CreateAsset(cast, Folder + cast.name + ".anim");

            var dodge = new AnimationClip { name = "Combat_Dodge_Upper", frameRate = 60 };
            foreach (string name in new[] { "spine_01", "spine_02", "chest", "head" })
            {
                var joint = animator.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);
                string path = AnimationUtility.CalculateTransformPath(joint, animator.transform);
                var bindings = "xyzw".Select(axis => EditorCurveBinding.FloatCurve(path, typeof(Transform),
                    "m_LocalRotation." + axis)).ToArray();
                var baseRotation = new Quaternion();
                for (int i = 0; i < 4; i++)
                    baseRotation[i] = AnimationUtility.GetEditorCurve(idle, bindings[i])?.Evaluate(0) ?? joint.localRotation[i];
                Vector3 axisInJoint = joint.InverseTransformDirection(animator.transform.right);
                var times = new[] { 0f, .045f, .12f, .19f, .25f };
                var angles = name == "head" ? new[] { 0f, -3f, 5f, 2f, 0f } : new[] { 0f, -4f, 12f, 7f, 0f };
                for (int axis = 0; axis < 4; axis++)
                {
                    var curve = new AnimationCurve(times.Select((t, i) =>
                        new Keyframe(t, (baseRotation * Quaternion.AngleAxis(angles[i], axisInJoint))[axis])).ToArray());
                    AnimationUtility.SetEditorCurve(dodge, bindings[axis], curve);
                }
            }
            dodge.EnsureQuaternionContinuity();
            AssetDatabase.CreateAsset(dodge, Folder + dodge.name + ".anim");

            var paths = animator.GetComponentsInChildren<Transform>(true).Select(t =>
                AnimationUtility.CalculateTransformPath(t, animator.transform)).ToArray();
            var mask = new AvatarMask { name = "Combat Upper Body", transformCount = paths.Length };
            for (int i = 0; i < paths.Length; i++)
            {
                mask.SetTransformPath(i, paths[i]);
                mask.SetTransformActive(i, UpperBody(paths[i]));
            }
            AssetDatabase.CreateAsset(mask, Folder + "AM_LumenariCombat.mask");
            result.AddParameter("CombatCastRate", AnimatorControllerParameterType.Float);
            result.AddLayer("Combat Action");
            var layers = result.layers;
            var layer = layers[^1];
            layer.avatarMask = mask;
            layer.defaultWeight = 0;
            layer.blendingMode = AnimatorLayerBlendingMode.Override;
            var empty = layer.stateMachine.AddState("Empty");
            empty.writeDefaultValues = false;
            var attack = layer.stateMachine.AddState("Cast");
            attack.motion = cast;
            attack.speedParameter = "CombatCastRate";
            attack.speedParameterActive = true;
            attack.writeDefaultValues = false;
            var evade = layer.stateMachine.AddState("Dodge");
            evade.motion = dodge;
            evade.writeDefaultValues = false;
            layer.stateMachine.defaultState = empty;
            result.layers = layers;
            EditorUtility.SetDirty(result);
            AssetDatabase.SaveAssets();
            return result;
        }

        private static bool UpperBody(string path)
        {
            if (path.Contains("/cape") || path.Contains("/mantle") || path.Contains("/thigh") ||
                path.Contains("/shin") || path.Contains("/foot"))
                return false;
            return path.EndsWith("/spine_01") || path.EndsWith("/spine_02") ||
                path.EndsWith("/chest") || path.Contains("/chest/");
        }
    }
}
