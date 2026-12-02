# Progreso

- Fase 1 implementada. Constructor físico, activación pasiva, escenario, jugador y raycast en `Assets/RagdollRobot.cs`, `Assets/RagdollLab.cs` y `Assets/Editor/RagdollLabBuilder.cs`.
- Fase 2 implementada. Activación del brazo impactado y reinicio por reconstrucción.
- Fase 3 implementada. Motores de rotación con pelvis fija, límites de giro y tres rigideces.
- Fase 4 implementada. HUD, líneas de articulación, cámara lenta y documentación en `README.md` y `PRESENTATION.md`.
- Fase 5 completada. `Assets/Scenes/RagdollLab.unity` generada y configurada como escena de inicio. Ruptura opcional omitida.
- Pendientes. Ningún sistema obligatorio. Queda sin revisión manual el control con teclado y ratón y la apariencia en Game View.
- Errores conocidos. Sin errores de compilación en la ejecución final.
- Última prueba. Play Mode en Unity 6000.0.83f1 sin gráficos. Raycast, caída pasiva, brazo parcial aislado, reinicio, cámara lenta, estados del HUD y líneas. El motor del Active redujo la desviación del antebrazo de 15,53° a 3,31° tras el impacto.

## Fase 2 · Arte y experiencia educativa

- A completada. Copia verificada en `Backups/RagdollLab-Lite.zip`. La escena regenerada compila y conserva los materiales anteriores. Arquitectura, bancos equivalentes, variantes de robots y perfil URP nuevos.
- Última prueba. Generación en Unity 6000.0.83f1 con salida 0. Inspección de referencias y escena guardada.
- Pendientes. Experimentos, interfaz, efectos y prueba integrada en Play Mode.
- Siguiente acción. Conectar las regiones, los motores y el ensayo comparativo.
