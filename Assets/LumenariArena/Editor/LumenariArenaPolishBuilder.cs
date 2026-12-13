using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace LumenariArena
{
    internal static class LumenariArenaPolishBuilder
    {
        [MenuItem("Lumenari/Configure Arena Controls")]
        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(LumenariArenaBuilder.ScenePath);
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            if (player.GetComponent<LumenariLockOn>())
                return;
            var orbit = Object.FindAnyObjectByType<LumenariThirdPersonCamera>();
            var arena = Object.FindAnyObjectByType<ArenaWaveManager>();
            string root = LumenariGameplayBuilder.Root;
            var marker = GameObject.CreatePrimitive(PrimitiveType.Cube);
            marker.name = "Lock-on Crystal";
            marker.transform.SetParent(player.transform, false);
            marker.transform.localRotation = Quaternion.Euler(26f, 35f, 45f);
            marker.transform.localScale = Vector3.one * .095f;
            var layer = LayerMask.NameToLayer("Ignore Raycast");
            if (layer >= 0)
                marker.layer = layer;
            Object.DestroyImmediate(marker.GetComponent<Collider>());
            var renderer = marker.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(root + "/VFX/Materials/M_FrostCrystal.mat");
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.enabled = false;

            var lockOn = player.gameObject.AddComponent<LumenariLockOn>();
            lockOn.Configure(arena, orbit.GetComponent<Camera>(), renderer);
            orbit.SetLockOn(lockOn);
            var combat = player.GetComponent<LumenariCombat>();
            combat.SetLockOn(lockOn);
            combat.RequireGroundForNova(player);
            var effect = AssetDatabase.LoadAssetAtPath<GameObject>(root + "/VFX/Prefabs/VFX_IceImpact.prefab");
            player.ConfigureFastDescent(effect.GetComponent<ParticleSystem>());
            PrefabUtility.RecordPrefabInstancePropertyModifications(player);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new System.IO.IOException("Could not save Arena controls");
        }
    }
}
