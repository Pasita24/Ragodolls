using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

public static class RagdollLabBuilder
{
    const string ScenePath = "Assets/Scenes/RagdollLab.unity";
    const string MaterialPath = "Assets/Scenes/RagdollLabArt";

    [MenuItem("Tools/Build Ragdoll Lab")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!AssetDatabase.IsValidFolder(MaterialPath))
            AssetDatabase.CreateFolder("Assets/Scenes", "RagdollLabArt");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var lab = new GameObject("Ragdoll Physics Lab").AddComponent<RagdollLab>();
        lab.Shell = Material("Cerámica", Hex(0xE8EDF2));
        lab.Dark = Material("Grafito", Hex(0x202630));
        lab.Accents = new[]
        {
            Material("Ámbar", Hex(0xFF9F1C)),
            Material("Celeste", Hex(0x25C9E8)),
            Material("Verde", Hex(0x51CF91))
        };
        lab.Signals = new[]
        {
            Material("Emisión ámbar", Hex(0xFF9F1C), emission: 1.7f),
            Material("Emisión celeste", Hex(0x25C9E8), emission: 1.7f),
            Material("Emisión verde", Hex(0x51CF91), emission: 1.7f)
        };
        lab.LineMaterial = Material("Trazos", Color.white, "Sprites/Default");
        BuildArchitecture(lab);
        BuildVolume();

        var lamp = new GameObject("Luz principal").AddComponent<Light>();
        lamp.type = LightType.Directional;
        lamp.intensity = 1.26f;
        lamp.shadows = LightShadows.Soft;
        lamp.transform.rotation = Quaternion.Euler(44, -28, 0);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = Hex(0x707D91);

