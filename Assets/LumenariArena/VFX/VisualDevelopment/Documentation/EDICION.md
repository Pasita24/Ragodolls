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
