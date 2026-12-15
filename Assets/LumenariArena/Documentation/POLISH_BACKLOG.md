# Backlog de pulido

## Verificado en 7A

- Lock-on con clic derecho, selección por cámara y visibilidad, indicador tridimensional y asistencia de cámara. Ice Bolt y Glacial Spear toman la posición al emitir y conservan la trayectoria recta.
- Frost Nova requiere contacto con el suelo y una solicitud rechazada no consume recarga.
- Doble Space activa descenso rápido con colisiones, recuperación y VFX provisional sin daño de aterrizaje.


## Integrado en 7B · pendiente de aprobación artística

- Idle, Walk levitado independiente, Run y siete ciclos aéreos. Takeoff, FastDescent, Landing y ambas esquivas ya tienen acciones editables.
- Tres poses de hechizo y capa híbrida con retraso hacia los extremos. Parpadeo de Attack recuperado, parpadeo ambiental variable y expresiones provisionales a partir del atlas.

## Pendiente

- Revisar a velocidad real siluetas, transición Walk–Run, poses de vuelo diagonales, amplitud de la capa y contactos entre capa, mangas y báculo durante todas las mezclas. Pulir timing de aterrizaje y esquivas según la revisión artística.
- Afinar movimiento secundario de mangas, expresiones restantes, efectos de material y disolución.
- **VFX y audio.** Refinar Core, Glow, Cold Smoke, Ice Shards, Shockwave, Sparks, Trail y partículas residuales. Ajustar timing, composición, contraste, lectura y disipación. Crear el audio definitivo.
- **Escenario.** Arena artística e iluminación definitiva.

## Fase 7B-R2A · Aprobada

El usuario aprobó Fast Flight, los giros en sitio, el apuntado visual de Ice Bolt y el comportamiento de la capa.

## Fase 7B-R2B.1 · Frost Nova

Frost Nova V2 fue rechazada artísticamente. El usuario aprobó de forma condicionada el blocking y el rig de V5. V6 corrigió el agarre izquierdo y el arco del báculo, y Frost Nova V3 se integró en Unity con 0,72 s de Windup. El usuario aceptó V6 como base artística. Quedan los ajustes manuales finos y la lectura del contacto en desniveles.

## Fase 7B-R2B · Walk y Frost Glide

Pendiente de autorización para una nueva iteración.

- **Walk.** Sustituir Walk levitado por un ciclo real con Contact, Down, Passing y Up, apoyo estable y transferencia de peso. Trabajar caderas, pelvis, rodillas, tobillos, pies, postura superior, cabeza y báculo. Ajustar la altura visual y usar IK editable de piernas si ayuda. Crear solo las variantes laterales o hacia atrás necesarias para caminar mirando hacia la cámara.
- **Frost Glide.** Sustituir Run con Shift por preparación flexionada, elevación visual cerca del suelo, deslizamiento estable y frenado con recuperación del contacto visual. Usar las gemas de hielo existentes en sockets de pies, sin física ni cambios de altura de cápsula. Conservar locomoción terrestre, colisiones y estado de vuelo. Interrumpir visualmente el Glide para preparar Frost Nova con contacto real.

## Fase 7B-R2B.2 · Glacial Spear

El usuario aprobó la dirección del Blocking V7. El Spline V8 y el FBX de Glacial Spear V2 están integrados y pasaron las pruebas dirigidas. Queda pendiente la revisión artística final de los agarres, retroceso, ropa y apuntado en ángulos extremos antes de 7C.

- **Glacial Spear (E).** Agarre a dos manos, postura de resistencia, carga pronunciada, orientación al blanco, liberación potente y retroceso sostenido con recuperación progresiva. Mantener funcionamiento en tierra y vuelo. Evaluar IK editable en Blender para mantener ambas manos en contacto con el báculo y hornear solo la exportación. Conservar el comportamiento de proyectil y la posibilidad de cancelar la preparación.
- **Referencia de dirección.** Frieren para concentración, silueta y contraste entre acumulación y liberación. Usar como referencia de principios, conservando animaciones originales del Lumenari.


## Fase 7C · VFX

- **Dash.** Diseñar una animación específica con anticipación, impulso y recuperación legibles. Sincronizar VFX de salida, rastro y disipación con sus fases. Pendiente para una revisión posterior.

