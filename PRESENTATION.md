# Guion de demostración

Un **ragdoll** es un conjunto de cuerpos rígidos conectados por articulaciones que reproducen el movimiento físico de un personaje. Aquí cada variante usa once segmentos. El **Rigidbody** aporta masa, velocidad y respuesta a fuerzas. El **Collider** define el volumen que puede contactar con el escenario. El **Joint** conecta segmentos, mantiene sus anclajes y limita sus giros.

- **Passive.** Empieza cinemático. El primer impacto activa la gravedad y la dinámica del cuerpo entero. El robot puede caer desde la plataforma.
- **Partial.** El brazo impactado se activa desde el hombro hasta el antebrazo. Cabeza, torso, pelvis y piernas se mantienen en la pose estática que sirve de referencia simplificada.
- **Active asistido.** La pelvis sirve de soporte fijo. Los demás segmentos son dinámicos y los motores intentan recuperar su rotación relativa inicial tras un impacto.

`isKinematic` hace que un cuerpo siga su pose prescrita y quede fuera de la respuesta dinámica a fuerzas. Sigue teniendo collider y puede sostener articulaciones. En Passive y Partial un **Character Joint** limita la torsión y la oscilación. En Active un **Configurable Joint** bloquea la traslación en el anclaje, limita el giro y aplica un motor de rotación en modo Slerp. La referencia inicial se expresa respecto al cuerpo conectado y se convierte al espacio de la articulación.

En el motor, **Spring** aumenta el esfuerzo correctivo con el error angular, **Damper** amortigua la velocidad relativa y **Maximum Force** limita el esfuerzo del motor. Al cambiar de rigidez, esta implementación ajusta los tres parámetros. `AddForceAtPosition` con `ForceMode.Impulse` añade impulso lineal y puede generar giro si el impacto queda fuera del centro de masa. La velocidad cambia según la masa.

`FixedUpdate` corresponde a los pasos de física. El código detecta el clic en `Update` y encola el impulso una vez para el siguiente paso de simulación. La cámara lenta escala `timeScale` y `fixedDeltaTime` juntos.

## Cinco minutos

1. **0:00–0:45.** Presenta los once segmentos. Pulsa G y explica azul para cinemático, naranja para dinámico y verde para motor activo.
2. **0:45–1:40.** Pulsa 1. Apunta al torso o al hombro, dispara y muestra la caída desde el escalón. Usa T para observar las colisiones.
3. **1:40–2:35.** Pulsa 2. Dispara primero al torso y después a un antebrazo. Compara el movimiento localizado y el brazo opuesto.
4. **2:35–4:15.** Pulsa 3. Compara en baja y alta rigidez disparando al mismo antebrazo con el mismo impulso. Pulsa R entre ensayos y señala que la pelvis sirve de soporte.
5. **4:15–5:00.** Muestra masa y estado en el HUD. Resume qué segmentos absorben el golpe y cuáles intentan recuperar la postura.

## Diez preguntas posibles

1. **¿Qué libera el Passive?** El primer impacto activa todos sus cuerpos antes de aplicar el impulso.
2. **¿Qué ancla el Partial?** El torso cinemático, unido al hombro por un Character Joint.
3. **¿Qué pasa al golpear su torso?** El HUD registra el impacto y el torso conserva su pose.
4. **¿Qué ancla el Active?** Su pelvis cinemática, que permite estudiar los motores con una base fija.
5. **¿Qué conserva unidos los segmentos?** Los anclajes de los joints. Los límites acotan el giro relativo.
6. **¿Por qué cambia el giro si disparas más lejos del centro?** Aumenta el brazo de palanca del impulso.
7. **¿Cómo influye la masa?** Para el mismo impulso lineal, un segmento de mayor masa cambia menos su velocidad.
8. **¿Qué causa un damper bajo?** Menor disipación y, en general, más oscilación alrededor de la postura objetivo.
9. **¿Cómo se restaura la prueba?** Se recrean cuerpos y articulaciones desde la misma pose inicial con velocidades iniciales nulas.
10. **¿Por qué el motor puede mantener un error residual?** El esfuerzo es finito y debe compensar la gravedad y las cargas transmitidas por las otras articulaciones.

Referencias oficiales de Unity. [Rigidbody y ForceMode](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody.AddForceAtPosition.html) · [Character Joint](https://docs.unity3d.com/6000.0/Documentation/Manual/class-CharacterJoint.html) · [Configurable Joint](https://docs.unity3d.com/6000.0/Documentation/Manual/class-ConfigurableJoint.html) · [FixedUpdate](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.FixedUpdate.html).
