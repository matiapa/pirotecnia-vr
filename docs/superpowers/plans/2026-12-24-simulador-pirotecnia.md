# Simulador de pirotecnia: plan de implementación

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Un simulador VR para Quest donde agarrás, prendés y mirás nueve tipos de pirotecnia argentina en una calle de Lamarque, la noche de Navidad.

**Architecture:** Lógica pura y testeable en `Core`; estallidos aéreos en forma cerrada dentro de un shader (posición = función del tiempo), un draw call por estallido; `ParticleSystem` sólo para lo cercano. Escena, mallas, prefabs, datos y sonidos los genera código de editor, repetible.

**Tech Stack:** Unity 6000.3.21f1, URP 17.3, XR Interaction Toolkit 3.5.1, OpenXR (Meta Quest), Vulkan, IL2CPP ARM64, Unity Test Framework 1.6.

**Spec:** `docs/superpowers/specs/2026-12-24-simulador-pirotecnia-design.md`

## Global Constraints

- Trabajar sólo en el worktree `.worktrees/simulador`, rama `feature/simulador-pirotecnia`. No tocar el proyecto raíz ni cerrar el Unity del usuario.
- Unity sólo por `tools/unity.sh` (compile | edit [filtro] | play [filtro] | run Clase.Metodo). Una instancia por vez.
- No descargar nada ni agregar paquetes. No modificar `Assets/Scenes`, `Assets/Samples` ni `Assets/VRTemplateAssets`.
- Todo lo nuevo va en `Assets/Pirotecnia/`. Namespaces `Pirotecnia.Core`, `Pirotecnia`, `Pirotecnia.EditorTools`.
- 72 FPS en Quest 2. Sin HDR, sin bloom ni postproceso, sin depth/opaque texture, MSAA x4, sin sombras en tiempo real.
- Topes: 48 estallidos simultáneos, 150.000 vértices de estrellas, 24 nubes de humo de cielo, 28 voces de audio, 4 destellos de luz, mundo ≤120 draw calls y ≤250.000 triángulos.
- Al pasarse, se sacrifican primero humo y fuegos del pueblo; nunca lo que tiró el jugador.
- Todo shader propio soporta single-pass instanced (macros `UNITY_VERTEX_INPUT_INSTANCE_ID`, `UNITY_SETUP_INSTANCE_ID`, `UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO`, `UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX`).
- Cero asignaciones por frame en los `Update` propios.
- Nadie sale herido: la gente se asusta, corre y se ríe. Sin sangre ni caídos.
- Textos visibles en castellano rioplatense.
- Los `.meta` se commitean junto con su archivo. Commits en castellano con `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
- Cada subagente anota avances, decisiones y salidas de pruebas en `docs/implementacion-<bloque>.md` a medida que trabaja.

## Review Focus

1. **Prender algo en la mano y soltarlo o tirarlo:** la mecha sigue y el objeto no vuelve a la mesa. (Tarea 5)
2. **Mortero mal usado** (vacío, bomba puesta al revés, segunda bomba, bomba ya prendida): vacío no dispara; al revés sale igual; la segunda no entra; la prendida sale o explota en el tubo. (Tarea 6)
3. **Cañita apuntando al piso o suelta en el suelo:** no atraviesa nada, no da NaN y explota igual. (Tarea 6)
4. **Vuela la mesa entera** (40 mechas juntas): se respetan los topes, sin excepciones, y no se pierde ningún estallido del jugador. (Tarea 8)
5. **Sacarse el visor a mitad de una torta:** al volver sigue donde estaba, sin escupir todos los tiros juntos. (Tarea 1)

## Estructura

```
tools/unity.sh
Assets/Pirotecnia/
  Scripts/Core/     Ballistics, FuseTimer, ShotPlan, ShotSequencer, Acoustics, VoiceBudget, BurstBudget
  Scripts/Runtime/
    Sky/            EffectDef, StarMesh, SkyFx, FlashLights
    Sound/          SoundId, SoundBank, SoundField
    Ignition/       Fuse, HeatSource, IgnitionWorld, BlastInfo
    Fireworks/      Firework, TubeLauncher, CakeDef, Projectile, Mortar, MortarShell, Rocket,
                    HandFlare, Fountain, Firecracker, FirecrackerString
    Hands/          Lighter, SupplyTable, BottleHolder, ResetGesture, PlayerSenses
    World/          Villager, Dog, CarAlarm, NochebuenaClock, TownFireworks, StartNotice, QualityBoot
  Shaders/          Star.shader, World.shader, Smoke.shader, Spark.shader, NightSky.shader, Flash.hlsl
  Editor/           AudioSynth, CatalogBuilder, PrefabBuilder, StreetBuilder, SceneBuilder, CaptureTool, ApkBuilder
  Tests/Edit, Tests/Play
  Data, Prefabs, Audio, Materials, Meshes, Scenes/Nochebuena.unity   (generados)
