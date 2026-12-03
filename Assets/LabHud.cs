using UnityEngine;
using UnityEngine.UI;

public sealed class LabHud
{
    static readonly string[] Regions = { "Brazo izq.", "Brazo der.", "Cabeza", "Pierna izq.", "Pierna der." };
    readonly GameObject regionList;
    readonly Text[] rows = new Text[Regions.Length];
    readonly Image[] reticle = new Image[2];

    public LabHud()
    {
        var canvas = new GameObject("Interfaz", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;
        regionList = new GameObject("Controles del Partial", typeof(RectTransform));
        LabUI.Rect(regionList, canvas.transform, new Vector2(240, 135), new Vector2(22, -22));
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = LabUI.Label(regionList.transform, "", new Vector2(240, 23), new Vector2(0, -i * 22),
                15, TextAnchor.MiddleLeft, new Color32(31, 31, 31, 255), true);
            var outline = rows[i].gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(1, 1, 1, .7f);
            outline.effectDistance = new Vector2(.7f, -.7f);
        }
        regionList.SetActive(false);
        reticle[0] = LabUI.Panel(canvas.transform, "Retícula horizontal", new Vector2(8, 1.4f),
            Vector2.zero, Color.white, Vector2.one * .5f);
        reticle[1] = LabUI.Panel(canvas.transform, "Retícula vertical", new Vector2(1.4f, 8),
            Vector2.zero, Color.white, Vector2.one * .5f);
        foreach (var line in reticle)
            line.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, .65f);
    }

    public void SetCrosshair(bool hit)
    {
        foreach (var line in reticle)
            line.color = hit ? LabVision.Dynamic : Color.white;
    }

    public void ShowRegions(bool visible, RagdollRobot robot)
    {
        regionList.SetActive(visible);
        if (!visible) return;
        for (int i = 0; i < rows.Length; i++)
        {
            var region = (RobotRegion)i;
            string state = robot.RegionIsDynamic(region) ? "Dinámico" : robot.RegionArmed(region) ? "Auto" : "Cinemático";
            rows[i].text = $"F{i + 1}  {Regions[i]} · {state}";
        }
    }
}
