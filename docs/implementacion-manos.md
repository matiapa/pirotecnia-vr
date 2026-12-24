# Implementación: manos, encendedor y mesa (Tarea 5)

## Estado: hecho
Rojo: `tools/unity.sh play HandsTests` con los tests escritos y sin código falló al compilar (`CS0246: Firework, SupplyTable, PlayerSenses`).
Primera corrida con código: 11 tests, 9 ok; los 2 fallos eran del test (con interpolación, mover sólo el `transform` de un Rigidbody no lo teletransporta).
Verde final: suite completa `edit` 48/48 y `play` 30/30 (incluye los 11 de `HandsTests`).
Visual: llama, chispa de piedra y velo revisados en capturas con una prueba temporal (borrada). Sin probar en visor.

## Revisión: los gastados ya no traban la mesa
Cumplida la espera, si lo que ocupa el lugar son sólo `Firework` gastados hace `restockSeconds` o más y sin mano que los tenga, `SupplyTable` los saca con `Firework.Discard` y repone. Cualquier otra cosa (sin gastar, agarrada, encendedor) bloquea como antes y no se borra nada. La espera del resto cuenta desde que quedó gastado (`Firework.SpentAt`).

`tools/unity.sh play HandsTests`
- Rojo (tests nuevos, código viejo): `tests: 14 ok: 13 fallan: 1` (`LoQueSeQuemaQuietoEnSuLugarSeReemplazaALosCuatroSegundosDeGastado`; los otros dos nuevos cuidan lo que ya andaba).
- Verde: `tests: 14 ok: 14 fallan: 0 omitidos: 0`, `exit=0`.

## Archivos
- `Scripts/Runtime/Fireworks/Firework.cs`
- `Scripts/Runtime/Hands/{Lighter,SupplyTable,ResetGesture,PlayerSenses}.cs`
- `Shaders/Resources/Velo.shader` (en Resources para que entre en el build)
- `Scripts/Runtime/Pirotecnia.asmdef`: suma XR Interaction Toolkit, Input System y XR CoreUtils
- `Tests/Play/HandsTests.cs` (incluye `TestFirework` y `TestHand`)

## Para la Tarea 6 (artefactos)
- Heredar de `Firework`; `Awake/Start/OnDestroy` son virtuales: llamar a la base.
- `fuse` se puede asignar en el prefab; si no, se busca en el objeto y sus hijos.
- `OnBurned()` al consumirse la mecha; `Activate()` para lo que no tiene mecha; `Finish()` cuando queda gastado.
- El prefab trae `Rigidbody`, colliders y `XRGrabInteractable`; `Firework` lo configura solo (`Firework.SetUpGrab`).
- No hay evento de prendido: se consulta `Current`. `Held` no cuenta los sockets. `Firework.Live` lista los que existen.

## Para quien arme la escena y los prefabs
- El encendedor necesita malla y collider en el prefab; la llama, el calor y la chispa se arman solos (`flamePoint` = de dónde sale).
- `Lighter.head` y `PlayerSenses.head` vacíos usan la cámara principal.
- Lugares de la mesa: a ras de la tapa (un artefacto a más de 10 cm de su lugar deja de contar como "vecino quieto").

## Decisiones
- El agarre usa velocity tracking, dynamic attach (queda como se lo tomó), modo Single (se pasa de mano) y `throwVelocityScale` por defecto de XRI.
- Encendedor: cinemático fuera de la mano, no se tira; vuelve en 1 s. Se apaga al soltarlo o pasarlo de mano. Ignora el choque con el CharacterController en el cinturón.
- Cinturón: 0,9 m sobre el piso del XR Origin, 25 cm a la derecha y 10 cm adelante; gira cuando la mirada se aleja más de 40 grados.
- Tope de restos: al pasar de 40 se borra el gastado más viejo que no esté en la mano.
- `RestockAll` borra todo `Firework` que no esté en la mano (también los prendidos) y llena la mesa. No toca `IgnitionWorld.Reset()`.
- Explosión cerca (< 1,5 m): vibración a tope; velo, zumbido y oído tapado como mucho cada 0,5 s.

## Dudas
- La vibración usa los `HapticImpulsePlayer` de la escena (el rig base los trae); falta confirmarlo en el visor, igual que el botón de menú.
