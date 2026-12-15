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


## Fase 7A · Fijación y movimiento

Las mejoras se activan en [Lumenari_Arena.unity](../Scenes/Lumenari_Arena.unity). Los laboratorios conservan sus controles de prueba.

- **Clic derecho** fija o libera un Umbra visible. El cristal pequeño del torso se oculta tras obstáculos. La fijación selecciona hasta 25 m y 35° desde el centro de la cámara, se mantiene hasta 32 m y tolera 0,8 s de oclusión. Termina al morir o desaparecer el blanco, al morir el jugador, al reiniciar y al terminar el encuentro.
- **Clic izquierdo / E** conservan Ice Bolt y Glacial Spear. Si hay blanco válido, toman su AimTarget en Release y el proyectil sigue un rumbo recto. Sin blanco, el disparo vuelve al raycast manual. El cuerpo gira en yaw durante el lanzamiento y mantiene el agarre y las capas de animación.
- **Q** requiere Grounded y contacto real al iniciar y antes de emitir. Un rechazo o una cancelación por perder el suelo deja disponible la recarga.
- **Space** conserva despegue y ascenso. Dos pulsaciones independientes en 0,28 s durante Flying activan FastDescent, con velocidad de 18 m/s, aceleración de 35 m/s², control horizontal del 20 % y recuperación de 0,25 s al tocar suelo. El descenso cancela preparaciones y conserva proyectiles emitidos. El impacto reutiliza partículas de hielo sin daño.

`LumenariLockOn` consulta los enemigos vivos del gestor y tiene parámetros de selección y visibilidad editables. La cámara solo aplica una corrección visual amortiguada, con máximos de 16° en yaw y 14° en pitch. La rotación que usa WASD sigue siendo la controlada por el mouse. `LumenariFastDescent` vive en el controlador existente y conserva colisiones mediante CharacterController. La pose de descenso y el aterrizaje siguen siendo provisionales.

**Validación.** Play Mode comprobó prioridad al centro, selección terrestre y aérea, oclusión temporal y prolongada, distancia, muerte, ausencia de selección de cadáveres y reinicio. Ice Bolt tomó la posición actual al liberar, mantuvo su dirección y falló cuando el blanco se apartó. Se verificaron Hover y ascenso con fijación, los rechazos de Nova, el ciclo descenso → Nova → despegue, la cancelación de preparación, la muerte y el reinicio. Son pruebas con entradas simuladas; el ajuste de sensación con controles físicos queda pendiente.

También pasaron las regresiones de Arena (36 apariciones, victoria y derrota), EnemyLab, CombatLab, FlightLab y GameplayLab. CombatLab verificó apuntado manual, bloqueo por paredes y daño único, Spear y esquiva.


## Fase 7B · Animación y capa expresiva

Abre [Lumenari_AnimationPolishLab.unity](../Scenes/Lumenari_AnimationPolishLab.unity). En Play conserva los controles de Arena y permite probar hechizos sin presión de oleadas. En modo edición, el Inspector de `LumenariAnimationPolish` permite seleccionar una acción y recorrer sus poses. Arena usa el mismo controlador nuevo. Los controladores, escenas de prueba y clips previos siguen disponibles.

La copia [Lumenari_AnimationPolish_V1.blend](../Characters/Lumenari/Animations/Polish/Source~/Lumenari_AnimationPolish_V1.blend) contiene 30 Actions, 18 de ellas nuevas o derivadas. Conserva 82 huesos, las cinco acciones originales y los siete ciclos aéreos previos. Los FBX de `Animations/Polish` contienen únicamente animación Generic. Se refinó Idle, Run y los siete ciclos de vuelo. Se añadió un Walk levitado independiente, más Takeoff, FastDescent, Landing, IceBolt, FrostNova, GlacialSpear, GroundDodge y AirDodge.

`AC_Lumenari_AnimationPolish` añade Walk a 2,5 m/s, conserva los ejes de vuelo y cambia las poses de despegue, descenso y aterrizaje según el estado físico. La máscara superior conserva locomoción, agarre y capas existentes. Ice Bolt deriva de Attack, Nova usa expansión radial y Spear una preparación más cerrada. La emisión sigue a cargo del temporizador de combate actual. Las poses no introducen Root Motion. Los clips de combate conservan los huesos auxiliares de la fuente. La capa recibe sus acentos durante el combate mediante offsets, mientras la máscara superior conserva la capa de locomoción.

`LumenariCapeMotion` suma offsets locales posanimación sobre las cinco cadenas de cuatro segmentos entre `cape_01_01` y `cape_05_04`. Aplica velocidad, aceleración, giro, altura, esquiva, emisión y aterrizaje con retraso por segmento. El Inspector expone influencia, arrastre, rigidez, amortiguación, giro, vuelo, verticalidad, ángulo, retraso y fuerza de ataque. Procedural permite ver la pose de Blender sola.

Los ojos conservan UV y atlas originales. Se trasladaron el rectángulo de Attack, el remapeo alfa y su cierre de los fotogramas 61–70. El parpadeo ambiental usa intervalos variables. Vuelo rápido, tres hechizos, daño y muerte tienen expresiones de primera pasada con variantes del atlas. La disolución y otros efectos de nodos quedan pendientes.

Evidencia desde la cámara de gameplay: [giro](AnimationPolishCaptures/01_Turn.png), [avance](AnimationPolishCaptures/02_Forward.png), [lateral](AnimationPolishCaptures/03_Lateral.png), [descenso](AnimationPolishCaptures/04_FastDescent.png), [aterrizaje](AnimationPolishCaptures/05_Landing.png), Nova [anticipación](AnimationPolishCaptures/06a_Nova_Anticipation.png) y [emisión](AnimationPolishCaptures/06b_Nova_Release.png), [Spear](AnimationPolishCaptures/07_Spear.png) y [esquiva aérea](AnimationPolishCaptures/08_AirDodge.png).

**Validación técnica.** Unity 6000.0.83f1 compiló y pasó el laboratorio de animación, la regresión de 7A, las cinco oleadas y los laboratorios anteriores. La pasada dirigida verificó ciclos, Walk levitado por velocidad, capa activa y desactivable, agarre, Air Dodge, estados de despegue/descenso/contacto, poses Nova y Spear, atlas y parpadeo de Attack, y una emisión de gameplay por lanzamiento. Se usaron entradas simuladas. Se revisaron capturas de momentos representativos. Queda pendiente evaluar todas las mezclas y contactos a velocidad real y aprobar la calidad artística.


## 7B-R1 · Capa, brazos en vuelo e Ice Bolt

El archivo editable [Lumenari_AnimationPolish_V2.blend](../Characters/Lumenari/Animations/Polish/Source~/Lumenari_AnimationPolish_V2.blend) conserva las 30 Actions de V1 y agrega cuatro: FlyForward_V2, FlyLeft_V2, FlyRight_V2 e IceBolt_V2. Hover es la referencia. Los FBX anteriores y `AC_Lumenari_AnimationPolish` se conservan como respaldo.

- **Capa.** El sistema toma la velocidad real relativa al aire en los ejes del personaje. El arrastre permanece a velocidad constante, la aceleración y el giro añaden una respuesta transitoria y el retardo crece hacia el faldón. Cada segmento parte de su tangente evaluada y tiene un objetivo mundial propio. Los objetivos de las cinco cadenas comparten el flujo y se ponderan de forma gradual. La corrección limita la inversión de la tela y restringe el avance del faldón durante retroceso. Se aplican offsets en `cape_01_01` a `cape_05_04`; `cape_root`, `mantle`, mangas y báculo conservan su animación.
- **Vuelo.** Se ajustaron curvas de rotación de columna, clavículas, hombros, antebrazos, manos y cabeza. El brazo libre da contrapeso. El báculo mantiene sus curvas relativas a `hand.R`. El blend tree usa la revisión en las tres direcciones modificadas.
- **Ice Bolt.** La Action tiene marcadores PREPARE (1), ANTICIPATION (5), CAST (10), RELEASE (14), RECOIL (17) y RECOVERY (20). La pose de emisión abarca los fotogramas 14–15 para coincidir con la fase normalizada 0,55 del sistema actual. La gema usa la malla y el material existentes en SpellOrigin y se oculta al emitir, cancelar o reiniciar. El único proyectil sigue saliendo del sistema de combate.

En el Inspector de `LumenariCapeMotion`, **Sustained Drag** y **Residual Motion** se pueden alternar por separado. Son editables Wind Drag, Acceleration Influence, Turn Influence, Vertical Influence, Stylized Gravity, Root/Tip Influence, Stiffness, Damping, Segment Delay y Maximum Bend Angle.

