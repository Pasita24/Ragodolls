# Ragdoll Physics Lab

Abre el proyecto en Unity **6000.0.83f1**, carga `Assets/Scenes/RagdollLab.unity` y pulsa **Play**. La escena usa maniquíes mate, un suelo gris, una pared trasera y soportes para las pruebas físicas. El arma es un cubo alargado y conserva los efectos de disparo.

| Control | Acción |
|---|---|
| WASD, ratón, Espacio | Mover, mirar y saltar |
| Clic / Esc | Capturar cursor y luego disparar / liberar cursor |
| 1 / 2 / 3 | Passive / Partial / Active |
| + / − | Cambiar impulso |
| R / T / G | Reinicio / cámara lenta / visión física |
| Passive · N / B | Masa proporcional / articulaciones irrompibles, resistentes o frágiles |
| Partial · F1–F5 | Alternar brazo izquierdo, derecho, cabeza, pierna izquierda y derecha |
| Active · H / M | Cambiar preset / alternar motores |
| Active · J y [ ] | Seleccionar parámetro y ajustar. También sirven Av Pág y Re Pág |

La cuarta simulación se retiró. En pantalla quedan la retícula y, al seleccionar Partial, las cinco teclas de región con su estado. **Auto** indica que el brazo se activa con el primer impacto. **Camera Shake** en el componente **Ragdoll Lab** admite cero para eliminar la vibración.

`PRESENTATION.md` se conserva como material de estudio e incluye la comparativa histórica. El respaldo anterior al cambio visual está en `Backups/RagdollLab-Phase2.zip`.
