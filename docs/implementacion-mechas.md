# Implementación: mechas, fuego y contagio (Tarea 4)

## Avances
- [x] Tests en rojo
- [x] Implementación
- [x] Spark.shader y materiales
- [x] Captura captures/mecha.png
- [x] Suite completa y commit

## Decisiones
- La `Fuse` va en un objeto ubicado en la base de la mecha (donde sale del cuerpo). `tip` es un hijo; la base es el origen del objeto. El cordón va de la base a `tip` con una curva leve y `tip` se mueve hacia la base mientras se quema. Si `tip` es null o está en el origen no hay cordón.
- Las mechas las avanza un componente interno (`IgnitionDriver`) que se crea solo y corre en `FixedUpdate`.
- El contacto con calor se descuenta al doble de velocidad al separarse (tolera el pulso), no se pone en cero de golpe.
- `Blast` anidado no es recursivo: se encola. Tope de 64 por paso de física; el resto sale en el paso siguiente.
- Azar fijable con `IgnitionWorld.Seed(int)`.
- Como máximo 2 mechas piden luz sostenida, para no quedarse con los lugares de `FlashLights` que usan los estallidos.

## Pruebas
- Rojo: `tools/unity.sh play IgnitionTests` -> `error CS0246: The type or namespace name 'Fuse' could not be found` (ídem `HeatSource`), `exit=1`.
- Primera verde parcial: `tests: 12 ok: 11 fallan: 1` (el fallo era `LogAssert.NoUnexpectedReceived` agarrando un aviso ajeno del editor, "User not signed in"; se sacó, las excepciones igual hacen fallar el test).
- Verde: `tests: 12 ok: 12 fallan: 0`. Suite completa: edit `48/48`, play `17/17`.

## Captura
`captures/mecha.png` (la genera el test `CapturaDeLaMecha`): entera a la izquierda, a la mitad a la derecha. En la primera versión las chispas se veían como óvalos gordos: se afinaron, acortaron su vida y se bajó el brillo propio del cordón.

## Para las tareas siguientes
- Estructura en el prefab: objeto "mecha" en la base (con `Fuse`) y un hijo "punta" asignado a `tip`. No escalar ese objeto.
- `Chispa.mat` (`Pirotecnia/Spark`): sirve para billboard y stretched; usa color y alfa de vértice. Propiedades `_Core` e `_Intensity`.
- `Mecha.mat` usa `Pirotecnia/World` con `_Emission` .45. Los dos se cargan con `Resources.Load` y los crea `CatalogBuilder.BuildEffects`.
- `IgnitionWorld.Reset()` borra los suscriptores de `Blasted` y las mechas registradas: es para tests y recarga; la reposición de la mesa no tiene que llamarlo.
- `Sparks`: la probabilidad es `chancePerSecond * dt` por llamada.

## Archivos
- `Assets/Pirotecnia/Scripts/Runtime/Ignition/` (BlastInfo, Fuse, HeatSource, IgnitionWorld, IgnitionDriver)
- `Assets/Pirotecnia/Shaders/Spark.shader`, `Materials/Resources/Chispa.mat` y `Mecha.mat`
- `Assets/Pirotecnia/Tests/Play/IgnitionTests.cs`; `Editor/CatalogBuilder.cs`; `Tests/Edit/SkyTests.cs` (Spark en el test de shaders)

## Dudas
- Sin probar en el visor: tamaño del cordón (3 mm de diámetro) y si se encuentra bien la punta de noche.

## Revisión: contagio entre mechas
- La brasa de una mecha prendida y no consumida prende a otra punta a 2 cm o menos, con el `holdToLight` de esa otra. Las brasas se juntan una vez por paso de física en una lista reutilizada; sin brasas ni fuentes calientes no se mide ninguna distancia. Lo que se prende en un paso contagia desde el siguiente.
- Rojo: `tools/unity.sh play IgnitionTests` -> `tests: 14 ok: 13 fallan: 1` (`UnaMechaPrendidaPrendeALaQueTocaDespuesDelContacto`, `Expected: True But was: False`).
- Verde: `tools/unity.sh play IgnitionTests` -> `tests: 14 ok: 14 fallan: 0`.
- Ojo para la Tarea 6 y 8: puntas a menos de 2 cm entre sí (tira de petardos, batería) se contagian solas.
