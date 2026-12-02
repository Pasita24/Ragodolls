# Ragdoll Physics Lab · presentación

Un **ragdoll** es un conjunto de cuerpos rígidos unidos por articulaciones. Aquí hay once segmentos por robot. Cada **Rigidbody** aporta masa y dinámica. El **Collider** representa el volumen de contacto. Cada **Joint** relaciona dos cuerpos mediante anclajes y límites.

| Método | Experimento | Ventaja y límite |
|---|---|---|
| Passive | Cambia la intensidad, el ángulo del disparo o la escala uniforme de masa. Observa la caída sobre el escalón. | Todo el cuerpo responde al entorno. Carece de pose objetivo. La ruptura es una extensión del experimento. |
| Partial | Dispara al brazo o alterna las cinco regiones. Observa qué segmentos se mueven y cuáles sostienen la pose. | Aísla la simulación. La referencia es estática y torso y pelvis permanecen cinemáticos. |
| Active asistido | Repite el impacto con tres presets y luego apaga los motores. | Permite estudiar resistencia y retorno. La pelvis fija sostiene la estructura. |

Un cuerpo **cinemático** conserva la pose prescrita, sigue teniendo collider y puede anclar otros segmentos. Un cuerpo **dinámico** responde a gravedad, impulsos, contactos y articulaciones. Passive y Partial usan **Character Joint**, especializado en torsión y oscilación con límites. Active usa **Configurable Joint** con traslaciones bloqueadas, rotaciones limitadas y motores **Slerp**. La referencia es la rotación relativa inicial, expresada en el espacio del joint.

**Position Spring** aumenta el esfuerzo correctivo con el error angular. **Position Damper** amortigua la velocidad relativa. **Maximum Force** limita el esfuerzo del motor. Los presets usan Spring/Damper/Max de **24/3/45**, **72/7/110** y **170/13/235**. Con motores apagados, esos esfuerzos son cero y tanto las conexiones como la pelvis fija siguen presentes.

## Leer el comparativo

El ensayo aplica el mismo `ForceMode.Impulse` a los tres antebrazos izquierdos de **1,60 kg**, en el mismo paso físico, con dirección común y punto local equivalente. El disparo descentrado también produce giro. Los bancos tienen la misma altura. La activación propia de cada método da **11, 2 y 10 cuerpos dinámicos**. El muestreo en `FixedUpdate` dura cinco segundos simulados. La cámara lenta cambia el tiempo real que tarda el ensayo.

- **Velocidad y pico**. Magnitud de `linearVelocity` y máximo entre las muestras.
- **Ángulo y pico**. Desviación respecto a la rotación inicial relativa al cuerpo conectado.
- **Retorno**. Si el Active con motores supera 5°, se mide cuándo vuelve a ≤5° y permanece ahí 0,25 s. La espera confirma el retorno. Sin esa confirmación en cinco segundos, no se reporta tiempo.

## Guion de cinco minutos

1. **0:00–0:40**. Presenta los once cuerpos. Activa G y reconoce celeste, naranja y verde.
2. **0:40–1:35**. En Passive, dispara a dos alturas y repite con otra masa. Si hay tiempo, activa Frágil y reinicia tras el impacto.
3. **1:35–2:25**. En Partial, compara un impacto al torso, un brazo y una pierna habilitada con F4.
4. **2:25–3:20**. En Active, abre Tab y explica Spring, Damper y Maximum Force. Apaga el motor y observa la pelvis.
5. **3:20–5:00**. Entra con 4, ejecuta con E y explica los máximos y el retorno. Repite cambiando un ajuste.

## Quince preguntas posibles

1. **¿Qué activa el Passive?** El impacto vuelve dinámicos los once segmentos antes de aplicar el impulso.
2. **¿Por qué se sostiene el Partial?** Las regiones dinámicas siguen conectadas a la referencia cinemática.
3. **¿Qué significa AUTO?** Ese brazo está cinemático y se activa con su primer impacto.
4. **¿Qué pasa al desactivar una región?** Vuelve a ser cinemática y restaura su pose inicial.
5. **¿El Active mantiene el equilibrio por sí solo?** La pelvis fija le proporciona soporte.
6. **¿Qué queda activo sin motores?** La gravedad, las colisiones, los anclajes y los límites.
7. **¿Cómo influye la masa?** El cambio ideal de velocidad lineal es impulso dividido por masa, antes de restricciones y contactos.
8. **¿Por qué un golpe descentrado genera giro?** El brazo de palanca produce un impulso angular.
9. **¿Qué hace un Spring mayor?** Aumenta el esfuerzo correctivo hasta el límite del motor.
10. **¿Qué hace Damper?** Amortigua las oscilaciones al oponerse a la velocidad angular relativa.
11. **¿Cómo se detecta el retorno?** ≤5° durante 0,25 s después de haber superado 5°.
12. **¿Por qué medir en FixedUpdate?** El muestreo sigue los pasos de física, con independencia de los fotogramas.
13. **¿Qué se mantiene igual en el ensayo?** Masa, pose, impulso, punto local y banco. Las articulaciones y el soporte dependen del método.
14. **¿Cómo se rompe una articulación?** El solver supera su `breakForce` o `breakTorque`. Los Rigidbody separados siguen activos.
15. **¿Cómo se restauran las articulaciones?** El reinicio reconstruye todos los segmentos y joints en la pose original.

Referencias de Unity. [Impulso aplicado en un punto](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Rigidbody.AddForceAtPosition.html) · [Character Joint](https://docs.unity3d.com/6000.0/Documentation/Manual/class-CharacterJoint.html) · [Configurable Joint](https://docs.unity3d.com/6000.0/Documentation/Manual/class-ConfigurableJoint.html) · [FixedUpdate](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/MonoBehaviour.FixedUpdate.html) · [Joint.breakForce](https://docs.unity3d.com/6000.0/Documentation/ScriptReference/Joint-breakForce.html).
