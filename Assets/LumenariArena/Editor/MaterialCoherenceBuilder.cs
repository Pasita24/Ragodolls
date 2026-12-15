using System.Linq;
using LumenariArena.VisualDevelopment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static LumenariArena.AnimeSpearStudyBuilder;

namespace LumenariArena
{
    internal static class MaterialCoherenceBuilder
    {
        private const string Root = "Assets/LumenariArena/";
        private const string Character = Root + "Characters/Lumenari/";
        private const string Study = Root + "VFX/VisualDevelopment/";
        private const string Spear = Root + "VFX/GlacialSpear/";
        private const string Variants = Study + "Materials/Coherence/";
        private const string Scene = Root + "Scenes/Lumenari_";

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        [MenuItem("Lumenari/Polish/Integrate material coherence")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(Variants.TrimEnd('/')))
                AssetDatabase.CreateFolder(Study + "Materials","Coherence");
            var ice = Load<Material>(Study+"Materials/M_VD_SemiRealisticIce.mat");
            var stylized = Load<Material>(Spear+"Materials/M_VFX_StylizedCryoIce.mat");
            var iceStudy = Save("M_CryoIce_Coherence",new Material(stylized), material =>
            {
                material.SetColor("_BaseColor",new Color(.23f,.47f,.56f));
                material.SetFloat("_Emission",.18f);
                material.SetFloat("_BandStrength",.55f);
                material.SetFloat("_BandWidth",.103f);
            });
            var body = Umbra(false,ice);
            var joints = Umbra(true,ice);

            foreach (string lab in new[] { "AnimationPolishLab", "VFXLab" })
            {
                var scene = EditorSceneManager.OpenScene(Scene+lab+".unity");
                var player = Object.FindAnyObjectByType<LumenariPlayerController>();
                Paint(player.GetComponentInChildren<Animator>().gameObject,ice);
                if (!player.TryGetComponent<LumenariMaterialEnergy>(out var energy))
                    energy = player.gameObject.AddComponent<LumenariMaterialEnergy>();
                var state = new SerializedObject(energy);
                state.FindProperty("combat").objectReferenceValue = player.GetComponent<LumenariCombat>();
                state.ApplyModifiedPropertiesWithoutUndo();
                var manager = Object.FindAnyObjectByType<ArenaWaveManager>();
                if (manager)
                {
                    if (!manager.TryGetComponent<UmbraMaterialStudy>(out var study))
                        study = manager.gameObject.AddComponent<UmbraMaterialStudy>();
                    study.Configure(body,joints);
                    EditorUtility.SetDirty(study);
                }
                EditorSceneManager.SaveScene(scene);
            }

            PopulateStation(ice,iceStudy,body,joints);

            var arena = EditorSceneManager.OpenScene(Scene+"Arena.unity");
            var hero = Object.FindAnyObjectByType<LumenariPlayerController>();
            if (!hero.GetComponentInChildren<LumenariFastFlightVfx>(true))
            {
                var entry = (GameObject)PrefabUtility.InstantiatePrefab(
                    Load<GameObject>(Root+"VFX/Prefabs/VFX_Lumenari_FastFlight.prefab"),hero.transform);
                entry.transform.localPosition = Vector3.up * .80f;
            }
            EditorSceneManager.SaveScene(arena);
            AssetDatabase.SaveAssets();
        }

        private static Material Save(string name,Material candidate,System.Action<Material> tune)
        {
            var current = Load<Material>(Variants + name + ".mat");
            if (current)
            {
                Object.DestroyImmediate(candidate);
                return current;
            }
            candidate.name = name;
            tune(candidate);
            AssetDatabase.CreateAsset(candidate,Variants+name+".mat");
            return candidate;
        }

        private static void Paint(GameObject actor,Material ice)
        {
            foreach (var renderer in actor.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool updated = false;
                var slots = renderer.sharedMaterials;
                for (int i=0; i<slots.Length; i++)
                {
                    var source = slots[i];
                    if (!source || !source.name.StartsWith("LM_") || !int.TryParse(source.name.Substring(3,2),out int id))
                        continue;
                    if (source.shader.name != "Lumenari/Stylized Frost") continue;
                    slots[i] = Save(source.name+"_Coherence",new Material(source) { shader=Shader.Find("Lumenari/Stylized Character") }, variant =>
                    {
                        variant.SetTexture("_DissolveNoise",ice.GetTexture("_Surface"));
                        variant.SetFloat("_ShadowSoftness",.095f);
                        variant.SetFloat("_LightSoftness",.09f);
                        if (id == 2)
                        {
                            variant.SetFloat("_Emission",.07f);
                            variant.SetFloat("_MagicResponse",.42f);
                            return;
                        }
                        bool metal = id==14 || id==15 || id==26 || id==27;
                        bool gem = id>=28 && id<=32;
                        bool fur = id>=7 && id<=10;
                        variant.SetFloat("_Smoothness",gem ? .78f : metal ? .58f : fur ? .16f : .22f);
                        variant.SetFloat("_Specular",gem ? .56f : metal ? .43f : fur ? .055f : .085f);
                        variant.SetFloat("_Rim",gem ? .33f : metal ? .13f : fur ? .095f : .08f);
                        if (!gem) return;
                        variant.SetFloat("_Crystal",id==30 ? .45f : .78f);
                        variant.SetTexture("_Fractures",ice.GetTexture("_Fractures"));
                        variant.SetFloat("_MagicResponse",id==28 || id==29 ? .84f : .49f);
                        variant.SetFloat("_Emission",.10f);
                    });
                    updated = true;
                }
                if (!updated) continue;
                renderer.sharedMaterials = slots;
                PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            }
        }

