using System;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace LumenariArena
{
    internal sealed class LumenariFlightImporter : AssetPostprocessor
    {
        internal const string Character = LumenariGameplayBuilder.Root + "/Characters/Lumenari";
        internal const string Flight = Character + "/Animations/Flight/";

        private bool IsPolishClip => assetPath.StartsWith(Character + "/Animations/Polish/", StringComparison.Ordinal) &&
            assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

        private bool IsFlightClip => assetPath.StartsWith(Flight, StringComparison.Ordinal) &&
            assetPath.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase);

        private void OnPreprocessModel()
        {
            if (!IsFlightClip && !IsPolishClip)
                return;

            var importer = (ModelImporter)assetImporter;
            var reference = (ModelImporter)AssetImporter.GetAtPath(Character + "/Models/SK_LumenariGelido.fbx");
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
            importer.globalScale = reference ? reference.globalScale : .9921163f;
            importer.useFileScale = !reference || reference.useFileScale;
            importer.preserveHierarchy = true;
            importer.bakeAxisConversion = true;
            importer.optimizeGameObjects = false;
            importer.importAnimation = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.animationCompression = ModelImporterAnimationCompression.Off;
        }

        private void OnPostprocessAnimation(GameObject root, AnimationClip clip)
        {
            if (!IsFlightClip && !IsPolishClip)
                return;

            clip.name = Path.GetFileNameWithoutExtension(assetPath);
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = IsFlightClip || clip.name.EndsWith("_Polish", StringComparison.Ordinal) ||
                clip.name == "AN_Lumenari_FastDescent" || clip.name == "AN_Lumenari_FastFlight_V3" ||
                (clip.name.StartsWith("AN_Lumenari_Fly", StringComparison.Ordinal) && clip.name.EndsWith("_V2", StringComparison.Ordinal));
            settings.loopBlend = false;
            settings.keepOriginalPositionXZ = true;
            settings.keepOriginalPositionY = true;
            settings.keepOriginalOrientation = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            // Los FBX contienen huesos. El clip Idle aporta los bindings
            // de la camisa y el correctivo estático de agarre.
            const string idlePath = Character + "/Animations/Idle.anim";
            context.DependsOnArtifact(idlePath);
            var idle = AssetDatabase.LoadAssetAtPath<AnimationClip>(idlePath);
            if (!idle)
                return;
            foreach (var binding in AnimationUtility.GetCurveBindings(idle))
            {
                if (binding.type != typeof(SkinnedMeshRenderer))
                    continue;
                float value = AnimationUtility.GetEditorCurve(idle, binding).Evaluate(0);
                AnimationUtility.SetEditorCurve(clip, binding, AnimationCurve.Constant(0, clip.length, value));
            }
        }
    }

    internal static class LumenariFlightAnimationBuilder
    {
        internal static bool IsReady =>
            AssetDatabase.LoadAllAssetsAtPath(LumenariFlightImporter.Flight + "Hover.fbx").OfType<AnimationClip>().Any();

        internal static void ExtendController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(
                LumenariFlightImporter.Character + "/Animations/AC_Lumenari_Gameplay.controller");
            var machine = controller.layers[0].stateMachine;
            var flight = machine.states.Select(item => item.state).FirstOrDefault(state => state.name == "FlightLocomotion");

            var ground = machine.states.Single(item => item.state.name == "GroundLocomotion").state;
            var attack = machine.states.Single(item => item.state.name == "Attack").state;
            var hover = Clip("Hover");
            var forward = Clip("FlyForward");
            var back = Clip("FlyBackward");
            var left = Clip("FlyLeft");
            var right = Clip("FlyRight");
            var up = Clip("FlyUp");
            var down = Clip("FlyDown");

            if (flight)
            {
                var existingVertical = (BlendTree)flight.motion;
                var verticalChildren = existingVertical.children;
                var existingHorizontal = (BlendTree)verticalChildren[1].motion;
                var horizontalChildren = existingHorizontal.children;
                Motion[] motions = { hover, forward, back, left, right };
                bool changed = verticalChildren[0].motion != down || verticalChildren[2].motion != up;
                for (int i = 0; i < motions.Length; i++)
                {
                    changed |= horizontalChildren[i].motion != motions[i];
                    horizontalChildren[i].motion = motions[i];
                }
                if (changed)
                {
                    verticalChildren[0].motion = down;
                    verticalChildren[2].motion = up;
                    existingHorizontal.children = horizontalChildren;
                    existingVertical.children = verticalChildren;
                    EditorUtility.SetDirty(existingHorizontal);
                    EditorUtility.SetDirty(existingVertical);
                    AssetDatabase.SaveAssets();
                }
                return;
            }

            controller.AddParameter("IsFlying", AnimatorControllerParameterType.Bool);
            controller.AddParameter("FlightX", AnimatorControllerParameterType.Float);
            controller.AddParameter("FlightZ", AnimatorControllerParameterType.Float);
            controller.AddParameter("FlightVertical", AnimatorControllerParameterType.Float);
            var horizontal = new BlendTree
            {
                name = "Flight Horizontal",
                blendType = BlendTreeType.SimpleDirectional2D,
                blendParameter = "FlightX",
                blendParameterY = "FlightZ",
                children = new[]
                {
                    Direction(hover, Vector2.zero), Direction(forward, Vector2.up), Direction(back, Vector2.down),
                    Direction(left, Vector2.left), Direction(right, Vector2.right)
                }
            };
            AssetDatabase.AddObjectToAsset(horizontal, controller);
            var vertical = new BlendTree
            {
                name = "Flight Vertical",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "FlightVertical",
                useAutomaticThresholds = false,
                children = new[]
                {
                    Elevation(down, -1f), Elevation(horizontal, 0f), Elevation(up, 1f)
                }
            };
            AssetDatabase.AddObjectToAsset(vertical, controller);
            flight = machine.AddState("FlightLocomotion", new Vector3(280, 200));
            flight.motion = vertical;
            Transition(ground, flight, AnimatorConditionMode.If, "IsFlying", .18f);
            Transition(flight, ground, AnimatorConditionMode.IfNot, "IsFlying", .20f);
            var airAttack = Transition(flight, attack, AnimatorConditionMode.If, "Attack", .12f);
            airAttack.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
            var groundReturn = attack.transitions.Single(t => t.destinationState == ground);
            groundReturn.AddCondition(AnimatorConditionMode.IfNot, 0, "IsFlying");
            var flightReturn = Transition(attack, flight, AnimatorConditionMode.If, "IsFlying", .14f);
            flightReturn.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");
            flightReturn.hasExitTime = true;
            flightReturn.exitTime = groundReturn.exitTime;
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
        }

        private static AnimationClip Clip(string name)
        {
            var clip = AssetDatabase.LoadAllAssetsAtPath(LumenariFlightImporter.Flight + name + ".fbx")
                .OfType<AnimationClip>().Single(c => !c.name.StartsWith("__preview__", StringComparison.Ordinal));
            if (!clip.isLooping || Mathf.Abs(clip.length - 3f) > .045f)
                throw new InvalidOperationException($"Unexpected flight clip {name}: {clip.length:F3}s, loop {clip.isLooping}");
            return clip;
        }

        private static ChildMotion Direction(Motion motion, Vector2 direction) =>
            new ChildMotion { motion = motion, position = direction, timeScale = 1 };

        private static ChildMotion Elevation(Motion motion, float threshold) =>
            new ChildMotion { motion = motion, threshold = threshold, timeScale = 1 };

        private static AnimatorStateTransition Transition(AnimatorState from, AnimatorState to,
            AnimatorConditionMode condition, string parameter, float duration)
        {
            var transition = from.AddTransition(to);
            transition.hasExitTime = false;
            transition.hasFixedDuration = true;
            transition.duration = duration;
            transition.AddCondition(condition, 0, parameter);
            return transition;
        }
    }
}
