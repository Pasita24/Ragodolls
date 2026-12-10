using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariGameplayBuilder
    {
        internal const string Root = "Assets/LumenariArena";
        private const string Character = Root + "/Characters/Lumenari";
        private const string Animations = Character + "/Animations";
        private const string ControllerPath = Animations + "/AC_Lumenari_Gameplay.controller";
        internal const string ScenePath = Root + "/Scenes/Lumenari_GameplayLab.unity";
        private const string PlayerPath = Character + "/Prefabs/PF_LumenariPlayer.prefab";

        [MenuItem("Lumenari/Build Gameplay Lab")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            var controller = CreateController();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var player = new GameObject("PlayerRoot");
            var motor = player.AddComponent<CharacterController>();
            motor.center = new Vector3(0, .91f, 0);
            motor.height = 1.82f;
            motor.radius = .31f;
            motor.stepOffset = .26f;
            motor.skinWidth = .045f;
            motor.minMoveDistance = 0;
            motor.slopeLimit = 50f;
            var visualRoot = Child(player.transform, "VisualRoot");
            var visual = Instantiate(Character + "/Prefabs/PF_LumenariGelido.prefab", visualRoot);
            visual.name = "LumenariGelido";
            var animator = visual.GetComponentInChildren<Animator>();
            animator.applyRootMotion = false;
            animator.runtimeAnimatorController = controller;
            var target = Child(player.transform, "CameraTarget");
            target.localPosition = new Vector3(0, 1.43f, 0);
            var origin = Find(visual.transform, "SpellOrigin");
            var grip = Find(visual.transform, "StaffGrip");
            var ambient = Find(visual.transform, "StaffAmbient").GetComponent<ParticleSystem>();
            var charge = Instantiate(Root + "/VFX/Prefabs/VFX_Lumenari_Charge.prefab", origin)
                .GetComponent<ParticleSystem>();
            var effects = Child(player.transform, "VFX");
            var bolt = Instantiate(Root + "/VFX/Prefabs/VFX_IceBolt.prefab", effects).GetComponent<ParticleSystem>();
            var preview = animator.gameObject.AddComponent<LumenariAttackPreview>();
            preview.Configure(origin, charge, bolt, ambient);
            preview.SetGrip(grip);
            player.AddComponent<LumenariPlayerController>().Configure(motor, animator, preview, target);
            var prefab = PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            Object.DestroyImmediate(player);

            var floorMaterial = AssetDatabase.LoadAssetAtPath<Material>(Character + "/Materials/M_LabFloor.mat");
            var geometry = new GameObject("Collision Lab").transform;
            Block(geometry, "Floor", new Vector3(0, -.25f, 0), new Vector3(28, .5f, 25), floorMaterial);
            Block(geometry, "Back Wall", new Vector3(0, 1.5f, 11.9f), new Vector3(27, 3, .55f), floorMaterial);
            Block(geometry, "Low Step", new Vector3(-4, .10f, 3.6f), new Vector3(2.8f, .20f, 2.3f), floorMaterial);
            Block(geometry, "Tall Block", new Vector3(4.8f, 1.15f, 3.8f), new Vector3(2.3f, 2.3f, 2.5f), floorMaterial);
            Block(geometry, "Offset Wall", new Vector3(-5.5f, 1.35f, -3.5f), new Vector3(3.5f, 2.7f, .60f), floorMaterial);
            Block(geometry, "Left Limit", new Vector3(-13.75f, 2, 0), new Vector3(.3f, 5, 25), null);
            Block(geometry, "Right Limit", new Vector3(13.75f, 2, 0), new Vector3(.3f, 5, 25), null);
            Block(geometry, "Front Limit", new Vector3(0, 2, -12.3f), new Vector3(28, 5, .3f), null);
            Block(geometry, "Back Limit", new Vector3(0, 2, 12.25f), new Vector3(28, 5, .3f), null);

            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(.45f, .49f, .56f);
            var sun = new GameObject("Key Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(56, -145, 0);
            sun.intensity = 1.15f;
            sun.shadows = LightShadows.Soft;
            sun.shadowBias = .24f;
            sun.shadowNormalBias = .5f;
            RenderSettings.sun = sun;

            player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            player.name = "PlayerRoot";
            player.transform.position = new Vector3(0, .05f, -4.2f);
            var camera = new GameObject("Third Person Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.12f, .16f, .21f);
            camera.fieldOfView = 53f;
            camera.nearClipPlane = .055f;
            camera.farClipPlane = 90f;
            var orbit = camera.gameObject.AddComponent<LumenariThirdPersonCamera>();
            orbit.Configure(Find(player.transform, "CameraTarget"), player.transform);
            player.GetComponent<LumenariPlayerController>().SetCamera(orbit);

            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save Gameplay Lab");
            AuditRootCurves(player.GetComponentInChildren<Animator>());
            Debug.Log("Lumenari Gameplay Lab built.");
        }

        private static AnimatorController CreateController()
        {
            var asset = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (asset)
                return asset;

            var original = Clip("Attack");
            var attack = Object.Instantiate(original);
            attack.name = "Attack_Gameplay";
            attack.hideFlags = HideFlags.None;
            AnimationUtility.SetAnimationEvents(attack, new[]
            {
                new AnimationEvent { time = 45f / 24f, functionName = "BeginFrostCharge" },
                new AnimationEvent { time = 64f / 24f, functionName = "ReleaseFrostBolt" }
            });
            AssetDatabase.CreateAsset(attack, Animations + "/Attack_Gameplay.anim");

            asset = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            asset.AddParameter("Speed", AnimatorControllerParameterType.Float);
            asset.AddParameter("Attack", AnimatorControllerParameterType.Trigger);
            asset.AddParameter("IsDead", AnimatorControllerParameterType.Bool);
            var machine = asset.layers[0].stateMachine;
            var ground = machine.AddState("GroundLocomotion", new Vector3(280, 70));
            var attackState = machine.AddState("Attack", new Vector3(540, 70));
            var die = machine.AddState("Die", new Vector3(540, 185));
            machine.defaultState = ground;
            var blend = new BlendTree
            {
                name = "Ground Speed",
                blendType = BlendTreeType.Simple1D,
                blendParameter = "Speed",
                useAutomaticThresholds = false,
                children = new[]
                {
                    new ChildMotion { motion = Clip("Idle"), threshold = 0f, timeScale = 1f },
                    new ChildMotion { motion = Clip("Run"), threshold = 6f, timeScale = 1f }
                }
            };
            AssetDatabase.AddObjectToAsset(blend, asset);
            ground.motion = blend;
            attackState.motion = attack;
            die.motion = Clip("Die");

            var begin = ground.AddTransition(attackState);
            begin.hasExitTime = false;
            begin.hasFixedDuration = true;
            begin.duration = .12f;
            begin.AddCondition(AnimatorConditionMode.If, 0, "Attack");
            begin.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");

            var finish = attackState.AddTransition(ground);
            finish.hasExitTime = true;
            finish.exitTime = .99f;
            finish.hasFixedDuration = true;
            finish.duration = .14f;
            finish.AddCondition(AnimatorConditionMode.IfNot, 0, "IsDead");

            var death = machine.AddAnyStateTransition(die);
            death.hasExitTime = false;
            death.hasFixedDuration = true;
            death.duration = .14f;
            death.canTransitionToSelf = false;
            death.AddCondition(AnimatorConditionMode.If, 0, "IsDead");
            return asset;
        }

        private static void AuditRootCurves(Animator animator)
        {
            foreach (string name in new[] { "Idle", "Run", "Attack", "Die", "Loop" })
            {
                var clip = Clip(name);
                var curves = AnimationUtility.GetCurveBindings(clip).Where(b =>
                    b.type == typeof(Transform) && (b.path == "Armature" || b.path == "Armature/root") &&
                    b.propertyName.StartsWith("m_LocalPosition", StringComparison.Ordinal));
                string report = string.Join(" | ", curves.GroupBy(binding => binding.path).Select(group =>
                {
                    float travel = 0;
                    foreach (var binding in group)
                    {
                        var curve = AnimationUtility.GetEditorCurve(clip, binding);
                        float start = curve.Evaluate(0);
                        float span = curve.keys.Max(key => Mathf.Abs(key.value - start));
                        travel += span * span;
                    }
                    return $"{group.Key} upper bound {Mathf.Sqrt(travel):F3}m";
                }));
                Debug.Log($"Lumenari root audit {name}: {report}; applies root motion {animator.applyRootMotion}.");
            }
        }

        private static AnimationClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AnimationClip>($"{Animations}/{name}.anim");

        private static GameObject Instantiate(string path, Transform parent) =>
            (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);

        private static Transform Child(Transform parent, string name)
        {
            var transform = new GameObject(name).transform;
            transform.SetParent(parent, false);
            return transform;
        }

        private static Transform Find(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).Single(child => child.name == name);

        private static void Block(Transform parent, string name, Vector3 position, Vector3 size, Material material)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            var renderer = block.GetComponent<MeshRenderer>();
            if (material)
                renderer.sharedMaterial = material;
            else
                renderer.enabled = false;
        }
    }
}