**Edición manual.** Abre V2, selecciona `Armature` y elige la Action en Dope Sheet → Action Editor. En Pose Mode ajusta las poses y usa Graph Editor para editar las curvas quaternion con manejadores Bézier. Conserva los marcadores de Ice Bolt y los extremos coincidentes de los ciclos. Exporta cada Action por separado con solo Armature seleccionado y el rango de esa Action a 24 fps. En FBX usa Selected Objects, Armature, Forward −Y, Up Z, Apply Unit Scale, FBX Units Scale, Add Leaf Bones desactivado, Bake Animation a paso 1 y simplificación 0,045, con All Actions y NLA Strips desactivados. Guarda con el mismo nombre en `Animations/Polish` para mantener el enlace en Unity.

**Integración y validación.** Arena y AnimationPolishLab usan `AC_Lumenari_AnimationPolish_R1`. Unity 6000.0.83f1 compiló y pasó las pruebas dirigidas de Play Mode en ambas escenas con entradas simuladas. Se usó una réplica temporal porque el Editor del proyecto seguía abierto. Las pruebas midieron arrastre lateral sostenido, inversión, frenado, retorno al reposo, avance, retroceso y descenso. También verificaron ascenso, agarre del báculo, gema de carga, emisión única en movimiento, cancelación por esquiva, apuntado al objetivo actualizado en Release, trayectoria recta y reinicio. La medición de la capa aproxima el extremo a partir de los huesos centrales, sin medir vértices.

**Evidencia.** [Vuelo y capa](AnimationR1Captures/Flight_Cape_R1.png) muestra Hover, derecha, izquierda, avance, ascenso y descenso. [Ice Bolt](AnimationR1Captures/IceBolt_R1_Beats.png) muestra seis momentos del lanzamiento con la cámara de gameplay en tres cuartos. Se revisaron ambos contactos de poses. La evaluación continua a velocidad normal, incluyendo el arrastre durante ascenso y la exageración durante FastDescent, y la aprobación artística quedan pendientes. Frost Nova y Glacial Spear quedan registrados para R2.


## 7B-R2A · Fast Flight, giros y apuntado visual

[Lumenari_AnimationPolish_V3.blend](../Characters/Lumenari/Animations/Polish/Source~/Lumenari_AnimationPolish_V3.blend) contiene las 34 Actions de V2 y tres nuevas. FastFlight_V3 compacta pelvis, columna, hombros, brazos y piernas, orienta la cabeza y alinea el báculo mediante su mano original. TurnLeft_V3 y TurnRight_V3 tienen anticipación superior, dos pasos con flexión real de rodilla y recuperación. Las curvas y marcadores son editables en Pose Mode y Dope Sheet → Action Editor. Para retocar, selecciona Armature, elige la Action de V3 y ajusta los fotogramas marcados en Pose Mode o Graph Editor. La exportación usa el procedimiento FBX de R1. Fast Flight es cíclico; los giros duran 16 fotogramas a 24 fps y son de una sola reproducción.

La mezcla FastFlightBlend responde al desplazamiento real con Shift en Flying y reduce el banking cuando entra la pose compacta. El componente Motion Review expone duración de entrada y salida, umbral de velocidad, inclinación máxima, influencia direccional, umbral de giro y límite de corrección de apuntado. La cámara y el collider quedan verticalmente independientes. La capa conserva el componente y los valores de R1.

Ice Bolt V2 conserva sus curvas, máscara y momento de emisión. El torso orienta la pose cerca de Release hacia el mismo punto que usa el proyectil, manual o Lock-on. La corrección se limita y se aplica antes de la emisión, conservando la mano y el báculo como cadena. En tierra el reposo sigue la cámara y los giros grandes accionan los pasos. El desplazamiento terrestre provisional aún mira hacia la dirección de marcha, porque los ciclos disponibles son frontales. La orientación terrestre hacia cámara durante pasos laterales y retroceso queda ligada a los clips de R2B.

**Validación técnica.** Unity 6000.0.83f1 compiló y pasó las pruebas dirigidas en AnimationPolishLab y Arena, ejecutadas en Play Mode por lotes sobre el proyecto original con entradas simuladas. Se probaron ambos giros sin desplazamiento, Shift en Hover, transición entre vuelo normal y rápido, ascenso diagonal, colisión, arrastre sostenido de la capa durante Fast Flight, agarre del báculo, apuntado arriba, abajo y lateral, emisión única, Lock-on al emitir, trayectoria recta y reinicio. La lectura de la capa se tomó en los huesos centrales. Queda pendiente la revisión artística a velocidad normal, incluido el apoyo de los pies durante todo el giro. [Comparación de vuelo y poses](AnimationR2ACaptures/DirectedPoses_R2A.png).


## 7B-R2B.1 · Frost Nova V2

El usuario aprobó R2A. [Blender V4](../Characters/Lumenari/Animations/Polish/Source~/Lumenari_AnimationPolish_V4.blend) conserva las 37 Actions de V3 y agrega `AN_Lumenari_FrostNova_V2`. Los marcadores son READY (1), GRIP (6), ANTICIPATION (13), CHARGE (17), IMPACT (23), ABSORPTION (25) y RECOVERY (33). La Action termina en 41. En el impacto, la compresión de pelvis y rodillas acompaña el báculo. Las cinco cadenas de capa tienen acentos propios con mayor amplitud hacia el faldón. El sistema procedural conserva su código y ajustes.

**Edición en Blender.** Selecciona Armature, abre Dope Sheet → Action Editor y elige `AN_Lumenari_FrostNova_V2`. En Pose Mode, posa el cuerpo y la mano derecha. El vacío `Nova_SecondaryGrip` está emparentado al hueso `staff` y define el agarre de la mano izquierda. Ajusta su transformación local para desplazar el agarre sobre el asta. En Constraints, `forearm.L` tiene el IK de dos huesos y `hand.L` copia la orientación del objetivo. Edita sus curvas Influence para controlar la toma y la suelta. Al revisar otras Actions en V4, usa influencia cero en ambas restricciones, o abre V3. Exporta solo Armature de 1 a 41 a 24 fps con el perfil de R1, Bake Animation activado, paso 1 y simplificación 0,02. El vacío queda en Blender y el FBX hornea el resultado.

**Integración.** AnimationPolishLab y Arena usan una copia del controlador de R2A con una capa de cuerpo completo exclusiva de Frost Nova. El Animator toma la fase del reloj existente de combate y planta el báculo en 0,55, con 0,45 s de preparación y 0,14 s de recuperación. La expresión de concentración utiliza la celda 10 durante el hechizo y vuelve al comportamiento neutral existente. Puede compararse en el laboratorio asignando temporalmente el controlador R2A al Animator. Los otros hechizos, movilidad, máscara superior, capa procedural y opciones de balance conservan su configuración.

**Validación.** Unity 6000.0.83f1 compiló y pasó la prueba dirigida en Play Mode sobre AnimationPolishLab del proyecto original. En el frame real de la emisión, la base del asta se midió a 1 cm del plano del laboratorio. Se verificaron emisión única, daño y radio originales, impulso de Ragdoll, reproducción al 50 %, cancelación al perder contacto, rechazo en vuelo y descenso rápido, aterrizaje → Nova → despegue, recuperación y reinicio. El contacto se midió en suelo plano, con entradas simuladas. La [hoja de contacto](AnimationNovaCaptures/FrostNova_SevenPoses.png) contiene siete poses laterales y una vista de impacto desde la cámara de gameplay. Pendiente la aprobación artística y revisar el apoyo del báculo en pendientes o desniveles.


## 7B-R2B.1 · Rig y blocking de Frost Nova V3

Frost Nova V2 fue **rechazada artísticamente**. [V5](../Characters/Lumenari/Animations/Polish/Source~/Lumenari_AnimationPolish_V5.blend) abre en Pose Mode, escena Frost Nova | Blocking, sobre CHARGE. Conserva la escena UE5 Export y las 38 Actions previas. La Action nueva `AN_Lumenari_FrostNova_V3_Blocking` contiene solo nueve poses marcadas con curvas Constant. La armature Nova Controls tiene 21 huesos no deformantes organizados en colecciones de color. Controla una copia de visualización de los 82 huesos originales y usa las mismas mallas, pesos, jerarquía y rest pose. La escena fuente conserva las restricciones de V4.

**Agarre.** El báculo original cuelga de `hand.R`. En la escena de blocking, `CTRL_Staff` conduce dos puntos de agarre por delante del pecho. Ambos brazos usan cadenas IK de dos huesos, polos calibrados para sus ejes y orientación de muñeca independiente. El báculo sigue dependiendo de `hand.R`; el control no depende del báculo deformado. Un driver mezcla el objetivo izquierdo entre mano libre y agarre. Las manos carecen de controles articulados de dedos en el rig fuente.

**Ropa.** La túnica larga y el tabardo dependen de `chest`, `pelvis` y ambos `thigh`; las rodillas avanzaban más que esa tela durante la flexión profunda. El blocking corrige el planteamiento con un apoyo más ancho y poca flexión. Los controles de manga actúan sobre auxiliares existentes y los de capa sobre el manto y las cinco cadenas. Revisé las superficies de las nueve poses en tres cuartos y cuatro en perfil. Tras reducir la flexión desapareció el cruce visible de rodilla en las vistas de impacto. Los contactos finos de las palmas, la unión manga/cuello al elevar y el comportamiento entre poses siguen pendientes de revisión.

