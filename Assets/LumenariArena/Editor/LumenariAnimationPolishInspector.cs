using System.Linq;
using UnityEditor;
using UnityEngine;

namespace LumenariArena
{
    [CustomEditor(typeof(LumenariAnimationPolish))]
    internal sealed class LumenariAnimationPolishInspector : Editor
    {
        private AnimationClip[] clips;
        private int selected;
        private float position;
        private bool ownsPreview;

        private void OnEnable()
        {
            var rig = ((LumenariAnimationPolish)target).GetComponentInChildren<Animator>();
            clips = rig.runtimeAnimatorController.animationClips
                .Where(clip => AssetDatabase.GetAssetPath(clip).StartsWith(LumenariCharacterPolishBuilder.Folder))
                .Distinct().OrderBy(clip => AssetDatabase.GetAssetPath(clip)).ToArray();
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();
            if (EditorApplication.isPlaying || clips.Length == 0)
                return;

            EditorGUILayout.Space();
            selected = EditorGUILayout.Popup("Clip", selected, clips.Select(clip =>
                System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(clip))).ToArray());
            position = EditorGUILayout.Slider("Normalized pose", position, 0f, 1f);
            using (new EditorGUI.DisabledScope(AnimationMode.InAnimationMode() && !ownsPreview))
            {
                if (GUILayout.Button(ownsPreview ? "Restore live pose" : "Preview selected clip"))
                {
                    if (ownsPreview)
                    {
                        StopPreview();
                        return;
                    }
                    AnimationMode.StartAnimationMode();
                    ownsPreview = true;
                }
            }

            if (!ownsPreview || !AnimationMode.InAnimationMode())
                return;
            var rig = ((LumenariAnimationPolish)target).GetComponentInChildren<Animator>();
            var clip = clips[selected];
            AnimationMode.BeginSampling();
            try
            {
                AnimationMode.SampleAnimationClip(rig.gameObject, clip, position * clip.length);
            }
            finally
            {
                AnimationMode.EndSampling();
            }
            SceneView.RepaintAll();
        }

        private void OnDisable() => StopPreview();

        private void StopPreview()
        {
            if (ownsPreview && AnimationMode.InAnimationMode())
                AnimationMode.StopAnimationMode();
            ownsPreview = false;
        }
    }
}
