# Lumenari Gélido · Fase 1

## Abrir el laboratorio

Abre `Assets/LumenariArena/Scenes/Lumenari_AnimationLab.unity`, entra en Play y enfoca la vista Game.

| Control | Vista previa |
|---|---|
| 1 / 2 / 3 / 4 / 5 | Idle / Run / Attack / Die / Loop |
| Espacio | Pausar o reanudar el Animator |
| C | Alternar entre vista frontal, trasera y tres cuartos |
| F1 / F2 / F3 | Ambiente del báculo / carga / IceBolt |
| F4 / F5 / F6 | IceImpact / FrostNova / Hover |

## Fuentes y rig

- Fuente artística local en `Desktop/Lumenari/Lumenari Gelido`. Se verificaron las cinco escenas y 216 Actions en `LumenariVacio1_Retopologia.blend` con Blender 4.5.3. Las Actions incluyen componentes de escena, poses y accesorios. Las cinco escenas ensambladas son las secuencias completas.
- Modelo y animaciones reutilizados de `Lumenari-MotionBricks/Phase01/Export`: `SK_LumenariGelido.fbx`, los cinco `A_Lumenari_*.fbx` y las dos texturas de ojos. La exportación existente procede de `Lumenari_Gelido_Export_PBR.blend`. La paleta y las curvas correctivas proceden de `material_manifest.json` y `LumenariSkeletonMap.json`.
- Referencias de apariencia y efectos: `Lumenari_Gelido_Toon.blend`, `Phase01/Evidence/Blender_Lumenari_Frontal.png` y fotogramas de Attack, Die y Vórtice de hielo en `RenderLumenari/_toon_proceso`. La referencia de efectos disponible es el render de Blender.
- Avatar Generic válido, 82 huesos propios y 85 piezas skinned. Generic conserva las rutas y movimientos de capa, mangas y báculo. Humanoid implicaría mapear el cuerpo a un avatar humano sin aportar valor al reproducir estos clips. La optimización ósea está desactivada. Se importan normales y se calculan tangentes MikkTSpace.
- `PF_LumenariGelido` usa raíz independiente y un hijo `Visual`. Los sockets siguen `staff`, `staff_crystal_1`, `hand.L`, `hand.R` y `root`; SpellOrigin hereda StaffTip. El báculo usa su propio hueso bajo la mano derecha.

## Animaciones

Todos los clips proceden de `Phase01/Export/Animations/A_Lumenari_<clip>.fbx`, a 24 fps y sobre el esqueleto del modelo. Los datos de raíz corresponden al muestreo de Blender. El Animator de prueba desactiva el desplazamiento del objeto raíz del personaje.

| Escena Blender | Frames | Duración | Loop | Movimiento de raíz |
|---|---:|---:|---|---|
| Idle · Presencia glacial | 1–96 | 3,958 s | Sí | Fija |
| Run · Impulso glacial | 1–48 | 1,958 s | Sí | Oscila hasta 5,45 cm, carrera en sitio |
| Attack · Rayo glacial | 1–116 | 4,792 s | No | Hasta 38,05 cm y vuelve al inicio |
| Die · Liberación de maná | 1–124 | 5,125 s | No | Termina con un descenso de 14,62 cm en Blender |
| Loop · Vórtice de hielo | 1–96 | 3,958 s | Sí | Fija |

Los cinco están importados en `AC_Lumenari_Preview`. Se restauraron las curvas existentes de agarre y rodilla desde el registro de muestreo. Attack cambia a las mangas articuladas y a la camisa específica del FBX. Walk, Hover dedicado, vuelo, Takeoff y Landing faltan entre las secuencias originales. MotionBricks contiene un Walk de Manny retargeteado y muestras de SOMA para Unreal.

## Materiales y VFX

