# Implementación: los nueve artefactos (Tarea 6)

## Estado: hecho
- `tools/unity.sh edit` -> `tests: 48 ok: 48 fallan: 0`
- `tools/unity.sh play` -> `tests: 44 ok: 40 fallan: 0 omitidos: 4` (36 s). Los 4 omitidos son las capturas `[Explicit]`,
  que pasan 4/4 con `tools/unity.sh play FireworksCaptures`.
- `PrefabBuilder.BuildAll` corrido de nuevo sobre lo commiteado: sin diferencias en git (salvo lo que Unity reescribe solo).

## Pruebas
- Rojo: `tools/unity.sh play FireworksTests` (código sin prefabs) -> `tests: 7 ok: 0 fallan: 7` ("falta el prefab ...").
- Verde: `tests: 7 ok: 7 fallan: 0`.

## Archivos
- `Scripts/Runtime/Fireworks/`: CakeDef, Projectile, Fx, TubeLauncher, Mortar, MortarShell, Rocket, HandFlare, Fountain,
  Firecracker, FirecrackerString. `Scripts/Runtime/Hands/BottleHolder.cs`.
- `Editor/`: PrefabBuilder, MeshKit, LabelArt (nuevos); CatalogBuilder (`BuildCakes`), CaptureTool (`Props`).
- Generados: `Prefabs/` (24), `Meshes/`, `Data/Cakes/` (6 tortas, candela y `TiroCanita`), `Materials/{Etiquetas.png,Objetos.mat}`,
  `Materials/Resources/{Papel,HumoParticulas}.mat`.
- `Tests/Play/{FireworksTests,FireworksCaptures}.cs`.
- Tocado de lo ya hecho: `Firework.Light()` (virtual, prende la mecha); `Pirotecnia.Editor.asmdef` referencia XRI.

## Para quien arme la escena
- El origen de cada prefab es su base (o la punta de abajo de la varilla) y su eje es +Y. Para acostar cañita, estrellita,
  bengala, candela o petardo, el lugar de la mesa va rotado y levantado el radio (ver `CaptureTool.Props`).
- Huellas: tortas de 0,14 a 0,38 m de ancho (1,39 m las seis en fila, 0,26 m de fondo); mortero 0,17 x 0,17; volcán 0,16.
  Todo entra en 2,2 x 0,8 m.
- Hacen falta en la escena `SkyFx`, `SoundField`, `FlashLights` y `PlayerSenses` (sin ellos nada se rompe, pero no se ve ni suena).
- Puntas de mecha a menos de 2 cm se contagian.
- La cañita se para en la botella soltándola en el pico.
- `Fx.Clear()` borra papelitos y humo en el aire; el reinicio no lo llama (se van solos en unos 10 s).

## Decisiones
- Proyectiles sin objeto propio: lugares fijos (256) en `Projectile`; lo visible lo dibuja `SkyFx` con la misma fórmula.
  Si se destruye quien tiró, se cortan sus tiros sin estallido. Sin collider de piso, el piso es y = 0.
- La torta queda gastada cuando salió el último tiro y ya no le queda ninguno en vuelo.
- La espoleta de los tiros que estallan es por tiempo (el de subir derecho): volcada, estalla cerca del piso.
- Estrellita y bengala: mecha interna de 0,05 s sin cordón, con 1 s de contacto.
- Cañita: vuelo propio (sin física de Unity), empuje calculado para 32 a 38 m derecha; con desvío queda en 30 a 40.
- Mortero: paredes de 8 colliders; al cargar, la mecha de la bomba se muda al borde de la boca. Dado vuelta, la bomba sin
  prender se cae. La boca sólo "junta" bombas con el tubo más o menos derecho.
- Volcán: 6 s hasta los 3 m, colores de 12 a 22 s, crackling desde 22 s. Tope 400 partículas más 24 de humo.
- Etiquetas: atlas de 1024 px (casilleros de 256), ASTC 5x5, letra de 5x7 propia. Marca inventada "Pirotecnia El Chispazo".
  `World.shader` ya soportaba textura: no se tocó.
- El tiro final de la cañita es un efecto propio chico (`Data/Cakes/TiroCanita`), fuera de los 20 del catálogo.
- Las fotos de mano y de tortas salen de tests de play (las partículas no corren en modo edición).
- Commits con `Co-Authored-By: Claude Sonnet 5.6` (el modelo que implementó), no el "Opus" del contexto común.

## Capturas revisadas
`captures/objetos*.png`, `mano-{estrellita,bengala,volcan}.png`, `tortas.png`. Corregido tras mirarlas: rótulos cortados o
encimados (bombas, candela, cañita, petardo, sidra), estrellita rala, llama de bengala chica, volcán ralo y chasquidos
invisibles (estirados por velocidad estando quietos).

## Pendientes y dudas
- Del diseño, fuera de la tabla del brief y sin hacer: clavar la candela en la tierra (hoy se apoya sobre una base chata)
  y colgar la batería.
- Los giratorios, cerca del apogeo, dibujan un aro (efecto del shader de la Tarea 2).
- Una bomba ya metida no se puede sacar con la mano; hay que dar vuelta el tubo.
- Sin visor: tamaños en la mano, retroceso del mortero (no hay test de que vuelque), vibración, y el costo en Quest 2
  del halo de la bengala, el humo cercano y el volcán.
