# Implementación: los nueve artefactos (Tarea 6)

## Estado: hecho
- `tools/unity.sh edit` -> `tests: 48 ok: 48 fallan: 0`
- `tools/unity.sh play` -> `tests: 48 ok: 44 fallan: 0 omitidos: 4`. Los 4 omitidos son las capturas `[Explicit]`,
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

## Revisión del coordinador (cuatro hallazgos)

### 1. Aturdimiento sólo con golpes fuertes
`PlayerSenses`: velo, zumbido y `Muffle` sólo con `power >= .5`. Cerca y flojo (salida del mortero .1, brasa .25, petardos
de la batería .06) es sólo vibración `max(.15, power)` durante 0,1 s; no tapa un golpe fuerte en curso.
Test `ElMorteroAlLadoNoAturdeYElPetardoSi` (a 1 m).

### 2. Candela clavada y batería colgada
- `Soil` (marcador): **la escena de la Tarea 7 lo pone en los colliders de tierra o pasto** (en el mismo objeto del collider o
  en un padre). La candela (`Stake`) soltada con la base a menos de 5 cm y a menos de 50° de la vertical queda cinemática,
  hundida 4 cm. Se saca agarrándola; un `Blast` con `power >= 1` a menos de 1 m la desclava.
- `Hook` (marcador): **la escena pone un objeto vacío con `Hook` en cada punto donde colgar** (clavo, alambre, rama), con al
  menos 55 cm libres hacia abajo. No lleva collider. La batería (`Hanger`) soltada con la punta opuesta a la mecha a menos de
  12 cm de un `Hook` libre queda vertical con la mecha abajo y se sacude al reventar. Se descuelga al agarrarla; gastada o
  destruida libera el gancho (gastada, además, cae).
- La base común es `Perch`: acomoda un frame después de soltar, cuando XRI ya aplicó el envión.
- Tests `LaCandelaSeClavaEnLaTierraYSeDesclava` y `LaBateriaSeCuelgaSeSacudeYLiberaElGancho`.

### 3. Giratorios sin aro
Vida 1,7 s (antes 2,5): se apagan antes del apogeo. En `Star.shader` el radio del giro se cierra al 15 % entre el 45 % y el
100 % de la vida. Tira rehecha con `tools/unity.sh play FireworksCaptures.Tortas` (`tests: 1 ok: 1`): ya no hay aro.

### 4. Retroceso del mortero
El test `ElRetrocesoSoloVolteaElMorteroMalApoyado` encontró un defecto: inclinado 20° **no se volcaba**; el empujón hacia
abajo sobre un borde lo enderezaba. Rojo: `tools/unity.sh play FireworksTests` -> `tests: 11 ok: 10 fallan: 1`
(`inclinado termina volcado, Expected: greater than 70.0f But was: 0.0f`). Ahora, mal apoyado (más de 7°), recibe un giro
hacia su lado y un saltito en lugar del empujón. Derecho queda parado; a 20° termina acostado (97°).

### Resultados finales
- `tools/unity.sh play FireworksTests` -> `tests: 11 ok: 11 fallan: 0`
- `tools/unity.sh edit` -> `tests: 48 ok: 48 fallan: 0 omitidos: 0`
- `tools/unity.sh play` -> `tests: 48 ok: 44 fallan: 0 omitidos: 4` (las capturas `[Explicit]`)

## Pendientes y dudas
- Una bomba ya metida no se puede sacar con la mano; hay que dar vuelta el tubo.
- Sin visor: tamaños en la mano, fuerza del retroceso, clavar y colgar con la mano real, vibración, y el costo en Quest 2
  del halo de la bengala, el humo cercano y el volcán.
