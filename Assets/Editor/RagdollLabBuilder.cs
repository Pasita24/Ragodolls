using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class RagdollLabBuilder
{
    const string ScenePath = "Assets/Scenes/RagdollLab.unity";
    const string Materials = "Assets/Scenes/RagdollLabArt";

    [MenuItem("Tools/Build Ragdoll Lab")]
    public static void Build()
    {
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var scene = EditorSceneManager.OpenScene(ScenePath);
        var lab = Object.FindFirstObjectByType<RagdollLab>();
        var environment = lab.Stations[0].parent;
        environment.name = "Escenario";
        var floor = Matte("Suelo neutro", new Color32(132, 132, 132, 255));
        var wall = Matte("Pared clara", new Color32(202, 202, 202, 255));
        var platforms = Matte("Soportes grises", new Color32(163, 163, 163, 255));
        lab.Dark = Matte("Gris oscuro mate", new Color32(64, 64, 64, 255));
        lab.Accents = new[]
        {
            Matte("Maniquí naranja", new Color32(201, 130, 70, 255)),
            Matte("Maniquí azul", new Color32(82, 134, 172, 255)),
            Matte("Maniquí verde", new Color32(113, 152, 121, 255))
        };
        lab.EffectMaterial = AssetDatabase.LoadAssetAtPath<Material>($"{Materials}/Emisión celeste.mat");
        for (int i = environment.childCount - 1; i >= 0; i--)
        {
            var item = environment.GetChild(i);
            if (System.Array.IndexOf(lab.Stations, item) >= 0) continue;
            Material material = item.name switch
            {
                "Base física del suelo" => floor,
                "Muro posterior" => wall,
                "Escalón de caída" => platforms,
                _ when item.name.StartsWith("Plataforma ") => platforms,
                _ => null
            };
            if (material != null) item.GetComponent<MeshRenderer>().sharedMaterial = material;
            else Object.DestroyImmediate(item.gameObject);
        }

        var limits = new GameObject("Límites invisibles").transform;
        limits.SetParent(environment, false);
        Boundary(limits, "Izquierda", new Vector3(-8.39f, 5, -3.43f), new Vector3(.24f, 10, 19.15f));
        Boundary(limits, "Derecha", new Vector3(8.39f, 5, -3.43f), new Vector3(.24f, 10, 19.15f));
        Boundary(limits, "Frente", new Vector3(0, 5, -12.92f), new Vector3(17, 10, .24f));
        Boundary(limits, "Sobre la pared trasera", new Vector3(0, 7.5f, 6), new Vector3(17, 5, .28f));
        Boundary(limits, "Altura máxima", new Vector3(0, 10, -3.44f), new Vector3(17, .25f, 19.15f));

        foreach (var volume in Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
            if (volume.name == "URP | tratamiento global") Object.DestroyImmediate(volume.gameObject);
        var light = GameObject.Find("Luz principal").GetComponent<Light>();
        light.color = Color.white;
        light.intensity = 1.10f;
        light.shadows = LightShadows.Soft;
        light.shadowStrength = .72f;
        RenderSettings.ambientMode = AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(.54f, .54f, .54f);
        lab.View.backgroundColor = new Color32(160, 160, 160, 255);
        lab.View.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }

    static Material Matte(string name, Color color)
    {
        string path = $"{Materials}/{name}.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = color };
        material.SetFloat("_Smoothness", .13f);
        material.SetFloat("_Metallic", 0f);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    static void Boundary(Transform parent, string name, Vector3 position, Vector3 size)
    {
        var boundary = new GameObject(name, typeof(BoxCollider));
        boundary.layer = LayerMask.NameToLayer("Ignore Raycast");
        boundary.transform.SetParent(parent, false);
        boundary.transform.localPosition = position;
        boundary.GetComponent<BoxCollider>().size = size;
    }
}
