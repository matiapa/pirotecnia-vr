# Implementación: núcleo de simulación (Tarea 1)

## Avance

- Asmdefs `Pirotecnia.Core` y `Pirotecnia.Tests.Edit`, y tests en `Assets/Pirotecnia/Tests/Edit/CoreTests.cs`.
- Rojo: `tools/unity.sh edit` -> `error CS0234: ... 'Core' does not exist in the namespace 'Pirotecnia'`, `error CS0246: 'Shot' / 'Voice' / 'BurstSlot' / 'FireOwner' could not be found`, `exit=1`.
- Implementados los siete archivos en `Assets/Pirotecnia/Scripts/Core/`.
- Verde: `tools/unity.sh edit` (suite completa) -> `tests: 29 ok: 29 fallan: 0 omitidos: 0`, `exit=0`.

## Decisiones (lo que el brief no fijaba)

- `FuseTimer.Lit` sigue en `true` después de consumirse; `Remaining01` queda en 0. Volver a llamar `Light` no la reinicia.
- `ShotPlan`: `shots` es el total, final incluido. Los últimos `finaleShots` usan `finaleEffect` y salen 3 veces más seguido. El último tiro cae en `duration`.
- `ShotPlan`: `spreadDeg` es la apertura total (`tilt` en ±spread/2). `lean` es una variación de ±1,5° (0 en `Straight`).
- `ShotPlan`: `Fan` va del centro hacia afuera alternando lados (5 posiciones); `ZSweep` barre en filas de `ShotPlan.SweepRow = 12` (constante pública agregada); `effectCycle` avanza tiro a tiro.
- `ShotSequencer` no copia el arreglo y supone que viene ordenado por tiempo.
- `Ballistics`: `g` va positiva; las exponenciales se calculan en `double`. El shader, en `float`, puede perder precisión con `k` apenas mayor que 1e-4 (los arrastres reales son del orden de 0,1 o más).
- `BurstBudget`: el tope del pueblo cuenta todos los estallidos activos; con 48 lugares entra mientras haya 28 o menos.
- Commit con `Co-Authored-By: Claude Sonnet 5.6` (el modelo que implementó); `contexto-comun.md` dice Opus 5.6.