        private static Material Umbra(bool joints,Material ice)
        {
            return Save(joints ? "M_Umbra_Stylized_Joints" : "M_Umbra_Stylized",
                new Material(Shader.Find("Lumenari/Stylized Character")), material =>
            {
                material.SetColor("_BaseColor",joints ? new Color(.24f,.19f,.32f) : new Color(.13f,.135f,.21f));
                material.SetColor("_ShadowColor",new Color(.026f,.032f,.067f));
                material.SetColor("_HighlightColor",joints ? new Color(.45f,.36f,.58f) : new Color(.31f,.30f,.42f));
                material.SetColor("_RimColor",new Color(.56f,.36f,.82f));
                material.SetFloat("_Rim",joints ? .29f : .13f);
                material.SetFloat("_Specular",joints ? .17f : .095f);
                material.SetFloat("_Smoothness",joints ? .38f : .26f);
                material.SetColor("_ErosionColor",new Color(.85f,.24f,1.7f));
                material.SetTexture("_DissolveNoise",ice.GetTexture("_Surface"));
            });
        }

        private static void PopulateStation(Material ice,Material tuned,Material body,Material joints)
        {
            var scene = EditorSceneManager.OpenScene(Scene+"VFXVisualDevelopment.unity");
            var lab = Object.FindAnyObjectByType<VisualDevelopmentLab>();
            var setup = new SerializedObject(lab);
            var stations = setup.FindProperty("stations");
            var earlier = scene.GetRootGameObjects().FirstOrDefault(o=>o.name=="07 Material Coherence");
            if (earlier) Object.DestroyImmediate(earlier);
            var station = new GameObject("07 Material Coherence").transform;
            station.position = new Vector3(192,0,0);
            var prior = (Transform)stations.GetArrayElementAtIndex(3).objectReferenceValue;
            var platform = Clone(prior.Cast<Transform>().First(c=>c.GetComponent<MeshRenderer>() && c.localScale.x>5),station);
            platform.localScale = new Vector3(14,.20f,7);
            var player = Load<GameObject>(Character+"Prefabs/PF_LumenariGelido.prefab");
            var idle = AssetDatabase.LoadAllAssetsAtPath(Character+"Animations/Polish/AN_Lumenari_Idle_Polish.fbx")
                .OfType<AnimationClip>().First(c=>!c.name.StartsWith("__preview__"));
            foreach (bool updated in new[] { false,true })
            {
                var model = Place(player,station,updated ? "Lumenari - Coherence" : "Lumenari - Original",
                    new Vector3(updated ? -2.65f : -4.45f,0,.20f));
                var animator = model.GetComponentInChildren<Animator>();
                idle.SampleAnimation(animator ? animator.gameObject : model, .15f);
                if (animator) animator.enabled = false;
                if (updated) Paint(model,ice);
            }

            var enemy = Load<GameObject>(Root+"Combat/Enemies/PF_UmbraCaster.prefab");
            foreach (bool updated in new[] { false,true })
            {
                // A visual copy uses the intact mesh hierarchy, with no AI or physical components.
                var model = Place(enemy,station,updated ? "Umbra - Coherence" : "Umbra - Original",
                    new Vector3(updated ? 1.03f : -.72f,0,.25f));
                PrefabUtility.UnpackPrefabInstance(model,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
                foreach (var behavior in model.GetComponentsInChildren<MonoBehaviour>(true)) behavior.enabled = false;
                foreach (var rb in model.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic = true;
                foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                if (updated)
                {
                    var comparison = station.gameObject.AddComponent<UmbraMaterialStudy>();
                    comparison.Configure(body,joints);
                    comparison.Paint(model.transform);
                }
            }

            var glacier = Mesh(Study,"VD_Ice_MainGlacier");
            Panel(station,"Ice - Semirealistic",glacier,ice,new Vector3(2.8f,.12f,.4f),
                Quaternion.Euler(0,22,0),Vector3.one*.77f);
            Panel(station,"Ice - Coherence",glacier,tuned,new Vector3(4.6f,.12f,.4f),
                Quaternion.Euler(0,22,0),Vector3.one*.77f);
            stations.arraySize=7;
            stations.GetArrayElementAtIndex(6).objectReferenceValue=station;
            var centers=setup.FindProperty("center"); centers.arraySize=7;
            centers.GetArrayElementAtIndex(6).vector3Value=new Vector3(0,1.05f,0);
            var framing=setup.FindProperty("framing"); framing.arraySize=7;
            framing.GetArrayElementAtIndex(6).floatValue=3.35f;
            setup.ApplyModifiedPropertiesWithoutUndo();
            station.gameObject.SetActive(false);
            EditorSceneManager.SaveScene(scene);
        }

        private static GameObject Place(GameObject prefab,Transform parent,string name,Vector3 position)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(prefab,parent);
            model.name = name;
            model.transform.SetLocalPositionAndRotation(position,Quaternion.Euler(0,180,0));
            return model;
        }
    }
}
