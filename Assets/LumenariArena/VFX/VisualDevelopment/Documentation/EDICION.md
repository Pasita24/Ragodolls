# Lumenari · Laboratorio de desarrollo visual

Abre [Lumenari_VFXVisualDevelopment](../../../Scenes/Lumenari_VFXVisualDevelopment.unity) y pulsa Play. Usa **1–4** para cambiar de estación, las **flechas** para orbitar, **L** para pasar entre luz lateral, frontal y contraluz, y **B** para alternar Bloom moderado. Bloom comienza apagado. La referencia V3 está a la izquierda. El cuadrado vertical marca un metro.

[Hoja de comparación](VD_Comparacion_URP.png) · [Secuencia de los cuatro estudios](VD_Estudios_URP.mp4)

## Hielo

Abre **VFX_Study_SemiRealisticIce** y ajusta **M_VD_SemiRealisticIce**. Las tres piezas están en [Blender](../Source~/Lumenari_IceVisualDevelopment_V1.blend) con biseles editables. Reexporta solo la pieza seleccionada a OBJ, eje vertical Y para Unity. En el material puedes variar profundidad, escarcha, intensidad de fracturas, escala, normal, reflejos y disolución. La profundidad resulta de desplazar dos proyecciones de fractura según la vista dentro de un shader opaco. Es un recurso de sombreado y no una refracción física.

Los mapas lineales se generan con [ice_artwork.py](../Source~/ice_artwork.py). InternalFractures usa R para trazos principales y G para ramas. SurfacePack usa R para escarcha, G para rugosidad y B para disolución. SurfaceNormal debe importarse como Normal Map. Para comparar el material, el glaciar izquierdo y el derecho comparten malla, tamaño, exposición e iluminación.

## Electricidad

Abre **VFX_Study_AnimeLightning**. Los grupos Single, Forked y Cluster se pueden separar o desactivar. **Lightning Study Pulse** controla la lista de mallas, semilla, duración, intervalo, variación, amplitud y curva. Las mallas están en [Blender](../Source~/Lumenari_AnimeLightning_V1.blend). El mapa UV transversal del trazo controla núcleo y halo, por lo que cambiar su ancho directamente en la malla conserva el gradiente.

## Energía

Abre **VFX_Study_EnergyRibbon**, **VFX_Study_EnergyRing** o **VFX_Study_EnergySphere**. Puedes variar el flujo, su intensidad, los umbrales y la distorsión en cada material, o la rotación en **Energy Study Rotation**. Las máscaras tienen cuerpo en R, núcleo en G y borde en B. **LongitudinalFlow** se repite y alimenta el movimiento. Las tres geometrías están en [Blender](../Source~/Lumenari_EnergySurfaces_V1.blend) y dejan espacios vacíos entre trazos. En un ángulo rasante se pierde grosor; queda para la revisión en cámara de gameplay cuando se autorice una integración.

## Humo y vapor

Abre **VFX_Study_DarkSmoke** y **VFX_Study_FrozenVapor**. Los dos Particle Systems tienen ráfagas, curvas de expansión, rotación y opacidad, y **Texture Sheet Animation** de 4×4. En el material, Density afecta el cuerpo, Interior Light ilumina las cavidades, y Opaque Depth Feather suaviza el contacto con el fondo. Los atlas de 512² son lineales y usan R para densidad, G para cavidades y B para breakup. Los lobos, su deriva y el horneado están en [smoke_flipbooks.py](../Source~/smoke_flipbooks.py). El vapor debe mantenerse bajo. Revisa la lectura con pisos inclinados cuando exista integración de gameplay.

## Validación y presupuesto

Unity 6000.0.83f1 en URP renderizó los cuatro estudios y validó shaders, texturas, siete prefabs, parámetros de disolución, pulsos y Particle Systems. Las capturas fueron de la cámara del laboratorio, con Bloom apagado en la hoja. La secuencia incluye la comparación a luz lateral, frontal y de contra, y muestra la electricidad y energía antes y después de Bloom moderado. Cada preset de humo tiene un tope de 12 partículas y usa una única pasada transparente con dos muestras del atlas. Falta medir el coste de overdraw y el tiempo GPU objetivo. Estos recursos esperan revisión artística antes de entrar en un hechizo.

## 7C.2-R2A.1 · Propagación y humo Mantaflow

