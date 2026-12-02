# Ragdoll Physics Lab

Abre el proyecto en Unity **6000.0.83f1**, carga `Assets/Scenes/RagdollLab.unity` y pulsa **Play**. **Tools > Build Ragdoll Lab** regenera la escena. La escena original Lite, sus scripts y sus materiales están en `Backups/RagdollLab-Lite.zip`, fuera de Assets.

| Control | Acción |
|---|---|
| WASD, ratón, Espacio | Mover, mirar y saltar |
| Clic / Esc | Capturar cursor y luego disparar / liberar cursor |
| 1 / 2 / 3 / 4 | Passive / Partial / Active / comparativa |
| + / − | Cambiar impulso |
| R / T / G / Tab | Reinicio / cámara lenta / visión física / modo presentación |
| Passive · N / B | Masa proporcional / articulaciones irrompibles, resistentes o frágiles |
| Partial · F1–F5 | Alternar brazo izquierdo, derecho, cabeza, pierna izquierda y derecha |
| Active · H / M | Cambiar preset / alternar motores |
| Active · J y [ ] | Seleccionar parámetro y ajustar. También sirven Av Pág y Re Pág |
| Comparativa · E | Recrear las tres poses y ejecutar el ensayo simultáneo |

Para comparar, pulsa **4**, activa **Tab** para mostrar la ficha técnica y pulsa **E**. Espera cinco segundos físicos y lee las tarjetas. Repite tras cambiar la rigidez con **H** o apagar los motores con **M**. El Passive comparativo usa masa base y juntas irrompibles.

`RagdollLab.cs` coordina la escena, `RagdollRobot.cs` define los segmentos y juntas, `ImpactTrial.cs` registra datos, `LabHud.cs` y `LabVision.cs` los muestran, e `ImpulseFeedback.cs` genera los efectos y el audio. **Camera Shake** en el componente **Ragdoll Lab** admite cero para eliminar la vibración.

Partial usa una referencia estática. Active conserva la pelvis fija y recupera la postura articular. El retorno se mide solo en el segmento Active impactado con motor habilitado y después de superar el umbral de desviación.