- **Ice Bolt.** V2 está integrada y validada técnicamente. Pendientes la revisión artística del efecto y la medición de overdraw y coste GPU en hardware objetivo. Frost Nova y Glacial Spear conservan sus efectos actuales.

- **Glacial Spear · Game Feel.** Probar un shake breve en Release, uno más intenso en Impact con atenuación por distancia y un posible acento al emerger los pilares. Exponer duración, amplitud y caídas. Revisar interferencias con apuntado y vuelo. Conectar posteriormente a Released/Impacted de GlacialSpearVfx; hoy solo emiten la posición. Evaluar por separado un haz sostenido semejante al Blender original si se autoriza cambiar la mecánica.

- **Glacial Spear · VFX/audio.** Haz, impacto criogénico, kit de pilares y seis cues integrados y validados técnicamente. Pendientes revisión artística, escucha espacial y medición GPU. Registrar ajustes sin tocar Frost Nova, Dash ni la cámara en esta fase.

- **Glacial Spear · V3.** Pendientes la revisión artística, escucha espacial y medición GPU. Game Feel puede conectar Shake a Release, ImpactContact, Detonation e IceEruption. Reservar la sacudida principal para Detonation. Evaluar la separación entre reacción física en contacto y detonación visual a +0,45 s antes de solicitar cambios de timing de daño.

- **7C.2-R2A · Desarrollo visual.** Hielo, electricidad, energía y humo quedan listos como estudios aislados. La estética de la secuencia Glacial Spear V3 continúa sin aprobación. Revisar contactos de luz en hielo, grosor de cintas desde ángulos rasantes y contraste del vapor. Tras aprobar los cuatro recursos, evaluar aplicación al ataque y medir overdraw. Mantener V2/V3 disponibles. Frost Nova, Dash y Camera Shake siguen en sus revisiones pendientes.

- **7C.2-R2A.1 · Revisión del usuario.** Hielo aprobado como base. Queda pendiente probar su adaptación al lenguaje visual de Thronefall. Energía aprobada por completo y cerrada a cambios en estas iteraciones. Electricidad conserva su diseño aprobado y espera revisión del nuevo movimiento. El humo de pinceladas queda rechazado y disponible para comparar. Los nuevos estudios Mantaflow de humo y vapor esperan revisión artística. La integración en Glacial Spear sigue pendiente, junto con la medición de GPU y la lectura desde cámara de gameplay.

- **7C.2-R2A.2 · Revisión del usuario.** Hielo aprobado como base, con adaptación a Thronefall pendiente. Energía aprobada completamente. Electricidad aprobada como base, con ajustes menores reservados para su integración. Humo oscuro V2 rechazado y vapor V2 pendiente de mejora. Humo y vapor V3 esperan revisión artística. Revisar la definición durante la disipación, el volumen cenital del vapor y el coste GPU antes de evaluar integración.

- **7C.2-R2B · Estado artístico.** Hielo, electricidad y humo volumétrico V3 aprobados como base. Energía aprobada completamente. Vapor V3 aprobado como secundario. La adaptación del hielo a Thronefall sigue pendiente. Revisar Charge, Beam V4 y las tres ondas en sus laboratorios, con énfasis en la lectura axial y la jerarquía entre núcleo y ondas. Reservar Cryo Vortex, detonación, grietas, erupción, Camera Shake y la integración en Arena para la siguiente revisión autorizada. Quedan pendientes GPU, overdraw y escucha espacial.

- **7C.2-R2C · Glacial Spear.** R2B se acepta como base. Las dos ondas axiales V5 y Cryo Vortex V4 quedan para revisión en VFXLab. En Game Feel, evaluar la separación de ~0,45 s entre reacción física y detonación visual. R2D conserva pendientes detonación definitiva, humo de detonación, grietas, erupción, fragmentos y su integración. Camera Shake y Arena siguen pendientes de autorización.

- **7C.2-R2D · Revisión artística.** R2C se acepta como base. Ondas con vapor, impacto cinematográfico y erupción R2D disponibles para revisión en VFXLab. Pendientes la mezcla de audio R2E, la medición GPU/overdraw y la revisión del encadenado desde gameplay. En Game Feel, evaluar el desfase de ~0,45 s entre el contacto físico y la detonación visual. Vincular por separado la sacudida breve a Release, el acento principal a Detonation y un impulso secundario a IceEruption. La integración en Arena queda pendiente de aprobación.

