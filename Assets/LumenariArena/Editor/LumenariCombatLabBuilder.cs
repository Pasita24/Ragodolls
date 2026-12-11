using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariCombatLabBuilder
    {
        private const string Root = LumenariGameplayBuilder.Root;
        private const string Folder = Root + "/Combat/";
        internal const string ScenePath = Root + "/Scenes/Lumenari_CombatLab.unity";

        [MenuItem("Lumenari/Build Combat Lab")]
        public static void Build()
        {
            if (!File.Exists(ScenePath))
            {
                var flight = EditorSceneManager.OpenScene(LumenariFlightLabBuilder.ScenePath);
                if (!EditorSceneManager.SaveScene(flight, ScenePath, true))
                    throw new IOException("Could not copy FlightLab");
            }
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<LumenariCombat>())
                return;
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var animator = player.GetComponentInChildren<Animator>();
            animator.runtimeAnimatorController = LumenariCombatAnimation.Build(animator);
            PrefabUtility.RecordPrefabInstancePropertyModifications(animator);
            var health = player.gameObject.AddComponent<HealthComponent>();
            health.Configure(100);
            var combat = player.gameObject.AddComponent<LumenariCombat>();
            var charge = player.GetComponentsInChildren<ParticleSystem>(true).Single(p => p.name == "VFX_Lumenari_Charge");
            var rig = animator.GetComponentsInChildren<Transform>(true);
            var origin = rig.Single(t => t.name == "SpellOrigin");
            combat.SetGrip(rig.Single(t => t.name == "StaffGrip"));
            var station = new GameObject("Training Lane").transform;

            var targetAsset = TargetPrefab();
            var spots = new[]
            {
                new Vector3(0, 0, 4.5f), new Vector3(4, 0, 7), new Vector3(-4, 0, 7),
                new Vector3(8, 8, 6), new Vector3(-8, 4.5f, 9),
                new Vector3(-2.4f, 0, -2.5f), new Vector3(-3.4f, 0, -1.2f), new Vector3(-1.2f, 0, -1.2f)
            };
            var targets = spots.Select((point, index) =>
            {
                var obj = (GameObject)PrefabUtility.InstantiatePrefab(targetAsset, station);
                obj.name = "Training Target " + (index + 1);
                obj.transform.position = point;
                return obj.GetComponent<RagdollTarget>();
            }).ToArray();
            var neutral = AssetDatabase.LoadAssetAtPath<Material>(Root + "/Characters/Lumenari/Materials/M_LabFloor.mat");
            Block(station, "Elevated Platform", new Vector3(-8, 4.25f, 9), new Vector3(3,.5f,3), neutral);
            Block(station, "Elevated Support", new Vector3(-8, 2.125f, 9), new Vector3(.7f,4.25f,.7f), neutral);
            var crateMaterial = CreateColor(Folder + "M_ImpulseProp.mat", new Color(.24f,.30f,.37f));
            var props = new Rigidbody[3];
            for (int i = 0; i < props.Length; i++)
            {
                var cube = Block(station, "Impulse Cube " + (i + 1), new Vector3(2 + i * .7f,.35f,-2.8f),
                    Vector3.one * .52f, crateMaterial);
                props[i] = cube.AddComponent<Rigidbody>();
                props[i].mass = 2.25f;
            }
            var emitter = new GameObject("Training Emitter").transform;
            var baseObject = Block(emitter, "Emitter Base", new Vector3(3,.65f,1.1f), new Vector3(.45f,1.3f,.45f), neutral);
            var muzzle = new GameObject("Emitter Muzzle").transform;
            muzzle.SetParent(baseObject.transform, false);
            muzzle.position = new Vector3(3,1.5f,1.1f);
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Emitter Crystal";
            orb.transform.SetParent(emitter, false);
            orb.transform.position = muzzle.position;
            orb.transform.localScale = Vector3.one * .30f;
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.GetComponent<Renderer>().sharedMaterial = CreateColor(Folder + "M_TrainingCrystal.mat", new Color(.60f,.26f,.86f));

            var boltVisual = Effect("VFX_IceBolt");
            var impact = Effect("VFX_IceImpact");
            var bolt = Spell("IceBolt", boltVisual, impact);
            var nova = Spell("FrostNova", Effect("VFX_FrostNova"), impact);
            nova.damage = 25; nova.cooldown = 5; nova.castTime = .45f;
            nova.radius = 4.5f; nova.impulse = 55; nova.movement = .45f; nova.visualScale = new Vector3(2.7f, 1.45f, 2.7f);
            var spear = Spell("GlacialSpear", boltVisual, impact);
            spear.damage = 40; spear.cooldown = 3; spear.castTime = .8f; spear.impulse = 19;
            spear.projectileSpeed = 18; spear.radius = .23f; spear.movement = .24f;
            spear.visualScale = new Vector3(1.30f, 1.30f, 2.20f); spear.reaction = ImpactReaction.Strong;
            var trainer = Spell("TrainingBolt", Variant(boltVisual, "VFX_TrainingBolt", true),
                Variant(impact, "VFX_TrainingImpact", true));
            trainer.damage = 20; trainer.projectileSpeed = 7; trainer.radius = .15f; trainer.impulse = 0;
            trainer.visualScale = Vector3.one * .72f;
            foreach (var spell in new[] { bolt, nova, spear, trainer })
                EditorUtility.SetDirty(spell);
            combat.Configure(animator, origin, charge, Camera.main, bolt, targets);
            combat.ConfigureActions(nova, spear, trainer, Variant(Effect("VFX_Lumenari_Hover"), "VFX_LumenariDodge", false), muzzle);
            combat.ConfigureProps(props);

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save CombatLab");
        }

        private static GameObject TargetPrefab()
        {
            const string path = Folder + "Targets/PF_LumenariTrainingTarget.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing)
                return existing;
            var body = CreateColor(Folder + "Targets/M_TrainingBody.mat", new Color(.24f,.19f,.31f));
            var joints = CreateColor(Folder + "Targets/M_TrainingJoints.mat", new Color(.38f,.32f,.48f));
            var rig = RagdollRobot.Create(Vector3.zero, RagdollMethod.Passive, body, joints);
            var root = rig.gameObject;
            root.name = "PF_LumenariTrainingTarget";
            foreach (var filter in root.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                string meshPath = Folder + "Targets/" + mesh.name + ".asset";
                var saved = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (!saved)
                {
                    saved = Object.Instantiate(mesh);
                    saved.name = mesh.name;
                    AssetDatabase.CreateAsset(saved, meshPath);
                }
                filter.sharedMesh = saved;
            }
            Object.DestroyImmediate(rig);
            var hull = root.AddComponent<CapsuleCollider>();
            hull.height = 1.97f; hull.radius = .39f; hull.center = Vector3.up * 1.04f;
            root.AddComponent<HealthComponent>().Configure(60);
            root.AddComponent<RagdollTarget>().Configure(hull);
            var asset = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return asset;
        }

        private static Material CreateColor(string path, Color color)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static GameObject Block(Transform parent, string label, Vector3 position, Vector3 size, Material material)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            obj.transform.SetParent(parent, false);
            obj.name = label; obj.transform.position = position; obj.transform.localScale = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = material;
            return obj;
        }

        private static ParticleSystem Effect(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/VFX/Prefabs/" + name + ".prefab").GetComponent<ParticleSystem>();

        private static SpellDefinition Spell(string name, ParticleSystem visual, ParticleSystem impact)
        {
            string path = Folder + "Spell_" + name + ".asset";
            var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(path);
            if (!spell)
            {
                spell = ScriptableObject.CreateInstance<SpellDefinition>();
                AssetDatabase.CreateAsset(spell, path);
            }
            spell.visual = visual; spell.impact = impact;
            return spell;
        }

        private static ParticleSystem Variant(ParticleSystem source, string name, bool purple)
        {
            string path = Folder + name + ".prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset)
                return asset.GetComponent<ParticleSystem>();
            var fx = (GameObject)PrefabUtility.InstantiatePrefab(source.gameObject);
            fx.name = name;
            foreach (var ps in fx.GetComponentsInChildren<ParticleSystem>())
            {
                var main = ps.main;
                if (purple)
                    main.startColor = new Color(.66f, .28f, 1f);
                else
                {
                    main.loop = false;
                    main.startLifetime = .46f;
                    main.startSize = .072f;
                    main.startSpeed = .34f;
                    main.simulationSpace = ParticleSystemSimulationSpace.World;
                    var emission = ps.emission;
                    emission.rateOverTime = 0;
                    emission.SetBursts(new[] { new ParticleSystem.Burst(0, (short)16) });
                }
                if (!purple)
                    continue;
                var renderer = ps.GetComponent<ParticleSystemRenderer>();
                var mat = renderer.sharedMaterial;
                if (!mat || !mat.HasProperty("_HighlightColor"))
                    continue;
                string matPath = Folder + "M_Training_" + mat.name + ".mat";
                var tinted = AssetDatabase.LoadAssetAtPath<Material>(matPath);
                if (!tinted)
                {
                    tinted = new Material(mat);
                    tinted.SetColor("_BaseColor", new Color(.60f,.25f,.88f));
                    tinted.SetColor("_ShadowColor", new Color(.22f,.08f,.39f));
                    tinted.SetColor("_HighlightColor", new Color(.87f,.67f,1f));
                    tinted.SetColor("_EmissionColor", new Color(.72f,.2f,1f));
                    AssetDatabase.CreateAsset(tinted, matPath);
                }
                renderer.sharedMaterial = tinted;
            }
            asset = PrefabUtility.SaveAsPrefabAsset(fx, path);
            Object.DestroyImmediate(fx);
            return asset.GetComponent<ParticleSystem>();
        }
    }
}