`Lumenari/Stylized Frost` reconstruye la rampa de tres tonos, el rim y el especular editables, con emisión moderada en cristales y proyección UV de los ojos neutros. El atlas original queda disponible como textura. El parpadeo, los cambios de expresión del atlas y la disolución se conservan en sus fuentes Blender y quedan pendientes de trasladar.

Los seis prefabs de `VFX/Prefabs` usan Particle System y materiales URP. StaffAmbient acompaña al cristal central; Charge converge en SpellOrigin; IceBolt usa núcleo y estela de partículas; IceImpact dispersa fragmentos; FrostNova expande dos anillos; Hover dispersa motas bajo los pies. Los controles permiten probar cada efecto de manera independiente del Animator.

## Validación y siguiente fase

Unity 6000.0.83f1 con Direct3D 11 compiló y guardó la integración. La validación entró en los cinco estados del Animator y muestreó a 24 fps la pose, la capa, el correctivo de agarre y la visibilidad de la camisa. Attack articuló la cadena de mangas. El báculo permaneció bajo hand.R en los cinco clips. La distancia máxima entre orígenes fue 8,6 cm en Idle, Run y Loop, 11,0 cm en Attack y 18,5 cm en Die. Se usó el agarre del recurso fuente.

Los seis Particle Systems emitieron en simulación. Se revisaron capturas URP de la pose frontal, Attack y los VFX a 1920 × 1080, con materiales visibles y sin magenta. La compilación no registró errores. El teclado físico queda pendiente de verificación manual. Git confirma que los cambios están limitados a Assets/LumenariArena y su archivo .meta.

- [Vista frontal](Captures/01_Frontal.png)
- [Pose de ataque](Captures/02_Attack.png)
- [Previsualización VFX](Captures/03_VFX.png)

La próxima fase requiere las animaciones originales de locomoción y vuelo que falten según el diseño, antes de conectar el controlador del jugador.

## Fase 2 · Gameplay terrestre

Abre [Lumenari_GameplayLab.unity](../Scenes/Lumenari_GameplayLab.unity), pulsa Play y enfoca Game. La escena contiene suelo, pared, escalón, bloque y límites de colisión. El prefab `PF_LumenariPlayer` anida `PF_LumenariGelido` bajo `VisualRoot`; `CameraTarget` y `CharacterController` dependen de `PlayerRoot`.

| Control | Acción |
|---|---|
| WASD | Moverse según el yaw de la cámara |
| Mouse | Orbitar |
| Shift | Correr a 6 m/s |
| Clic derecho sostenido | Apuntar y girar hacia la cámara. La locomoción se detiene mientras se apunta |
| Clic izquierdo | Ataque visual en suelo, orientado hacia la cámara |
| K / R | Mostrar Die y mantener la pose final / reiniciar |
| Escape | Liberar cursor. El siguiente clic lo vuelve a capturar |

`LumenariPlayerController` usa Input System, CharacterController, aceleración de 18 m/s², frenado de 22 m/s², giro de 0,12 s y gravedad. El Animator recibe la velocidad horizontal real. `LumenariThirdPersonCamera` usa LateUpdate y SphereCast, excluye la jerarquía del jugador y suaviza el seguimiento y la recuperación del brazo. `LumenariAttackPreview` usa SpellOrigin y StaffGrip para orientar el IceBolt visual. Los eventos de `Attack_Gameplay.anim` están en los fotogramas fuente 46 y 65 a 24 fps. El ataque bloquea el movimiento y las pulsaciones repetidas durante la secuencia.

`AC_Lumenari_Gameplay` contiene GroundLocomotion con Blend Tree 1D Idle–Run, Attack y Die. A 2,5 m/s se usa una mezcla provisional de Idle y Run. Run tiene una zancada elevada y puede verse deslizamiento de pies a velocidad baja. El análisis de las curvas importadas confirmó posición fija en Armature y un desplazamiento máximo acotado en Armature/root de 0,054 m para Run, 0,378 m para Attack y 0,229 m para Die. El primer valor se conserva como oscilación en sitio; los siguientes pertenecen a la pose artística. Apply Root Motion está desactivado. Loop corresponde a Vórtice de hielo con raíz fija y queda en el controlador de previsualización.

