# Pirotecnia

Simulador VR de pirotecnia argentina para Meta Quest (Unity 6000.3.21f1, URP, OpenXR). Es Nochebuena en una calle de
Lamarque: agarrás petardos, cañitas, tortas y bombas de la mesa, los prendés con el encendedor y mirás. El código, la
escena y los assets del juego están en `Assets/Pirotecnia/`.

Aviso: tiene destellos fuertes y luces que parpadean.

## Controles en el visor

| Qué | Cómo |
|---|---|
| Cerrar el aviso (arranca el reloj, 3 minutos para las doce) | Gatillo de cualquier mano |
| Agarrar, soltar, tirar | Grip (botón del costado) |
| Prender la llama | Agarrá el encendedor y apretá el gatillo de esa mano |
| Prender una mecha | Arrimá la llama a la punta y dejala medio segundo |
| Moverte y girar | Sticks: izquierdo camina; derecho a los costados gira. Los dos son continuos, sin saltos |
| Reponer la mesa y limpiar la calle | Mantené 2 s el botón de menú (mano izquierda) |
| Intensidad de los explosivos | Tocá el botón de menú (soltalo antes de medio segundo). Se abre adelante tuyo; apuntá a − o + y apretá el gatillo, o tocalos con la mano. Otro toque o CERRAR lo cierra |

El encendedor vuelve solo a tu cintura, a la derecha.

**El mortero** no tiene mecha propia: la mecha es la de la bomba. Agarrá una bomba de la mesa, soltala en la boca del
tubo, prendé la mecha que queda asomando y alejate. Al acercarte, un cartel te va diciendo cada paso; después de tu
primer tiro no aparece más (queda el aro verde en la boca cuando tenés una bomba en la mano).

**Intensidad:** Suave, Como antes, Fuerte (la que viene puesta), Muy fuerte y Bestial. Cambia el volumen, el empujón,
la vibración y el fogonazo de lo que explota, y queda guardada.

La cañita se para en el pico de una botella. El encendedor no choca con nada mientras lo tenés en la mano: llega a cualquier mecha parado o apenas inclinado.
Lo que dejás tirado sin usar tiene un tope de 40: pasado eso, se va lo más viejo.

## Instalar en el Quest (por cable)

1. Activá el modo desarrollador en el visor (app Meta Horizon del celular: Dispositivos > tu visor > Modo desarrollador).
2. Conectá el cable USB y, adentro del visor, aceptá "Permitir depuración USB".
3. Instalá:
   ```bash
   ADB="/Applications/Unity/Hub/Editor/6000.3.21f1/PlaybackEngines/AndroidPlayer/SDK/platform-tools/adb"
   "$ADB" devices                      # tiene que aparecer el visor
   "$ADB" install -r Builds/Pirotecnia.apk
   ```
4. En el visor: Biblioteca > Orígenes desconocidos > Pirotecnia.

El APK es de desarrollo, con firma de depuración. Pide Android 12L (API 32) o más nuevo.

## Probar sin visor (en el editor)

1. Abrí `Assets/Pirotecnia/Scenes/Nochebuena.unity`.
2. Menú **Pirotecnia > Probar sin visor** (queda tildado; destildalo para apagarlo).
3. Play. Aparece el XR Interaction Simulator con su ayuda en pantalla.

| Tecla | Qué hace |
|---|---|
| W A S D | Caminar (cuerpo entero) |
| Q / E | Bajar / subir |
| Botón derecho del mouse + mover, o flechas | Mirar / girar |
| `[` / `]` | Manejar sólo la mano izquierda / derecha |
| H | Manejar sólo la cabeza |
| Tab | Cambiar qué se maneja |
| Mouse (manejando una mano) | Apuntar con esa mano |
| G (mantenida) | Grip: agarrar |
| T | Gatillo: llama / cerrar el aviso |
| Shift izquierdo + M | Menú izquierdo: toque corto, intensidad; 2 s, reponer todo |
| R | Volver las manos al frente |

Para prender algo: apuntá al encendedor, mantené G, apretá T y llevá la llama a la punta de la mecha.
El aviso también se cierra con espacio o clic.

## Registro de rendimiento

Cada 5 segundos el juego anota FPS promedio, peor cuadro, estallidos, vértices, voces y nivel de recorte:

```bash
"$ADB" logcat -s Unity | grep "\[Pirotecnia\]"
```

Si no llega a unos 68 FPS durante 2 s recorta un escalón: 1) humo, 2) ritmo de los fuegos del pueblo, 3) y 4) resolución
(0,9 y 0,8). Con 15 s holgados devuelve un escalón. Lo que tirás vos no se recorta. En el editor no recorta.

## Regenerar todo

Los assets del juego se generan por código. Con el editor cerrado, desde la raíz del repo:

```bash
tools/unity.sh run Pirotecnia.EditorTools.AudioSynth.BuildAll      # sonidos
tools/unity.sh run Pirotecnia.EditorTools.PrefabBuilder.BuildAll   # efectos, tortas y prefabs
tools/unity.sh run Pirotecnia.EditorTools.SceneBuilder.BuildAll    # calle y escena
tools/unity.sh run Pirotecnia.EditorTools.ApkBuilder.Build         # Builds/Pirotecnia.apk
tools/unity.sh edit                                                # tests de edición
tools/unity.sh play                                                # tests de juego
```

Compilar el APK hace que Unity toque solo algunos assets del template y de `ProjectSettings`: revisá `git status` y
descartá esos cambios antes de commitear.

Desde el editor, los pasos de prefabs y escena son **Pirotecnia > Regenerar prefabs y escena**. Ojo: regenerar pisa los cambios
hechos a mano en la escena, los prefabs y los efectos y tortas que vienen de fábrica.

## Agregar una torta sin tocar código

1. En `Assets/Pirotecnia/Data/Cakes/` duplicá una torta (Ctrl/Cmd + D) y ponele un nombre nuevo, por ejemplo `Torta_Mia`.
2. En el Inspector cambiá lo que quieras: `shots` (tiros), `duration` (segundos), `apexMin`/`apexMax` (altura),
   `spreadDeg` (apertura), `pattern`, `effects` (archivos de `Data/Effects`), `finaleShots` y `finaleEffect`
   (posición en `effects` del efecto del final).
3. Menú **Pirotecnia > Regenerar prefabs y escena**.

Aparece en el piso, a la izquierda del mortero (entran cuatro). Tiene que tener al menos un efecto y un tiro.

## Qué falta probar en el visor

Nada de esto está verificado: no hubo un Quest conectado.

- Que instale y arranque, que entre en VR y que respondan los controles, la vibración y el botón de menú.
- FPS reales en Quest 2 y 3 (sobre todo a medianoche con la mesa entera prendida), 72 Hz y foveado.
- Escala, altura de la mesa, cartel de inicio y distancia al reloj.
- Menú de intensidad y carteles del mortero en el visor, y que el nivel Bestial no sature ni moleste.
- Agarrar, tirar, clavar la candela, colgar la batería, meter la bomba en el mortero y prender mechas bajas.
- Comodidad: destellos, caminar y girar con el stick (no hay viñeta que tape los bordes), volumen.
- Si se parece al recuerdo.
