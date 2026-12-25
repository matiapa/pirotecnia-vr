# Implementación: integración, rendimiento y APK (Tarea 8)

## Avances
- [x] Tests en rojo (PerfGovernor, IntegrationTests)
- [x] QualityBoot + PerfGuard + URP Quest
- [x] Cero basura
- [x] Probar sin visor
- [x] ApkBuilder + APK verificado
- [x] README

Estado: hecho. Sin visor conectado: nada de esto se probó corriendo en un Quest.

## Tests en rojo y en verde
- `PerfTests` (edit, 6): se escribieron junto con `Core/PerfGovernor.cs`, no hubo corrida en rojo aparte. Verde: `tests: 6 ok: 6`.
- `IntegrationTests` (play). Rojo: `tools/unity.sh play IntegrationTests` -> `error CS1061/CS0246` (`RejectedPlayer`, `PerfGuard`,
  `QualityBoot`, `StarScale`, `pace`). Primera corrida con código: `tests: 9 ok: 6 fallan: 3`. Verde: `tests: 9 ok: 9`.
  Máximos con la mesa entera a medianoche: 48 estallidos, 28 voces, ~110.000 a 120.000 vértices; cero rechazados del jugador.

## Hecho
- `QualityBoot`, `PerfGuard`, `Core/PerfGovernor`; en la escena por `SceneBuilder`.
- Cero basura: `System.Random` por estallido en `SkyFx` (matriz y humo) cambiado por un azar de struct. Con eso ningún
  `Update` propio asigna, en reposo (30 s con fuegos del pueblo) ni durante una torta (`Torta_Crackling` entera).
  Se mide invocando cada `Update/LateUpdate/FixedUpdate` propio con el `Recorder` de `GC.Alloc` (hay un test que prueba
  que el medidor ve una asignación). No cuenta lo que asigna una sola vez al prender algo (mecha, plan de tiros).
- `QualityBoot` arma al arrancar las mallas de estrellas y los sistemas compartidos (sin trabas en el primer estallido).
- El reinicio ahora también borra papelitos y humo (`Fx.Clear`).

## Decisiones
- Recorte: 0 nada; 1 humo al 35 %; 2 pueblo al 35 %; 3 y 4 resolución 0,9 y 0,8. Ventanas de medio segundo; baja con
  <68 FPS 2 s; sube con >=71 FPS 15 s (a 72 Hz no se puede medir "sobra" más arriba); si vuelve a caer antes de 30 s,
  la espera para subir se duplica (tope 120 s).
- Los estallidos del jugador que pisan a otros del jugador con los 48 llenos no cuentan como rechazo (es el tope).
- El test de la torta lleva el encendedor casi acostado: parado, la base choca con la mesa antes de que la llama llegue
  a las mechas bajas (quedaba a 3,4 cm con radio de calor 2,5). Queda para probar en el visor.
- "La mesa se repone" se mira cuando todo se apagó: la torta más larga (55 s + 5 de mecha) todavía tira a los 60 s y
  su lugar está bien ocupado.

## Probar sin visor
- Sample "XR Interaction Simulator" importado con `UnityEditor.PackageManager.UI.Sample` en `Assets/Samples/` (única
  excepción autorizada). Compila con los paquetes instalados. Se le puso `defineConstraints: [UNITY_EDITOR]` a su asmdef
  para que no entre al APK.
- `Editor/SimulatorMenu.cs`: menú tildable, apagado por defecto, nunca en modo consola.
- `Tests/Play/SimulatorTests.cs` instancia el prefab en la escena y manda teclas: T gatillo, G agarre, Shift+M menú.
  El apuntado con mouse y el recorrido completo a mano no se probaron (no hay ventana en consola).
- El test encontró un error real: `CalloutGazeController` del rig del template registraba un error por cada cartel
  apagado al mover la cabeza (también pasaría en el visor). `SceneBuilder` ahora lo deshabilita (test en `SceneTests`).

## Ajustes del proyecto para Quest (`ApkBuilder.SetUp`)
- `QualitySettings`: sólo el `customRenderPipeline` del nivel "Low" (el de Android) pasa a `Data/QuestURP.asset`.
- `ProjectSettings`: identificador `com.pirotecnia.lamarque`; versión mínima 34 -> 32 (el 34 del template deja afuera
  Quest 2 con sistema anterior a Android 14; no hay nada que requiera 34).