**Validación.** Unity 6000.0.83f1 compiló y ejecutó Play Mode en el proyecto original. La prueba de entrada simulada midió 2,50 m/s en recta y diagonal y 6,00 m/s al correr. Comprobó giro suave, cámara y pared, vuelta a Idle, carga y IceBolt, cambio de mangas y vínculo del báculo, pose final de Die, reinicio manual y reinicio al caer. También comprobó la ausencia de HUD. El teclado y el ratón físicos quedan pendientes de prueba manual.

**Siguiente tarea.** Crear una caminata terrestre original. Para vuelo, diseñar Takeoff, Hover sostenido, avance en vuelo, giros o inclinaciones, ascenso, descenso y Landing. Preparar poses de ataque aéreo y desplazamientos laterales según lo que requieran el apuntado y el controlador.

## Fase 3A · Vuelo tridimensional

Movimiento, estados, límite de altura y escena independiente codificados. FlightLab habilita el vuelo en la instancia del jugador. Pendiente de validar entradas y colisiones en Play Mode antes de las animaciones.

3A validada en Play Mode con entrada simulada: despegue con Space, W ascendente/descendente/horizontal, mouse sin desplazamiento, A/D/S, diagonal rápida limitada a 11 m/s, Ctrl, colisión de muro, aterrizaje F, muerte y reinicio. La escena se guardó separada de GameplayLab.

## Fase 3B · Animación

Loop es el Vórtice de hielo, una acción de hechizo con raíz fija y movimiento de capa, sin locomoción aérea. La pose base de Hover viene de Idle; se aprovecha un aporte suave de la capa de Loop.

Blender 4.5.3 exportó Hover, FlyForward, FlyBackward, FlyLeft, FlyRight, FlyUp y FlyDown con ciclos de 73 muestras y extremos coincidentes. La copia editable está en Animations/Flight/Source~/Lumenari_FlightAnimations.blend. La rama aérea, la inclinación visual y las partículas están implementadas.

## Fase 3C · Vuelo, animación direccional y ataque

Abre [Lumenari_FlightLab.unity](../Scenes/Lumenari_FlightLab.unity) y pulsa Play. La escena anterior conserva la configuración terrestre. FlightLab activa el vuelo en la instancia del prefab jugable.

- **F** despega desde tierra, inicia el aterrizaje desde el aire o cancela un descenso de aterrizaje. **Space** despega o asciende. **Ctrl** desciende.
- **W/S** avanzan o retroceden según el pitch de la cámara. **A/D** se desplazan horizontalmente. **Shift** aumenta la velocidad. Suelta los controles para quedar en Hover.
- **Clic izquierdo** ejecuta el ataque existente en tierra y en suspensión. En el aire se mantiene la altura y la secuencia devuelve el control al vuelo. **Clic derecho** apunta. **K**, **R** y **Escape** conservan sus funciones.

La velocidad aérea es de 7/11 m/s, el ascenso dedicado de 4 m/s y el descenso de 5 m/s. Aceleración y frenado son 12/16 m/s². El techo configurable es 15 m sobre el punto de aparición y puede desactivarse. CharacterController sigue siendo el único motor. El giro sigue el yaw y VisualRoot aplica banking y pitch progresivos de hasta 30°/25° sin inclinar la cápsula ni la cámara. El VFX de Hover reutiliza las motas en espacio de mundo y aumenta su emisión de forma moderada con la velocidad.

