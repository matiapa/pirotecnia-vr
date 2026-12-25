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

## Segunda tanda

### Mesa: lugar que quedaba sin reponer (el intermitente)
- Diagnóstico (con `TodaLaMesaPrendidaALaMedianoche` instrumentado): dos causas.
  1. Del juego: algo sin usar y quieto (bomba vecina corrida por un estallido, estrellita suelta) quedaba a menos de
     15 cm de un lugar. No cuenta como vecino (está a más de 10 cm del suyo) ni como resto: el lugar no se reponía nunca.
  2. Del test: la cadena de reposiciones que se vuelven a prender dura a veces más de los 60 s que esperaba.
- Arreglo: `SupplyTable`, trabado 3 veces el tiempo de reposición (12 s), saca lo olvidado (sin usar, quieto, sin mano,
  soporte ni tubo) y repone. El test espera a que no arda nada (tope 300 s, con assert).
- Rojo: `HandsTests.AlgoOlvidadoSobreUnLugarNoLoDejaVacioParaSiempre`. Verde: `HandsTests` 16/16 y el de integración
  4 de 4 corridas (la cadena duró 173, 0, 0 y 112 s de más).

### Sin voces ni ladridos
- Fuera `CrowdMurmur`, `CrowdCheer`, `CrowdScare`, `DogBark` (enum, perfiles, banco, síntesis, WAV). La semilla de
  `AudioSynth` salta los números sacados: ningún WAV que queda cambió. `EffectDef.burstSound` llega hasta 6, no se corre.
- El perro ya no hace el gesto de ladrar. Test `SoundTests.NoHayVocesNiLadridos` (rojo, después 8/8).

### Intensidad de los explosivos (sonido y física)
- `ExplosiveIntensity` y `SoftLimiter` en Core; `Explosives` (PlayerPrefs) y `MasterLimiter` en Runtime.
- Cada voz sale dividida por 4,5 y la ganancia vuelve junto al `AudioListener`; las explosiones del jugador se
  multiplican por el factor antes del limitador. Los demás `AudioSource` saltean el filtro (`bypassListenerEffects`).
  El pueblo no se intensifica.
- Limitador: igual hasta 0,94, redondea hacia 1; baja la ganancia sólo si la suma pasa de 3.
- Síntesis: grave de 42-60 Hz y cola más larga en petardo, salva y estallidos; `Boom` satura menos (deja margen).
- Medido (RMS de 200 ms): petardo a 5 m, fuerte +5,7 dB y bestial +9,8 dB; bomba a 65 m, +5,1 y +6,7. Pico máximo 1,0.
- Física: `BlastInfo.explosive`. El alcance del empuje crece con la raíz cúbica; el de prender mechas NO cambia
  (decisión: "no cambia mechas"). Tope 16 m/s. Destello y fogonazo crecen con la raíz cuadrada, y el destello no
  pasa de 3,5 de potencia.

### Silbidos
- `SoundId.ShellWhistle` (al final), 4 alturas, 4,6 s, baja de tono; semilla propia.
- `SoundField.PlayMoving/Move/Playing`: suena una vez desde el principio, sigue al proyectil, no le saca la voz a un
  estallido; si pierde la voz no vuelve. Se corta con fundido de 50 ms al abrir, rebotar o cancelar.
- Mortero siempre; torta el primero y hasta 4 a la vez; candela 1 de 3 y bajito; pueblo 1 de 4 y hasta 2.
- Decisión: el silbido no se retrasa por distancia (arranca con el tiro y se corta cuando se ve abrir).
- `edit SoundTests` 9/9, `play WhistleTests` 7/7.

### Menú de intensidad
- `ExplosiveMenu` + `SceneBuilder.Menu`: cartel de malla y letras de puntos, botones `XRSimpleInteractable` (capa UI,
  sin choques físicos) con `XRPokeFilter`. Sin EventSystem. Gatillo apuntando, agarre o toque.
- Toque < 0,5 s abre y cierra; 2 s sigue reponiendo. Glifo `+` nuevo.
- `play MenuTests` 3/3 (incluye rayo + gatillo con control simulado y recarga de escena). Captura
  `captures/juego-menu.png` revisada: se lee bien.

### Indicación del mortero
- `MortarSign` + `SceneBuilder.MortarHelp`: un cartel por paso a 45 cm de la boca (gira sólo en la vertical), aro en
  la boca con bomba en la mano y brillo en la punta de la mecha con el tubo cargado. Sin luces ni UI.
- El texto no vuelve después del primer tiro del jugador (`Mortar.PlayerShots`); el aro sí.
- Zona de atrape: 9 cm de radio y 20 cm por encima. No atrapa una que va a más de 1,2 m/s de costado o subiendo.
- `play MortarSignTests` 3/3; capturas `captures/juego-mortero-*.png` revisadas.

### Cierre
- Suite completa: edit 75/75; play 114: 103 ok, 0 fallan, 11 omitidos (capturas, explícitas).
- La primera pasada completa de play falló en 4: el menú medía el toque con tiempo real (ahora tiempo de juego, como
  el reinicio de la mesa) y dos tests dependían del orden.
- Nada de esto está probado en el visor.
- APK desde cero: 68.098.464 bytes, 0 errores, sin huecos. No se instaló en el visor.
