# Ragdoll Physics Lab Lite

Abre el proyecto en Unity **6000.0.83f1**. Abre `Assets/Scenes/RagdollLab.unity` y pulsa **Play**. Si necesitas regenerarla, ejecuta **Tools > Build Ragdoll Lab**. El menú guarda la escena y la registra como escena de inicio del proyecto.

| Control | Acción |
|---|---|
| WASD, ratón, Espacio | Moverse, mirar y saltar |
| Clic izquierdo | Capturar el cursor o aplicar impulso cuando ya está capturado |
| 1, 2, 3 | Ir a la estación |
| R | Reconstruir los tres robots |
| T | Alternar cámara lenta al 30 % |
| G | Mostrar u ocultar conexiones |
| H | Ciclar rigidez baja, media y alta |
| + / − | Ajustar impulso. También funcionan las teclas del teclado numérico |
| Esc | Liberar el cursor |

- `Assets/RagdollRobot.cs` construye los once cuerpos, sus articulaciones y las tres variantes.
- `Assets/RagdollLab.cs` controla el jugador, el disparo, el HUD, el reinicio y las líneas.
- `Assets/Editor/RagdollLabBuilder.cs` genera el escenario y asigna sus referencias.

Partial utiliza una pose estática como referencia simplificada. Solo se activa el brazo alcanzado. Active usa una pelvis fija y conserva un pequeño error de postura bajo gravedad según la rigidez. El laboratorio no incluye locomoción autónoma ni articulaciones rompibles.