```

Los builders son idempotentes: correrlos dos veces reescribe los mismos assets y conserva los GUID.

---

### Task 1: Núcleo de simulación

**Files:** Create `Scripts/Core/*.cs`, `Pirotecnia.Core.asmdef`, `Tests/Edit/CoreTests.cs`, `Pirotecnia.Tests.Edit.asmdef`; commitear `tools/unity.sh`.

**Produces:**

```csharp
public static class Ballistics {
  public static Vector3 Position(Vector3 p0, Vector3 v0, float drag, Vector3 accel, float t);
  public static Vector3 Velocity(Vector3 v0, float drag, Vector3 accel, float t);
  public static float ApexTime(float vy, float drag, float g);
  public static float SpeedForApex(float height, float drag, float g); }
public sealed class FuseTimer { public FuseTimer(float seconds); public bool Lit {get;} public float Remaining01 {get;}
  public void Light(); public bool Tick(float dt); }           // true una sola vez, al consumirse
public enum CakePattern { Straight, Fan, ZSweep, Random }
public struct Shot { public float time; public float tilt; public float lean; public int effect; } // grados
public static class ShotPlan { public static Shot[] Build(int shots, float duration, CakePattern pattern,
  float spreadDeg, int[] effectCycle, int finaleShots, int finaleEffect, int seed); }
public sealed class ShotSequencer { public const float MaxStep = 0.1f; public ShotSequencer(Shot[] shots);
  public bool Done {get;} public int Tick(float dt, List<Shot> due); }   // limpia y llena due; recorta dt a MaxStep
public static class Acoustics { public const float SoundSpeed = 340f; public static float Delay(float distance);
  public static float LowpassHz(float distance); public static float Gain(float distance, float refDistance); }
public struct Voice { public bool active; public float priority; }
public static class VoiceBudget { public static int Choose(Voice[] voices, float priority); }  // -1 = descartar
public enum FireOwner { Player, Town }
public struct BurstSlot { public bool active; public FireOwner owner; public float startTime; }
public static class BurstBudget { public static int Choose(BurstSlot[] slots, FireOwner owner); }
```

Movimiento con arrastre lineal, idéntico en C# y HLSL: `vt = accel/k`, `p = p0 + vt·t + (v0 − vt)(1 − e^(−kt))/k`; con `k < 1e-4`, parábola.

- [ ] **Step 1: Tests que fallan**

```csharp
float v = Ballistics.SpeedForApex(65f, .15f, 9.81f); float t = Ballistics.ApexTime(v, .15f, 9.81f);
Assert.AreEqual(65f, Ballistics.Position(Vector3.zero, Vector3.up*v, .15f, Vector3.down*9.81f, t).y, .05f);
Assert.AreEqual(0f, Ballistics.Velocity(Vector3.up*v, .15f, Vector3.down*9.81f, t).y, .01f);
// drag 0 coincide con la parábola: v0=10 arriba, t=1 → y=5.095
// FuseTimer(3): sin Light, Tick(10)=false; con Light, Tick(2)=false, Tick(1.1)=true, Tick(1)=false; Light doble no reinicia
var s = ShotPlan.Build(132, 38f, CakePattern.ZSweep, 50f, new[]{0,1}, 12, 2, 7);
Assert.AreEqual(132, s.Length); Assert.LessOrEqual(s[^1].time, 38f); Assert.AreEqual(2, s[^1].effect);
// tiempos no decrecientes; |tilt| ≤ 25; en ZSweep la dirección del barrido se invierte en cada fila; misma semilla = mismo plan
// ShotSequencer: Tick(5f) avanza sólo 0.1 s (visor sacado); sumando pasos de 0.05 salen los 132 tiros una vez cada uno
Assert.AreEqual(1f, Acoustics.Delay(340f), 1e-4f);
Assert.Greater(Acoustics.LowpassHz(10f), Acoustics.LowpassHz(300f)); Assert.GreaterOrEqual(Acoustics.LowpassHz(400f), 1200f);
// VoiceBudget: usa libre; si no hay, pisa la de menor prioridad sólo si es menor que la nueva; si no, -1
// BurstBudget: Town → -1 si ya hay 60 % ocupado; Player siempre obtiene lugar: libre, si no el Town más viejo, si no el Player más viejo
```

- [ ] **Step 2:** `tools/unity.sh edit` → falla por tipos inexistentes.
- [ ] **Step 3:** Implementar las firmas.
- [ ] **Step 4:** `tools/unity.sh edit` → `fallan: 0`.
- [ ] **Step 5:** Commit `feat: núcleo de simulación`.

---

### Task 2: Cielo: estrellas, estallidos y luz

**Files:** Create `Scripts/Runtime/Sky/*`, `Scripts/Runtime/Sound/SoundId.cs` (el enum completo que figura en la Task 3), `Pirotecnia.asmdef`, `Shaders/Star.shader`, `World.shader`, `Smoke.shader`, `NightSky.shader`, `Flash.hlsl`, `Editor/CatalogBuilder.cs`, `Editor/CaptureTool.cs`, `Pirotecnia.Editor.asmdef`, `Tests/Edit/SkyTests.cs`.

**Consumes:** `Ballistics`, `BurstBudget`, `FireOwner`.

**Produces:**

```csharp
public enum StarPattern { Peony, Chrysanthemum, Willow, Palm, Crossette, Crackle, Strobe, Ring, Pearl, Comet, Spinner, Horsetail, Salute }
public sealed class EffectDef : ScriptableObject { public StarPattern pattern; public Color colorA, colorB; public float colorChange01;
  public int stars; public float speed, drag, gravityScale, life, trailSeconds, starSize, splitTime, strobeHz, crackle01;
  public Color flashColor; public float flashPower; public SoundId burstSound; public float soundPower;
  public EffectDef rising; public EffectDef[] palette; }
public sealed class SkyFx : MonoBehaviour { public static SkyFx Instance; public const int MaxBursts = 48;
  public int Burst(EffectDef def, Vector3 pos, Vector3 inherited, int seed, FireOwner owner);
  public int Tail(EffectDef def, Vector3 p0, Vector3 v0, float drag, float duration, int seed, FireOwner owner);
  public void Cut(int handle);                       // el proyectil chocó: la cola deja de emitir
  public void RenderAt(EffectDef def, Vector3 pos, float time, int seed, Camera cam); // para capturas en edit mode
  public Vector3 Wind; public int ActiveCount {get;} }
public sealed class FlashLights : MonoBehaviour { public static FlashLights Instance;
  public void Flash(Vector3 pos, Color color, float power, float seconds);
  public int Hold(Vector3 pos, Color color, float power); public void Move(int id, Vector3 pos, float power); public void Release(int id); }
```

**Decisiones:**
- `StarMesh.Get(pattern, stars)` cachea una malla por patrón: cada estrella es una cinta de N segmentos con dirección unitaria, 4 aleatorios, parámetro de cola `u` y lado. El vertex shader evalúa la posición en `t − u·trailSeconds` y ensancha hacia la cámara. Ancho mínimo de ~1,2 píxeles, bajando brillo, para que no titile.
- Mezcla aditiva, núcleo casi blanco y halo de color dentro del mismo quad: ese es el resplandor.
- Colas de `Comet`, `Horsetail`, `Spinner` y `Willow`: chispas emitidas a lo largo de la trayectoria cerrada, cada una con su tiempo de emisión.
- `Crossette`: cuatro hijas por estrella que coinciden hasta `splitTime` y después se abren en cruz. `Crackle`: al final de la vida cada estrella da 3 a 6 destellos cortos corridos al azar. `Strobe`: parpadeo por hash, desfasado. `Ring`: direcciones en un plano inclinado más un centro de `colorB`.
- `Flash.hlsl` declara `_FlashPos[4]`, `_FlashColor[4]`, `_LampPos[8]`, `_LampColor[8]`. `World.shader`: color de vértice por textura opcional, ambiente nocturno, faroles por vértice, destellos por píxel. `Smoke.shader` usa los mismos destellos.
- Humo de cielo: 1 o 2 nubes por estallido, 12 a 20 s, movidas por `Wind`.

**Catálogo** (`CatalogBuilder.BuildEffects` → `Data/Effects/`):

| Bomba de mortero | Patrón | Colores | Diám. | Vida |
|---|---|---|---|---|
| Peonia | Peony | rojo → azul | 45 m | 2,2 s |
| Crisantemo | Chrysanthemum | verde → plata | 50 m | 2,8 s |
| Sauce | Willow | dorado → ámbar | 40 m | 6 s, cae hasta ~10 m del piso |
| Palmera | Palm (14 brazos gruesos) | dorado, puntas verdes | 45 m | 3 s |
| Crossette | Crossette, abre a 0,9 s | violeta / amarillo | 45 m | 2,4 s |
| Cracker | Crackle | rojo → oro crepitante | 40 m | 3 s |
| Estrobo | Strobe, 9 Hz | blanco | 40 m | 4 s |
| Anillo | Ring | celeste, centro rojo | 45 m | 2,2 s |

De tortas y candela (diám. 15-25 m los que abren): `Perla` (paleta roja, verde, azul, amarilla, violeta, blanca), `CometaCrackling`, `CometaDorado`, `EstruendoTitanio` (Salute), `GiratorioPlata`, `GiratorioOro`, `BombaAzul`, `BombaRoja`, `ColaDeCaballo`, `BombaCracker`, `CrossetteRoja`, `CrossetteVerde`.

- [ ] **Step 1: Tests que fallan**

```csharp
// CatalogBuilder.BuildEffects() deja 20 EffectDef; correrlo de nuevo conserva los GUID
// StarMesh: para cada EffectDef, vértices ≤ 5000; el Crossette tiene 4 hijas por estrella
// 60 Burst de Player seguidos: ActiveCount == 48 y no tira excepción
// RenderAt a t=1 s sobre fondo negro: cada EffectDef enciende >200 píxeles en 512x512; a t=vida+3 s, 0 píxeles
// Distintos de verdad: para cada par de las 8 bombas, la diferencia media absoluta entre imágenes a t=1.5 s es >0.01
// RenderAt dibuja sólo estrellas, sin humo
// Shaders sin errores: ShaderUtil.GetShaderMessages sin severidad Error para los 4
```

- [ ] **Step 2:** `tools/unity.sh edit SkyTests` → falla.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** `tools/unity.sh edit SkyTests` → `fallan: 0`.
- [ ] **Step 5:** `CaptureTool.Effects` escribe `captures/efectos-<nombre>.png`: 4 cuadros (0,3 / 1 / 2 / 3,5 s) con campo visual de 60°, desde 80 m. Mirar todas y corregir lo que no se reconozca como su nombre.
- [ ] **Step 6:** Commit `feat: estallidos aéreos`.

---

### Task 3: Sonido

**Files:** Create `SoundBank` y `SoundField` en `Scripts/Runtime/Sound/` (`SoundId` ya existe), `Editor/AudioSynth.cs`, `Tests/Edit/SoundTests.cs`, `Tests/Play/SoundPlayTests.cs`, `Pirotecnia.Tests.Play.asmdef`.

**Consumes:** `Acoustics`, `VoiceBudget`.

**Produces:**

```csharp
public enum SoundId { MortarThump, ShellBoom, SmallBoom, Salute, Crackle, Whistle, TubePop, FuseHiss, SparklerFizz, FlareBurn, FountainRoar,
  Firecracker, FirecrackerString, LighterClick, Crickets, DogBark, CarAlarm, CrowdMurmur, CrowdCheer, CrowdScare, TownRumble, EarRing, MusicMuffled }
public sealed class SoundField : MonoBehaviour { public static SoundField Instance; public const int MaxVoices = 28;
  public void Play(SoundId id, Vector3 pos, float power = 1f, float pitchJitter = .08f);
  public int Loop(SoundId id, Transform follow, float power); public void Stop(int handle, float fade = .15f);
  public void Muffle(float seconds); }
```

**Decisiones:** `AudioSynth.BuildAll` escribe WAV mono 16 bit 44,1 kHz con semilla fija, 2 a 4 variantes para los estallidos. Explosión = transitorio corto + ruido filtrado que cae + grave de 35-70 Hz + cola. `Play` espera `Acoustics.Delay`, aplica filtro y agrega un eco a 0,25-0,6 s, más bajo y apagado. `MusicMuffled` es un ritmo original tapado por paredes; ninguna canción existente.

- [ ] **Step 1: Tests que fallan:** cada `SoundId` tiene al menos un clip; ninguno satura (pico ≤0,98) ni es mudo (RMS >0,005); los loops empalman con salto <0,05. En Play: algo a 340 m suena entre 0,95 y 1,1 s después; 100 `Play` juntos no pasan de 28 voces.
- [ ] **Step 2:** Correr `edit SoundTests` y `play SoundPlayTests` → fallan.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** Ambos → `fallan: 0`.
- [ ] **Step 5:** Commit `feat: sonido sintetizado con distancia`.

---

### Task 4: Mecha, fuego y contagio

**Files:** Create `Scripts/Runtime/Ignition/*`, `Shaders/Spark.shader`, `Tests/Play/IgnitionTests.cs`.

**Consumes:** `FuseTimer`, `SoundField`.

**Produces:**

```csharp
public struct BlastInfo { public Vector3 pos; public float radius, power; public FireOwner owner; }
public static class IgnitionWorld { public static event Action<BlastInfo> Blasted;
  public static void Blast(BlastInfo b);                              // empuja, prende mechas y avisa
  public static void Sparks(Vector3 pos, float radius, float chancePerSecond, float dt);
  public static void Register(Fuse f); public static void Unregister(Fuse f);
  public static void Register(HeatSource h); public static void Unregister(HeatSource h); public static void Reset(); }
public sealed class Fuse : MonoBehaviour { public float seconds; public Transform tip; public float holdToLight; // s de contacto
  public bool Lit {get;} public event Action Burned; public void Light(); }
public sealed class HeatSource : MonoBehaviour { public float radius = .025f; public bool hot; }
```

**Decisiones:** chequeo por distancia en `FixedUpdate`, sin colliders. `Blast` prende con seguridad dentro del 50 % del radio y con probabilidad decreciente hasta el borde. La mecha se acorta a la vista, chispea y sisea. No se apaga.

- [ ] **Step 1: Tests que fallan:** calor sobre la punta `holdToLight` segundos prende, menos no; `Burned` sale una vez; `Blast` prende la mecha a 0,3 radios y no la que está a 2 radios; un cuerpo rígido cercano recibe impulso; destruir una mecha prendida no tira excepción.
- [ ] **Step 2:** `tools/unity.sh play IgnitionTests` → falla.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** `fallan: 0`.
- [ ] **Step 5:** Commit `feat: mechas y contagio`.

---

### Task 5: Agarrar, prender y reponer

**Files:** Create `Lighter, SupplyTable, ResetGesture, PlayerSenses` en `Scripts/Runtime/Hands/`, `Scripts/Runtime/Fireworks/Firework.cs`, `Tests/Play/HandsTests.cs`.

**Consumes:** `Fuse`, `HeatSource`, `IgnitionWorld`, `SoundField`, `FlashLights`.

**Produces:**

```csharp
public abstract class Firework : MonoBehaviour { public enum State { Idle, Fusing, Active, Spent }
  public State Current {get;} public FireOwner owner; protected abstract void OnBurned(); protected void Finish(); }
public sealed class Lighter : MonoBehaviour { public void SetFlame(bool on); }
public sealed class SupplyTable : MonoBehaviour { public GameObject[] prefabs; public Transform[] slots; public float restockSeconds = 4f; public void RestockAll(); }
public sealed class ResetGesture : MonoBehaviour { public float holdSeconds = 2f; }
public sealed class PlayerSenses : MonoBehaviour { public static PlayerSenses Instance; public void Rumble(Vector3 pos, float power, float seconds); }
```

**Decisiones:** `XRGrabInteractable` con velocity tracking para poder tirar. Encendedor: gatillo = llama, con chispa y luz tenue; si se suelta, vuelve al cinturón (a la derecha, 0,9 m de alto) en 1 s. Se repone un lugar cuando lo que había está a más de 0,6 m o ya se prendió. Restos: tope de 40, se borra el más viejo que no esté agarrado ni activo. `PlayerSenses` escucha `Blasted`: a menos de 1,5 m, velo blanco de 0,15 s, vibración a tope, `EarRing` y `Muffle(4)`; vibración decreciente hasta 12 m. Reinicio: botón de menú 2 s.

- [ ] **Step 1: Tests que fallan:** prendido en la mano y soltado, sigue `Fusing` y termina, y no vuelve a la mesa; el lugar se repone a los 4 s; algo movido 0,2 m no duplica; con 60 restos quedan 40; `RestockAll` no borra lo que está agarrado; explosión a 1 m aturde, a 20 m no.
- [ ] **Step 2:** `tools/unity.sh play HandsTests` → falla.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** `fallan: 0`.
- [ ] **Step 5:** Commit `feat: manos, encendedor y mesa`.

---

### Task 6: Los nueve artefactos

**Files:** Create el resto de `Scripts/Runtime/Fireworks/*`, `Scripts/Runtime/Hands/BottleHolder.cs` (`XRSocketInteractor` que sólo acepta `Rocket`), `Editor/PrefabBuilder.cs`, agregar tortas a `CatalogBuilder`, `Tests/Play/FireworksTests.cs`.

**Consumes:** todo lo anterior.

**Produces:** `CakeDef : ScriptableObject { int shots; float duration, apexMin, apexMax, spreadDeg; CakePattern pattern; EffectDef[] effects; int finaleShots; int finaleEffect; }`, `TubeLauncher` (lo usan candela y tortas), `Projectile.Launch(EffectDef def, Vector3 pos, Vector3 vel, float burstTime, FireOwner owner)`, y prefabs en `Prefabs/`: `Canita, Candela, Mortero, Bomba_<8>, Torta_<6>, Estrellita, Bengala, Volcan, Bateria, Petardo, Encendedor, Botella`.

| Prefab | Valores |
|---|---|
| Canita | mecha 3 s; empuje 1,1 s; silbido; 30-40 m; tiro final; varilla 45 cm. Libre: se desvía al azar; sobre botella o mano: sale por su eje |
| Candela | mecha 4 s; 10 perlas cada 1,5 s; 15-20 m; retroceso: vibración 0,3 y pequeño cabeceo |
| Mortero | tubo 2,5"; bomba con mecha larga de 5 s; sube a 60-70 m; retroceso que voltea el tubo si está mal apoyado |
| Torta_Perlas | 48 / 25 s, Random 20°, `Perla` |
| Torta_Crackling | 19 / 25 s, Fan 30°, `CometaCrackling` |
| Torta_CometasDorados | 25 / 30 s, Fan 40°, `CometaDorado`, final 5 × `EstruendoTitanio` |
| Torta_Giratorios | 36 / 55 s, Fan 30°, `GiratorioPlata, GiratorioOro, BombaAzul` |
| Torta_ColaDeCaballo | 50 / 45 s, Fan 35°, `ColaDeCaballo, BombaRoja, BombaAzul`, final 8 × `BombaCracker` |
| Torta_Abanico | 132 / 38 s, ZSweep 50°, `CrossetteRoja, CrossetteVerde`, final 12 × `BombaCracker` |
| Estrellita | alambre 20 cm; contacto 1 s; 40 s; chispas doradas ramificadas; la punta es `HeatSource` |
| Bengala | contacto 1 s; 45 s; roja, verde o blanca al azar; luz `Hold` fuerte y humo teñido |
| Volcan | mecha 3 s; 30 s; crece a 3 m; dorado → color → cracker; `Sparks` en 1,5 m |
| Bateria | mecha 3 s; 100 petardos en 8 s; saltos y papel rojo |
| Petardo | mecha 3 s; `Blast` radio 2 m; humo y papelitos |

Mecha de tortas: 5 s. Alturas de tortas: 25-45 m; perlas 15-20 m. Cada tiro varía ±8 % de altura y ±2° de ángulo.

**Decisiones:** los tiros salen por el `up` real del objeto en ese instante: volcado, dispara de costado. `Projectile` hace raycast entre posiciones sucesivas; si choca, rebota una vez perdiendo 60 % y estalla a los 0,3 s, o estalla ahí si ya le tocaba. Lo que estalla a menos de 6 m del piso llama a `Blast`. Tapas y etiquetas con texturas generadas, papel de colores y nombre inventado.

- [ ] **Step 1: Tests que fallan**

```csharp
// Cada prefab: Light() → llega a Spent dentro de su duración + mecha + 8 s (con Time.captureDeltaTime = 1/60; nunca subir timeScale, porque ShotSequencer recorta el paso)
// Torta_<X>: dispara exactamente sus tiros; volcada 90°, la velocidad media de salida tiene |y| < 0.35 del módulo
// Mortero vacío prendido: no lanza. Bomba al revés: sale por la boca. Segunda bomba: rechazada. Bomba ya prendida al entrar: sale
// Bomba de mortero: estalla entre 58 y 72 m con el tubo derecho
// Canita apuntando al piso: nunca y < -0.05, ninguna posición NaN, termina en Spent
// Estrellita prendida acercada a otra: la segunda se prende
// Bateria: 100 estallidos; Petardo a 0.5 m de otro lo prende
```

- [ ] **Step 2:** `tools/unity.sh play FireworksTests` → falla.
- [ ] **Step 3:** Implementar; `tools/unity.sh run Pirotecnia.EditorTools.PrefabBuilder.BuildAll`.
- [ ] **Step 4:** `fallan: 0`.
- [ ] **Step 5:** `CaptureTool.Props` → `captures/objetos.png`, todos con iluminación neutra, y `captures/mano-*.png` con estrellita, bengala y volcán prendidos. Mirarlas y corregir.
- [ ] **Step 6:** Commit `feat: los nueve artefactos`.

---

### Task 7: La calle, la gente y el reloj

**Files:** Create `Scripts/Runtime/World/*`, `Editor/StreetBuilder.cs`, `Editor/SceneBuilder.cs`, `Tests/Edit/SceneTests.cs`, `Tests/Play/WorldTests.cs`.

**Consumes:** prefabs, `IgnitionWorld.Blasted`, `SkyFx`, `SoundField`.

**Produces:** `SceneBuilder.BuildAll()` → `Scenes/Nochebuena.unity`, primera del build (SampleScene sale de la lista, el archivo queda igual). `NochebuenaClock { float secondsToMidnight = 180f; event Action Midnight; }`. `TownFireworks { float intensity; }`.

**Decisiones:**
- Cuadra de 100 m: calzada de 9 m, cordón, veredas de 4 m con tierra y pasto, 10 a 12 casas bajas variadas (revoque, ladrillo, chapa, rejas, tapiales, tanque de agua), postes con cables, 6 faroles naranjas, álamos al fondo, luces navideñas en 4 frentes, mesa con sidra y pan dulce, reposeras, un auto. Mallas estáticas combinadas por material.
- Cielo: `NightSky.shader` con estrellas y Vía Láctea tenue; sin luna.
- Rig: prefab `Complete XR Origin Set Up Variant`, en la vereda, frente a la mesa de pirotecnia. `TeleportationArea` en calle y veredas; límites a los 100 m. Materiales de los controles visibles de noche.
- Nueve personas de geometría redondeada (~2.500 triángulos), ropa y tamaños variados, tres chicos, dos con estrellitas. `Villager`: `Idle, Talk, LookUp, CoverEars, Flee, Laugh`; huye de un `Blast` a menos de 6 m, en dirección opuesta y sin salir de la cuadra, y vuelve a los 5-8 s. Movimiento por código, con desfase propio.
- Perro: ladra con estallidos a menos de 40 m y se esconde bajo el auto si son a menos de 10. Alarma del auto con `Blast` a menos de 5 m, 12 s.
- A las doce: `CrowdCheer`, `TownFireworks.intensity` pasa de 0,1 a 1 durante 4 minutos y baja a 0,25. Fuegos del pueblo a 80-300 m, con `FireOwner.Town`.
- `StartNotice`: cartel en el mundo con "Este juego tiene destellos fuertes y luces que parpadean. Si sos fotosensible, no lo uses. Apretá el gatillo para arrancar." El reloj corre al cerrarlo.

- [ ] **Step 1: Tests que fallan:** la escena abre sin scripts faltantes y tiene 1 rig, 1 `SupplyTable`, 9 `Villager`, 1 `SkyFx`, 1 `SoundField`; triángulos y renderers dentro de los topes; `Nochebuena` es la escena 0 y `SampleScene.unity` no cambió en git. En Play: `Blast` a 3 m hace huir y después volver; `Midnight` sale una vez; ninguna persona termina fuera de la cuadra tras 20 `Blast`.
- [ ] **Step 2:** `edit SceneTests` y `play WorldTests` → fallan.
- [ ] **Step 3:** Implementar; `run Pirotecnia.EditorTools.SceneBuilder.BuildAll`.
- [ ] **Step 4:** Ambos → `fallan: 0`.
- [ ] **Step 5:** `CaptureTool.Street` → 6 vistas a 1,65 m de altura: calle a cada lado, mesa, gente de cerca, frente con luces y calle bajo un estallido. Mirarlas y corregir.
- [ ] **Step 6:** Commit `feat: calle, gente y medianoche`.

---

### Task 8: Integración, rendimiento y APK

**Files:** Create `Scripts/Runtime/World/QualityBoot.cs`, `Editor/ApkBuilder.cs`, `Tests/Play/IntegrationTests.cs`, `README.md`; Modify `ProjectSettings/ProjectSettings.asset`, asset URP propio en `Assets/Pirotecnia/Data/`.

**Decisiones:** perfil URP nuevo asignado a Android (MSAA x4, sin HDR, sin sombras, sin luces adicionales). `QualityBoot`: 72 Hz y foveado fijo alto; en Quest 3/3S, 1,5 veces más estrellas, sin pasar los topes. `Time.maximumDeltaTime = 0.1`. Identificador `com.pirotecnia.lamarque`, nombre "Pirotecnia". `ApkBuilder.Build` → `Builds/Pirotecnia.apk` (development, firma de depuración).

- [ ] **Step 1: Tests que fallan:** en `Nochebuena`, prender todas las mechas de la mesa: 60 s sin excepciones, `ActiveCount ≤ 48`, voces ≤28, ningún estallido `Player` rechazado, y la mesa se repone; recorrido completo de una torta con encendedor real (llama arrimada a la punta); cero basura por frame en reposo (`GC.Alloc` del código propio); reinicio con todo encendido deja la calle limpia.
- [ ] **Step 2:** `tools/unity.sh play IntegrationTests` → falla.
- [ ] **Step 3:** Implementar.
- [ ] **Step 4:** `tools/unity.sh edit` y `tools/unity.sh play` completos → `fallan: 0`.
- [ ] **Step 5:** Verificar >5 GB libres y correr `tools/unity.sh run Pirotecnia.EditorTools.ApkBuilder.Build` → existe `Builds/Pirotecnia.apk`, sin errores de shader.
- [ ] **Step 6:** README: controles, cómo instalar, cómo regenerar todo, cómo agregar una torta. Commit `feat: integración y build para Quest`.

---

## Queda para la prueba con el visor

FPS reales, escala, vibración, comodidad y parecido con el recuerdo. Nada de eso se da por verificado antes.
