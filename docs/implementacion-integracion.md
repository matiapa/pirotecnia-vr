# Implementación: integración, rendimiento y APK (Tarea 8)

## Avances
- [x] Tests en rojo (PerfGovernor, IntegrationTests)
- [x] QualityBoot + PerfGuard + URP Quest
- [x] Cero basura
- [x] Probar sin visor
- [ ] ApkBuilder + APK verificado
- [ ] README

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
- `OpenXRPackageSettings` (Android): se apaga "Android XR Support" (su manifiesto es para otros visores, y ya está
  prendido "Meta Quest Support"), se prende "Foveated Rendering" y la API de foveado pasa a SRP (la que usa URP).
