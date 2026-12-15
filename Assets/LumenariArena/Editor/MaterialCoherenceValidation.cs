using System;
using System.Collections.Generic;
using System.Linq;
using LumenariArena.VisualDevelopment;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;
using static LumenariArena.LumenariGameplaySmoke;

namespace LumenariArena
{
    [InitializeOnLoad]
    internal static class MaterialCoherenceValidation
    {
        private const string Session = "Lumenari.Coherence";
        private static IEnumerator<float> steps;
        private static float resume;
        private static bool failed;
        static MaterialCoherenceValidation() => EditorApplication.playModeStateChanged += OnMode;
        public static void Gallery() => Start("VFXVisualDevelopment");
        public static void Combat() => Start("VFXLab");
        public static void Arena() => Start("Arena");
        private static void Start(string scene)
        {
            EditorSceneManager.OpenScene("Assets/LumenariArena/Scenes/Lumenari_"+scene+".unity");
            SessionState.SetString(Session,scene);
            EditorApplication.EnterPlaymode();
        }

        private static void OnMode(PlayModeStateChange state)
        {
            var scene = SessionState.GetString(Session,"");
            if (scene.Length == 0) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
            {
                steps = (scene == "VFXLab" ? VerifyCombat() : scene == "Arena" ? VerifyArena() : VerifyGallery()).GetEnumerator();
                EditorApplication.update += Step;
            }
            else if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.EraseString(Session);
                if (Application.isBatchMode) EditorApplication.Exit(failed ? 1 : 0);
            }
        }

        private static void Step()
        {
            if (Time.time < resume) return;
            try
            {
                if (steps.MoveNext()) { resume=Time.time+steps.Current; return; }
                Debug.Log("MATERIAL COHERENCE DIRECTED VALIDATION PASSED");
            }
            catch (Exception error) { failed=true; Debug.LogException(error); }
            steps.Dispose();
            EditorApplication.update -= Step;
            EditorApplication.ExitPlaymode();
        }

        private static void Capture(int index,string title)
        {
            LumenariIceBoltVfxSmoke.Capture(Camera.main ? Camera.main : Object.FindAnyObjectByType<Camera>(),Environment.GetEnvironmentVariable("LUMENARI_MATERIAL_CAPTURE"),index,title);
        }

        private static IEnumerable<float> VerifyGallery()
        {
            Time.captureFramerate=60;
            yield return .2f;
            var lab = Object.FindAnyObjectByType<VisualDevelopmentLab>();
            lab.Show(6);
            var station = GameObject.Find("07 Material Coherence");
            var mage = station.transform.Find("Lumenari - Coherence");
            var caster = station.transform.Find("Umbra - Coherence");
            Check(mage && caster,"Lab comparison station has both materials");
            lab.SetAngle(0,8);
            lab.SetBloom(false);
            lab.SetLight(0);
            yield return .08f;
            Capture(0,"Station_White_NoBloom");

            var point = new GameObject("Temporary material validation light").AddComponent<Light>();
            point.type=LightType.Point;
            point.color=new Color(.45f,.83f,1);
            point.range=4;
            point.intensity=3.0f;
            point.transform.position = mage.position + new Vector3(1.05f,1.61f,-1.22f);
            yield return .08f;
            Capture(1,"Station_Cyan_NoBloom");
            lab.SetBloom(true);
            lab.SetLight(2);
            station.GetComponent<UmbraMaterialStudy>().SetDissolve(caster,.54f);
            yield return .08f;
            Capture(2,"Station_Backlight_Dissolve_Bloom");
            Object.Destroy(point.gameObject);
            lab.SetBloom(false);
            lab.SetLight(0);
            lab.SetAngle(0,7);
            var view = Object.FindAnyObjectByType<Camera>();
            view.orthographicSize=1.43f;
            view.transform.position += Vector3.left*3.55f;
            yield return .08f;
            Capture(4,"Lumenari_Material_Closeup");

            foreach (var material in station.GetComponentsInChildren<Renderer>(true).SelectMany(r=>r.sharedMaterials).Where(m=>m).Distinct())
                Check(material.shader.isSupported && !ShaderUtil.ShaderHasError(material.shader),"Supported shader "+material.name);
        }