**Edición manual.** En Dope Sheet → Action Editor, elige Frost Nova V3 Blocking en Nova Controls y salta al marcador. Mueve `CTRL_Staff` con G/R. Edita `Grip L` en las propiedades personalizadas del hueso activo (0 libre, 1 sujeta). Ajusta el encaje de ambas muñecas con `GRIP_Right` y `GRIP_Left`, y la mano libre con `CTRL_Hand_IK_L`. Los dos `CTRL_ElbowPole` cambian la dirección de los codos. Para la túnica, ajusta pelvis, controles de pie y polos de rodilla. Para mangas y capa, usa la colección Cloth. Inserta Location/Rotation con I y añade clave a Grip L directamente en su campo. Mantén Constant en Graph Editor hasta aprobar el blocking. Para volver a una Action anterior, cambia de escena a UE5 Export y elige su Action en Armature.

**Validación.** Reabrí V5 y verifiqué los agarres, la manipulación y giro del báculo, el cambio del polo, la suelta izquierda y la respuesta de torso y capa. [Nueve poses](AnimationNovaBlocking/FrostNova_V3_Blocking.png) y [perfiles críticos](AnimationNovaBlocking/FrostNova_V3_Side.png) se generaron en Blender con la geometría de producción visible y sin efectos. El asta alcanza el plano en IMPACT y ABSORPTION. El Windup actual sigue en 0,45 s. Propuesta para revisión posterior: 0,72 s, con unos 0,17 s dedicados a CHARGE. Esta revisión termina en blocking. Unity continúa con V2.


## 7B-R2B.1 · Frost Nova V3 final

[Blender V6](../Characters/Lumenari/Animations/Polish/Source~/Lumenari_AnimationPolish_V6.blend) incorpora `AN_Lumenari_FrostNova_V3` y conserva el Blocking V5 como Action separada. La muñeca izquierda se orientó y acercó al asta. El objetivo libre coincide con el del agarre al entrar y salir del espacio del báculo. Grip L llega a 1 en GRIP, queda fijo durante el impacto y se libera entre los fotogramas 32 y 33. El agarre principal conserva su control y offset originales.

El arco de `CTRL_Staff` se abre por delante de la capucha con desgloses durante golpe, contacto y salida. El marcador IMPACT pasa del 22 en V5 al 23 en V6. En el rango 1–41 representa la fase 0,55 que utiliza el Animator. La espera de carga abarca desde 14 hasta 19, unos 0,16 s con el Windup de 0,72 s. El último tramo del golpe, del 20 al 23, ocupa unos 0,10 s. Se conservaron los acentos de hombros, mangas y capa. Las curvas de transformación usan Bézier con manejadores Auto Clamped y la propiedad de agarre usa tramos lineales con mesetas.

**Edición.** Abre V6 en la escena de Blocking y elige la Action final en Nova Controls. En Pose Mode, edita Location/Rotation de `GRIP_Left` en sus claves 1 y 41 para mantener el mismo offset de muñeca durante el hechizo. Cambia `Grip L` en las propiedades personalizadas de `CTRL_Staff`. Al mover las claves de la suelta, vuelve a igualar `CTRL_Hand_IK_L` con `GRIP_Left` en el punto de cambio. Usa `CTRL_ElbowPole_L/R` para ajustar el codo. Edita la trayectoria de `CTRL_Staff` en Graph Editor y vuelve a comprobar el área de capucha durante el arco. `export_nova_v3.py` hornea exclusivamente este resultado a 24 fps sobre una copia temporal de los 82 huesos. Usa la escala 0,01 de UE5 Export, perfil Generic, eje Forward −Y / Up Z y bake a paso 1 sin leaf bones. V6 conserva los controles y las curvas editables.

**Validación.** El barrido de malla del báculo completo contra la cabeza evaluó 161 muestras a cuartos de fotograma sin intersecciones. Se revisaron secuencias renderizadas de frente, perfil y tres cuartos. El modelo conserva contactos de solape preexistentes entre ropa y piernas. En las vistas revisadas no se apreció el cruce grave de las rodillas que motivó la revisión. La [comparación V5/V6](AnimationNovaFinal/FrostNova_V3_Trajectory.png) muestra agarre e impacto. La [previsualización MP4](AnimationNovaFinal/FrostNova_V3_Preview.mp4) incluye tres cuartos a velocidad de gameplay y frente/perfil al 50 %.

**Unity.** AnimationPolishLab y Arena comparten el controlador Nova. Solo se sustituyó la Motion de PlantStaff y se cambió el Windup de Frost Nova de 0,45 a 0,72 s. El reloj existente emite una sola vez. Unity 6000.0.83f1 compiló y pasó la prueba dirigida en Play Mode sobre una copia temporal porque el Editor original tenía el proyecto bloqueado. La prueba en AnimationPolishLab verificó agarre horneado, emisión a fase 0,55 con el asta a 1 cm del suelo, recuperación, cancelación, restricción terrestre, descenso/Nova/despegue, reinicio, radio, daño e impulso de Ragdoll. Se comprobó el vínculo del mismo controlador en Arena. Queda pendiente la aprobación del usuario y la lectura del contacto en desniveles.


## 7B-R2B.2 · Glacial Spear Blocking

El usuario aceptó Frost Nova V3 como base artística. [Blender V7](../Characters/Lumenari/Animations/Polish/Source~/Lumenari_AnimationPolish_V7.blend) abre en Pose Mode sobre CHARGE con `AN_Lumenari_GlacialSpear_V2_Blocking` activa en Nova Controls. Las 40 Actions de V6 se conservan. La revisión usa el mismo rig, IK, polos, Custom Shapes y puntos de agarre. Las claves de la mano izquierda y Grip L son propias de esta Action. El agarre derecho conserva el offset original. Para editar, selecciona un marcador, usa `CTRL_Staff`, `GRIP_Left` y `CTRL_ElbowPole_L/R`, y guarda claves de transformación con interpolación Constant.

**Poses y timing.** READY 1, GRIP 5, ANTICIPATION 8, AIM 12, CHARGE 16, RELEASE 20, RECOIL 21, ABSORPTION 22 y RECOVERY 24. El báculo apunta desde el lado derecho, con el extremo posterior fuera del torso y de la capa seleccionada. El impulso va hacia delante en Release. Recoil devuelve torso y hombros hacia atrás, con respuesta opuesta del extremo de la capa. El Windup existente de 0,80 s se conserva. A 24 fps, CHARGE reserva aproximadamente 0,17 s antes de RELEASE. En una integración futura, remapear RELEASE al reloj de emisión y ajustar el final a los 0,14 s de recuperación funcional. Comprobar que el eje visual del báculo coincida con el apuntado sin alterar la trayectoria del proyectil.

**Tierra y aire.** Mantener la misma capa superior de poses, incluido el agarre, sobre apoyo terrestre en tierra y locomoción inferior de Hover o vuelo en el aire. Se probaron dos composiciones temporales en Blender con piernas de Hover y Fly Forward, sin crear otra Action. Para el Spline, revisar si basta un pequeño ajuste del contrapeso en RECOIL y ABSORPTION en el aire. Las muestras todavía no reproducen el banking dinámico de Unity ni validan mezclas de locomoción.

**Validación.** En las nueve poses se verificó la coincidencia de las muñecas con sus objetivos IK y se comprobó la malla del báculo contra cabeza, túnica, tabardo y capa. Se inspeccionaron las superficies renderizadas, incluida la ropa. Quedan para la revisión del usuario los contactos finos de las palmas, la lectura de mangas y rodillas durante los futuros intervalos interpolados y la intensidad de RECOIL. [Nueve poses](AnimationSpearBlocking/GlacialSpear_Blocking.png), [perfiles y pruebas de aire](AnimationSpearBlocking/GlacialSpear_SideAndAir.png) y [previsualización escalonada](AnimationSpearBlocking/GlacialSpear_Blocking.mp4).


## 7B-R2B.2 · Glacial Spear V2 final

[V8](../Characters/Lumenari/Animations/Polish/Source~/Lumenari_AnimationPolish_V8.blend) conserva todas las Actions de V7 y suma `AN_Lumenari_GlacialSpear_V2`. Mantiene las nueve poses aprobadas y agrega desgloses de hombros, báculo, cabeza, mangas y faldón. RELEASE pasa al fotograma 23 del rango 1–41, equivalente a la fase 0,55 del Animator. La concentración dura unos 0,18 s dentro del Windup original de 0,80 s. El torso inicia el golpe, el báculo retrocede en un tramo más corto y el faldón conserva movimiento después de la reacción de hombros. La mano izquierda queda en el espacio del báculo durante la carga, emisión y retroceso y sale en RETURN_LEFT. Las curvas Bézier usan manejadores limitados; el cambio de Grip L tiene tramos lineales.

