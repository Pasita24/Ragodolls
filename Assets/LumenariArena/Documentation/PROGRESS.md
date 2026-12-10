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

Controlador CharacterController, acciones de Input System, cámara orbital y señalización de VFX implementados. El generador de Gameplay Lab reutiliza el prefab de Fase 1 y prepara los assets jugables. Validación en Unity pendiente.