        private static IEnumerable<float> VerifyCombat()
        {
            Time.captureFramerate=60;
            yield return .34f;
            var player=Object.FindAnyObjectByType<LumenariPlayerController>();
            var combat=player.GetComponent<LumenariCombat>();
            var energy=player.GetComponent<LumenariMaterialEnergy>();
            var expressions=player.GetComponent<LumenariAnimationPolish>();
            var idle=energy.CurrentEnergy;
            var originals = AssetDatabase.FindAssets("t:Material",new[]{"Assets/LumenariArena/Characters/Lumenari/Materials"})
                .Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<Material>).ToDictionary(m=>m.name);
            var materials=player.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(r=>r.sharedMaterials)
                .Where(m=>m && m.name.EndsWith("_Coherence")).Distinct().ToArray();
            Check(materials.Length>=8,"Comparable original materials remain assigned as separate variants");
            foreach(var material in materials)
            {
                var source=originals[material.name.Substring(0,material.name.Length-"_Coherence".Length)];
                Check(material.GetTexture("_BaseMap")==source.GetTexture("_BaseMap"),"Preserved map "+source.name);
            }

            foreach (var cast in new (Func<bool> start,float time,string name)[]
                { (combat.TryIceBolt,.20f,"Ice Bolt"),(combat.TryNova,.72f,"Frost Nova"),(combat.TrySpear,.80f,"Glacial Spear") })
            {
                combat.ResetCombat();
                yield return .17f;
                Check(cast.start(),cast.name+" starts");
                yield return cast.time*.81f;
                Check(energy.CurrentEnergy>idle+.12f && expressions.CurrentEyeCell>=0,cast.name+" changes energy and expression");
                yield return cast.time*.22f;
                Check(combat.Releases==1 && energy.CurrentEnergy>idle+.57f,cast.name+" release pulse");
                if (cast.name=="Glacial Spear") Capture(3,"Combat_Crystal_Release");
                yield return .64f;
                Check(Mathf.Abs(energy.CurrentEnergy-idle)<.025f,cast.name+" returns to idle");
            }

            var waves = Object.FindAnyObjectByType<ArenaWaveManager>();
            var config = new SerializedObject(waves);
            config.FindProperty("preparation").floatValue = .09f;
            config.FindProperty("telegraphTime").floatValue = .08f;
            config.FindProperty("corpseLifetime").floatValue = 3.2f;
            config.ApplyModifiedPropertiesWithoutUndo();
            waves.enabled=true;
            combat.ResetCombat();
            for(int i=0;i<24 && !waves.LiveEnemies.Any();i++) yield return .12f;
            var enemy = waves.LiveEnemies.FirstOrDefault();
            Check(enemy,"Umbra spawned in the optional VFXLab encounter");
            var target = enemy.GetComponent<RagdollTarget>();
            var body = enemy.GetComponentsInChildren<MeshRenderer>().First(r=>r.sharedMaterial.name=="M_Umbra_Stylized");
            enemy.Health.Defeat();
            yield return .22f;
            Check(target.IsPhysical && waves.Corpses>=1,"Umbra remains physical after death");
            var block = new MaterialPropertyBlock();
            body.GetPropertyBlock(block);
            int dissolve = Shader.PropertyToID("_Dissolve");
            Check(block.GetFloat(dissolve)==0,"Body remains visible during the fall");
            yield return 2.65f;
            Check(enemy,"Existing corpse lifetime still applies");
            body.GetPropertyBlock(block);
            Check(block.GetFloat(dissolve)>.15f,"Dissolve progresses before cleanup");
            for(int i=0;i<14 && enemy;i++) yield return .22f;
            Check(!enemy,"Existing cleanup removes the dissolved ragdoll");
            combat.ResetCombat();
            yield return .09f;
            Check(waves.Corpses==0 && Mathf.Approximately(energy.CurrentEnergy,idle),"Reset clears presentation and corpse state");
            bool blinked = false;
            for (int frame=0;frame<355 && !blinked;frame++)
            {
                yield return .001f;
                blinked = expressions.EyeClosure > .55f;
            }
            Check(blinked,"Idle blink remains active with the original expression component");
        }

        private static IEnumerable<float> VerifyArena()
        {
            yield return .2f;
            var player = Object.FindAnyObjectByType<LumenariPlayerController>();
            var fx = player.GetComponentInChildren<LumenariFastFlightVfx>();
            Check(fx && new SerializedObject(fx).FindProperty("useFlightVfx").boolValue,"Approved Fast Flight prefab and selector enabled in Arena");
            Check(!player.GetComponent<LumenariMaterialEnergy>() && !Object.FindAnyObjectByType<UmbraMaterialStudy>(),
                "Arena retains its original material configuration");
            var shaders = player.GetComponentsInChildren<SkinnedMeshRenderer>()
                .SelectMany(r=>r.sharedMaterials).Where(m=>m).Select(m=>m.shader.name);
            Check(shaders.All(name=>name!="Lumenari/Stylized Character"),"No candidate assigned to Arena player slots");
        }
    }
}