**Edición.** En V8, selecciona Nova Controls y la Action Glacial Spear V2 en Dope Sheet → Action Editor. Edita `GRIP_Left` para el offset de muñeca, `Grip L` para la sujeción, `CTRL_ElbowPole_L/R` para orientar codos y `CTRL_Staff` para el arco. Iguala `CTRL_Hand_IK_L` con `GRIP_Left` en los fotogramas de cambio de espacio. Ajusta el retroceso desde `CTRL_Chest`, hombros y los dos controles de capa. Exporta con `export_spear_v2.py`, que hornea solo los 82 huesos originales de una copia temporal, a 24 fps y escala 0,01. V8 conserva IK y F-Curves.

**Integración.** El controlador de AnimationPolishLab y Arena toma la pose superior desde una capa Generic que incluye torso, ambos brazos, mangas y capa. La segunda capa añade pelvis y apoyo cuando hay contacto terrestre. En aire, Hover y vuelo conservan las piernas, con un acento de retroceso aplicado al torso. El apuntado gira el torso y ambas manos juntas, con un límite de 67° respecto a la pose evaluada. Los ángulos extremos pueden dejar diferencia visual. El lanzamiento conserva el punto de origen y la dirección calculada por el reloj de combate.

**Blender.** Se comprobó la geometría en frente, perfil y tres cuartos. El barrido de 161 muestras no detectó cruces del báculo con cabeza, túnica, tabardo ni capa. [Previsualización](AnimationSpearFinal/GlacialSpear_V2_Preview.mp4) con tres cuartos al ritmo de gameplay y frente/perfil al 50 %.

**Unity.** Unity 6000.0.83f1 compiló y pasó dos pruebas dirigidas de Play Mode, en AnimationPolishLab y Arena, ejecutadas por lotes sobre el proyecto original. Se usaron entradas simuladas. Se verificaron tierra, Hover y vuelo en avance, apuntado horizontal, elevado y hacia abajo en diagonal, apoyos en tierra, agarre horneado, emisión única a 0,80 s, recuperación, cancelación por esquiva, Lock-on al emitir, trayectoria recta después del lanzamiento y reinicio. La pose y la precisión en ángulos extremos quedan para revisión artística.


## 7C.1 · Ice Bolt VFX

Tres prefabs nativos en `VFX/Prefabs`. **Charge V2** usa la fase existente de Windup para formar el cristal y concentra motas hacia SpellOrigin. Release oculta la gema de carga y crea un solo proyectil. **Travel V2** reúne gema facetada, destello de salida, corona discreta, estela afilada, vapor mundial y fragmentos. **Impact V2** separa destello, fragmentos, onda orientada a la normal, vapor y motas residuales. El vapor y la estela del proyectil terminan en el contenedor existente de efectos temporales, que también limpia el reinicio. Los recursos originales quedan como respaldo.

**Edición.** En VFXLab o Arena, selecciona el jugador y activa o desactiva **Use Layered Effects** en Ice Bolt Vfx para comparar versiones antes de lanzar. Abre los prefabs por separado para habilitar cada capa. Edita **Main/Emission** y sus ráfagas, **Size/Color over Lifetime**, **Noise**, **Velocity** o **Rotation over Lifetime** según el sistema. En EnergyTrail ajusta **Time**, **Width** y **Gradient**. Los materiales reutilizan FrostShard y añaden facetas controladas, máscaras de energía aditiva y vapor alfa. Ajusta Tint, Intensity, Opacity, Dissolve, Noise y Soft Edges en los materiales de `VFX/Materials`; el material de cristal tiene controles de luz, sombra, emisión y Fresnel/rim. Las seis máscaras de 128² tienen fuente editable en `VFX/Textures/Source~/ice_masks.py`. Se reutiliza el mesh `FrostShard.asset` para gema y fragmentos.

