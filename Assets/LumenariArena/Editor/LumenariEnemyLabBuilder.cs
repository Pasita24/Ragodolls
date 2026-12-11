using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariEnemyLabBuilder
    {
        private const string Root = LumenariGameplayBuilder.Root;
        private const string Folder = Root + "/Combat/Enemies/";
        internal const string ScenePath = Root + "/Scenes/Lumenari_EnemyLab.unity";
        internal const string PrefabPath = Folder + "PF_UmbraCaster.prefab";

        [MenuItem("Lumenari/Build Enemy Lab")]
        public static void Build()
        {
            if (!File.Exists(ScenePath))
            {
                var source = EditorSceneManager.OpenScene(LumenariCombatLabBuilder.ScenePath);
                if (!EditorSceneManager.SaveScene(source, ScenePath, true))
                    throw new IOException("Could not copy CombatLab");
            }
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var prefab = BuildEnemy();
            if (Object.FindAnyObjectByType<EnemyAI>())
                return;

            var combat = Object.FindAnyObjectByType<LumenariCombat>();
            var health = combat.GetComponent<HealthComponent>();
            combat.UseEnemyEncounter();
            EditorUtility.SetDirty(combat);
            foreach (var target in Object.FindObjectsByType<RagdollTarget>(FindObjectsSortMode.None))
                Object.DestroyImmediate(target.gameObject);
            var emitter = GameObject.Find("Training Emitter");
            if (emitter)
                Object.DestroyImmediate(emitter);

            var anchor = health.transform.Find("CameraTarget");
            var group = new GameObject("Umbra Casters").transform;
            var starts = new[] { new Vector3(-4, .04f, 8), new Vector3(4, .04f, 10), new Vector3(0, .04f, 14) };
            for (int i = 0; i < starts.Length; i++)
            {
                var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                enemy.name = "Umbra Caster " + (i + 1);
                enemy.transform.position = starts[i];
                enemy.transform.rotation = Quaternion.Euler(0, 180, 0);
                var ai = enemy.GetComponent<EnemyAI>();
                ai.Initialize(health, anchor, combat);
                PrefabUtility.RecordPrefabInstancePropertyModifications(ai);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save EnemyLab");
        }

        private static GameObject BuildEnemy()
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (existing)
            {
                if (AssetDatabase.GetAssetPath(existing.GetComponentInChildren<MeshRenderer>().sharedMaterial).StartsWith(Folder))
                    return existing;
                var contents = PrefabUtility.LoadPrefabContents(PrefabPath);
                try
                {
                    ApplyMatte(contents);
                    return PrefabUtility.SaveAsPrefabAsset(contents, PrefabPath);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(contents);
                }
            }
            var basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root +
                "/Combat/Targets/PF_LumenariTrainingTarget.prefab");
            var obj = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
            obj.name = "PF_UmbraCaster";
            obj.GetComponent<CapsuleCollider>().enabled = false;
            var motor = obj.AddComponent<CharacterController>();
            motor.center = Vector3.up * 1.02f;
            motor.height = 2.04f;
            motor.radius = .40f;
            motor.stepOffset = .23f;
            motor.skinWidth = .04f;
            motor.minMoveDistance = 0;
            obj.GetComponent<RagdollTarget>().ConfigureForMobile(motor);
            var hp = obj.GetComponent<HealthComponent>();
            hp.SetTeam(CombatTeam.Enemy);

            var spell = AssetDatabase.LoadAssetAtPath<SpellDefinition>(Folder + "Spell_UmbraBolt.asset");
            if (!spell)
            {
                spell = ScriptableObject.CreateInstance<SpellDefinition>();
                spell.damage = 10;
                spell.castTime = .8f;
                spell.projectileSpeed = 14;
                spell.lifetime = 4;
                spell.impulse = 0;
                spell.radius = .15f;
                spell.visualScale = Vector3.one * .8f;
                spell.visual = LoadEffect("VFX_TrainingBolt");
                spell.impact = LoadEffect("VFX_TrainingImpact");
                AssetDatabase.CreateAsset(spell, Folder + "Spell_UmbraBolt.asset");
            }

            var aim = Point(obj.transform, "AimTarget", new Vector3(0, 1.58f, 0));
            var muzzle = Point(obj.transform, "UmbraOrigin", new Vector3(.19f, 1.58f, .52f));
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "Umbra Charge Orb";
            orb.transform.SetParent(muzzle, false);
            Object.DestroyImmediate(orb.GetComponent<Collider>());
            orb.transform.localScale = Vector3.one * .13f;
            orb.GetComponent<Renderer>().sharedMaterial = OrbMaterial();
            orb.SetActive(false);
            var particles = (GameObject)PrefabUtility.InstantiatePrefab(spell.impact.gameObject, muzzle);
            particles.name = "Umbra Charge Particles";
            particles.transform.localScale = Vector3.one * .32f;
            ApplyMatte(obj);
            var ai = obj.AddComponent<EnemyAI>();
            ai.Configure(spell, muzzle, aim, orb.transform, particles.GetComponent<ParticleSystem>());
            foreach (var comp in obj.GetComponents<Component>())
                PrefabUtility.RecordPrefabInstancePropertyModifications(comp);
            var prefab = PrefabUtility.SaveAsPrefabAsset(obj, PrefabPath);
            Object.DestroyImmediate(obj);
            return prefab;
        }

        private static void ApplyMatte(GameObject enemy)
        {
            var body = MatteMaterial("M_UmbraBody", new Color(.22f, .18f, .29f));
            var joints = MatteMaterial("M_UmbraJoints", new Color(.35f, .29f, .43f));
            foreach (var renderer in enemy.GetComponentsInChildren<MeshRenderer>())
            {
                if (!renderer.transform.parent.TryGetComponent<Rigidbody>(out _))
                    continue;
                renderer.sharedMaterial = renderer.sharedMaterial.name.Contains("Joints") ? joints : body;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        private static Material MatteMaterial(string name, Color color)
        {
            string path = Folder + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                return material;
            material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
            material.SetFloat("_Smoothness", .14f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Material OrbMaterial()
        {
            const string path = Folder + "M_UmbraCharge.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat)
                return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = new Color(.45f,.12f,.72f) };
            mat.SetFloat("_Smoothness", .26f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", new Color(.43f, .10f, .92f));
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static Transform Point(Transform owner, string name, Vector3 local)
        {
            var point = new GameObject(name).transform;
            point.SetParent(owner, false);
            point.localPosition = local;
            return point;
        }

        private static ParticleSystem LoadEffect(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(Root + "/Combat/" + name + ".prefab")
                .GetComponent<ParticleSystem>();
    }
}
