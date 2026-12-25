# Implementación: la calle, la gente y el reloj (Tarea 7)

## Estado
- [x] Tests en rojo (compilación: `CS0246 Villager/NochebuenaClock/...` en SceneTests y WorldTests)
- [x] Componentes de mundo (`Scripts/Runtime/World/`)
- [x] Calle, gente y escena (`Editor/{StreetBuilder,StreetProps,PeopleBuilder,SceneBuilder,SceneIds}.cs`)
- [x] Capturas revisadas en varias rondas (`captures/calle-*.png`, incluida `calle-medianoche.png`)
- [x] Suite completa: edit 54/54; play 54 (50 ok, 0 fallan, 4 omitidos: las capturas `[Explicit]` de `FireworksCaptures`)

## Cómo regenerar
```
tools/unity.sh run Pirotecnia.EditorTools.SceneBuilder.BuildAll
tools/unity.sh run Pirotecnia.EditorTools.CaptureTool.Street
```
Correr `BuildAll` dos veces no deja diferencias (salvo `.vscode/settings.json`, que Unity reescribe solo).

## Topes (mundo quieto, `Logs/topes.txt`)
| | Draw calls | Triángulos | Tope |
|---|---|---|---|
| Sin la mesa | 50 | 125.058 | 120 / 250.000 |
| Con la mesa | 103 | 141.728 | 120 / 250.000 |

Las draw calls se cuentan como renderers (sin partículas); falta medirlo en el visor.

## Decisiones
- Calle a lo largo de X (100 m). El jugador está en la vereda sur (z = -6,6) mirando al norte, con la mesa en z = -5,6.
- "intensity pasa de 0,1 a 1 durante 4 minutos y baja a 0,25": a las doce sube en 3 s, se sostiene 4 min y baja en 20 s.
- La gente huye de un estallido a menos de 6 m con potencia >= 0,2, o si hay dos chicos seguidos (batería). Un golpe suelto
  y flojo (salida del mortero) sólo hace que se tapen los oídos.
- El mortero es un `Firework`, así que el reinicio lo borraría: va como un lugar más de `SupplyTable`, en el piso.
- El reloj está en el frente del kiosco, enfrente del jugador.
- El cielo tiene un resplandor bajo para que álamos y techos se recorten; sin eso la silueta no se veía.
- La escena se normaliza (`SceneIds`) para que los `fileID` sean deterministas.

## Cambios en código de tareas anteriores
- `SkyFx`: `LastBurst` / `LastBurstTime` (la gente mira hacia ahí; priorizan los del jugador).
- `SoundField.SetPower` para el retumbe del pueblo.
- `SupplyTable.Restocked` para devolver las botellas.
- `MeshKit`: huesos, loft, elipsoide, texto. `LabelArt`: letras que faltaban.

## Errores encontrados al mirar las capturas
- La malla `fondo` tenía vértices NaN (`Mathf.Pow` de un negativo en la punta de los álamos): Unity la descartaba entera.
  Quedó cubierto por `NingunaMallaTieneLimitesRotos`.
- Mallas con huesos que en modo edición quedaban con la pose de la primera foto.
- Casco de pelo al revés y coronilla asomando; muslos atravesando las polleras.

## Revisión previa de fallas (lo que puede romperse)
- Rendimiento en Quest: nueve personas de 2.850 a 3.500 triángulos (el brief pedía unos 2.500), con huesos movidos por
  código, más iluminación por vértice; nada de esto se midió en el visor.
- La huida usa rectángulos bloqueados a mano (`Walkable`): si se mueve un mueble en el builder hay que actualizar el suyo.
- Teletransporte, stick, gatillo del aviso y agarre no se probaron con visor; sólo por tests y capturas.
- Las capturas son de edición: las estrellitas y los destellos se simulan para la foto.

## Para la Tarea 8
- Escena: `Assets/Pirotecnia/Scenes/Nochebuena.unity`, única en EditorBuildSettings.
- El aviso se cierra con cualquiera de los dos gatillos (espacio o clic en el editor); ahí arranca el reloj (3 min a las doce).
- Probar con visor: altura de la mesa, tamaño del aviso, ganchos, teletransporte y medir FPS a la medianoche.

## Correcciones de la revisión

### Chispas y estelas de cerca (`Shaders/Star.shader`)
- Chispas: eran rombos de borde duro. Ahora la caída es radial respecto del segmento de la cápsula y llega a 0 antes del
  borde del quad (el quad creció un 25 %; los vértices son los mismos y no hay texturas).
- Estelas: las filas extremas se estiran un ancho y el fragment redondea y desvanece las dos puntas.
- Ramas de palmera: por debajo de 60 m se afinan (hasta 50 %) y bajan de brillo (hasta 30 %). Desde 60 m no cambian.
- `CaptureTool.Edges` genera `captures/bordes-{Palmera,Sauce,Crisantemo,CrossetteRoja}.png` (20 m y 65 m, con recorte x4).
- Queda una muesca muy leve en el cruce de los brazos de las crossettes, visible sólo ampliado.
- El quad más grande suma algo de overdraw en las chispas; falta medirlo en el visor.

### Pan dulce (`Editor/StreetProps.cs`)
Más alto que ancho, molde de papel marrón plisado con guarda clara, copa apenas más ancha, glaseado chorreado, frutas
y almendras.

### Comandos y salidas
```
tools/unity.sh run Pirotecnia.EditorTools.CaptureTool.Edges     exit=0
tools/unity.sh run Pirotecnia.EditorTools.CaptureTool.Effects   exit=0
tools/unity.sh run Pirotecnia.EditorTools.SceneBuilder.BuildAll exit=0
tools/unity.sh run Pirotecnia.EditorTools.CaptureTool.Street    exit=0
tools/unity.sh edit SceneTests   tests: 6 ok: 6 fallan: 0 omitidos: 0
tools/unity.sh edit SkyTests     tests: 13 ok: 13 fallan: 0 omitidos: 0
```
La suite de Play no se volvió a correr después de estos cambios.