- `Editor/QuestManifest.cs` (después de generar el proyecto Gradle) saca del manifiesto lo que meten los paquetes y un
  Quest 2/3 no tiene: `oculus.software.eye_tracking` obligatorio (por el foveado, al apuntar a Quest Pro), y lo de Android
  XR (`android.*.xr.*` obligatorios, permisos de ojos y manos de Android). Estaban en `xrmanifest.androidlib`.
- `OpenXRPackageSettings` (Android): se apaga "Android XR Support" (su manifiesto es para otros visores, y ya está
  prendido "Meta Quest Support"), se prende "Foveated Rendering" y la API de foveado pasa a SRP (la que usa URP).

## Tortas nuevas sin código
El diseño lo pedía y no estaba: la lista de tortas era fija en el código. Ahora un `CakeDef` duplicado en `Data/Cakes`
genera su prefab y va en el piso, pasando el mortero (hasta 4), con **Pirotecnia > Regenerar prefabs y escena**.
Caja y etiqueta son comunes (la de Perlas).

## Errores encontrados y corregidos al integrar
- `CalloutGazeController` del rig: un error por cartel apagado al mover la cabeza.
- Recorte de resolución: `XRSettings.eyeTextureResolutionScale` no sirve con URP (lo pisa en cada cuadro). Va por
  `renderScale` del perfil. Rojo: `Expected: 0.8 But was: 1.0`; verde: `tests: 1 ok: 1`.
- Manifiesto con seguimiento de ojos obligatorio (ver arriba).

## Suite completa
- `tools/unity.sh edit` -> `tests: 63 ok: 63 fallan: 0 omitidos: 0`
- `tools/unity.sh play` -> `tests: 64 ok: 60 fallan: 0 omitidos: 4` (las capturas `[Explicit]`)

## APK: `Builds/Pirotecnia.apk` (71.423.115 bytes, 68 MiB)
`tools/unity.sh run Pirotecnia.EditorTools.ApkBuilder.Build` -> `[apk] Succeeded; errores 0; advertencias 0`.

Verificado con `aapt2`, `apksigner` y el log:
- `com.pirotecnia.lamarque`, nombre "Pirotecnia", versión 1.0 (1), `minSdk 32`, `targetSdk 34`, sólo `arm64-v8a`.
- `com.oculus.supportedDevices = quest|quest2|cambria|eureka|quest3s`; categoría `com.oculus.intent.category.VR`,
  `android.hardware.vr.headtracking` obligatorio, `com.oculus.vr.focusaware`. Sin ojos ni Android XR obligatorios.
- Firma `CN=Android Debug`, `debuggable` (development). Permisos: INTERNET, HAND_TRACKING de Oculus (opcional) y OpenXR.
- Los 6 shaders propios compilados; 0 errores y 0 advertencias de shaders; sin scripts faltantes.
- El sample del simulador no está (no figura su assembly en `ScriptingAssemblies.json`).

Ojo: compilar deja cambios que no hay que commitear (perfiles URP del template, `DefaultVolumeProfile`, el global de URP,
prefiltrado de `QuestURP`, `preloadedAssets`, ids reordenados en `OpenXRPackageSettings`). Se descartan con
`git checkout -- Assets/DefaultVolumeProfile.asset Assets/Settings Assets/XR/Settings ProjectSettings Assets/Pirotecnia/Data/QuestURP.asset`
(sólo si no hay cambios propios sin commitear ahí).

## Revisión previa de fallas (lo que puede romperse en el visor)
- Todo el camino de dispositivo (72 Hz, foveado, medición y recorte, estrellas x1,5) no se ejecutó nunca.
- El recorte a resolución 0,9/0,8 reasigna los búferes de los ojos: puede notarse un tirón.
- En Quest 3 las estrellas x1,5 suman carga; el cuidado de rendimiento no las baja (son de lo que tira el jugador).
- El manifiesto se limpia por nombres: una versión nueva de los paquetes puede agregar otro requisito.
- `GC.Alloc` se midió en el editor; en el editor `PerfGuard.Update` sale enseguida, así que su medición no está cubierta
  (una línea de registro cada 5 s asigna, a propósito).
- El encendedor atraviesa mesa y objetos en la mano: a las mechas bajas se llega metiendo la base en la tabla.
  Hay que ver en el visor si se nota raro.
- El modo sin visor se probó con teclas simuladas (gatillo, agarre, menú), no jugando con mouse en el editor.

