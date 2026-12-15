using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using static LumenariArena.AnimeSpearStudyBuilder;

namespace LumenariArena.EditorTools
{
    internal static class DashV2Builder
    {
        private const string Arena = "Assets/LumenariArena/";
        private const string Animation = Arena + "Characters/Lumenari/Animations/Polish/";
        private const string Vfx = Arena + "VFX/";
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        [MenuItem("Lumenari/Polish/Integrate Dash V2 and approved Nova")]
        public static void Build()
        {
            var ground = BuildEffect(false);
            var air = BuildEffect(true);
            var ring = NewPrefab(Vfx, "VFX_Lumenari_Dash_Acceleration", root =>
            {
                var template = Load<GameObject>(Vfx + "Prefabs/VFX_GlacialSpear_AccelerationWave_R2D.prefab");
                var instance = Clone(template.transform, root);
                instance.localScale = Vector3.one * .48f;
            });
            FrostNovaVfx approved = null;
            foreach (string name in new[] { "Lumenari_AnimationPolishLab", "Lumenari_VFXLab", "Lumenari_Arena" })
            {
                var scene = EditorSceneManager.OpenScene(Arena + "Scenes/" + name + ".unity",
                    name == "Lumenari_Arena" ? OpenSceneMode.Additive : OpenSceneMode.Single);
                var player = scene.GetRootGameObjects().Select(x => x.GetComponentInChildren<LumenariPlayerController>(true))
                    .First(x => x);
                var animator = player.GetComponentInChildren<Animator>();
                if (name == "Lumenari_Arena")
                {
                    var nova = player.GetComponent<FrostNovaVfx>();
                    if (!nova) nova = player.gameObject.AddComponent<FrostNovaVfx>();
                    var rig = animator.GetComponentsInChildren<Transform>(true);
                    var source = new SerializedObject(approved);
                    var target = new SerializedObject(nova);
                    var iterator = source.GetIterator();
                    for (bool children = true; iterator.NextVisible(children); children = false)
                    {
                        if (iterator.propertyType != SerializedPropertyType.ObjectReference || iterator.name == "m_Script")
                            continue;
                        var value = iterator.objectReferenceValue;
                        if (value && EditorUtility.IsPersistent(value))
                            target.FindProperty(iterator.name).objectReferenceValue = value;
                    }
                    target.ApplyModifiedPropertiesWithoutUndo();
                    var configure = new SerializedObject(nova);
                    foreach (var prop in new[] { "shaft", "staff", "cameraShake" })
                    {
                        var field = configure.FindProperty(prop);
                        if (field == null) continue;
                        if (prop == "shaft") field.objectReferenceValue = rig.Single(x => x.name.StartsWith("Part_062_Asta_facetada")).GetComponent<SkinnedMeshRenderer>();
                        else if (prop == "staff") field.objectReferenceValue = rig.Single(x => x.name == "staff");
                        else field.objectReferenceValue = player.GetComponent<SpearCameraShake>();
                    }
                    configure.ApplyModifiedPropertiesWithoutUndo();
                }
                else
                {
                    animator.runtimeAnimatorController = Controller(animator, name);
                    var dash = player.GetComponent<LumenariDashPresentation>();
                    if (!dash) dash = player.gameObject.AddComponent<LumenariDashPresentation>();
                    var data = new SerializedObject(dash);
                    data.FindProperty("animator").objectReferenceValue = animator;
                    data.FindProperty("ground").objectReferenceValue = ground;
                    data.FindProperty("air").objectReferenceValue = air;
                    data.FindProperty("accelerationRing").objectReferenceValue = ring;
                    data.FindProperty("upperBody").objectReferenceValue = animator.GetComponentsInChildren<Transform>(true)
                        .FirstOrDefault(x => x.name == "spine_02" || x.name == "chest");
                    data.ApplyModifiedPropertiesWithoutUndo();
                    if (name == "Lumenari_VFXLab") approved = player.GetComponent<FrostNovaVfx>();
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        internal static AnimatorController Controller(Animator animator, string scene)
        {
            string path = Animation + "AC_DashV2_" + scene + ".controller";
            var controller = Load<AnimatorController>(path);
            if (controller) return controller;
            var original = AssetDatabase.GetAssetPath(animator.runtimeAnimatorController);
            if (!AssetDatabase.CopyAsset(original, path))
                throw new System.InvalidOperationException("Unable to copy " + original);
            controller = Load<AnimatorController>(path);
            controller.AddLayer("Directional Dash V2");
            var layer = controller.layers.Last();
            foreach (string kind in new[] { "Ground", "Air" })
            {
                string fbx = Animation + "AN_Lumenari_Dash_" + kind + "_V2.fbx";
                var importer = (ModelImporter)AssetImporter.GetAtPath(fbx);
                importer.animationType = ModelImporterAnimationType.Generic;
                importer.SaveAndReimport();
                var state = layer.stateMachine.AddState(kind);
                state.motion = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<AnimationClip>()
                    .First(clip => !clip.name.StartsWith("__preview__"));
                state.writeDefaultValues = false;
            }
            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static GameObject BuildEffect(bool airborne)
        {
            return NewPrefab(Vfx, "VFX_Lumenari_Dash_" + (airborne ? "Air" : "Ground") + "_V2", root =>
            {
                var sweep = Node(root, "Energy Burst and Speed Lines");
                sweep.localRotation = Quaternion.Euler(0, 180, 0);
                var lines = Particles(sweep, (short)(airborne ? 8 : 6), .26f, 2.9f, .19f, 19, 0);
                var renderer = lines.GetComponent<ParticleSystemRenderer>();
                renderer.sharedMaterial = Load<Material>(Vfx + "GlacialSpear/Materials/M_AnimeCryoVortexRibbons.mat");
                renderer.renderMode = ParticleSystemRenderMode.Stretch;
                renderer.lengthScale = 3.2f;
                var trail = Node(root, "Energy Trail").gameObject.AddComponent<TrailRenderer>();
                trail.sharedMaterial = Load<Material>(Vfx + "Materials/M_VFX_EnergyTrail.mat");
                trail.time = .23f;
                trail.minVertexDistance = .045f;
                trail.widthCurve = AnimationCurve.EaseInOut(0, airborne ? .24f : .17f, 1, 0);
                Vapor(root, "Frozen Vapor", new Vector3(0,-.22f,-.16f), .56f, true);
                if (!airborne)
                {
                    AddDebris(root, "Frozen Ground Debris", "M_VFX_FrozenGroundDebris", 6);
                    AddDebris(root, "Stylized Cryo Ice", "M_VFX_StylizedCryoIce", 4);
                }
                var audio = Node(root, "Cold acceleration").gameObject.AddComponent<AudioSource>();
                audio.clip = Load<AudioClip>(Vfx + "GlacialSpear/Audio/SFX_GlacialSpear_Travel.wav");
                audio.playOnAwake = true;
                audio.spatialBlend = 1;
                audio.volume = airborne ? .18f : .16f;
                audio.pitch = airborne ? 1.33f : 1.16f;
                audio.maxDistance = 17;
            });
        }

        private static void AddDebris(Transform root, string name, string material, short count)
        {
            var node = Node(root, name);
            node.localPosition = Vector3.down * .52f;
            node.localRotation = Quaternion.Euler(-25, 180, 0);
            var particles = Particles(node,count,.49f,2.15f,.068f,35,0);
            var main = particles.main;
            main.gravityModifier = .65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var renderer = particles.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = AssetDatabase.LoadAllAssetsAtPath(Vfx + "GlacialSpear/Meshes/Ground_Chip_10.obj")
                .OfType<Mesh>().First();
            renderer.sharedMaterial = Load<Material>(Vfx + "GlacialSpear/Materials/" + material + ".mat");
        }
    }
}
