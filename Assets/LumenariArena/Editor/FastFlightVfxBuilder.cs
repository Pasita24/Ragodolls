using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using static LumenariArena.AnimeSpearStudyBuilder;

namespace LumenariArena
{
    internal static class FastFlightVfxBuilder
    {
        private const string Root = "Assets/LumenariArena/";
        private const string Vfx = Root + "VFX/";
        private const string Study = Vfx + "VisualDevelopment/";
        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        [MenuItem("Lumenari/Polish/Build Fast Flight VFX")]
        public static void Build()
        {
            var prefab = NewPrefab(Vfx,"VFX_Lumenari_FastFlight",BuildLayers);
            foreach (string lab in new[] { "AnimationPolishLab", "VFXLab" })
            {
                var scene = EditorSceneManager.OpenScene(Root + "Scenes/Lumenari_" + lab + ".unity");
                var player = Object.FindAnyObjectByType<LumenariPlayerController>();
                if (!player.GetComponentInChildren<LumenariFastFlightVfx>(true))
                {
                    var entry = (GameObject)PrefabUtility.InstantiatePrefab(prefab,player.transform);
                    entry.transform.localPosition = new Vector3(0,.80f,0);
                }
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }

        private static void BuildLayers(Transform root)
        {
            var lines = Particles(Node(root,"Air Resistance"),6,.30f,3.3f,.17f,13,0);
            lines.transform.localRotation = Quaternion.Euler(0,180,0);
            var lineMain = lines.main;
            lineMain.startSize = new ParticleSystem.MinMaxCurve(.075f,.15f);
            lineMain.startLifetime = new ParticleSystem.MinMaxCurve(.17f,.34f);
            lineMain.maxParticles = 16;
            var lineShape = lines.shape;
            lineShape.radius = .57f;
            var lineRenderer = lines.GetComponent<ParticleSystemRenderer>();
            lineRenderer.lengthScale = 5;
            lineRenderer.sharedMaterial = Load<Material>(Study + "Materials/M_VD_EnergyBrush.mat");
            Continuous(lines);

            var bank = Node(root,"Frozen Vapor");
            var template = Load<GameObject>(Study + "Prefabs/VFX_Study_FrozenVapor_V3.prefab");
            var puff = Clone(template.GetComponentsInChildren<ParticleSystem>().First(
                item => item.GetComponent<ParticleSystemRenderer>().sharedMaterial).transform,bank).GetComponent<ParticleSystem>();
            puff.transform.localPosition = new Vector3(0,-.11f,-.35f);
            puff.transform.localRotation = Quaternion.Euler(0,180,0);
            var vaporMain = puff.main;
            vaporMain.startLifetime = new ParticleSystem.MinMaxCurve(.37f,.62f);
            vaporMain.startSpeed = new ParticleSystem.MinMaxCurve(.6f,1.2f);
            vaporMain.startSize = new ParticleSystem.MinMaxCurve(.17f,.32f);
            vaporMain.maxParticles = 6;
            var vaporShape = puff.shape;
            vaporShape.shapeType = ParticleSystemShapeType.Cone;
            vaporShape.angle = 24;
            vaporShape.radius = .32f;
            Continuous(puff);

            var wake = Node(root,"Energy Trails");
            TrailRenderer[] trails = { Trail(wake,-.35f), Trail(wake,.35f) };
            var wind = Node(root,"Wind Audio").gameObject.AddComponent<AudioSource>();
            wind.clip = Load<AudioClip>(Study + "SFX_Lumenari_FastFlight_Wind.wav");
            if (!wind.clip) throw new System.InvalidOperationException("Fast Flight wind loop is missing");
            wind.loop = true;
            wind.playOnAwake = false;
            wind.spatialBlend = .3f;
            wind.volume = 0;
            wind.priority = 192;

            var vfx = new SerializedObject(root.gameObject.AddComponent<LumenariFastFlightVfx>());
            vfx.FindProperty("airResistance").objectReferenceValue = lines;
            vfx.FindProperty("frozenVapor").objectReferenceValue = puff;
            vfx.FindProperty("windAudio").objectReferenceValue = wind;
            vfx.FindProperty("accelerationRing").objectReferenceValue =
                Load<GameObject>(Vfx + "Prefabs/VFX_Lumenari_Dash_Acceleration.prefab");
            var array = vfx.FindProperty("energyTrails");
            array.arraySize = trails.Length;
            for (int i=0; i<trails.Length; i++) array.GetArrayElementAtIndex(i).objectReferenceValue = trails[i];
            vfx.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Continuous(ParticleSystem system)
        {
            system.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = system.emission;
            emission.enabled = true;
            emission.rateOverTime = 0;
            emission.SetBursts(System.Array.Empty<ParticleSystem.Burst>());
        }

        private static TrailRenderer Trail(Transform root,float side)
        {
            var transform = Node(root,side < 0 ? "Left Wake" : "Right Wake");
            transform.localPosition = new Vector3(side,-.05f,-.3f);
            var trail = transform.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = Load<Material>(Vfx + "Materials/M_VFX_EnergyTrail.mat");
            trail.widthCurve = AnimationCurve.EaseInOut(0,.115f,1,0);
            trail.time = .19f;
            trail.minVertexDistance = .075f;
            trail.startColor = new Color(.68f,.9f,1,.45f);
            trail.endColor = new Color(.27f,.61f,.85f,0);
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.emitting = false;
            return trail;
        }
    }
}