## Revisión final (sobre 37f796a)
1. **Encendedor y mechas bajas.** En la mano no choca con nada (`excludeLayers`) y su calor tiene radio 4 cm (antes
   2,5). Con el radio solo no alcanzaba: la boquilla de un encendedor parado queda a 8,75 cm de la mesa y la batería
   tiene la punta a ~1 cm. Rojo: 14 fallas (no prendía, o el choque lo acostaba a 50-90 grados). Verde: parado y a
   30 grados prende torta, volcán, petardo, batería, candela y estrellita, sin prender al petardo vecino. No se tocó
   el radio de las estrellitas ni el contagio. (Reemplaza lo dicho arriba sobre llevarlo casi acostado.)
2. **Sueltos sin usar: tope 40** (`SupplyTable.MaxLoose`), se va el más viejo; el único mortero no se saca ni ocupa
   lugar en el tope. Se revisa cada 0,5 s.
3. **Estallidos cercanos.** Las estrellas miden hasta 2 m de radio y el destello hasta 17 m: a pocos metros eran
   manchas borrosas que tapaban todo (y sobredibujo). `Star.shader`: por debajo de 30 m (destello: 45 m) conservan el
   tamaño en pantalla que tienen a esa distancia. A más de eso no cambia nada. Un estallido a 8 m pasó de cubrir
   34,6 % de la pantalla a 14,7 %.

### Capturas del juego corriendo (`tools/unity.sh play GameCaptures`, `captures/juego-*.png`)
Escena real en Play, sin posar estallidos, con la cámara del jugador (la torta, el volcán y la batería se apoyan en
la calle antes de prenderlos). Sin visor: es una vista plana.
- Bien: llama y mecha prendiendo; cola de subida de la torta; bombas abiertas; volcán; batería saltando; medianoche.
- No convence: el humo casi no se ve; con la mesa entera prendida las chispas cercanas cruzan la vista y los destellos
  tiñen toda la calle; la mecha de las tortas queda de costado, entre cajas, y cuesta verla desde adelante; los
  crepitantes son cruces grandes y parejas; la flama del encendedor es chica.

### Suite y APK después de estos cambios
- `edit`: `tests: 63 ok: 63 fallan: 0`; `play`: `tests: 86 ok: 77 fallan: 0 omitidos: 9` (capturas `[Explicit]`).
- APK recompilado: `[apk] Succeeded; errores 0; advertencias 0`; `Builds/Pirotecnia.apk`, 83.279.529 bytes. El contenido
  comprimido son 67,7 MB: el resto son huecos del empaquetado incremental de Gradle. Mismas verificaciones que arriba
  (`aapt2`, firma debug, 6 shaders propios, sin errores de shaders, sin scripts faltantes, sin simulador). Reemplaza el
  tamaño anterior.

## Ajuste visual (sobre ec6a767)
Sin mecánicas nuevas; mirado en `captures/juego-*.png` (ampliadas donde hacía falta) y en la lámina.
1. **Chispas cercanas** (`Star.shader`): por debajo de 40-60 m las chispas son puntos y trazos finos, casi blancos al
   nacer, naranja y rojo oscuro al morir, con más brillo en lugar de más tamaño; las colas de los cometas tienen ancho
   máximo en pantalla y núcleo claro. La lámina a 80 m queda igual
   (155 bytes de 12,8 M difieren, máximo 10).
2. **Humo:** nube tras cada estallido, una cada 10 tiros de torta y bruma baja en la calle a medianoche (hasta 6,
   dentro de las 24). Las nubes reciben 8 veces más luz ambiente que las partículas. Cuenta para los topes y el recorte.
3. **Mechas de las tortas:** salen al frente desde la esquina superior derecha, sin tapar el nombre, a 5 cm o más de
   cualquier otra punta. Test: prender cada una no prende otra.
4. **Llama:** de unos 3-4 cm, con base azul.

Queda flojo: la parte baja de las colas de subida es tenue; las cabezas de las crossettes siguen siendo discos
grandes de color; el humo se evaluó sólo en vista plana y en el visor puede pedir ajuste (multiplicador en
`Smoke.shader`, opacidad en `SkyFx` y `TownFireworks`).

### Suite y APK
- `edit`: 63/63; `play`: 89, 80 ok, 0 fallan, 9 omitidos (`[Explicit]`).
- APK desde cero (borrados `Builds/Pirotecnia.apk` y el `launcher-debug.apk` intermedio de Gradle en `Library/Bee`;
  borrando sólo el primero quedaba en 106 MB por huecos): **67.853.038 bytes**, 0 errores, 0 advertencias. Verificado
  con `aapt2` y `apksigner` (arm64-v8a, minSdk 32, categoría VR, firma de depuración, sin simulador). Reemplaza los
  tamaños anteriores. No se probó en visor.
