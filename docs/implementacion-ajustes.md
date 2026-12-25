# Ajustes: sin alarma, locomoción continua

## Avance
- Tests escritos: SceneTests (alarma, viñeta, teletransporte, giro), SoundTests (cada sonido con su WAV),
  play LocomotionTests (controles XR simulados), WorldTests (perro sin alarma).

### Rojo (antes de implementar)
- `tools/unity.sh edit SceneTests`: 11, 7 ok, 4 fallan (balizas, viñeta activa, sin giro continuo, TeleportationArea).
- `tools/unity.sh play LocomotionTests`: 3, 1 ok (caminar, que ya era continuo), 2 fallan (un solo salto de giro;
  aparece "Teleport Interactor" y atrás gira 180).

### Cambios
- Alarma: fuera `CarAlarm`, `SoundId.CarAlarm`, su perfil, su síntesis, el WAV, las balizas y su malla. El auto y su
  collider quedan; el perro se esconde igual.
- `SoundId` corre un lugar desde `CrowdMurmur`. La semilla de `AudioSynth` salta ese número, así los WAV que quedan
  salen byte a byte iguales (git no marca ninguno como cambiado). `SoundBank.asset` se regeneró alineado; test
  `CadaSonidoApuntaASuWav`. El único `SoundId` serializado fuera del banco (`EffectDef.burstSound`) llega hasta 6.
- Locomoción (`SceneBuilder.Locomotion`, overrides en la escena): viñeta apagada; acciones de teletransporte en null en
  los dos controles y rayo apagado; giro continuo en la derecha; 90°/s; sin vuelta de 180. Se sacaron las
  `TeleportationArea`. El asmdef del editor referencia ahora los Starter Assets.

### Verde
- `edit SceneTests`: 11/11. `play LocomotionTests`: 3/3.

### Suite completa
- `edit`: 68/68.
- `play`, primera corrida: 92, 82 ok, 1 falla, 9 omitidos. Falla `TodaLaMesaPrendidaALaMedianoche` ("sin reponer").
- Segunda corrida completa: 92, 83 ok, 0 fallan, 9 omitidos.
- Es intermitente y anterior a estos cambios: corrido solo, falló 1 de 3 veces en la base (4a49431) y 1 de 3 con los
  cambios (más otra falla en una corrida suelta). El test no se tocó.

### APK
- `Builds/Pirotecnia.apk`, 67.812.442 bytes, 0 errores, 0 advertencias. Desde cero (borrados el APK y el
  `launcher-debug.apk` intermedio). No se instaló ni se probó en el visor.

## Dudas
- En el visor hay que ver el mareo sin viñeta y si 90°/s se siente bien.
- Con un objeto agarrado de lejos con el rayo, el stick sigue manipulando el objeto y no gira ni camina (como antes).
