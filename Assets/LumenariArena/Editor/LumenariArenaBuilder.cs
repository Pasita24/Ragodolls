using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariArenaBuilder
    {
        internal const string ScenePath = LumenariGameplayBuilder.Root + "/Scenes/Lumenari_Arena.unity";

        [MenuItem("Lumenari/Build Arena")]
        public static void Build()
        {
            if (!File.Exists(ScenePath))
            {
                var source = EditorSceneManager.OpenScene(LumenariEnemyLabBuilder.ScenePath);
                if (!EditorSceneManager.SaveScene(source, ScenePath, true))
                    throw new IOException("Could not copy EnemyLab");
            }
            var scene = EditorSceneManager.OpenScene(ScenePath);
            if (Object.FindAnyObjectByType<ArenaWaveManager>())
                return;

            var group = GameObject.Find("Umbra Casters");
            if (group)
                Object.DestroyImmediate(group);

            string root = LumenariGameplayBuilder.Root;
            var combat = Object.FindAnyObjectByType<LumenariCombat>();
            var player = combat.GetComponent<HealthComponent>();
            var floor = GameObject.Find("Floor").GetComponent<Collider>();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LumenariEnemyLabBuilder.PrefabPath).GetComponent<EnemyAI>();
            var spawnVfx = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/Combat/VFX_TrainingImpact.prefab")
                .GetComponent<ParticleSystem>();
            var signal = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/VFX/Prefabs/VFX_FrostNova.prefab")
                .GetComponent<ParticleSystem>();
            var managerObj = new GameObject("Arena Encounter");
            var spawns = new GameObject("Spawn Points").transform;
            spawns.SetParent(managerObj.transform, false);
            var markers = new[]
            {
                new Vector2(-18, -17), new Vector2(0, -20), new Vector2(18, -17), new Vector2(21, 0),
                new Vector2(18, 17), new Vector2(0, 20), new Vector2(-18, 17), new Vector2(-21, 0)
            };
            var spawnPoints = new Transform[markers.Length];
            for (int i = 0; i < markers.Length; i++)
            {
                var marker = new GameObject("Spawn " + (i + 1)).transform;
                marker.SetParent(spawns, false);
                marker.position = new Vector3(markers[i].x, 0, markers[i].y);
                spawnPoints[i] = marker;
            }

            var definitions = new[]
            {
                Wave(prefab, 3, 3, 45, 8, 13, 2.8f, .95f),
                Wave(prefab, 5, 4, 50, 9, 14, 2.6f, .85f),
                Wave(prefab, 7, 5, 55, 10, 14.5f, 2.4f, .76f),
                Wave(prefab, 9, 6, 60, 11, 15, 2.2f, .68f),
                Wave(prefab, 12, 8, 60, 12, 16, 2f, .60f)
            };
            managerObj.AddComponent<ArenaWaveManager>().Configure(combat, player, player.transform.Find("CameraTarget"),
                floor, spawnPoints, definitions, spawnVfx, signal);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save Arena");
        }

        private static WaveDefinition Wave(EnemyAI prefab, int total, int simultaneous, float health, float damage,
            float speed, float cadence, float spawn) => new WaveDefinition
        {
            prefab = prefab, total = total, concurrent = simultaneous, health = health, damage = damage,
            projectileSpeed = speed, attackInterval = cadence, spawnInterval = spawn, intermission = 4f
        };
    }
}
