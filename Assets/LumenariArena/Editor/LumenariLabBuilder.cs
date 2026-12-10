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
    internal static partial class LumenariLabBuilder
    {
        const string Root = "Assets/LumenariArena";
        const string Character = Root + "/Characters/Lumenari";
        const string Model = Character + "/Models/SK_LumenariGelido.fbx";
        const string Animations = Character + "/Animations";
        const string ControllerPath = Animations + "/AC_Lumenari_Preview.controller";
        const string PrefabPath = Character + "/Prefabs/PF_LumenariGelido.prefab";
        const string Lab = Root + "/Scenes/Lumenari_AnimationLab.unity";
        static readonly string[] States = { "Idle", "Run", "Attack", "Die", "Loop" };

        [Serializable] sealed class Source
        {
            public Palette[] materials;
            public ClipData[] clips;
            public string[] attackSlots, idleSlots;
        }

        [Serializable] sealed class Palette
        {
            public string name, category, rimColor, emissionColor;
            public string[] colors;
            public float[] ramp;
            public float tint, rim, rimPower, roughness, specular, emission;
        }

        [Serializable] sealed class ClipData
        {
            public string name;
            public float fps;
            public int[] frames;
            public Morph[] morphs;
        }

        [Serializable] sealed class Morph
        {
            public string name;
            public float[] values;
        }

        public static void BuildAndValidate()
        {
            Build();
            ValidateAndCapture();
        }

        [MenuItem("Lumenari/Build Animation Lab")]
        public static void Build()
        {
            Require(!EditorSceneManager.GetActiveScene().isDirty, "Save the open scene before building the lab.");
            var source = JsonUtility.FromJson<Source>(File.ReadAllText(Root + "/Editor/LumenariSource.json"));
            float previousScale = ((ModelImporter)AssetImporter.GetAtPath(Model)).globalScale;
            Import(Model, false, previousScale);
            var imported = AssetDatabase.LoadAssetAtPath<GameObject>(Model);
            var bindRenderers = imported.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var bounds = bindRenderers[0].bounds;
            foreach (var renderer in bindRenderers)
                bounds.Encapsulate(renderer.bounds);
            float scale = previousScale * 2.096011f / bounds.size.y;
            Require(float.IsFinite(scale) && scale > 0, "Invalid bind bounds");
            if (Mathf.Abs(scale / previousScale - 1) > .005f)
                Import(Model, false, scale);
            else
                scale = previousScale;
            foreach (string state in States)
                Import(Fbx(state), true, scale);

            var materials = CreateMaterials(source);
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var effects = CreateEffects();
            var character = new GameObject("LumenariRoot");
            var visual = Child(character.transform, "Visual");
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Model));
            model.transform.SetParent(visual, false);
            var animator = model.GetComponent<Animator>();
            Require(animator && animator.avatar && animator.avatar.isValid && !animator.avatar.isHuman, "Generic Avatar invalid");
            var renderers = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var face = renderers.Single(r => r.name.StartsWith("Part_000_", StringComparison.Ordinal));
            int eyes = Array.FindIndex(face.sharedMaterials, m => m.name.StartsWith("LM_02_", StringComparison.Ordinal));
            var vertices = face.sharedMesh.vertices;
            var indices = face.sharedMesh.GetTriangles(eyes);
            var faceCenter = indices.Aggregate(Vector3.zero, (sum, i) => sum + vertices[i]) / indices.Length;
            var front = Vector3.ProjectOnPlane(face.transform.TransformVector(faceCenter - face.sharedMesh.bounds.center),
                Vector3.up).normalized;
            Require(front.sqrMagnitude > .5f, "Face orientation unresolved");
            float frontYaw = Mathf.Round(Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg / 90) * 90;
            visual.rotation = Quaternion.Euler(0, -frontYaw, 0);

            var attack = renderers.Where(r => r.sharedMaterials.Any(m => source.attackSlots.Contains(m.name))).ToArray();
            var idle = renderers.Where(r => r.sharedMaterials.Any(m => source.idleSlots.Contains(m.name))).ToArray();
            Require(attack.Length == 3 && idle.Length == 1, "Incorrect shirt variants");
            foreach (var renderer in renderers)
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => materials.Single(p => p.name == m.name)).ToArray();
            foreach (var renderer in attack)
                renderer.enabled = false;

            Child(Bone(model.transform, "staff"), "StaffGrip");
            var tip = Child(Bone(model.transform, "staff_crystal_1"), "StaffTip");
            Child(tip, "SpellOrigin");
            Child(Bone(model.transform, "hand.L"), "LeftHand");
            Child(Bone(model.transform, "hand.R"), "RightHand");
            var feet = Child(Bone(model.transform, "root"), "FeetOrigin");
            feet.position = Vector3.up * .045f;
            Child(character.transform, "VFX");
            PlaceEffect(effects[0], tip, "StaffAmbient");
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = BuildController(source, animator, renderers, idle, attack);
            AssetDatabase.SaveAssets();
            Require(PrefabUtility.SaveAsPrefabAsset(character, PrefabPath), "Could not save character prefab");
            Object.DestroyImmediate(character);
            character = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            character.name = "LumenariRoot";
            animator = character.GetComponentInChildren<Animator>();
            var vfx = Bone(character.transform, "VFX");
            var systems = new[]
            {
                Bone(character.transform, "StaffAmbient").GetComponent<ParticleSystem>(),
                PlaceEffect(effects[1], Bone(character.transform, "SpellOrigin"), "Charge"),
                PlaceEffect(effects[2], vfx, "IceBolt", new Vector3(-1.12f, 1.14f, .32f)),
                PlaceEffect(effects[3], vfx, "IceImpact", new Vector3(1.1f, .30f, .24f)),
                PlaceEffect(effects[4], vfx, "FrostNova", Vector3.up * .07f),
                PlaceEffect(effects[5], Bone(character.transform, "FeetOrigin"), "Hover")
            };
            systems[2].transform.localRotation = Quaternion.Euler(0, 48, 0);
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Neutral Floor";
            floor.transform.localScale = Vector3.one * 14;
            Object.DestroyImmediate(floor.GetComponent<Collider>());
            var floorMaterial = MaterialAt(Character + "/Materials", "M_LabFloor", Shader.Find("Universal Render Pipeline/Lit"));
            floorMaterial.color = Hex("#303D4D");
            floorMaterial.SetFloat("_Smoothness", .12f);
            EditorUtility.SetDirty(floorMaterial);
            floor.GetComponent<MeshRenderer>().sharedMaterial = floorMaterial;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = Hex("#748395");
            RenderSettings.skybox = null;
            var light = new GameObject("Key Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(47, 151, 0);
            light.intensity = 1.10f;
            light.shadows = LightShadows.Soft;
            light.shadowBias = .24f;
            light.shadowNormalBias = .50f;
            RenderSettings.sun = light;
            var camera = new GameObject("Preview Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Hex("#192533");
            camera.fieldOfView = 35;
            camera.nearClipPlane = .06f;
            camera.farClipPlane = 100;
            var frontView = new Vector3(0, 1.33f, 4.65f);
            var rearView = new Vector3(0, 1.98f, -4.7f);
            var angleView = new Vector3(-2.25f, 1.68f, 4.12f);
            camera.transform.position = angleView;
            camera.transform.LookAt(Vector3.up * 1.04f);
            new GameObject("Animation and VFX Preview").AddComponent<LumenariAnimationPreview>()
                .Configure(animator, States, systems, camera, frontView, rearView, angleView);
            Require(EditorSceneManager.SaveScene(scene, Lab), "Could not save lab");
            AssetDatabase.SaveAssets();
            Debug.Log($"Lumenari lab saved. Scale {scale:F5}, {renderers.Length} skinned parts, front {front}.");
        }

        static string Fbx(string state) => $"{Animations}/A_Lumenari_{state}.fbx";

        static void Import(string path, bool animation, float scale)
        {
            var i = (ModelImporter)AssetImporter.GetAtPath(path);
            i.animationType = ModelImporterAnimationType.Generic;
            i.avatarSetup = animation ? ModelImporterAvatarSetup.NoAvatar : ModelImporterAvatarSetup.CreateFromThisModel;
            i.optimizeGameObjects = false;
            i.preserveHierarchy = true;
            i.bakeAxisConversion = true;
            i.globalScale = scale;
            i.useFileScale = true;
            i.importBlendShapes = !animation;
            i.importCameras = false;
            i.importLights = false;
            i.importAnimation = animation;
            i.importNormals = ModelImporterNormals.Import;
            i.importTangents = ModelImporterTangents.CalculateMikk;
            i.animationCompression = ModelImporterAnimationCompression.Off;
            i.isReadable = !animation;
            if (AssetDatabase.WriteImportSettingsIfDirty(path))
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);
        }

        static Material[] CreateMaterials(Source source)
        {
            string path = Character + "/Textures/Lumenari_Eyes_Neutral.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.wrapMode != TextureWrapMode.Clamp || importer.npotScale != TextureImporterNPOTScale.None)
            {
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.SaveAndReimport();
            }
            var eye = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var shader = Shader.Find("Lumenari/Stylized Frost");
            Require(shader && shader.isSupported && !ShaderUtil.ShaderHasError(shader), "Lumenari shader invalid");
            return source.materials.Select(p =>
            {
                var m = MaterialAt(Character + "/Materials", p.name, shader);
                string[] colors = { "_ShadowColor", "_BaseColor", "_HighlightColor" };
                for (int i = 0; i < colors.Length; i++)
                    m.SetColor(colors[i], (Hex(p.colors[i]).linear * p.tint).gamma);
                string[] ramp = { "_ShadowEdge", "_ShadowSoftness", "_LightEdge", "_LightSoftness" };
                for (int i = 0; i < ramp.Length; i++)
                    m.SetFloat(ramp[i], p.ramp[i]);
                m.SetColor("_RimColor", Hex(p.rimColor));
                m.SetFloat("_Rim", p.rim);
                m.SetFloat("_RimPower", p.rimPower);
                m.SetFloat("_Smoothness", 1 - p.roughness);
                m.SetFloat("_Specular", p.specular);
                m.SetFloat("_UnlitFace", p.category == "Face" ? 1 : 0);
                m.SetFloat("_Emission", Mathf.Min(.17f, p.emission * .20f));
                m.SetColor("_EmissionColor", Hex(p.emissionColor));
                m.SetFloat("_EyeMap", p.category == "Eyes" ? 1 : 0);
                m.SetFloat("_EyeUV", p.category == "Eyes" ? 1 : 0);
                m.SetTexture("_BaseMap", p.category == "Eyes" ? eye : null);
                EditorUtility.SetDirty(m);
                return m;
            }).ToArray();
        }

        static AnimatorController BuildController(Source source, Animator animator, SkinnedMeshRenderer[] renderers,
            SkinnedMeshRenderer[] idle, SkinnedMeshRenderer[] attack)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (!controller)
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            var machine = controller.layers[0].stateMachine;
            for (int index = 0; index < States.Length; index++)
            {
                string name = States[index];
                var data = source.clips.Single(clip => clip.name == name);
                var original = AssetDatabase.LoadAllAssetsAtPath(Fbx(name)).OfType<AnimationClip>()
                    .Single(clip => !clip.name.StartsWith("__preview__", StringComparison.Ordinal));
                float expected = (data.frames[1] - data.frames[0]) / data.fps;
                Require(Mathf.Abs(expected - original.length) < .045f, $"Clip duration {name}: {original.length}");
                var clip = Object.Instantiate(original);
                clip.name = name;
                clip.hideFlags = HideFlags.None;
                var settings = AnimationUtility.GetAnimationClipSettings(clip);
                settings.loopTime = name == "Idle" || name == "Run" || name == "Loop";
                settings.loopBlend = false;
                settings.keepOriginalPositionXZ = true;
                settings.keepOriginalPositionY = true;
                settings.keepOriginalOrientation = true;
                AnimationUtility.SetAnimationClipSettings(clip, settings);

                foreach (var renderer in renderers)
                {
                    string path = AnimationUtility.CalculateTransformPath(renderer.transform, animator.transform);
                    for (int i = 0; i < renderer.sharedMesh.blendShapeCount; i++)
                    {
                        string shape = renderer.sharedMesh.GetBlendShapeName(i);
                        var morph = data.morphs.SingleOrDefault(m => shape == m.name || shape.EndsWith("." + m.name, StringComparison.Ordinal));
                        var curve = morph == null
                            ? AnimationCurve.Constant(0, clip.length, 0)
                            : new AnimationCurve(morph.values.Select((value, frame) => new Keyframe(frame / data.fps, 100 * value)).ToArray());
                        if (morph != null)
                            for (int key = 0; key < curve.length; key++)
                            {
                                AnimationUtility.SetKeyLeftTangentMode(curve, key, AnimationUtility.TangentMode.Linear);
                                AnimationUtility.SetKeyRightTangentMode(curve, key, AnimationUtility.TangentMode.Linear);
                            }
                        clip.SetCurve(path, typeof(SkinnedMeshRenderer), "blendShape." + shape, curve);
                    }
                }
                foreach (var renderer in idle.Concat(attack))
                {
                    bool visible = (name == "Attack") == attack.Contains(renderer);
                    clip.SetCurve(AnimationUtility.CalculateTransformPath(renderer.transform, animator.transform),
                        typeof(SkinnedMeshRenderer), "m_Enabled", AnimationCurve.Constant(0, clip.length, visible ? 1 : 0));
                }
                string output = $"{Animations}/{name}.anim";
                var existing = AssetDatabase.LoadAssetAtPath<AnimationClip>(output);
                if (existing)
                {
                    EditorUtility.CopySerialized(clip, existing);
                    Object.DestroyImmediate(clip);
                    clip = existing;
                    EditorUtility.SetDirty(clip);
                }
                else
                    AssetDatabase.CreateAsset(clip, output);
                var state = machine.states.Select(child => child.state).SingleOrDefault(s => s.name == name)
                    ?? machine.AddState(name, new Vector3(300, 65 * index));
                state.motion = clip;
                if (index == 0)
                    machine.defaultState = state;
                EditorUtility.SetDirty(state);
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        static Material MaterialAt(string folder, string name, Shader shader)
        {
            string path = $"{folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                material.shader = shader;
            else
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        static Transform Child(Transform parent, string name)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            return child;
        }

        static Transform Bone(Transform parent, string name) =>
            parent.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);

        static Color Hex(string hex)
        {
            ColorUtility.TryParseHtmlString(hex, out var color);
            return color;
        }

        static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
