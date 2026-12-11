using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LumenariArena
{
    internal static class LumenariFlightLabBuilder
    {
        internal const string ScenePath = LumenariGameplayBuilder.Root + "/Scenes/Lumenari_FlightLab.unity";

        [MenuItem("Lumenari/Build Flight Lab")]
        public static void Build()
        {
            if (!File.Exists(ScenePath))
            {
                var ground = EditorSceneManager.OpenScene(LumenariGameplayBuilder.ScenePath);
                if (!EditorSceneManager.SaveScene(ground, ScenePath, true))
                    throw new IOException("Could not create Flight Lab");
            }
            var scene = EditorSceneManager.OpenScene(ScenePath);
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            player.EnableFlight(true);
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
            var geometry = GameObject.Find("Collision Lab").transform;
            Resize(geometry, "Floor", new Vector3(0, -.25f, 0), new Vector3(54, .5f, 52));
            Resize(geometry, "Back Wall", new Vector3(0, 3, 24.9f), new Vector3(52, 6, .55f));
            Resize(geometry, "Left Limit", new Vector3(-26.75f, 8, 0), new Vector3(.3f, 17, 52));
            Resize(geometry, "Right Limit", new Vector3(26.75f, 8, 0), new Vector3(.3f, 17, 52));
            Resize(geometry, "Front Limit", new Vector3(0, 8, -25.8f), new Vector3(54, 17, .3f));
            Resize(geometry, "Back Limit", new Vector3(0, 8, 25.7f), new Vector3(54, 17, .3f));
            Resize(geometry, "Tall Block", new Vector3(8, 4, 6), new Vector3(3, 8, 3));
            Resize(geometry, "Offset Wall", new Vector3(-8, 2.7f, 3), new Vector3(4, 5.4f, .65f));
            if (LumenariFlightAnimationBuilder.IsReady)
            {
                LumenariFlightAnimationBuilder.ExtendController();
                ConfigurePresentation(player);
            }
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save Flight Lab");
        }

        private static void ConfigurePresentation(LumenariPlayerController player)
        {
            if (player.TryGetComponent<LumenariFlightPresentation>(out _))
                return;
            var feet = player.GetComponentsInChildren<Transform>(true).Single(t => t.name == "FeetOrigin");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(LumenariGameplayBuilder.Root +
                "/VFX/Prefabs/VFX_Lumenari_Hover.prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, feet);
            var hover = instance.GetComponent<ParticleSystem>();
            var main = hover.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hover);
            player.gameObject.AddComponent<LumenariFlightPresentation>().Configure(player.transform.Find("VisualRoot"), hover);
        }

        private static void Resize(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            var piece = parent.Find(name);
            piece.localPosition = position;
            piece.localScale = scale;
        }
    }
}
