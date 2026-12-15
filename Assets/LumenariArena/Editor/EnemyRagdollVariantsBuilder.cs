using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LumenariArena
{
    internal static class EnemyRagdollVariantsBuilder
    {
        private const string Root="Assets/LumenariArena/";
        private const string Folder=Root+"Combat/Enemies/";
        private const string Arena=Root+"Scenes/Lumenari_Arena.unity";
        private const string Lab=Root+"Scenes/Lumenari_RagdollEnemyLab.unity";
        private static readonly int[][] Counts =
        {
            new[] {3,0,0,0}, new[] {3,2,0,0}, new[] {3,2,2,0},
            new[] {3,2,2,2}, new[] {3,3,3,3}
        };

        [MenuItem("Lumenari/Build Ragdoll Enemy Variants")]
        public static void Build()
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"PF_UmbraCaster.prefab");
            Color[] pigment={new(.66f,.68f,.72f),new(.62f,.26f,.12f),new(.43f,.26f,.62f),new(.27f,.43f,.57f)};
            var variants=new EnemyAI[4];
            for(int i=0;i<variants.Length;i++)
            {
                var type=(RagdollTarget.Technique)i;
                string name="PF_Enemy_"+type+"Ragdoll";
                var paint=AssetDatabase.LoadAssetAtPath<Material>(Folder+"M_Enemy_"+type+".mat");
                if (!paint)
                {
                    paint=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=pigment[i]};
                    paint.SetFloat("_Smoothness",i==1?.30f:.19f);
                    AssetDatabase.CreateAsset(paint,Folder+"M_Enemy_"+type+".mat");
                }
                var actor=(GameObject)PrefabUtility.InstantiatePrefab(source);
                try
                {
                    actor.name=name;
                    actor.GetComponent<RagdollTarget>().ConfigureTechnique(type);
                    foreach(var renderer in actor.GetComponentsInChildren<MeshRenderer>(true))
                        if(renderer.sharedMaterial && renderer.sharedMaterial.name=="M_UmbraBody")
                            renderer.sharedMaterial=paint;
                    variants[i]=PrefabUtility.SaveAsPrefabAsset(actor,Folder+name+".prefab").GetComponent<EnemyAI>();
                }
                finally { Object.DestroyImmediate(actor); }
            }
            var arena=EditorSceneManager.OpenScene(Arena);
            var manager=Object.FindAnyObjectByType<ArenaWaveManager>();
            Undo.RecordObject(manager,"Assign enemy Ragdoll lineups");
            for(int wave=0;wave<Counts.Length;wave++)
            {
                var lineup=new EnemyAI[Counts[wave].Sum()];
                int index=0;
                var remaining=(int[])Counts[wave].Clone();
                // Alternate types so each wave demonstrates variety before its concurrent cap.
                while(index<lineup.Length)
                    for(int kind=0;kind<remaining.Length;kind++)
                        if(remaining[kind]>0)
                        {
                            lineup[index++]=variants[kind];
                            remaining[kind]--;
                        }
                manager.ConfigureLineup(wave,lineup);
            }
            EditorUtility.SetDirty(manager);
            EditorSceneManager.MarkSceneDirty(arena);
            EditorSceneManager.SaveScene(arena);
            var lab=EditorSceneManager.OpenScene(LumenariEnemyLabBuilder.ScenePath);
            foreach(var enemy in Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None))
                Object.DestroyImmediate(enemy.gameObject);
            var player=Object.FindAnyObjectByType<LumenariCombat>();
            var host=new GameObject("Four Ragdoll techniques");
            host.transform.position=new Vector3(0,.04f,9);
            host.AddComponent<EnemyRagdollExhibit>().Configure(player,player.transform.Find("CameraTarget"),variants);
            EditorSceneManager.SaveScene(lab,Lab);
            AssetDatabase.SaveAssets();
        }
    }
}