        var player = new GameObject("Jugador FPS");
        player.layer = LayerMask.NameToLayer("Ignore Raycast");
        player.transform.position = new Vector3(-4.55f, .02f, -2.73f);
        lab.Player = player.AddComponent<CharacterController>();
        lab.Player.height = 1.78f;
        lab.Player.radius = .30f;
        lab.Player.center = new Vector3(0, .89f, 0);
        var camera = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
        camera.tag = "MainCamera";
        camera.transform.SetParent(player.transform, false);
        camera.transform.localPosition = new Vector3(0, 1.62f, 0);
        lab.View = camera.GetComponent<Camera>();
        lab.View.clearFlags = CameraClearFlags.SolidColor;
        lab.View.backgroundColor = Hex(0x202630);
        lab.View.fieldOfView = 58;
        lab.View.nearClipPlane = .06f;
        lab.View.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        lab.Status = BuildHud();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = lab.gameObject;
    }

    static Color Hex(uint value) => new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);

    static Material Material(string name, Color color, string shader = "Universal Render Pipeline/Lit", float emission = 0)
    {
        string path = $"{MaterialPath}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find(shader)) { color = color };
        if (emission > 0)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * emission);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void BuildVolume()
    {
        string path = $"{MaterialPath}/Tratamiento.asset";
        var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        if (profile == null)
        {
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, path);
            var bloom = profile.Add<Bloom>();
            bloom.threshold.Override(1.18f);
            bloom.intensity.Override(.20f);
            bloom.scatter.Override(.61f);
            AssetDatabase.AddObjectToAsset(bloom, profile);
            var grading = profile.Add<ColorAdjustments>();
            grading.contrast.Override(8);
            grading.saturation.Override(-5);
            grading.postExposure.Override(-.08f);
            AssetDatabase.AddObjectToAsset(grading, profile);
            EditorUtility.SetDirty(profile);
        }
        var volume = new GameObject("URP | tratamiento global").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.sharedProfile = profile;
    }

    static void BuildArchitecture(RagdollLab lab)
    {
        var root = new GameObject("Arquitectura modular").transform;
        var tile = Material("Pavimento", Hex(0x414F60));
        var pale = Material("Panel técnico", Hex(0xB5C3D0));
        var glass = Material("Vidrio azul", Hex(0x79CFDE));
        if (glass.GetFloat("_Surface") == 0)
        {
            glass.color = new Color(glass.color.r, glass.color.g, glass.color.b, .16f);
            glass.SetFloat("_Surface", 1);
            glass.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            glass.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0);
            glass.DisableKeyword("_SURFACE_TYPE_OPAQUE");
            glass.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glass.SetOverrideTag("RenderType", "Transparent");
            glass.renderQueue = (int)RenderQueue.Transparent;
            glass.SetShaderPassEnabled("ShadowCaster", false);
            EditorUtility.SetDirty(glass);
        }
        void Block(string name, Vector3 position, Vector3 size, Material mat, bool solid = false) =>
            LabGeometry.Primitive(root, name, PrimitiveType.Cube, position, size, mat, solid);

        Block("Base física del suelo", new Vector3(0, -.24f, -3), new Vector3(17, .48f, 20), lab.Dark, true);
        for (int x = -4; x <= 4; x++)
        for (int z = -6; z <= 3; z++)
            Block("Loseta", new Vector3(x * 1.86f, -.012f, z * 1.92f - .52f),
                new Vector3(1.827f, .026f, 1.884f), (x + z) % 3 == 0 ? pale : tile);
        Block("Muro posterior", new Vector3(0, 2.08f, 6), new Vector3(17, 4.16f, .28f), lab.Dark, true);
        Block("Límite de acceso", new Vector3(0, .6f, -12.9f), new Vector3(17, 1.2f, .27f), lab.Dark, true);
        for (int x = -5; x <= 5; x++)
        {
            float center = x * 1.49f;
            Block("Panel posterior", new Vector3(center, 2.1f, 5.80f), new Vector3(1.45f, 3.7f, .15f),
                x % 3 == 0 ? pale : lab.Shell);
            Block("Ranura y zócalo", new Vector3(center, .46f, 5.68f), new Vector3(1.36f, .6f, .10f), lab.Dark);
        }
        foreach (int side in new[] { -1, 1 })
        {
            Block("Cerramiento lateral", new Vector3(side * 8.4f, 1.75f, -3.4f), new Vector3(.3f, 3.5f, 19), lab.Dark, true);
            for (int i = 0; i < 9; i++)
            {
                float z = 5 - i * 2.08f;
                Block("Panel lateral", new Vector3(side * 8.17f, 1.83f, z), new Vector3(.18f, 3.19f, 2), i % 3 == 1 ? pale : lab.Shell);
                Block("Luz mural", new Vector3(side * 8.06f, 2.86f, z), new Vector3(.10f, .07f, 1.65f), lab.Signals[1]);
            }
            Block("Carril técnico", new Vector3(side * 7.32f, .013f, -2.8f), new Vector3(.08f, .02f, 18), lab.Accents[1]);
        }

        string[] labels = { "PASSIVE", "PARTIAL", "ACTIVE" };
        string[] captions = { "Caída libre · impulso y masa", "Simulación por regiones", "Motores · pelvis fija" };
        lab.Stations = new Transform[3];
        lab.ComparisonStations = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            float x = (i - 1) * 4.59f;
            float height = i == 0 ? .58f : .30f;
            Block("Plataforma " + labels[i], new Vector3(x, height * .5f, 2), new Vector3(2.62f, height, 1.31f), lab.Dark, true);
            Block("Borde de plataforma", new Vector3(x, height - .075f, 1.329f), new Vector3(2.53f, .055f, .055f), lab.Signals[i]);
            Block("Superficie de pruebas", new Vector3(x, height - .014f, 2), new Vector3(2.58f, .031f, 1.27f), pale);
            for (int stripe = -6; stripe <= 6; stripe++)
                Block("Marca de seguridad", new Vector3(x + stripe * .215f, .013f, 1.07f),
                    new Vector3(.108f, .023f, .14f), i == 0 ? lab.Accents[0] : lab.Accents[i]);
            lab.Stations[i] = Marker(root, "Origen " + labels[i], new Vector3(x, height + .01f, 2.37f));
            if (i == 0)
            {
                Block("Escalón de caída", new Vector3(x, .125f, 3.18f), new Vector3(2.62f, .25f, 1.04f), pale, true);
                Block("Borde del escalón", new Vector3(x, .173f, 3.71f), new Vector3(2.54f, .065f, .035f), lab.Signals[0]);
            }
            Block("Cabecera " + labels[i], new Vector3(x, 3.02f, 4.99f), new Vector3(3.75f, 1.11f, .22f), lab.Dark);
            Block("Acento de cabecera", new Vector3(x, 3.57f, 4.865f), new Vector3(3.75f, .065f, .036f), lab.Signals[i]);
            Sign(root, new Vector3(x, 3.11f, 4.863f), $"0{i + 1}  /  {labels[i]}", captions[i], lab.Accents[i].color, 370, 100);
            var light = new GameObject("Luz " + labels[i]).AddComponent<Light>();
            light.transform.SetParent(root);
            light.transform.position = new Vector3(x, 3.55f, .99f);
            light.type = LightType.Point;
            light.range = 5;
            light.intensity = 1.35f;
            light.color = Color.Lerp(Color.white, lab.Accents[i].color, .27f);

            float comparisonX = (i - 1) * 2.34f;
            const float comparisonZ = -5.30f;
            Block("Banco comparativo", new Vector3(comparisonX, .16f, comparisonZ - .18f),
                new Vector3(1.96f, .32f, 1.85f), lab.Dark, true);
            Block("Carril de comparativa", new Vector3(comparisonX, .258f, comparisonZ - 1.11f),
                new Vector3(1.94f, .056f, .039f), lab.Signals[i]);
            lab.ComparisonStations[i] = Marker(root, "Ensayo " + labels[i], new Vector3(comparisonX, .33f, comparisonZ));
            Sign(root, new Vector3(comparisonX, 2.50f, -3.62f), labels[i], "", lab.Accents[i].color, 205, 45);
        }
        foreach (int side in new[] { -1, 1 })
        {
            float x = side * 2.295f;
            Block("Separador de vidrio", new Vector3(x, 1.03f, 3.91f), new Vector3(.055f, 1.91f, 2.14f), glass);
            Block("Barandal de vidrio", new Vector3(x, 2.01f, 3.91f), new Vector3(.09f, .055f, 2.15f), lab.Dark);
            Block("Plinto de vidrio", new Vector3(x, .095f, 3.91f), new Vector3(.14f, .19f, 2.2f), lab.Dark);
        }
        Block("Terminal comparativo", new Vector3(0, .62f, -7.98f), new Vector3(.62f, 1.23f, .46f), lab.Dark, true);
        Block("Pantalla terminal", new Vector3(0, 1.045f, -8.215f), new Vector3(.57f, .36f, .04f), lab.Dark);
        Block("Indicador terminal", new Vector3(0, 1.23f, -8.24f), new Vector3(.58f, .036f, .04f), lab.Signals[1]);
        Sign(root, new Vector3(0, 1.067f, -8.245f), "[ E ]", "", lab.Accents[1].color, 85, 55, .006f);
        lab.ComparisonView = Marker(root, "Acceso comparativo", new Vector3(0, .02f, -10.90f));
    }

    static Transform Marker(Transform parent, string label, Vector3 pos)
    {
        var marker = new GameObject(label).transform;
        marker.SetParent(parent, false);
        marker.localPosition = pos;
        return marker;
    }

    static void Sign(Transform parent, Vector3 position, string title, string sub, Color accent,
        float width, float height, float scale = .01f)
    {
        var canvas = new GameObject(title, typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        LabUI.Rect(canvas.gameObject, parent, new Vector2(width, height), Vector2.zero, Vector2.one * .5f);
        canvas.transform.localPosition = position;
        canvas.transform.localScale = Vector3.one * scale;
        int titleHeight = sub.Length == 0 ? (int)height : 60;
        if (sub.Length == 0 && scale == .01f)
            LabUI.Panel(canvas.transform, "Fondo", new Vector2(width, height), Vector2.zero, Hex(0x202630));
        LabUI.Label(canvas.transform, title, new Vector2(width, titleHeight), Vector2.zero,
            sub.Length == 0 ? 24 : 40, TextAnchor.MiddleCenter, accent, true);
        if (sub.Length > 0)
            LabUI.Label(canvas.transform, sub, new Vector2(width, 30), new Vector2(0, -59), 20,
                TextAnchor.MiddleCenter, Hex(0xE8EDF2));
    }

    static Text BuildHud()
    {
        var canvas = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        panel.transform.SetParent(canvas.transform, false);
        panel.rectTransform.anchorMin = panel.rectTransform.anchorMax = new Vector2(0, 1);
        panel.rectTransform.pivot = new Vector2(0, 1);
        panel.rectTransform.anchoredPosition = new Vector2(20, -20);
        panel.rectTransform.sizeDelta = new Vector2(715, 157);
        panel.color = new Color(.035f, .055f, .075f, .94f);
        panel.raycastTarget = false;
        var status = Label(panel.transform, "Estado", "", new Vector2(14, -10), new Vector2(684, 123), 17, TextAnchor.UpperLeft);
        Label(panel.transform, "Controles", "WASD / ratón / Espacio    Clic impulso    1–3 estación    R reinicio\nT cámara lenta    G juntas    H rigidez    +/− impulso    Esc cursor",
            new Vector2(14, -113), new Vector2(685, 41), 15, TextAnchor.UpperLeft);
        var cross = Label(canvas.transform, "Retícula", "+", Vector2.zero, new Vector2(32, 32), 26, TextAnchor.MiddleCenter);
        cross.rectTransform.anchorMin = cross.rectTransform.anchorMax = new Vector2(.5f, .5f);
        cross.rectTransform.pivot = new Vector2(.5f, .5f);
        cross.rectTransform.anchoredPosition = Vector2.zero;
        return status;
    }

    static Text Label(Transform parent, string name, string value, Vector2 position, Vector2 size, int fontSize, TextAnchor align)
    {
        var text = new GameObject(name, typeof(RectTransform), typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0, 1);
        text.rectTransform.pivot = new Vector2(0, 1);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = size;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = align;
        text.color = Color.white;
        text.text = value;
        text.raycastTarget = false;
        return text;
    }
}
