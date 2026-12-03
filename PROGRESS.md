# Progreso

## Versión Lite original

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
- B completada. Masa proporcional, cinco regiones, controles de motor y ensayo simultáneo implementados en `RagdollRobot.cs`, `RagdollLab.cs` e `ImpactTrial.cs`.
- C completada. HUD de jugador y presentación con datos físicos, panel de regiones, tabla comparativa y Physics Vision en `LabHud.cs` y `LabVision.cs`.
- D completada. Modelo, retroceso y vibración regulable, destello, trazo, onda, chispas y audio sintetizado en `ImpulseFeedback.cs`.
- E completada. Encuadre ajustado y revisado a 1920×1080. Ruptura física real en Passive y reconstrucción de sus juntas. `README.md` y `PRESENTATION.md` actualizados.
- Última prueba. Unity 6000.0.83f1 compiló y ejecutó la escena en Play Mode. El comparativo dio 11/2/10 cuerpos dinámicos. Active débil/estable/rígido/sin motor alcanzó 24,9°/11,1°/7,2°/65,6° de desviación máxima, con retornos de 0,68/0,46/0,28 s para los tres presets. El impacto de 45 N·s en Frágil redujo las juntas de 10 a 4, mantuvo los cuerpos dinámicos y el reinicio restauró las 10. También se validaron el HUD, los 33 contornos, las 30 conexiones, el vector, los efectos y los datos de audio.
- Pendientes de revisión manual. Teclado, ratón y escucha del audio. La inyección de teclado en modo batch no llegó al dispositivo de la prueba. El retorno visual de una pose fantasma se omitió.
- Siguiente acción. Abrir RagdollLab y pulsar Play. Pulsa 4 y E para ejecutar la comparativa.

## Fase 3 · Simplificación visual

- Respaldo verificado. `Backups/RagdollLab-Phase2.zip` contiene la escena funcional anterior y sus dependencias.
- Implementación. Edición del escenario existente, materiales mate, maniquíes sobre los mismos cuerpos físicos y arma de un cubo con feedback original.
- Interfaz y navegación. Solo quedan 1–3, retícula y lista F1–F5 del Partial. Retirados la cuarta estación y sus mediciones.
- Verificación. Unity 6000.0.83f1 compiló y ejecutó Play Mode. Se probaron los tres métodos, el límite lateral del jugador, los 11 cuerpos y 10 juntas por maniquí, el aislamiento de regiones, efectos, audio generado, ruptura real y reinicio. Active volvió de 15,54° a 3,27°. Se revisaron capturas a 1920×1080 y se comprobó que la cuarta selección no está enlazada.
- Pendientes de revisión manual. Entrada por dispositivos y escucha del audio.
- Siguiente acción. Abrir `RagdollLab.unity`, pulsar Play y usar 1–3 en la presentación.