La jerarquía de valores toma como referencia la claridad del juego descrita en los [recursos metodológicos de Riot Games](https://www.riotgames.com/es/artedu/visual-effects). VFXLab conserva locomoción/animación de la Arena y añade tres blancos bajo iluminación existente.

**Validación.** Unity 6000.0.83f1 compiló y pasó Play Mode dirigido en VFXLab y Arena sobre el proyecto original. Con entradas simuladas se comprobó formación y desactivación en Release, impacto en blanco y pared, disparo consecutivo, Hover, vuelo rápido, Lock-on, trayectoria recta, daño original, cancelación, caducidad de residuos y reinicio. Se midieron 33 partículas activas como máximo en la secuencia aislada de un disparo. Se revisó el encuadre de gameplay y la transparencia visual. El overdraw y el coste GPU siguen pendientes de medición en hardware objetivo. [Previsualización a velocidad normal y reducida](IceBoltVfxPreview/IceBolt_V2_Gameplay.mp4). Pendiente la revisión artística del usuario.


## 7C.2 · Glacial Spear Frozen Energy Beam

**A · Fuente y haz.** En `LumenariVacio1_Retopologia.blend`, escena Attack · Rayo glacial, se localizaron núcleo y envoltura de 196 vértices, siete filamentos de 64 vértices y sus Actions a 24 fps. El efecto emerge entre 63 y 66, se mantiene y se apaga aproximadamente en 93. La envoltura combina Noise, Layer Weight, transparencia y emisión, mientras el núcleo usa emisión directa. Se extrajeron copias normalizadas de esas mallas. El shader URP recrea flujo, borde cian y núcleo claro. La descarga en Unity viaja a 18 m/s sobre la distancia recorrida por el proyectil y apaga el haz al detectar el impacto. El láser sostenido del original necesitaría una mecánica futura autorizada. La carga reutiliza las máscaras de Ice Bolt y el Windup de 0,80 s.

**B/C · Impacto y kit.** Se preparó el shader Cryo Crystal con facetas, profundidad, vetas y disolución, un kit Blender editable de seis variantes y componentes para humo oscuro, descargas cian, niebla disociada y aparición anclada mediante rayos contra la superficie ya alcanzada.

**D · Audio.** Se generaron seis WAV mono de 48 kHz desde síntesis local editable. Se configurarán con fuentes 3D ligadas a carga, emisión, viaje, impacto, surgimiento y disipación.

**E · Integración.** [VFXLab](../Scenes/Lumenari_VFXLab.unity) y Arena comparten tres prefabs editables: `VFX_GlacialSpear_Charge_V2`, `VFX_GlacialSpear_Beam_V2` y `VFX_GlacialSpear_Impact_V2`. En el componente Glacial Spear Vfx del jugador, desactiva **Use Frozen Beam** antes de lanzar para volver a la presentación original. La formación terrestre usa nueve pilares mayores y doce secundarios, con dos acentos de unos 5,5 m. En pared se reduce a un máximo de ocho anclajes. Los impactos contra actores usan solo humo, descargas, fragmentos y niebla. Los colliders y los impulsos del proyectil conservan el comportamiento anterior.

**Edición manual.** En Charge modifica los módulos Radial Velocity, Emission y Size del núcleo, motas, cristales y anillos. En Beam cambia el espesor, longitud máxima y curva del cuerpo en Glacial Spear Beam Vfx. En Frozen Beam cambia Tint, Pulse, Speed y Fresnel. En Impact habilita o deshabilita GameObjects para cada capa. Edita explosión, niebla y disipación en los módulos de partículas. Cambia escala, distribución y variantes de pilares en Giant Ice Pillars / Secondary Crystals. Glacial Spear Impact Vfx expone retraso, curva, escalonado, disolución y duración. El [kit Blender](../VFX/GlacialSpear/Source~/Lumenari_CryoPillarKit.blend) contiene seis geometrías facetadas y las mallas normalizadas del rayo. Las máscaras reutilizadas tienen su fuente en Ice Bolt. Para audio, cada nodo SFX tiene clip WAV, ganancia, espacialización, rango, rolloff y prioridad editables en AudioSource. Glacial Spear Timed Audio controla variación de pitch y retardo. [Fuente de síntesis](../VFX/GlacialSpear/Source~/spear_audio.py).

**Pruebas.** Unity 6000.0.83f1 compiló y pasó Play Mode dirigido en VFXLab y Arena sobre el proyecto original. En el disparo registrado, la emisión fue a 0,800 s y el impacto a 0,983 s. Se comprobó una emisión, alcance visual limitado a la distancia recorrida, trayectoria recta, Lock-on que toma la orientación al emitir, apuntado a suelo/pared/objetivo aéreo, daño y Ragdoll, cancelación, anclajes sin colliders, crecimiento/disolución, limpieza y reinicio. Pico del disparo aislado: 61 partículas y 69 transforms activos de VFX, incluidos hasta 21 cristales anclados. Falta medir el overdraw y coste GPU en hardware objetivo. Los seis WAV tienen picos entre −16,1 y −3,1 dBFS, sin clipping en los archivos. Se comprobó la creación y limpieza de las fuentes; queda pendiente la escucha espacial en juego. La [previsualización](GlacialSpearVfxPreview/GlacialSpear_FrozenBeam_Gameplay.mp4) combina la cámara de Unity a velocidad normal y reducida con una mezcla de referencia de los WAV sincronizada a los eventos medidos. Pendiente de revisión artística.


## 7C.2-R1 · Cryogenic Impact V3

**A · Carga y haz.** V3 conserva las mallas originales de núcleo, envoltura y filamentos. Añade cizalla UV, cintas editables, bordes irregulares y relámpagos ramificados de núcleo blanco y halo cian. La carga crece en intensidad, gana descargas al final y añade luz localizada. Release incluye destello propio en el socket, fragmentos y luz breve.

**B · Detonación.** Cryo Vortex combina núcleo, envoltura, cintas contrarrotantes, anillo, partículas entrantes y luz. El reloj visual separa el contacto en suelo, la contracción y la detonación prevista a 0,45 s. Humo oscuro orgánico con feather de profundidad, humo cian interior, dos ondas en el plano de impacto y una estela de vapor.

**C · Hielo y suelo.** Siete fracturas irregulares ramificadas ajustan sus vértices a la superficie impactada y se revelan radialmente. Los cristales V3 mantienen el kit base con material facetado y pulido variable. Arranque de la propagación a +0,04 s de Detonation y de la formación a +0,07 s. V3 conserva la política de pared y aire de V2. El Blender V3 mantiene el kit y añade las cintas y fracturas.

**D · Integración.** Se añadieron pulsos de luz sin sombras, acento localizado sobre el Lumenari y recoil de capa por dirección del disparo. Las capas reutilizan los WAV del hechizo. Se exponen Released, ImpactContact, Detonation e IceEruption para una futura integración de Game Feel.

**Edición.** En VFXLab o Arena, el componente Glacial Spear Vfx permite alternar Use Cinematic V3 antes del siguiente lanzamiento. Use Frozen Beam permite volver además al aspecto provisional anterior a V2. Los prefabs V2 quedan disponibles. En Charge/Beam V3 se ajustan descargas, materiales de cizalla, pulsos de luz y Release Burst. En Cryo Vortex V3 se editan Compression, Spin Speed, cintas, núcleo y audio de tensión. En Impact V3, Cryo Impact Sequence controla los tiempos de suelo, pared y aire. Ground Fracture controla expansión y fade. Cada Light Pulse controla intensidad, radio y curva. En Cape Motion se editan Spear Recoil Strength, Duration y Damping. El aporte se suma al sistema posanimación existente. El ajuste localizado de emisión del personaje conserva el resto del bloque de propiedades del material.

[Kit Blender V3](../VFX/GlacialSpear/Source~/Lumenari_CryoPillarKit_V3.blend) y scripts fuente en Source~. Las tres máscaras de humo, destello y onda se conservan como texturas de 192². Los cristales se renderizan opacos con recorte en disolución. Se usa profundidad de cámara para suavizar el humo en el perfil Desktop. La iluminación no cambia los parámetros globales de la escena. Los sonidos de contacto, tensión, detonación, erupción y residual reutilizan los WAV de V2, con configuraciones separadas. Los eventos Released, ImpactContact, Detonation e IceEruption quedan disponibles para Game Feel.

**Pruebas.** VFXLab y Arena pasaron Play Mode dirigido con entradas simuladas en Unity 6000.0.83f1 sobre una réplica temporal, porque el Editor original tenía bloqueado el proyecto. Integré los prefabs serializados y referencias de ambas escenas en el original. La captura registró Release a 0,800 s, contacto a 0,983 s, detonación a 1,433 s y erupción a 1,500 s. Se comprobaron secuencia, ápice de luces, grietas, reacción procedural de capa, emisión única, impacto, daño único, Lock-on, trayectoria, colisiones, paredes, blanco aéreo, cancelación, Ragdoll y limpieza de VFX/audio al reiniciar. Pico del disparo aislado: 58 partículas y 133 transforms activos, incluidas las ramas de rayos y hasta 21 cristales. El coste GPU y el overdraw se mantienen pendientes de perfilado en hardware objetivo.

**Evidencia.** [Vídeo a velocidad normal y reducida](GlacialSpearCinematicPreview/GlacialSpear_V3_CinematicImpact.mp4), con una mezcla de referencia de WAV sincronizada al ensayo normal. Capturas de [Charge](GlacialSpearCinematicPreview/01_Charge.png), [Beam](GlacialSpearCinematicPreview/02_Beam.png), [Detonation](GlacialSpearCinematicPreview/03_Detonation.png) y [Ice Eruption](GlacialSpearCinematicPreview/04_Ice_Eruption.png). Se revisaron las capturas desde gameplay. Quedan para revisión artística la densidad del humo y el encuadre de las puntas a distancias cortas. El daño se aplica al contacto y puede preceder al flash y al surgimiento. La escucha espacial sigue pendiente.


## 7C.2-R2A · Visual Development aislado

**A · Hielo.** La revisión de V3 muestra bandas de brillo repetidas, facetas de tamaño parecido y escasa separación entre fractura, escarcha y color profundo. Se guardaron tres siluetas nuevas en Blender, tres mapas fuente con funciones separadas y un shader URP con dos capas de fractura desplazadas, microdetalle normal, escarcha selectiva y reflejos. La profundidad es una aproximación opaca; el material conserva una salida de disolución para iteraciones futuras.

**B · Electricidad.** Tres familias editables de trazos, geometría con un tronco y ramas terminadas en punta, máscara transversal que separa blanco, cian y azul, y pulsos con semilla repetible. El estudio utiliza sustitución de siluetas y variación de intensidad y ancho.

**C · Energía.** Tres geometrías de estudio con huecos reales, cuatro máscaras que dibujan el contorno y la jerarquía del trazo, y un shader con flujo longitudinal y distorsión limitada. La esfera se construye con cintas curvas separadas.

**D · Humo.** Dos atlas 4×4 de 512 px generan evolución coherente de densidad, cavidades iluminadas y remolinos. Los modelos fuente describen masas que crecen y se desplazan, sin simulación volumétrica de runtime. El shader interpola fotogramas y suaviza la intersección con la profundidad en Desktop.

**E · Laboratorio.** Se creó Lumenari_VFXVisualDevelopment con cuatro estaciones y siete prefabs editables. Se revisaron las capturas y fotogramas del vídeo de Glacial Spear V3: el haz y el vórtice comprimían valores hacia un bloque brillante, la electricidad presentaba aristas anchas y el humo aportaba una silueta tenue alrededor de pilares muy saturados. La hoja compara V3 y estudios bajo las mismas condiciones, con el mismo glaciar a ambos lados y Bloom apagado. Los estudios de electricidad y energía también se capturaron con Bloom moderado. No se localizaron imágenes de usuario adicionales para esta pasada; se usó su descripción artística.

**Validación.** Unity 6000.0.83f1 compiló y pasó la prueba URP aislada en Play Mode en una réplica temporal porque el Editor original tenía abierto el proyecto. Se renderizaron 232 fotogramas. Se comprobaron los shaders, tres controles de disolución, pulsos, Particle Systems, texturas y siete prefabs. Verifiqué la hoja de comparación de las cuatro estaciones. La energía conserva un perfil delgado en vista rasante y la profundidad del hielo es aproximada. El coste GPU y la lectura desde la futura cámara de gameplay quedan pendientes. Arena y VFXLab se compararon contra la copia y conservan sus archivos.

[Guía, fuentes y evidencias](../VFX/VisualDevelopment/Documentation/EDICION.md). Detenido en desarrollo visual, a la espera de aprobación para integrar recursos en hechizos.

## 7C.2-R2A.1 · Movimiento eléctrico y humo volumétrico

**A · Electricidad.** Las tres familias V1 conservan su geometría, color, núcleo y halo en una revisión V2. Las UV longitudinales miden el arco acumulado. El canal revela su punta, alimenta cada rama en su unión y pasa por pico, retorno opcional y extinción. En la primera pasada URP se observó revelación parcial a 30 FPS y 25 % de velocidad.

**B · Humo.** Dos dominios editables de Blender 4.5.3 LTS simulan una expansión de humo oscuro y un vapor frío separado. Las densidades OpenVDB se proyectan con una cámara fija en dos atlas RGBA de 8×8 a 1792². Se comparó el sombreado dedicado contra URP Particles Lit usando el mismo bake. La toma cenital de la primera pasada delató algunos bordes rectos; la segunda pasada suaviza densidad cerca de los límites del dominio y reduce el aporte cian.

**C · Entrega y validación.** Lumenari_VFXVisualDevelopment compara ambas generaciones en las estaciones 2 y 4 y conserva los controles 1–4, flechas, L y B. Unity 6000.0.83f1 (URP/D3D11) pasó la prueba aislada en Play Mode en una copia temporal del proyecto y renderizó 321 fotogramas entre propagación normal y al 25 %, humo frontal, lateral, vista alta y Particles Lit. El pico observado fue de 16 partículas con la referencia anterior visible. Revisé las capturas. El nuevo humo muestra evolución interna y disipación, con una base más plana vista desde arriba por la proyección en tarjetas. Se mantiene el shader dedicado para controlar el cian localizado y Particles Lit como comparación. Quedan pendientes aprobación artística, lectura desde gameplay, overdraw y coste GPU.

[Vídeo de 9,4 s](../VFX/VisualDevelopment/Documentation/VD_Electricidad_y_Humo_V2.mp4) · [Comparación](../VFX/VisualDevelopment/Documentation/VD_Electricidad_y_Humo_V2.png) · [Guía de edición](../VFX/VisualDevelopment/Documentation/EDICION.md)

## 7C.2-R2A.2 · Humo de explosión

**A · Diagnóstico.** Revisé el fotograma 20 de la caché V2 en un render nativo de Cycles y comparé la proyección del atlas con las capturas de la partícula Particles Lit y del sistema en URP. El render nativo ya muestra un lóbulo pequeño con un ascenso diagonal dominante, una base recta y poca separación de masas. La proyección y el material V2 reducen aún más el contraste: el atlas sustituye las sombras volumétricas por un gradiente local y Unity aplica una contribución cian amplia. La importación lineal y el alfa recto son coherentes con el shader. La revisión cambia la emisión, el sombreado y la composición.

**B–D · Simulación y atlas.** Dos dominios V3 editables en Blender 4.5.3 LTS. La prueba a 64 divisiones sirvió para revisar la forma antes del bake final a 96 (humo) y 80 (vapor). El humo combina siete pulsos orientados, suelo de colisión, turbulencia amortiguada y una masa dominante. El vapor utiliza cuatro pulsos de menor flotabilidad, una cámara elevada y una proyección que ayuda a leer su altura. Revisé seis fases del humo en Cycles, además de vistas oblicuas y del vapor. La simulación final ganó forma y contraste respecto a V2, con menor detalle en la disipación tardía. Exporté dos mapas lineales por familia a 1920², 6×6, 320 px por celda, frente a 224 en V2. El máximo por celda gana definición sin atlas de 4096².

**E–H · Unity y validación.** URP y Shader Graph 17.0.4 incluyen el subtarget Six Way. Visual Effect Graph no figura entre las dependencias. Probé la contribución directa del shader nativo de URP y una partícula Particles Lit con la misma proyección y cobertura. Elegí el shader localizado para controlar el alfa, la interpolación de fotogramas y la luz cian en el Particle System existente. Las seis direcciones mostraron inversión lateral, relleno cenital y contraluz diferente. En la estación 4, el humo V3 utiliza núcleo, lóbulos, expansión baja y residuo. El vapor V3 distribuye tres capas a alturas escalonadas. Quedan disponibles las referencias V2.

**Pruebas.** Unity 6000.0.83f1 y URP/D3D11, Play Mode dirigido en la copia temporal del proyecto. Se renderizaron 396 fotogramas de movimiento y 10 comparaciones estáticas. El pico V3 observado fue de 6 partículas de humo y 4 de vapor. Usa tres materiales y cuatro atlas RGBA32 de 1920², ~56,25 MiB sin mipmaps. La referencia de una celda añade ~0,39 MiB para la prueba. Cada fragmento transparente interpola cuatro lecturas de atlas y usa una lectura de profundidad cuando está activo el suavizado de contacto. Lóbulos y núcleo pueden superponerse. Queda pendiente medir GPU y overdraw. Al revisar los resultados, los bordes rectos de la primera proyección se redujeron con un desvanecimiento suave. La fase de expansión densa funciona mejor que el tramo difuso, y el vapor aún pierde relieve desde arriba. Ambos esperan aprobación artística.

[Diagnóstico](../VFX/VisualDevelopment/Documentation/VD_Diagnostico_Humo_V2.png) · [Comparación V3](../VFX/VisualDevelopment/Documentation/VD_Pyro_y_Vapor_V3.png) · [Vídeo](../VFX/VisualDevelopment/Documentation/VD_Pyro_y_Vapor_V3.mp4).

## 7C.2-R2B · Ondas expansivas, carga y rayo anime

**A · Ondas.** Tres prefabs nativos usan el shader Anime Energy, el anillo irregular y las cintas esféricas aprobadas. Energy Shockwave, Blast Dome abierto y Ground Shockwave tienen curvas independientes de expansión, grosor, opacidad, emisión y disolución. La quinta estación del laboratorio usa la misma cámara. Ground Shockwave reutiliza las capas de Pyro V3 y vapor V3 con fragmentos. La primera pasada URP mostró la expansión y disipación de las tres siluetas. El domo conserva una solución sin distorsión.

**B–D · Glacial Spear V4.** Carga y haz reutilizan tintas, mallas de Blender, electricidad, vapor y WAV existentes. El haz registra StaffTip y utiliza la posición real del proyectil y el centro de esfera en el contacto. La persistencia de 0,15 s conserva solo la geometría visual y se limpia con el contenedor de combate. La opción de cola limita el tramo a 8,8 m. La primera prueba del recorrido completo pasó contacto con pared, disparo aéreo y Lock-on. La toma de perfil muestra la longitud. La comparación de cámara habitual motivó reducir el ancho óptico cerca del eje del disparo, sin tocar el frente ni la cámara. El único selector nuevo activo se guarda en VFXLab con impacto V3.

**Validación dirigida.** Unity 6000.0.83f1, URP/D3D11, Play Mode en una réplica temporal. Se comprobó emisión única con el Windup original, crecimiento del tramo hasta el frente real, contacto con pared, disparo aéreo al suelo, persistencia al contacto, cancelación y limpieza al reiniciar. La prueba existente de Lock-on en Arena se ejecutó con V4 asignada solo en memoria, sin guardar la escena. El pico previo al impacto fue de 17 partículas, 19 renderers habilitados y 1 luz temporal. Las capas de humo reutilizan los atlas existentes y sus ~56,25 MiB. Coste GPU y overdraw pendientes. La vista de perfil muestra la longitud completa. La alineación axial continúa acortando la proyección aunque el ancho visual se reduzca. Aprobación artística y escucha espacial pendientes.

[Comparación](GlacialSpear_AnimeV4_Comparacion.png) · [Vídeo a velocidad normal y reducida](GlacialSpear_AnimeV4_Preview.mp4) · [Edición manual](../VFX/VisualDevelopment/Documentation/EDICION.md)

## 7C.2-R2C · Aceleración visual y Cryo Vortex

**Ondas y haz.** El haz V5 conserva la geometría de V4 y dibuja dos ondas axiales estacionarias. La primera nace en StaffTip al emitir. La segunda exige que el frente haya recorrido 3,25 m y transcurrido al menos 0,12 s. La primera pasada mostró que un impacto terrestre cercano no alcanzaba el umbral inicial de 4,15 m. Se redujo el umbral para recorridos habituales y se añadió un caso con pared corta. El haz conserva la dirección y ancho óptico ajustable, con una envoltura algo más ancha y flujo longitudinal más rápido.

**Cryo Vortex.** El prefab V4 usa cintas curvas de Anime Energy, tres descargas de propagación, anillo de contacto, partículas convergentes, vapor V3 discreto y una luz local. En la pared se comprime sobre la normal. En aire rodea el contacto sin anillo, vapor de base ni pilares. Formación y contracción usan curvas editables. VFXLab conserva Charge V4 e invoca la detonación V3. El reemplazo visual usa 0,45 s para las tres superficies; el selector de respaldo recupera los tiempos de la secuencia anterior.

**Pruebas.** Play Mode en Unity 6000.0.83f1 y URP/D3D11 sobre una copia temporal. Se midió una única Release con Windup de 0,80 s. El suelo, el disparo descendente y el blanco aéreo dieron 1+1 ondas. La pared cercana dio 1+0. Ambas ondas permanecieron fijas y normales al disparo. El frente conservó trayectoria recta y Lock-on pasó con la configuración V5 en memoria. La detonación se observó entre 0,450 y 0,460 s después del contacto. El objetivo aéreo recibió un solo evento de daño. Se comprobó la limpieza al reiniciar. Arena conserva su escena de origen.

**Límites.** El impacto físico precede al acento visual por unos 0,45 s. Se registra para Game Feel. La lectura de la onda secundaria depende del ángulo axial y es más clara en tres cuartos. El adelgazamiento visual y la compresión de pared se ajustan desde Inspector. Quedan pendientes aprobación artística, escucha espacial y coste GPU. La previsualización está capturada sin una pista de audio.

[Previsualización normal y al 25 %](GlacialSpear_CryoVortex_V4_Preview.mp4) · [Edición manual](../VFX/VisualDevelopment/Documentation/EDICION.md)

## 7C.2-R2D · Explosión cinematográfica y erupción

**A · Ondas del rayo.** Los prefabs R2D usan los dos anillos de R2C con una fase legible y una salida más larga. Anillo de salida 0,35 s, segundo anillo 0,32 s y vapor radial V3 hasta 0,67 s. Se conservan su orientación, anclaje y los umbrales de 3,25 m y 0,12 s. El vapor usa un Particle System nativo en espacio mundial, con seis u ocho partículas, arrastre, ruido y alfa de vida.

**B · Composición.** La variante de impacto R2D encadena el vórtice V4 con un Impact Frame de trazos radiales, luz breve, humo Six-Way V3, las tres ondas de la estación 5 y rayos de propagación. El terreno recibe dos mallas conformadas, una oscura y otra de costuras cian que siguen las bases. La erupción usa cuatro formaciones dominantes y seis secundarias de hielo semirrealista. Cada pieza emerge desde debajo de su anclaje y se disuelve con un desfase. La pared reduce la escala. El aire conserva humo, electricidad, ondas abiertas y fragmentos sin erupción ni grietas.

**Validación y presupuesto.** Prueba Play Mode dirigida en una copia temporal con Unity 6000.0.83f1 y URP/D3D11. Se verificaron emisión única con Windup de 0,80 s, 2 ondas en suelo y vuelo, 1 ante pared cercana, Lock-on, frente recto, impactos en suelo/pared/aire, una detonación a 0,450–0,460 s y un solo evento de daño sobre el objetivo aéreo. La erupción se omite en aire. Se inspeccionaron los colliders bajo el contenedor visual, la transición y la limpieza al reiniciar. También se recuperó V3 desde el selector de estudio. Arena conservó su archivo original. Máximos observados en el contenedor de efectos durante las pruebas: 44 partículas, 38 renderers con componente habilitado, 3 luces encendidas y 72 objetos visuales activos. Las dos mallas conformadas sumaron 21.504 bytes medidos por el Profiler. El efecto comparte los cuatro atlas V3 y su memoria de texturas existente. El tiempo GPU, overdraw y la memoria total del efecto quedan sin medir.

**C · Game Feel.** El daño y la reacción física siguen en el primer contacto, unos 0,45 s antes de la detonación visual. Se conservan Release, ImpactContact, Detonation e IceEruption. Pendientes la mezcla sonora y la evaluación de sacudidas breves en Release, principal en Detonation y secundaria en IceEruption. La lectura de los anillos se acorta a lo largo del eje de disparo. La grieta gana visibilidad a tres cuartos. El resultado espera revisión artística.

[Vídeo](GlacialSpearR2DPreview/GlacialSpear_R2D.mp4) · [Implosión](GlacialSpearR2DPreview/01_Implosion.png) · [Detonación](GlacialSpearR2DPreview/02_Detonacion.png) · [Erupción máxima](GlacialSpearR2DPreview/03_Erupcion.png) · [Disipación](GlacialSpearR2DPreview/04_Disipacion.png)

## 7C.2-R2E · Shaders estilizados, Ground Shatter y Game Feel

**A–B · Materiales y kit.** Variante de hielo con bandas suaves sobre el sombreado semirrealista, shader de escombros con caras superiores y laterales diferenciadas, versión congelada y grieta con escarcha localizada. El kit Blender editable incluye cuatro losas, cinco fragmentos medianos y tres pequeños, con UV de clasificación de superficie. El perfil radial controla posición, alzado, balística, rebote visual, escarcha y disipación. Direccional y aterrizaje están disponibles como distribuciones para futuras integraciones. El efecto no añade Rigidbody ni colisiones de gameplay.

**C–D · Integración de Glacial Spear y Game Feel.** La variante R2E conserva el contacto, las ondas, el vórtice y la composición R2D. Ground Shatter arranca 0,072 s después de Detonation y solo sobre suelo válido. El alzado y la caída usan anclajes de superficie. Los fragmentos usan Particle System con gravedad, rebote visual sobre el plano del impacto y desaparición. Incluye un soplo único de vapor al caer. La sacudida de Release, Detonation e IceEruption altera la matriz de vista solo durante el render. El transform de apuntado y vuelo conserva su orientación. La mezcla ajusta cada etapa espacial, reutiliza seis WAV e incluye una ruptura de piedra original sintetizada localmente.

**Validación.** Play Mode dirigido en Unity 6000.0.83f1 y URP/D3D11 sobre una copia temporal. Pasaron emisión única, Lock-on, contacto real, suelo, pared, aire, reinicio, R2D recuperable, shaders y ausencia de colliders bajo los efectos. El daño se aplicó una vez al contacto. La detonación siguió a 0,450–0,460 s. Se observaron impulsos de cámara sin cambio de orientación de apuntado. Después de la prueba breve de primera oleada, Lock-on y reinicio, se guardó R2E en Arena y se conservaron los selectores de respaldo. La estación 6 compara hielo semirrealista y estilizado bajo la misma iluminación. Pico observado en el contenedor de efectos: 77 partículas, 46 renderers, 3 luces y 82 objetos visuales. Las mallas temporales de grieta ocuparon 21.504 bytes. Se reutilizan los atlas Six-Way. GPU y overdraw quedan pendientes.

**Evaluación artística.** Se revisaron fotogramas del estudio, la erupción y el disparo descendente. La piedra se concentra en la base y el perímetro. La previsualización incluye una mezcla de referencia de los WAV editada sobre las capturas, no una grabación espacial del motor. Quedan pendientes la escucha espacial final y la evaluación del desfase. Propuesta para Game Feel: dejar un acento de contacto inmediato y experimentar con intensificar el feedback no físico en Detonation antes de considerar mover daño o impulso.

[Previsualización normal y reducida](GlacialSpear_R2E_GroundShatter.mp4) · [Comparación de materiales y Ground Shatter](GlacialSpear_R2E_Materiales.png) · [Edición manual](../VFX/VisualDevelopment/Documentation/EDICION.md).

## 7C.3 · Frost Nova, impacto criogénico radial

**Composición.** Los prefabs visuales de carga e impacto se seleccionan únicamente en VFXLab. El arco del báculo alimenta la estela mientras baja. El golpe visual usa la geometría evaluada de la base del báculo y la emisión existente de Q. Se separan el origen del destello y el centro de la onda para que el frente principal coincida con la huella radial de 4,5 m. Ground Shatter emplea un perfil propio con centro despejado. El hielo y las losas emergen con desfases por distancia. La presión se comunica mediante vapor frío y formaciones bajas, usando los materiales aprobados y los atlas V3 existentes.

**Validación.** Play Mode dirigido en Unity 6000.0.83f1 con URP/D3D11 en una copia temporal. Se verificaron Q terrestre, emisión única, Windup de 0,72 s, 25 de daño, radio de 4,5 m, cooldown de 5 s y respuesta Ragdoll. La base del báculo quedó a 0,010 m de la superficie al emitir. Pasaron cancelación al perder suelo, rechazo durante vuelo y descenso rápido, descenso–Nova–despegue, limpieza y reinicio. El impulso vertical se aplicó solo a la vista renderizada. Se inspeccionaron la cámara de combate y la vista elevada con ondas, fragmentos, hielo y vapor. Arena conserva su archivo de origen.

**Límites.** La escarcha se concentra en las grietas y en los materiales de hielo y vapor. La onda exterior es una estela visual. El vídeo es una captura sin pista de audio. Quedan pendientes revisión artística, escucha espacial y perfilado GPU.

[Comparación visual](FrostNova_VFX_V2_Comparacion.png) · [Vídeo normal y al 25 %](FrostNova_VFX_V2_Preview.mp4) · [Guía de edición](../VFX/VisualDevelopment/Documentation/EDICION.md)

## 7C.4A · Dash terrestre y aéreo

Frost Nova VFX V2 queda habilitada en Arena sobre la animación Frost Nova V3 y el Windup de 0.72 s. El componente FrostNovaVfx permite recuperar la presentación anterior. La iluminación reforzada de la carga queda para su propia revisión.

Dash V2 está disponible en AnimationPolishLab y VFXLab. El rig de control de Blender V9 contiene las Actions independientes Dash Ground V2 y Dash Air V2 con cinco poses marcadas, IK, agarre principal y curvas editables. La exportación Generic hornea únicamente los dos clips nuevos. La capa Directional Dash V2 del Animator es visual y el impulso de la capa se deriva de la dirección fijada al comenzar la esquiva. Se reutilizan la onda con vapor, los materiales anime, el vapor Six-Way y el audio espacial de recorrido de Glacial Spear. Los fragmentos pequeños son exclusivos de la variante terrestre.

Play Mode dirigido en una réplica local de Unity 6000.0.83f1. Pasaron la activación de los clips Ground y Air, la protección inicial y su final, la cancelación de Glacial Spear durante Windup, el rechazo por cooldown, el desplazamiento lateral y el Dash aéreo diagonal, el retorno a vuelo, la limpieza al reiniciar y la emisión visual única de Frost Nova V2 en Arena. La captura de gameplay compara la presentación anterior con las variantes terrestre y aérea, a velocidad normal y al 25 %. La vista de gameplay no permite certificar la ausencia de intersecciones de ropa desde todos los ángulos. No se añadió sacudida al Dash y su activación en Arena queda pendiente de revisión artística.

La prueba dirigida ampliada verificó que el CharacterController detiene Dash V2 ante un obstáculo y que la esquiva vigente de Arena conserva el objetivo de Lock-on. La combinación de Lock-on con la presentación V2 queda para la revisión antes de activarla en Arena. V9 se reabrió en Blender 4.5.3 con 44 Actions y los cinco marcadores de cada Dash a 24 FPS.

## 7C.4B · Fast Flight y activación de Dash V2

Fast Flight VFX queda en AnimationPolishLab y VFXLab, con selector Use Flight Vfx. V9, los clips de Fast Flight, el Animator de vuelo y la física se conservan. Velocidad real tridimensional, entrada a 8.65 m/s, salida a 7.75 m/s y máxima intensidad a 11 m/s. La onda reutilizada queda fija en la trayectoria y se emite una vez al entrar, con intervalo mínimo de 0.65 s. Las pinceladas, el vapor Six-Way y las dos estelas quedan en espacio mundial. El sonido usa un WAV procedural de viento continuo con fuente reproducible. El FOV renderizado aumenta hasta 6 grados y vuelve a su valor habitual al desacelerar, atacar, esquivar o reiniciar. La capa recibe un refuerzo de viento relativo en su sistema actual.

En la réplica de Unity 6000.0.83f1 pasaron compilación, Shift en Hover, entrada por velocidad real, una onda por transición, ascenso diagonal, descenso durante vuelo rápido, velocidad sostenida, colisión antes del umbral, exclusión durante descenso rápido, retorno de FOV, Ice Bolt, inicio de Glacial Spear, cancelación con Dash y limpieza al reiniciar. También se comprobó coexistencia con Lock-on en una instancia temporal de Fast Flight dentro de la réplica de Arena. Se inspeccionaron capturas URP/D3D11 desde la cámara de gameplay. El vídeo compara aceleración y cambio a descenso a velocidad normal y al 25 %.

El prefab añade cuatro renderers persistentes, sin luces. Límite configurado de 22 partículas para las dos capas continuas, más seis durante la onda, que añade tres renderers temporales. Coste GPU, overdraw y mezcla sonora en escucha manual quedan pendientes.

Dash V2 pasó Lock-on terrestre y aéreo diagonal en Arena. Las poses de inicio, desplazamiento y recuperación se inspeccionaron en vistas de tres cuartos y lateral, sin intersecciones graves visibles en la muestra. Se habilitó Dash V2 en Arena con el selector Use Dash V2 y se mantuvo Frost Nova aprobada. La animación de Dash sigue como base provisional. Arena mantiene la presentación anterior de Fast Flight hasta la revisión artística.

## 7C.5 · Coherencia visual y materiales

Fast Flight aprobado queda habilitado en Arena, con Use Flight Vfx como selector. Arena continúa usando sus materiales originales. Se aplazó 7C.4C y se registraron la mejora del humo de vuelo, la propulsión del Dash, Ground Shatter para descenso y aterrizaje, y la luz de carga de Frost Nova.

El shader fuente Lumenari/Stylized Character se deriva de la rampa local Lumenari/Stylized Frost, que ya conservaba la intención cromática del personaje y el atlas de ojos. Se mantuvieron UV, texturas, colores base, ranuras y animaciones originales. Se ajustaron sombras de transición suave, respuesta a luces adicionales, reflejos por superficie, máscara de ojos y vetas internas en las caras del cristal. El báculo y los ojos reciben los estados de energía mediante MaterialPropertyBlock y los tiempos existentes. Se conservan las luces dinámicas previas.

Las variantes Umbra cambian el cuerpo y juntas a negro azulado y morado, con destello violeta en la frontera de disolución. El encuentro opcional de VFXLab aplica los materiales al aparecer y sincroniza el recorte con la ventana del temporizador de limpieza ordinaria. El Ragdoll conserva la caída y la simulación hasta su retirada original. Las variantes de hielo comparan el semirrealista con un ajuste del shader estilizado existente, exclusivo de la galería.

La estación 7 de VFXVisualDevelopment muestra los pares de personaje, Umbra y hielo. Se inspeccionó la hoja de capturas URP/D3D11 con luz blanca, luz cian adicional y contraluz, con y sin Bloom. En Play Mode pasaron shaders compatibles, conservación de mapas, expresiones y pulsos de carga, emisión y recuperación de los tres hechizos, caída del Umbra, disolución, limpieza y reinicio. La disolución cian del jugador está preparada en el material y queda sin conexión al flujo de derrota. Quedan pendientes la revisión artística y el perfilado GPU.

La comprobación dirigida de Arena confirmó el selector Fast Flight encendido y las ranuras del jugador con sus shaders anteriores. El encuentro de VFXLab sigue desactivado al abrir la escena. Puede habilitarse temporalmente para revisar el Ragdoll y la disolución en combate.

## Entrega urgente 1/3 · Sistema de enemigos Ragdoll

Los cuatro prefabs están en Combat/Enemies y comparten el maniquí modular, IA, salud, locomoción y proyectil del Umbra Caster. Se reutilizó la jerarquía de rigidbodies y CharacterJoint del maniquí local y el patrón de activación por región de la demo. Las demos se conservan intactas. El laboratorio Lumenari_RagdollEnemyLab coloca las cuatro variantes en fila y R reconstruye sus instancias completas, incluyendo los joints rotos.

| Variante | Técnica física | Componentes Unity | Script responsable | Activación | Parámetros editables | Limitaciones |
| --- | --- | --- | --- | --- | --- | --- |
| Standard, gris claro | Ragdoll pasivo | Rigidbody, Collider, CharacterJoint, CharacterController | RagdollTarget.cs y EnemyAI.cs | HealthComponent.Apply → OnDeath → Activate; OnDamage aplica el impulso letal. ReceiveCorpseImpact permite impactos posteriores | Masas, colisiones y límites de los joints del prefab | El Umbra vivo usa locomoción procedural. Se deshabilita el Animator si se añade uno compatible. |
| Breakable, cobre | Rotura de articulaciones | Rigidbody, Collider y CharacterJoint con Break Force y Break Torque | RagdollTarget.cs | ArmBreakable habilita límites finitos al morir por golpe fuerte o radial, o al recibir uno posterior. PhysX rompe el joint por carga | Break Force 160 N, Break Torque 23 N·m de partida; masas y límites angulares | El cuerpo vivo permanece estable. Las piezas conservan el propietario y se retiran juntas. |
| Partial, violeta | Un segmento dinámico con recuperación interpolada | Rigidbody del antebrazo, CharacterJoint y ancla cinemática del brazo | RagdollTarget.cs | OnDamage → BeginPartial elige el antebrazo más cercano al impacto ligero. LateUpdate recupera su posición y rotación relativas | Partial Hold, Partial Recovery, Partial Impulse | Un antebrazo por vez. Durante la reacción local, el collider del miembro queda desactivado para conservar el hull del enemigo. Muerte activa el cuerpo completo. |
| Explosion, azul desaturado | Impulso radial con caída y giro físicos | Rigidbody, Collider, CharacterJoint y ForceMode | RagdollTarget.cs, LumenariCombatActions.cs y MagicProjectile.cs | Explode → ApplyRadialImpulse para Nova. Resolve → ReceiveSpearBurst para el blanco letal o cadáver alcanzado por Spear | Explosion Lift, Explosion Impulse Scale, Explosion Launch Speed y Spear Force Radius | Si sobrevive conserva el stagger del Umbra. El radio físico de Spear distribuye fuerza en el cuerpo alcanzado y no añade objetivos ni daño. |

ArenaWaveManager.SpawnEnemy usa WaveDefinition.PrefabFor con un índice por aparición exitosa. El reparto Standard/Breakable/Partial/Explosion es 3/0/0/0, 3/2/0/0, 3/2/2/0, 3/2/2/2 y 3/3/3/3. Las cinco oleadas conservan 36 apariciones, topes originales 3/4/5/6/8 y descansos. La muerte se cuenta en el propietario original y retirar su GameObject retira también las piezas separadas.

Validación dirigida en una réplica de Unity 6000.0.83f1. El laboratorio comprobó Ice Bolt letal sobre Standard, un solo antebrazo físico con recuperación en Partial, rotura real de un CharacterJoint mediante Glacial Spear, fuerza radial de Frost Nova y Glacial Spear sobre Explosion, y reemplazo de muñecos y piezas al reiniciar. En la muestra de Nova se observó un pico planar de 0.72 m/s durante los primeros fotogramas tras morir. Arena comprobó Lock-on sobre Standard, composición exacta por oleada, topes de concurrencia, 36 apariciones, limpieza, victoria, derrota y reinicio. No se midió el coste de física en hardware de entrega.
