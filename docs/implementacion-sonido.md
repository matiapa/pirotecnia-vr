# Implementación: sonido (Tarea 3)

## Estado
Terminado. Suite completa: `tools/unity.sh edit` 47/47, `tools/unity.sh play` 5/5.
Nadie lo escuchó todavía: lo verificado son números y espectrogramas. Falta la prueba de oído (editor y visor).

## Pruebas
- Rojo (`tools/unity.sh edit SoundTests`): `error CS0246: ... 'SoundBank' could not be found` y lo mismo con `SoundField` en los de Play.
- Primer verde: edit `tests: 6 ok: 6 fallan: 0`; play `tests: 5 ok: 4 fallan: 1` (`MuffleTapaYDespuesSeDestapa`, esperaba >0,5 y daba 0,399).
  Causa: la rampa de destape era fija de 1,5 s y un `Muffle` corto nunca tapaba del todo. Ahora es `min(1,5 s, mitad de la duración)`.
- Verde final: edit `47/47`, play `5/5`.

## Archivos
- `Assets/Pirotecnia/Scripts/Runtime/Sound/{SoundBank,SoundField}.cs`
- `Assets/Pirotecnia/Editor/AudioSynth.cs` (`tools/unity.sh run Pirotecnia.EditorTools.AudioSynth.BuildAll`)
- `Assets/Pirotecnia/Audio/*.wav` y `Audio/Resources/SoundBank.asset` (13 MB)
- `Assets/Pirotecnia/Tests/Edit/SoundTests.cs`, `Tests/Play/{SoundPlayTests.cs,Pirotecnia.Tests.Play.asmdef}`

## Cómo usarlo desde las tareas siguientes
- Hace falta un `SoundField` en la escena; `bank` se puede asignar o dejar vacío (lo busca en Resources).
- `Play(id, posición del estallido)`: el retardo, el pasabajos, la atenuación y el eco salen solos.
- Loops (`SoundBank.IsLoop`): FuseHiss, SparklerFizz, FlareBurn, FountainRoar, Crickets, CarAlarm, CrowdMurmur, TownRumble, MusicMuffled. Guardar el handle y llamar `Stop`. Si el transform seguido se destruye, se apagan solos.
- `FirecrackerString` es la ristra entera (4,2 s); para petardos de a uno, `Firecracker`.
- `EarRing` y `TownRumble` son 2D y sin retardo, se les pase la posición que se les pase. `Muffle` no tapa a `EarRing`.

## Decisiones
- Eventos y helpers agregados a la interfaz: `Started`, `ActiveVoices`, `Muffling`, `IsSounding(handle)`.
- Atenuación propia (`Acoustics.Gain`) con distancia de referencia por sonido (estallido 70 m, petardo 8 m, encendedor 1,5 m); Unity solo panea.
- Prioridad = peso del tipo x potencia x cercanía. Los ecos valen el 20 %; una voz que se está apagando pierde hasta la mitad.
- Un loop que se queda sin voz conserva el handle y vuelve cuando hay lugar. Así los grillos no desaparecen después de una tanda de bombas.
- Los tiempos van por `Time.time`, no por `isPlaying`, para que funcione sin dispositivo de audio.
- El test de 340 m mide el arranque de la voz (`Started`), no la salida del parlante.
- Loops sintetizados en forma circular y rotados para que la costura caiga cerca de cero.
- Import: clips de 6 s o más van con Vorbis en memoria; el resto ADPCM con Decompress On Load. Se apaga `m_Normalize` para que "forzar mono" no pise los niveles.

## Espectrogramas (captures/sonido/: lam1.png, lam2.png, lam3.png, retoque.png)
- MortarThump: grave con resonancias de tubo, casi nada arriba después del golpe.
- ShellBoom / SmallBoom: transitorio de banda ancha, los agudos caen y queda grave. SmallBoom más corto y brillante.
- Salute: latigazo hasta 16 kHz, cuerpo corto y 4 rebotes visibles.
- Crackle: chasquidos sueltos, densos al principio y desgranados al final.
- Whistle: silbido ascendente con dos armónicos y vibrato; se quiebra en escalones al final.
- TubePop, Firecracker: cortos, con rebote. FirecrackerString: racimos irregulares y remate junto.
- FuseHiss, SparklerFizz: banda alta granulada. FlareBurn, FountainRoar: ruido ancho irregular, el volcán con más cuerpo.
- LighterClick: chasquido, raspado y soplido de gas. Crickets: pulsos en 4-5 kHz. DogBark: tres ladridos con formantes.
- CarAlarm: los cuatro patrones. CrowdMurmur/Cheer/Scare: formantes móviles; el susto muestra grito que cae y risas.
- TownRumble: casi todo grave. EarRing: dos líneas (3,1 y 6,2 kHz). MusicMuffled: ritmo por debajo de ~600 Hz.

Ajustes después de mirarlos:
- ShellBoom: la cola era floja (-26 dB al segundo, -42 a los 2 s). Se subió: ahora -22/-25 y -34/-37.
- Firecracker: el grave le ganaba al chasquido. Se bajó y acortó.

## Pendientes y dudas
- Calidad percibida sin confirmar. Lo más riesgoso: las voces (CrowdMurmur/Cheer/Scare) y los ladridos.
- El costo de hasta 28 pasabajos en Quest 2 no está medido.
- `Whistle` suena donde se lo dispara; no sigue al cohete. Si se usa `Loop` con él, se repite.
