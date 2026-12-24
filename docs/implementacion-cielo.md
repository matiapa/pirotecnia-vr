# Implementación: cielo (Tarea 2)

## Avance

- Leído el brief, el contexto, el diseño y el núcleo (Ballistics, BurstBudget).
- Rojo: `tools/unity.sh edit SkyTests` -> `error CS0246: ... 'SkyFx' / 'EffectDef' could not be found`, `error CS0234: ... 'EditorTools'`, `exit=1`.
- Primer verde parcial: `tests: 12 ok: 11 fallan: 1` (EstruendoTitanio con 7 píxeles a 1 s; vivía 0,7 s).
- Verde: `tools/unity.sh edit` (suite completa) -> `tests: 41 ok: 41 fallan: 0 omitidos: 0`, `exit=0`.
- Capturas: `tools/unity.sh run Pirotecnia.EditorTools.CaptureTool.Effects` -> `captures/efectos-*.png` y `captures/lamina-efectos.png`
  (orden: `CatalogBuilder.Names`, 5 por fila).

## Archivos

- `Scripts/Runtime/Sky/`: EffectDef, StarMesh, SkyFx, FlashLights. `Scripts/Runtime/Sound/SoundId.cs`. `Pirotecnia.asmdef`.
- `Shaders/`: Star, World, Smoke, NightSky, Flash.hlsl.
- `Editor/`: CatalogBuilder, CaptureTool, SkyShot, `Pirotecnia.Editor.asmdef`.
- Generados: `Data/Effects/` (20 efectos, con paletas y cola de subida como sub-assets), `Materials/Resources/{Estrella,Humo}.mat`.
- `Tests/Edit/SkyTests.cs`.

## Para las tareas siguientes

- Pearl, Comet y Spinner (`EffectDef.IsCarrier`) son el proyectil: `SkyFx.Burst(def, boca, velocidad, ...)` al disparar,
  sin estallido en el apogeo. La velocidad sale de `Ballistics.SpeedForApex(altura, def.drag, 9.81)`; no llevan viento.
- `Tail(def, p0, v0, drag, duracion, ...)` usa gravedad normal; `def.rising` de las bombas es la cola a usar.
- `SkyFx` no reproduce sonido: usar `burstSound` y `soundPower`.
- `RenderAt` sólo encola el dibujo: después hay que llamar `cam.Render()`. En edit mode, una cámara nueva por foto
  (la misma vuelve a dibujar lo encolado antes). Las capturas tienen que forzar alfa 255 (el humo lo baja).
- `World.shader` multiplica color de vértice por `_BaseColor` y `_BaseMap`: una malla sin colores sale negra.
- Faroles: globales `_LampPos[8]` (w = 1/alcance²) y `_LampColor[8]` (lineal, con intensidad); los publica el mundo.
- `Smoke.shader` con `_Billboard = 0` sirve para sistemas de partículas.
- Los shaders World y NightSky no tienen material: asignarlos desde la escena para que entren al build.

## Decisiones

- Los portadores ignoran `speed` si reciben `inherited`; sin él suben derecho.
- Para no pasar de 150.000 vértices, el que llega con poco margen usa media o cuarta malla; el pueblo entra al menos en media.
  Nada del jugador se descarta.
- Las variantes de color de Perla (6) y CometaCrackling (4) se eligen por `seed`.
- El anillo se orienta hacia la cámara principal con algo de azar, para que no quede de canto.
- Flash: intensidad `0,6 · min(p, 3)`, alcance `3 + 5p²` metros.
- El estruendo de titanio dura 1,4 s (con menos no quedaba nada a 1 s).

## Lo que se vio en las capturas y se cambió

- Sauce: a 3,5 s parecía lluvia; estela y chispas más largas, ahora cae en arcos desde el centro.
- Palmera: brazos cortos; estelas más largas y gruesas.
- Crisantemo: chispas invisibles; más grandes y brillantes (siguen siendo sutiles a 80 m).
- Cometas: casi invisibles; cabeza y cola más grandes. Perla: punto diminuto; radio 2 m.
- Giratorios: brazos amontonados; repartidos parejo y radio mayor.
- Cola de caballo: parecía un plumero; penacho más angosto, más veloz y con caída larga. Sigue siendo chica al lado de las bombas.
- Cracker: pocos chasquidos; más duraderos, más grandes, y las estrellas titilan en la fase dorada.
- Anillo: a 0,3 s era un disco; estela más corta.
- Crossettes chicas: las cruces no se leían; menos estrellas y apertura proporcional. A 80 m siguen siendo tenues como cruz.
- Escena de prueba (temporal, borrada): humo en bloques y saturado, Vía Láctea demasiado marcada, cuadrados por el alfa; corregidos.

## Sin verificar

- Estéreo single-pass y 72 FPS en el visor: no hay Quest.

## Correcciones tras la revisión (Crossettes chicas y Palmera)

- CrossetteRoja / CrossetteVerde: 10 estrellas de 1,15 m, diámetro de estrellas madre 18 m (con los brazos, ~20-22 m),
  vida 2,4 s, abren a 0,45 s. `EffectDef` suma `splitSpeed` y `splitRate` (0 = lo de antes, así la Crossette grande no cambia):
  19 m/s y 4,2. Con `splitSpeed` propio el shader dibuja la estela como brazo recto del centro a cada hija (`_CrossArms`).
  Con la estela común, a 80 m seguían leyéndose como puntos.
- Palmera: 14 brazos parejos en azimut (con azar por brazo) y alturas de una tabla (`StarMesh.PalmHeights`). 42 estrellas
  juntas en la punta (3 por brazo); el brazo es la estela larga (2,2 s) más 22 chispas por estrella repartidas parejo en
  distancia, que se afinan hacia el origen. Estela y chispas quedan doradas; sólo la punta pasa a verde (`_Branch`).
  Con menos detalle conserva los 14 brazos.
- `tools/unity.sh run Pirotecnia.EditorTools.CaptureTool.Effects` -> `exit=0`. Comparando tiras, fuera de estos tres efectos
  sólo hay diferencias de 1 byte en 1 nivel (ruido de redondeo).
- `tools/unity.sh edit SkyTests` -> `tests: 12 ok: 12 fallan: 0 omitidos: 0`, `exit=0`.
- Los otros `.asset` cambian sólo porque se serializan los dos campos nuevos en 0.