Los siete FBX Generic son ciclos in-place de 3 s a 24 fps. La copia editable [Lumenari_FlightAnimations.blend](../Characters/Lumenari/Animations/Flight/Source~/Lumenari_FlightAnimations.blend) conserva 82 huesos, 85 piezas skinned y las acciones de referencia Idle y Loop. El controlador usa velocidad real local con amortiguación de 0,15 s, un Blend Tree horizontal 2D Simple Directional y una mezcla vertical 1D. Se preservaron los eventos originales de Attack y el correctivo de agarre. La combinación aérea actual utiliza el clip de cuerpo completo y no requiere máscara.

Takeoff y Landing usan transiciones de pose provisionales. Las diagonales se mezclan a partir de las direcciones principales. Los siete ciclos constituyen una primera pasada artística editable. Permanecen pendientes una caminata original, clips dedicados de despegue y aterrizaje y una pose de ataque aéreo específica.

Capturas del laboratorio: [Hover](FlightCaptures/01_Hover.png), [avance](FlightCaptures/02_Forward.png), [izquierda](FlightCaptures/03_Left.png), [derecha](FlightCaptures/04_Right.png), [ascenso](FlightCaptures/05_Ascend.png), [descenso](FlightCaptures/06_Descend.png) y [ataque](FlightCaptures/07_AirAttack.png).

**Validación.** Unity 6000.0.83f1 en Direct3D 11 pasó en la misma sesión las pruebas de vuelo y regresión terrestre en Play Mode. Se usaron teclado y ratón simulados. Se comprobó la correspondencia entre velocidad real y mezclas direccionales, la suspensión estable, el techo, las colisiones, el agarre, las mangas, la capa, el ataque aéreo y el retorno a vuelo, el aterrizaje, la muerte y el reinicio. Se generaron siete capturas durante Play Mode. Las escenas originales quedaron intactas.


## Fase 4 · Combate mágico y reacciones físicas

Abre [Lumenari_CombatLab.unity](../Scenes/Lumenari_CombatLab.unity) y pulsa Play. Conserva los controles terrestres y de vuelo, añade ocho maniquíes, dos blancos elevados, tres cubos físicos y un emisor fijo apagado al iniciar. `PF_LumenariTrainingTarget` reutiliza la geometría, las masas y los CharacterJoint del maniquí original. El jugador mantiene su prefab con componentes de combate añadidos en CombatLab.

| Entrada | Acción | Balance inicial |
|---|---|---|
| Clic izquierdo | Ice Bolt | 15 de daño, 0,6 s de recarga, preparación de 0,20 s, 25 m/s, vida de 4 s |
| Q | Frost Nova | 25 de daño, radio tridimensional de 4,5 m, preparación de 0,45 s y recarga de 5 s |
| E | Glacial Spear | 40 de daño, preparación de 0,8 s, recarga de 3 s, 18 m/s y reacción fuerte |
| Alt izquierdo | Esquiva | 4 m en 0,25 s, recarga de 1,2 s, invulnerabilidad de 0,12 s. Sin dirección activa usa retroceso |
| T | Alternar emisor de entrenamiento | Preparación visible, proyectil morado de 7 m/s y 20 de daño |
| K / R | Muerte / reinicio | R y la caída al vacío restauran salud, acciones, recargas, objetivos, cubos y efectos temporales |

`LumenariCombat` resuelve Windup, Release y Recovery. Hace raycast desde el centro de la cámara y lanza desde SpellOrigin. `MagicProjectile` barre el trayecto por paso físico, excluye el propietario y consume el impacto al primer contacto. Nova deduplica el daño por HealthComponent y el impulso por Rigidbody, activa primero el ragdoll letal y reparte el impulso entre sus segmentos. Los golpes leves conservan al maniquí estable y muestran VFX. Spear puede derribar antes de agotar la salud. El jugador tiene 100 de salud y cada maniquí 60.