En la estación **2**, la descarga original está a la izquierda y **VFX_Study_AnimeLightning_V2** a la derecha. En la estación **4**, el humo anterior está a la izquierda, **VFX_Study_DarkSmoke_V2** en el centro y **VFX_Study_FrozenVapor_V2** a la derecha. En el Inspector puedes alternar las instancias. Para comparar **Particles Lit** bajo el mismo encuadre, desactiva el humo central y activa **VFX_Study_DarkSmoke_ParticlesLit**. Bloom comienza apagado. Hielo y energía conservan sus estaciones.

### Propagación

En **Lightning Propagation**, asigna **Origin** y **Target** externos para adaptar el trazo a dos puntos. Sin referencias se usa la pose del prefab. Ajusta **Propagation Duration** (0,12 s), **Propagation Curve**, **Branch Propagation Speed**, **Peak Intensity**, **Peak Duration** (0,035 s), **Afterglow Duration** (0,10 s), **Return Pulse Influence**, **Width Curve** y **Random Seed**. **Playback Speed** a 0,25 permite revisar la propagación sin disminuir la velocidad del resto de la escena. La semilla selecciona mallas y longitud de muestra al comenzar la descarga.

[Blender de trazos](../Source~/Lumenari_AnimeLightning_Propagation.blend) y [generador de UV](../Source~/lightning_propagation.py). El eje U registra la longitud acumulada normalizada en cada trazo. V reserva una banda por rama con su punto de unión, longitud relativa y distancia recorrida por su rama padre. Si editas la topología, conserva esa información o recalcula las UV a partir de los puntos en el script. El material expone el mismo núcleo blanco, cian y halo de V1. [Etapas de un relámpago, NWS](https://www.weather.gov/safety/lightning-science-slow-motion-flashes).

### Editar la simulación y regenerar los atlas

1. Abre [Lumenari_SmokeDevelopment_V2.blend](../Source~/Lumenari_SmokeDevelopment_V2.blend). Usa el selector de escenas para elegir **Dark Explosion Smoke** o **Frozen Vapor**. En **Mantaflow Gas Domain**, ajusta resolución, flotabilidad, vorticidad y disipación. **Smoke pulse** controla densidad, velocidad inicial y fotogramas de emisión. **Eddies** define los dos tamaños de turbulencia. Conserva **Fixed atlas camera** para mantener el encuadre durante cada secuencia.
2. Para previsualizar en Blender, asigna una carpeta de caché diferente a cada dominio y pulsa **Bake Data**. La fuente conserva los ajustes de ambos dominios. El repo contiene los atlas y el procedimiento, mientras la caché OpenVDB se genera localmente. [Dominios de gas de Blender 4.5](https://docs.blender.org/UATEST/manual/en/4.5/physics/fluid/type/domain/settings.html).
3. Guarda las ediciones y, desde la raíz del proyecto en PowerShell, ejecuta el siguiente comando. El script hornea ambos dominios, proyecta las densidades y actualiza las texturas. Usa una carpeta de caché nueva para cada iteración que quieras conservar.

```powershell
$vd = (Resolve-Path 'Assets/LumenariArena/VFX/VisualDevelopment').Path
& 'C:/Program Files/Blender Foundation/Blender 4.5/blender.exe' -b "$vd/Source~/Lumenari_SmokeDevelopment_V2.blend" -t 7 --python-exit-code 1 --python "$vd/Source~/mantaflow_studies.py" -- $vd "$env:TEMP/LumenariSmokeEdit" --use-open-file
```

Con **Texture Sheet Animation** en 8×8, cada atlas tiene 64 celdas de 224 px y conserva el mismo encuadre y exposición en todos los frames. Los atlas lineales guardan sombreado en R, entrada de luz interna en G y opacidad en A. La variante gris alimenta la comparación nativa **URP Particles Lit**. Ajusta **Emission**, **Color over Lifetime**, **Size over Lifetime** y **Limit Velocity over Lifetime** por separado en **Core Smoke**, **Outer Billows**, **Ground Roll** y **Residual**. La luz local y la iluminación interna simulada comparten la curva del componente **Smoke Study Light**. El material dedicado suaviza el contacto mediante Depth Texture cuando la cámara la suministra. Su dispersión es una aproximación a partir de densidad horneada. [URP Particles Lit](https://docs.unity.cn/6000.0/Documentation/Manual/urp/particles-lit-shader.html).

[Previsualización V2 a velocidad normal y al 25 %](VD_Electricidad_y_Humo_V2.mp4) · [Comparación de fotogramas](VD_Electricidad_y_Humo_V2.png)

## 7C.2-R2A.2 · Humo de explosión y vapor V3

En la estación **4**, el humo V2 está a la izquierda, **DarkSmoke V3** en el centro y **FrozenVapor V3** a la derecha. Puedes activar **FrozenVapor V2** y desactivar V3 en el Inspector para comparar el vapor. Mantén Bloom apagado al comparar bordes y valores. Las flechas conservan la órbita y **L** cambia la luz blanca. Para aislar la luz blanca, desactiva la luz cian y el componente **Smoke Study Light** antes de entrar en Play Mode.

**Blender.** Abre [Lumenari_SmokeDevelopment_V3.blend](../Source~/Lumenari_SmokeDevelopment_V3.blend). Selecciona **Pyro Explosion** o **Frozen Ground Drift** en el menú de escenas. En **Smoke Domain**, ajusta Vorticity, Buoyancy, Dissolve y Resolution. En **Emitters / Frozen Vapor**, modifica Density, Initial Velocity y los fotogramas de Flow. En **Force Fields**, ajusta las curvas de fuerza de los tres remolinos. **Ground deflector** define la reacción baja. **Lighting** controla los renders de revisión de Cycles. La luz en Unity se reconstruye con mapas de transferencia en seis direcciones y conserva sus propios parámetros.

Guarda el archivo y hornea de nuevo con [pyro_studies.py](../Source~/pyro_studies.py). Asigna una carpeta nueva de caché cuando quieras conservar otro bake. Para recalcular solo los atlas desde una caché existente, omite **--bake** y pasa la misma carpeta. **--review** recibe una ruta opcional para los renders de comparación.

```powershell
$vd = (Resolve-Path 'Assets/LumenariArena/VFX/VisualDevelopment').Path
& 'C:/Program Files/Blender Foundation/Blender 4.5/blender.exe' -b "$vd/Source~/Lumenari_SmokeDevelopment_V3.blend" -t 8 --python-exit-code 1 --python "$vd/Source~/pyro_studies.py" -- $vd "$env:TEMP/LumenariSmokeV3Edit" --bake --atlases
```

**Atlas.** Cada pareja guarda +X/+Y/+Z en RGB del mapa Positive y −X/−Y/−Z en RGB del Negative, con ejes relativos a la cámara de horneado. A de Positive guarda cobertura óptica recta y A de Negative guarda profundidad media. Usa lineal, alfa de entrada, clamp, bilineal, sin mipmaps, sin compresión y sin reescalado NPOT. El shader interpola fotogramas ponderando el color por su cobertura y conserva el alfa recto para la mezcla. El guion añade margen transparente e introduce un desvanecimiento del dominio y del recorte de cámara. La referencia gris de Particles Lit contiene una sola celda con la misma cobertura. [Six Way en URP](https://docs.unity.com/en-us/engine/6000.0/manual/materials-and-shaders/built-in/shaders-in-universalrp/prebuilt-shader-graphs-urp) · [Flujo de horneado Six Way](https://unity.com/blog/engine-platform/realistic-smoke-with-6-way-lighting-in-vfx-graph).

**Unity.** Edita por separado Explosion Core, Secondary Billows, Ground Roll, Residual Smoke y las tres capas de vapor. **Texture Sheet Animation** controla el ritmo 6×6 y **Limit Velocity over Lifetime** la desaceleración. **Optical Density**, **Opacity** y **Contact Feather** cambian cobertura y contacto. **White key gain** y **Ambient fill** cambian contraste. Edita el rango, posición y curva de **Smoke Study Light** para mover el acento cian. El prefab sigue usando partículas orientadas a cámara y profundidad aparente horneada. La vista cenital extrema depende de esa aproximación.

[Diagnóstico V2](VD_Diagnostico_Humo_V2.png) · [Comparación V3](VD_Pyro_y_Vapor_V3.png) · [Seis direcciones y Particles Lit](VD_Pyro_Luz_Direccional_V3.png) · [Vídeo de 12,3 s](VD_Pyro_y_Vapor_V3.mp4)

## 7C.2-R2B · Ondas y Glacial Spear V4

**Ondas.** Pulsa **5** en Lumenari_VFXVisualDevelopment. Los tres prefabs están en **VisualDevelopment/Prefabs**. Su normal es el eje local +Z. En **Anime Shockwave**, ajusta **Radius**, **Duration**, **Width**, **Intensity**, **Color**, **Surface Offset** y las curvas de expansión, grosor, opacidad, emisión y disolución. **Contracting** invierte el radio para la carga. El grosor atenúa las zonas externas de las pinceladas mediante su máscara. El domo usa bandas abiertas sin distorsión. La onda terrestre usa Smoke/Vapor V3 con una sola reproducción; el reinicio de demostración está en **Shockwave Exhibit**.

**Comparar Glacial Spear.** Abre **Lumenari_VFXLab**, selecciona el jugador y activa o desactiva **Use Anime Study** en **Glacial Spear Vfx**. Activado usa Charge/Beam V4, desactivado recupera Charge/Beam V3 si **Use Cinematic V3** sigue activo. Los dos modos comparten el impacto V3 y los WAV anteriores. **E** inicia el hechizo durante el Windup existente de 0,80 s. Conserva el encuadre al comparar.

**Editar carga y haz.** Los dos prefabs V4 están en **VFX/Prefabs**. En **Anime Spear Charge** edita la curva **Mass** y la potencia de luz. Desactiva nodos individuales para separar núcleo, tintas, electricidad, compresión, fragmentos, vapor y audio. En cada **Lightning Propagation** puedes editar semilla, cadencia y propagación. En **Anime Spear Span**, **Connect To Release** muestra el tramo desde el origen registrado hasta el frente. Desactívalo para usar **Trailing Length** (8,8 m). **Impact Persistence** (0,15 s) y **Dissipation** actúan sobre el efecto visual tras el contacto. **Axial Width** estrecha el perfil cuando la cámara mira casi a lo largo del disparo. Ese control actúa sobre el grosor visible y conserva dirección, longitud y colisión.

[Comparación V3/V4](../../../Documentation/GlacialSpear_AnimeV4_Comparacion.png) · [Previsualización](../../../Documentation/GlacialSpear_AnimeV4_Preview.mp4). El vídeo muestra las tres ondas, ambos disparos en tierra, un perfil diagnóstico separado, el disparo desde vuelo y la repetición aérea al 25 %. La comparación principal usa la cámara de gameplay. El vídeo se capturó sin una pista de audio.

## 7C.2-R2C · Ondas axiales y Cryo Vortex

En **Lumenari_VFXLab**, con **Use Anime Study** activado, alterna **Use Vortex Study** en **Glacial Spear Vfx**. Activado selecciona Beam V5, Cryo Vortex V4 y la detonación V3. Desactivado recupera Beam V4 y el impacto V3 original. Charge V4 se conserva en ambos modos. En **VFX_GlacialSpear_Impact_R2C**, el selector **Use Anime Vortex** de **Cryo Impact Sequence** permite comparar solo el vórtice. Al usar el vórtice antiguo se recuperan también sus tiempos por superficie.

**Ondas.** Abre **VFX_GlacialSpear_ReleaseWave_V5** y **VFX_GlacialSpear_AccelerationWave_V5** en **VFX/Prefabs**. Ajusta **Initial Radius**, **Radius** (radio final), **Expansion Speed**, **Width**, **Intensity**, **Duration** y las curvas de expansión, emisión, grosor, alfa y disolución en **Anime Shockwave**. En **Beam V5 / Spear Acceleration Waves**, **Secondary Wave Distance** y **Secondary Wave Delay** son requisitos simultáneos. El punto queda fijado a la distancia indicada sobre la trayectoria original. Valores iniciales de 3,25 m y 0,12 s. La salida dura 0,19 s y la segunda onda 0,16 s.

**Vórtice.** Abre **VFX_GlacialSpear_CryoVortex_V4** para editar por separado núcleo, volumen principal, trazos exteriores, anillo, descargas, partículas, vapor, luz y audio. **Formation End** y **Compression Start** son fracciones del intervalo de detonación. A 0,45 s corresponden a aproximadamente 0,08 s y 0,32 s. **Formation**, **Accumulation**, **Implosion**, **Angular Gain** y **Light Gain** controlan las fases. **Wall Scale** y **Air Scale** cambian el tamaño de cada variante. La normal de impacto orienta el anillo y el volumen sale hacia el exterior de la superficie. Un impacto aéreo desactiva el anillo y el vapor de base. **Anime Detonation At** en **Cryo Impact Sequence** ajusta el intervalo visual. El daño se resuelve al contacto, antes de la detonación visual.

[Previsualización R2C](../../../Documentation/GlacialSpear_CryoVortex_V4_Preview.mp4) con la cámara habitual, una toma diagnóstica lateral, pared cercana, vuelo y reproducción al 25 %.

## 7C.2-R2D · Detonación, erupción y vapor de las ondas

En **Lumenari_VFXLab**, conserva activados **Use Anime Study** y **Use Vortex Study**. **Use Cinematic Detonation** alterna R2D y la prueba R2C. Para comparar con el impacto V3, desactiva **Use Vortex Study** con **Use Cinematic V3** activo. Se conserva el encuadre y la iluminación de la escena.

- **Ondas del rayo.** Abre **VFX_GlacialSpear_ReleaseWave_R2D** y **VFX_GlacialSpear_AccelerationWave_R2D**. En **Anime Shockwave**, **Duration**, **Expansion**, **Alpha over Lifetime**, **Emission over Lifetime** y **Dissolve** controlan la forma y su pérdida de definición. **Residual Lifetime** determina cuándo se retira el prefab completo. En **Residual radial vapor**, edita **Emission / Bursts** para la cantidad, **Start Lifetime** para duración, **Limit Velocity over Lifetime** para arrastre y **Noise** para turbulencia. Los dos umbrales de la segunda onda siguen en **Spear Acceleration Waves**.
- **Detonación.** En **VFX_GlacialSpear_Impact_R2D**, **Cryo Impact Sequence** controla el intervalo desde el contacto y los desfases de grietas y erupción. Abre **Cinematic Detonation R2D / Cryo Detonation Vfx** para editar el desfase, la vida y el filtro de suelo por capa. Para ocultar una capa quita su referencia de la lista o desactiva sus componentes de render/partículas. El controlador activa las capas programadas al detonar. La luz de impulso tiene su propia curva en **Cryo Light Pulse**. La nube y el vapor enlazan los flipbooks Six-Way V3 existentes.
- **Hielo y suelo.** En **Glacial Spear Impact Vfx**, **Rise Depth**, **Growth**, **Growth Duration**, **Stagger**, **Secondary Delay** y **Dissolve Start/End** controlan salida y caída visual. Mueve las piezas bajo **GiantIcePillars** y **SecondaryCrystals** para retocar la composición. Sus coordenadas XY corresponden al plano de la superficie. Las mallas **CryoDarkFractures_R2D** y **CryoSelectiveSeams_R2D** se conforman al collider en runtime. Sus trazados siguen las posiciones definidas en **CryoDetonationStudyBuilder**. Los materiales separan cavidad oscura y cian localizado.

[Vídeo normal y al 25 %](../../../Documentation/GlacialSpearR2DPreview/GlacialSpear_R2D.mp4). La secuencia incluye comparación V3 y vistas de gameplay y tres cuartos. La captura de revisión no contiene pista de audio.

## 7C.2-R2E · Materiales, Ground Shatter y Game Feel

Pulsa **6** en **Lumenari_VFXVisualDevelopment**. El hielo semirrealista está a la izquierda y **Stylized Cryo Ice** a la derecha. Usa **L** y **B** para comparar iluminación y Bloom. **M_VFX_StylizedCryoIce** expone **Soft toon bands**, **Band softness**, los ajustes de fractura y escarcha y **Dissolve**. Los materiales **M_VFX_StylizedGroundDebris** y **M_VFX_FrozenGroundDebris** exponen tintado, rugosidad, escarcha y disolución. En la variante activa, las grietas conservan la proyección de R2D y añaden **Frost rim** editable.

El [kit Blender](../GlacialSpear/Source~/Lumenari_GroundShatterKit_V1.blend) conserva las piezas separadas. La coordenada U clasifica cara superior y cara fracturada. Exporta cada pieza por separado con Y arriba y −Z hacia adelante. Conserva el origen sobre la cara superior. [El guion fuente](../GlacialSpear/Source~/ground_shatter_kit.py) reproduce el kit y el WAV original de piedra. **GroundShatter_Radial** edita radio, recuento, tamaños, fuerzas visuales, velocidad angular, gravedad, rebote, tiempos, tintado de respaldo, escarcha y semilla. **VFX_GroundShatter_Radial** contiene las losas, los tres Particle Systems de fragmentos, el vapor y un único AudioSource. Se usa un plano de rebote visual alineado con la normal del impacto. Puedes usar **Directional** o **Landing** sin dependencias del hechizo.

En **VFXLab** y **Arena**, alterna **Use Game Feel Study** para comparar R2E con R2D. R2E se habilita al cargar ambas escenas. En **Spear Camera Shake** puedes desactivar el componente o usar **Multiplier = 0**. **Release**, **Detonation** e **Ice Eruption** exponen amplitud, duración, alcance y curva de recuperación compartida. Solo se desplaza la vista renderizada. La mezcla espacial usa volúmenes por etapa en las instancias R2E. En **VFX_GlacialSpear_Impact_R2E** puedes editar los AudioSource de contacto, implosión, detonación y erupción. El sonido de piedra está en Ground Shatter.

**Dirección artística.** Arthur Munoz en *No Rest for the Wicked — FrostMage* es la referencia principal de futuras animaciones de combate. Las notas del usuario sobre anticipación, peso, arcos y fragmentación informan este estudio. Se localizó la referencia pública y se trabajó con esas observaciones sin verificar la reproducción del vídeo exacto. Frieren informa la magia, Dragon Ball la escala energética, Thronefall el sombreado del personaje y Anime Real-Time VFX con materiales semirrealistas la dirección de los efectos. [Referencia pública de FrostMage](https://www.sotwe.com/hashtag/classsystem).

[Previsualización normal y reducida](../../../Documentation/GlacialSpear_R2E_GroundShatter.mp4) · [Estación 6](../../../Documentation/GlacialSpear_R2E_Materiales.png).

## 7C.3 · Frost Nova radial

En **Lumenari_VFXLab**, selecciona el jugador y alterna **Use Nova V2** en **Frost Nova Vfx**. Pulsa **Q** en tierra para comparar. Los prefabs **VFX_FrostNova_Charge_V2** e **Impact V2** están en **VFX/Prefabs**. La carga usa los sockets reales y lee la fase existente. La estela usa la base del báculo. Puedes editar Trail Renderer, intensidad de luz, descargas y las fuentes espaciales en el prefab.

En el impacto, **Radial timing** contiene las capas de destello, ondas, electricidad, humo y vapor. Edita tiempos y duraciones en **Cryo Detonation Vfx**. Para excluir una capa de la reproducción, retira su referencia de la lista antes de entrar en Play Mode. **Frost Nova Radial Impact** expone la fase de grietas, el primer alzado, la curva y la duración. En **Anime Shockwave** edita grosor, alfa, expansión y disolución de cada onda. El anillo inicial de esta versión se dimensionó con la malla de trazo para alcanzar aproximadamente 4,5 m.

**GroundShatter_FrostNova** reutiliza las piezas de piedra de R2E. **Clear Core** fija el espacio libre cerca del jugador. **Propagation Delay Per Meter** añade un retraso según el radio de cada losa. **Nova Pulse** en **Spear Camera Shake** controla amplitud, duración y alcance del golpe de Q. El audio usa WAV locales de cristal, descarga, ruptura, residuo y piedra.

[Comparación](../../../Documentation/FrostNova_VFX_V2_Comparacion.png) · [Previsualización](../../../Documentation/FrostNova_VFX_V2_Preview.mp4)

## 7C.4A · Dash y selector de Frost Nova

- Abre Lumenari_AnimationPolish_V9.blend y selecciona Nova Controls en Pose Mode. En Dope Sheet → Action Editor selecciona AN_Lumenari_Dash_Ground_V2 o AN_Lumenari_Dash_Air_V2. Usa los marcadores READY, ACCELERATION, TRAVEL, FOLLOW_THROUGH y RECOVERY para retocar poses. CTRL_Staff mantiene el agarre principal mediante el IK del rig. Ajusta la silueta con CTRL_Pelvis, CTRL_Chest, los controles de pies y los Pole Targets. Las curvas de posición y rotación se editan en Graph Editor. Los FBX contienen el horneado del esqueleto Generic.
- En AnimationPolishLab o VFXLab, desmarca Use Dash V2 en Lumenari Dash Presentation para usar la esquiva anterior. Los campos Cape Strength, Cape Recovery y Directional Lean regulan las correcciones visuales. Use Effects desactiva las capas V2 y recupera las partículas anteriores mientras mantiene la pose V2.
- En VFX/Prefabs abre VFX_Lumenari_Dash_Ground_V2 o VFX_Lumenari_Dash_Air_V2. Ajusta los bursts, el tamaño y la velocidad en Particle System. Edita Time y Width Curve del Trail Renderer para controlar el recorrido residual. Desactiva cualquier hijo para aislar una capa. La onda compartida está en VFX_Lumenari_Dash_Acceleration. Ajusta ahí la escala y las curvas de los componentes anidados; su orientación se fija al inicio de la esquiva. El AudioSource Cold acceleration tiene el WAV compartido, volumen, pitch y atenuación espacial editables.
- En Arena, desmarca Use Nova V2 en Frost Nova Vfx para recuperar la presentación anterior. El cambio se limita a la presentación.

## 7C.4B · Fast Flight

- En AnimationPolishLab y VFXLab, selecciona el hijo VFX_Lumenari_FastFlight del jugador. Use Flight Vfx permite comparar con la presentación previa. Enter Speed y Exit Speed se miden en m/s de desplazamiento tridimensional real. Full Speed e Intensity controlan cómo ganan presencia las capas entre el umbral y el máximo. Minimum Ring Interval limita la frecuencia de transiciones visibles.
- Use Ring habilita la onda fija en el espacio, con su disipación de vapor. Edita su prefab referenciado para ajustar escala y curvas. Air Resistance y Frozen Vapor se pueden apagar por separado. Ajusta tamaño, duración y distribución desde Particle System y las tasas en el componente Fast Flight Vfx.
- Edita Time y Width Curve en Left Wake y Right Wake para cambiar longitud y grosor. Trail Opacity controla la presencia del par. Ambas estelas se decantan en espacio mundial.
- Usa Use Fov, Fov Degrees y Fov Multiplier para ajustar únicamente la proyección de la vista durante el render. Wind Volume y Wind Pitch controlan el bucle local. Cape Impulse añade una resistencia suave al sistema existente. Attack Visibility regula cuánto se atenúa la presentación al lanzar un hechizo.

En Arena, Use Dash V2 permite recuperar la esquiva anterior. La revisión con Lock-on y las capturas de vestimenta precedieron a su activación. El nuevo Fast Flight permanece en los laboratorios.

## 7C.5 · Coherencia de materiales

- Usa la estación 7 de VFXVisualDevelopment. Izquierda y derecha de cada grupo muestran el original y el candidato de Lumenari, Umbra y hielo. Flechas orbitan, L cambia la dirección de la luz y B alterna Bloom. En AnimationPolishLab y VFXLab las variantes del personaje aparecen al jugar; VFXLab también aplica las variantes Umbra a los enemigos que aparecen.
- Los materiales candidatos están en VFX/VisualDevelopment/Materials/Coherence. Stylized Character conserva Base Map, los colores de banda y el contrato de parámetros del atlas. Shadow Threshold y Shadow Softness controlan la transición. Ajusta Smoothness, Specular Strength y Rim Strength según tela, metal, pelaje o cristal.
- Magic Color, Magic Response y Emission Strength definen el color y la ganancia del cristal y de los ojos. Lumenari Material Energy expone Idle, Charge, Release y Release Decay. El controlador escribe Magic Energy por ranura mediante MaterialPropertyBlock usando la fase y el contador de emisiones existentes. La luz real del entorno se ajusta por separado.
- Dissolve, Erosion Scale, Erosion Border y Erosion Color controlan el recorte. Se reutiliza el canal azul de la máscara de hielo. En VFXLab, Umbra Material Study sincroniza el desvanecimiento violeta con la ventana final de limpieza ordinaria, preservando la simulación física. Los desmontajes inmediatos al reiniciar y la retirada por presupuesto conservan sus reglas. La variante cian se puede ensayar en el material del Lumenari.
- Arena mantiene sus materiales durante la revisión y ahora usa Fast Flight aprobado. Use Flight Vfx en el prefab del jugador permite comparar con la presentación anterior.

Para probar Umbra en combate, habilita temporalmente Arena Wave Manager en Arena Encounter dentro de VFXLab y reinicia el encuentro. VFXLab inicia con ese encuentro desactivado para conservar su modo de pruebas existente.