- **7C.2-R2E · Dirección artística.** Arthur Munoz y su trabajo de animación en *No Rest for the Wicked — FrostMage* son la referencia principal para futuras animaciones de combate. Conservar Frieren para magia, Dragon Ball para potencia energética, Thronefall para sombreado del personaje y Anime Real-Time VFX con materiales semirrealistas como dirección general. Estudiar anticipación, asimetría, transferencia de peso, arcos del báculo y respuesta del suelo, usando las observaciones del usuario para 4–7 s y ~8,5–9 s. La referencia pública se localizó sin una reproducción verificada del clip exacto. [Referencia pública de FrostMage](https://www.sotwe.com/hashtag/classsystem).
- **Reutilización y Game Feel.** Probar el perfil radial de Ground Shatter para Frost Nova y adaptar Directional y Landing a futuros impactos descendentes. Quedan pendientes la escucha espacial, GPU/overdraw y la decisión sobre los 0,45 s entre contacto y detonación. R2E conserva el daño físico en contacto.

- **7C.3 · Frost Nova visual V2.** Disponible para revisión en VFXLab. Conservar Q terrestre y el contacto original. Arena conserva la presentación previa hasta la aprobación. Después de esta revisión, reutilizar **Ground Shatter** en el impacto del descenso rápido mediante un perfil de aterrizaje, con área compacta y fragmentación puramente visual. Quedan pendientes la escucha espacial y la medición GPU.

## 7C.4A · Pendientes tras Dash V2

- Iluminación de Frost Nova. Reforzar progresivamente la luz de concentración durante la elevación del báculo. Revisar el rostro, brazos, mangas y entorno, conservando la lectura de las poses y el contraste.
- Revisar Dash V2 a velocidad normal y reducida. Inspeccionar báculo, túnica y capa desde frente y costado en direcciones opuestas y diagonales. Activar en Arena tras aprobación.
- Para descenso rápido, retomar Ground Shatter en la revisión correspondiente.

## 7C.4B · Próxima revisión de Dash

- La esquiva debe representar propulsión mágica gélida. El báculo canaliza la energía y una acción corporal justifica el impulso.
- La pose debe comunicar intención, liberación, aceleración y recuperación. La dirección del impulso mágico debe corresponder al desplazamiento.
- Conservar la respuesta inmediata de los controles y los VFX de Dash V2 aprobados. Arthur Munoz sigue siendo el referente principal de animación de combate. La animación V2 queda como base provisional.

## 7C.5 · Aplazamientos acordados

- Fast Flight aprobado como base. Revisar después el humo residual y su disipación.
- Desarrollar en otra revisión la acción corporal y la propulsión mágica gélida del Dash, con el báculo como canalizador y respuesta inmediata de los controles.
- 7C.4C se aplaza. Retomar descenso rápido y aterrizaje con Ground Shatter sin cambiar el movimiento físico.
- Mejorar la iluminación del báculo durante la elevación y carga de Frost Nova en la fase de iluminación.
- Arthur Munoz sigue como referencia principal de animación de combate. Se mantienen Thronefall para el lenguaje del personaje, Frieren para magia y Anime Real-Time VFX para energía.
- La disolución cian del jugador queda preparada en el material. Revisar su presentación durante derrota y reinicio antes de conectarla.

## Entrega urgente 1/3 · Ragdolls de enemigos

- Los cuatro prefabs y la mezcla de Arena quedan integrados. Para la presentación, abrir Lumenari_RagdollEnemyLab y usar Ice Bolt sobre Partial, Glacial Spear letal sobre Breakable, y Frost Nova cerca de Explosion. R restablece los cuatro maniquíes y sus articulaciones.
- El movimiento vivo de Umbra sigue siendo procedural. Si se planifica un Animator compatible para el maniquí, conservar la desactivación al pasar a física.
- Partial se limita al antebrazo más cercano. Si se amplía a hombro o torso, revisar articulaciones con el CharacterController en locomoción antes de habilitar múltiples regiones.