`AC_Lumenari_Combat` es una copia del controlador de gameplay con una capa Override y máscara Transform del torso, brazos, mangas auxiliares y báculo. `Combat_Cast_Upper` adapta el clip original y su pose de emisión. La temporización de Release en LateUpdate usa la preparación de cada hechizo y toma la posición actual del socket. Las piernas, la raíz y la capa mantienen las animaciones base. `Combat_Dodge_Upper` es una pose editable provisional. La esquiva usa el CharacterController existente y el límite aéreo. Nova y Spear ralentizan la preparación; Ice Bolt conserva la velocidad. Se reutilizaron partículas existentes y se añadieron variantes de entrenamiento, esquiva y formas de onda procedurales para la emisión y el impacto.

**Validación.** Unity 6000.0.83f1 ejecutó Play Mode con entrada simulada. Se verificaron Ice Bolt terrestre y elevado, obstáculos, daño único, Nova y ragdoll físico, ataque en movimiento aéreo, esquiva, invulnerabilidad, cancelación, emisor, muerte y reinicio. Se comprobó además la emisión de Nova en vuelo y el impacto de Spear con 40 de daño, caída física y cooldown. También pasaron las regresiones terrestre y de vuelo. La puntería física con mouse y el audio por altavoces quedan pendientes de comprobación manual.

Capturas de Play Mode: [Ice Bolt](CombatCaptures/01_IceBolt.png), [Frost Nova](CombatCaptures/02_FrostNova.png) y [Esquiva](CombatCaptures/03_Dodge.png).

**Siguiente tarea.** Pulir las poses de hechizos y esquiva, revisar el balance y ajustar el feedback de los impactos ligeros antes de conectar objetivos con comportamiento.


## Fase 5 · Enemigos Umbra

Abre [Lumenari_EnemyLab.unity](../Scenes/Lumenari_EnemyLab.unity) y pulsa Play. Hay tres Umbra Caster activos. Se conservan vuelo, apuntado, Ice Bolt, Frost Nova, Glacial Spear, esquiva y reinicio. Los blancos estáticos y el emisor se retiraron únicamente de EnemyLab.

`PF_UmbraCaster` es una variante del maniquí de entrenamiento, con acabado mate, 60 de salud, CharacterController, articulaciones originales, `UmbraOrigin` y `AimTarget`. `EnemyAI.Initialize` acepta las referencias del jugador y del combate para instancias creadas en ejecución. `IsSelectable` y `AimTarget` exponen la información que necesitará el futuro Lock-on.

| Sistema | Ajuste inicial |
|---|---|
| Persecución terrestre | 2,5 m/s, giro de 280°/s, detección a 25 m y separación de 1,5 m |
| Distancia de combate | Preferida 10 m, mínima 4 m, alcance tridimensional máximo 25 m |
| Umbra Bolt | 10 de daño, 14 m/s, vida de 4 s, anticipación de 0,8 s, recuperación de 1,4 s |
| Cadencia | 3 s con variación de ±0,55 s |
| Animación | Balanceo provisional del maniquí y pose de anticipación con esfera y partículas moradas |

Estados: Idle, Chase, Windup, Attack, Recovery, Stagger y Dead. La IA decide el movimiento en el plano y comprueba la línea de visión tridimensional al preparar y emitir. El lanzamiento toma un destino corporal y conserva su vector durante el vuelo. Los equipos impiden el daño entre Umbra. Los impactos fuertes y Nova desplazan a los supervivientes mediante el controlador. Las muertes activan los segmentos físicos antes del impulso. R restaura posiciones, salud, IA, proyectiles y articulaciones; la muerte del jugador cancela las cargas pendientes.

**Validación.** Unity 6000.0.83f1 compiló y ejecutó EnemyLab en Play Mode con entrada simulada. Pasaron detección y persecución, cobertura, anticipación visible, daño sin fuego amigo, disparo a Hover, trayectoria recta y esquiva aérea con invulnerabilidad. Se verificaron los tres hechizos, Stagger y recuperación, muerte física por impacto y Nova, instanciación dinámica, cancelación al morir el jugador y reinicio del encuentro. La sesión de regresión también cubrió CombatLab, FlightLab y GameplayLab. Falta probar teclado, ratón y audio físicos.

