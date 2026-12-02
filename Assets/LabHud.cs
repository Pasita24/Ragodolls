using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class LabHud
{
    static readonly Color Ink = new(.91f, .94f, .97f);
    static readonly Color Muted = new(.66f, .75f, .83f);
    static readonly Color PanelColor = new(.075f, .105f, .145f, .96f);
    static readonly string[] Methods = { "Passive Ragdoll", "Partial Ragdoll", "Active asistido", "Comparativa de impactos" };
    static readonly string[] Questions =
    {
        "¿Cómo cambia una caída según la fuerza y dirección del impacto?",
        "¿Podemos simular solamente una región del cuerpo?",
        "¿Cómo puede un cuerpo físico volver a su postura?",
        "¿Qué cambia al aplicar el mismo impulso a los tres métodos?"
    };
    static readonly string[] Instructions =
    {
        "Dispara a distintas alturas. Ajusta el impulso con +/− y cicla la masa con N. Usa R para repetir.",
        "Dispara a un brazo o habilita una región con F1–F5. La pose de referencia sostiene el resto.",
        "Dispara a un antebrazo. Compara los ajustes con H y apaga los motores con M. Busca el retorno.",
        "Pulsa E para disparar los tres antebrazos en el mismo paso de física. R limpia el ensayo."
    };
    static readonly string[] Results =
    {
        "Observa la caída sobre el escalón y el giro producido por impactos alejados del centro.",
        "Observa qué anclajes siguen fijos al activar o devolver una región a la pose.",
        "Observa cuánto se desvía el antebrazo y cuánto tarda en volver al umbral.",
        "Compara los máximos medidos en 5 s y la cantidad de cuerpos que responden."
    };
    static readonly string[] Technique =
    {
        "Control físico sobre todo el cuerpo y caídas convincentes. Al activarse, ningún motor sostiene la pose.",
        "Simulación localizada mediante Character Joint. El torso y la pelvis siguen la pose estática. Un brazo marcado AUTO se activa con el primer impacto.",
        "Configurable Joint en modo Slerp. Sus motores corrigen el giro relativo. La pelvis cinemática mantiene el soporte incluso con los motores apagados.",
        "Tres antebrazos izquierdos, misma masa base, orientación inicial, magnitud y punto local. La activación y el soporte dependen del método."
    };
    static readonly string[] Regions = { "Brazo izq.", "Brazo der.", "Cabeza", "Pierna izq.", "Pierna der." };
    static readonly string[] ParameterNames = { "Spring", "Damper", "Maximum Force" };

    readonly Color[] colors;
    readonly Image accent;
    readonly Text section;
    readonly Text title;
    readonly Text question;
    readonly Text instruction;
    readonly Text observation;
    readonly Text status;
    readonly Text controls;
    readonly GameObject details;
    readonly Text theory;
    readonly Text readings;
    readonly GameObject regionPanel;
    readonly Text[] regionRows = new Text[5];
    readonly GameObject comparisonPanel;
    readonly Text[] comparisonRows = new Text[3];
    readonly Text comparisonSummary;
    readonly Image[] reticle = new Image[5];
    bool presentation;

    public LabHud(Material[] materials)
    {
        colors = new[] { materials[0].color, materials[1].color, materials[2].color, materials[1].color };
        var canvas = new GameObject("Interfaz del laboratorio", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.matchWidthOrHeight = .5f;

        var brief = LabUI.Panel(canvas.transform, "Instrucciones", new Vector2(398, 184), new Vector2(20, -20), PanelColor).transform;
        accent = LabUI.Panel(brief, "Acento de estación", new Vector2(4, 184), Vector2.zero, colors[0]);
        section = Label(brief, "", 368, 17, 16, 12, 12, true, Muted);
        title = Label(brief, "", 368, 32, 16, 31, 23, true);
        question = Label(brief, "", 368, 38, 16, 66, 16, true);
        instruction = Label(brief, "", 368, 44, 16, 109, 14);
        status = Label(brief, "", 368, 20, 16, 155, 13, true);

        var side = LabUI.Panel(canvas.transform, "Modo presentación", new Vector2(287, 361), new Vector2(-20, -20),
            PanelColor, Vector2.one).transform;
        details = side.gameObject;
        Label(side, "LECTURA DEL EXPERIMENTO", 253, 21, 17, 15, 14, true, Muted);
        theory = Label(side, "", 253, 114, 17, 42, 15);
        observation = Label(side, "", 253, 68, 17, 149, 14, true);
        readings = Label(side, "", 253, 125, 17, 224, 14);

        Vector2 leftBottom = Vector2.zero;
        var region = LabUI.Panel(canvas.transform, "Regiones físicas", new Vector2(216, 145), new Vector2(20, 66), PanelColor, leftBottom).transform;
        regionPanel = region.gameObject;
        Label(region, "REGIONES FÍSICAS", 190, 18, 13, 10, 12, true, Muted);
        for (int i = 0; i < regionRows.Length; i++)
            regionRows[i] = Label(region, "", 190, 18, 13, 32 + i * 20, 13, true);

        var results = LabUI.Panel(canvas.transform, "Muestras comparativas", new Vector2(760, 152),
            new Vector2(0, 66), PanelColor, new Vector2(.5f, 0)).transform;
        comparisonPanel = results.gameObject;
        comparisonSummary = Label(results, "", 731, 24, 14, 11, 14, true);
        for (int i = 0; i < comparisonRows.Length; i++)
        {
            var card = LabUI.Panel(results, Methods[i], new Vector2(235, 110), new Vector2(14 + i * 248, -33),
                new Color(.13f, .17f, .22f)).transform;
            LabUI.Panel(card, "Código de método", new Vector2(235, 2), Vector2.zero, colors[i]);
            Label(card, Methods[i], 216, 20, 10, 10, 15, true, colors[i]);
            comparisonRows[i] = Label(card, "", 216, 76, 10, 32, 14);
        }

        var footer = LabUI.Panel(canvas.transform, "Controles", new Vector2(1050, 44), new Vector2(0, 12),
            PanelColor, new Vector2(.5f, 0)).transform;
        controls = LabUI.Label(footer, "", new Vector2(1032, 42), new Vector2(9, -1), 14, TextAnchor.MiddleCenter, Ink);
        var positions = new[] { new Vector2(-10, 0), new Vector2(10, 0), new Vector2(0, 10), new Vector2(0, -10), Vector2.zero };
        for (int i = 0; i < reticle.Length; i++)
        {
            Vector2 size = i < 2 ? new Vector2(7, 2) : i < 4 ? new Vector2(2, 7) : new Vector2(2, 2);
            reticle[i] = LabUI.Panel(canvas.transform, "Retícula", size, positions[i], Ink, Vector2.one * .5f);
            reticle[i].gameObject.AddComponent<Shadow>().effectColor = Color.black;
        }
        details.SetActive(false);
    }

    static Text Label(Transform parent, string value, int width, int height, int x, int y, int font, bool bold = false,
        Color? color = null) => LabUI.Label(parent, value, new Vector2(width, height), new Vector2(x, -y),
            font, TextAnchor.UpperLeft, color ?? Ink, bold);

    public void TogglePresentation()
    {
        presentation = !presentation;
        details.SetActive(presentation);
    }

    public void Show(int station, float impulse, bool slow, bool vision, bool cursorCaptured)
    {
        accent.color = section.color = status.color = colors[station];
        section.text = station == 3 ? "04 / BANCO COMPARATIVO" : $"0{station + 1} / CÁMARA DE PRUEBAS";
        title.text = Methods[station];
        question.text = Questions[station];
        instruction.text = Instructions[station];
        observation.text = Results[station];
        theory.text = Technique[station];
        status.text = $"{impulse:0} N·s   /   {(slow ? "Lenta ×0,30" : "Tiempo normal")}   /   {(vision ? "Visión física" : "Vista normal")}";
        regionPanel.SetActive(station == 1);
        comparisonPanel.SetActive(station == 3);
        foreach (var mark in reticle) mark.gameObject.SetActive(station != 3);
        string extra = station switch
        {
            0 => "N masa · B ruptura · Tab presentación · G visión física · T cámara lenta",
            2 => "H ajuste · M motores · J parámetro · [ ] valor · Tab presentación · G visión física",
            3 => "E ejecutar ensayo · Tab ficha · G visión física · T cámara lenta",
            _ => "F1–F5 regiones · Tab presentación · G visión física · T cámara lenta"
        };
        controls.text = (cursorCaptured ? "WASD mover · Ratón mirar · Espacio saltar · Esc liberar" : "Clic para capturar el cursor") +
            "    |    1–4 estaciones · R reinicio · +/− impulso\n" + extra +
            (vision ? "    |    Celeste cinemático · Naranja dinámico · Verde motor" : "");
    }

    public void SetCrosshair(bool hit)
    {
        foreach (var mark in reticle) mark.color = hit ? LabVision.Dynamic : Ink;
    }

    public void ShowRegions(RagdollRobot robot)
    {
        for (int i = 0; i < Regions.Length; i++)
        {
            var region = (RobotRegion)i;
            bool dynamic = robot.RegionIsDynamic(region);
            regionRows[i].text = $"F{i + 1}   {Regions[i]}   {(dynamic ? "DIN" : robot.RegionArmed(region) ? "AUTO" : "CIN")}";
            regionRows[i].color = dynamic ? LabVision.Dynamic : LabVision.Kinematic;
        }
    }

    public void ShowReading(int station, RagdollRobot.Segment hit, ImpactTrial trial, float massScale, Vector3 settings,
        ConfigurableJoint actual, int adjustedParameter, int preset, int breakMode)
    {
        string info = hit == null ? "Impacto —" : $"{hit.Body.name} · {hit.Body.mass:0.00} kg · {(hit.Body.isKinematic ? "Cinemático" : "Dinámico")}\n" +
            (hit.Joint == null ? hit.Parent == null ? "Segmento raíz · sin joint" : "Articulación desprendida" :
                hit.Joint is CharacterJoint ? "Character Joint" : "Configurable Joint");
        if (station == 0) info += $"\nMasa ×{massScale:0.00} · {RagdollRobot.BreakNames[breakMode]}\nRuptura opcional del Passive.";
        if (station >= 2 && actual != null)
        {
            var drive = actual.slerpDrive;
            bool powered = drive.maximumForce > 0;
            string presetName = settings == RagdollRobot.Presets[preset] ? RagdollRobot.StiffnessNames[preset] : "Personalizado";
            info += $"\n{presetName} · {(powered ? "Motores activos" : "Motores apagados")}\n" +
                $"Spring {drive.positionSpring:0}   Damper {drive.positionDamper:0}   Max {drive.maximumForce:0}\n" +
                $"Ajuste [ ]  {ParameterNames[adjustedParameter]} {settings[adjustedParameter]:0}";
        }
        if (trial != null) info += $"\nPico {trial.PeakSpeed:0.00} m/s · {trial.PeakAngle:0.0}°";
        if (station == 3) info += "\nRetorno del Active: ≤5° durante 0,25 s.";
        readings.text = info;
    }

    public void ShowComparison(IReadOnlyList<ImpactTrial> trials)
    {
        comparisonSummary.text = trials.Count == 0 ? "E  INICIAR ENSAYO  /  tres antebrazos izquierdos" :
            $"ENSAYO  /  {trials[0].Elapsed:0.00} de {ImpactTrial.Duration:0} s físicos · datos muestreados";
        for (int i = 0; i < comparisonRows.Length; i++)
        {
            if (i >= trials.Count)
            {
                comparisonRows[i].text = "En espera";
                continue;
            }
            var row = trials[i];
            string recovery = row.Recovery is float recovered ? $"Retorno {recovered:0.00} s" :
                row.CanRecover ? row.Elapsed < ImpactTrial.Duration ? "Retorno en medición" : "Sin retorno en 5 s" : "Retorno no evaluado";
            comparisonRows[i].text = $"{row.Impulse:0} N·s · {row.Mass:0.00} kg · {row.DynamicCount}/11 din.\n" +
                $"Vel. {row.Speed:0.00} / pico {row.PeakSpeed:0.00} m/s\n" +
                $"Ángulo {row.Angle:0.0}° / pico {row.PeakAngle:0.0}°\n{recovery}";
        }
    }
}