La persecución usa dirección directa, deslizamiento y desvíos cortos ante obstáculos. La escena conserva una planta abierta; rutas complejas requerirán navegación. El arte del maniquí y sus poses son provisionales. Las mejoras solicitadas para Lock-on, Nova, descenso rápido, VFX y animación están en [POLISH_BACKLOG.md](POLISH_BACKLOG.md). El siguiente bloque funcional podrá conectar el spawn y el recuento de enemigos para las oleadas.


## Fase 6 · Arena y cinco oleadas

Abre [Lumenari_Arena.unity](../Scenes/Lumenari_Arena.unity) y pulsa Play. La arena hereda vuelo, combate, esquiva y colisiones de EnemyLab. Los Umbra aparecen desde ocho puntos perimetrales. Una señal morada anuncia cada aparición después de comprobar el suelo, los bordes, el espacio libre y una separación horizontal mínima de 7 m. El gestor vuelve a validar el punto al terminar el aviso.

`ArenaWaveManager` administra Preparing, Spawning, Combat, Intermission, Victory y Defeat. `WaveDefinition` configura las instancias sin cambiar el prefab. El Inspector muestra estado, oleada, vivos, pendientes, eliminados y total aparecido. `Debug Starting Wave` permite cambiar la oleada inicial al entrar en Play. R siempre devuelve a la primera oleada.

| Oleada | Total | Máx. vivos | Vida | Daño | Velocidad proyectil | Intervalo objetivo |
|---|---:|---:|---:|---:|---:|---:|
| 1 | 3 | 3 | 45 | 8 | 13 m/s | 2,8 s |
| 2 | 5 | 4 | 50 | 9 | 14 m/s | 2,6 s |
| 3 | 7 | 5 | 55 | 10 | 14,5 m/s | 2,4 s |
| 4 | 9 | 6 | 60 | 11 | 15 m/s | 2,2 s |
| 5 | 12 | 8 | 60 | 12 | 16 m/s | 2,0 s |

La IA conserva 0,8 s de preparación y 1,4 s de recuperación. La cadencia real incluye variación y el tiempo necesario para recuperar línea de visión. La detección en Arena es de 75 m y el ataque alcanza 32 m para cubrir el techo de vuelo de 15 m. El descanso es de 4 s y recupera 15 de salud, configurable a cero. El cierre de cada oleada limpia los proyectiles enemigos y conserva los cooldowns del jugador. Victoria y derrota detienen apariciones sin detener el tiempo. R y la caída al vacío reinician el encuentro y descartan avisos, enemigos, cadáveres, proyectiles y VFX de la partida anterior.

Los cuerpos conservan físicamente el impulso y la respuesta a las explosiones. Se retiran al asentarse después de 15 s, o antes bajo presión del presupuesto blando de 12 cuerpos. Los cuerpos aún en movimiento tienen prioridad de conservación. La señalización usa VFX existentes y queda abierta al pulido de sonido.

**Validación.** Unity 6000.0.83f1 ejecutó el ciclo completo en Play Mode con temporizadores acelerados y muertes controladas. Se verificaron 36 apariciones, límites por oleada, espera por enemigos pendientes, recuento único de muertes, curación, limpieza de cuerpos, victoria y derrota. Pasaron reinicios durante combate, aparición pendiente, descanso, victoria, derrota y caída al vacío. Se probaron disparos enemigos reales en tierra, cerca del techo, durante ascenso, descenso y vuelo lateral. Las regresiones de EnemyLab, CombatLab, FlightLab y GameplayLab cubrieron los tres hechizos y ragdolls físicos. Queda pendiente una partida manual para evaluar la dificultad, las señales y el audio. POLISH_BACKLOG.md se conserva para la Fase 7.
