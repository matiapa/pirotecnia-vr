using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Pirotecnia.Tests
{
    /// <summary>El juego entero, sobre la escena de verdad.</summary>
    public class IntegrationTests
    {
        const float Dt = 1f / 60f;
        readonly List<string> errors = new List<string>();

        [UnitySetUp]
        public IEnumerator Load()
        {
            IgnitionWorld.Reset();
            IgnitionWorld.Seed(99);
            Random.InitState(7);
            yield return SceneManager.LoadSceneAsync("Nochebuena", LoadSceneMode.Single);
            Time.captureDeltaTime = Dt;
            errors.Clear();
            Application.logMessageReceived += Listen;
            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Application.logMessageReceived -= Listen;
            Time.captureDeltaTime = 0f;
            var loaded = SceneManager.GetActiveScene();
            var next = SceneManager.CreateScene("vacia " + Time.frameCount);
            SceneManager.SetActiveScene(next);
            yield return SceneManager.UnloadSceneAsync(loaded);
            Projectile.Clear();
            Fx.Clear();
            IgnitionWorld.Reset();
        }

        void Listen(string message, string stack, LogType type)
        {
            // El editor por consola avisa cosas propias que no son del juego.
            if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && !message.Contains("signed in"))
                errors.Add(message + "\n" + stack);
        }

        void AssertNoErrors() => Assert.IsEmpty(errors, string.Join("\n---\n", errors.Take(5)));

        static IEnumerator Seconds(float s)
        {
            for (int i = Mathf.CeilToInt(s / Dt); i > 0; i--) yield return null;
        }

        static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>();

        static void LightAll()
        {
            foreach (var f in Firework.Live.ToArray())
            {
                var fuse = f.GetComponentInChildren<Fuse>();
                if (fuse != null) fuse.Light();
            }
        }

        [UnityTest]
        public IEnumerator TodaLaMesaPrendidaALaMedianoche()
        {
            Find<StartNotice>().Close();
            NochebuenaClock.Instance.Advance(NochebuenaClock.Instance.secondsToMidnight);
            yield return Seconds(4f);
            var town = Find<TownFireworks>();
            Assert.Greater(town.intensity, .9f, "el pueblo no está a pleno");
            var table = Find<SupplyTable>();
            var sky = SkyFx.Instance;
            var sound = SoundField.Instance;
            LightAll();

            int bursts = 0, voices = 0, vertices = 0;
            for (int i = 0; i < 3600; i++)
            {
                yield return null;
                bursts = Mathf.Max(bursts, sky.ActiveCount);
                voices = Mathf.Max(voices, sound.ActiveVoices);
                vertices = Mathf.Max(vertices, sky.ActiveVertices);
            }
            Debug.Log($"[test] máximos: estallidos {bursts}, voces {voices}, vértices {vertices}");
            AssertNoErrors();
            Assert.LessOrEqual(bursts, SkyFx.MaxBursts);
            Assert.LessOrEqual(voices, SoundField.MaxVoices);
            Assert.LessOrEqual(vertices, SkyFx.MaxVertices);
            Assert.AreEqual(0, sky.RejectedPlayer, "estallidos del jugador rechazados");
            Assert.AreEqual(0, Projectile.RejectedPlayer, "tiros del jugador rechazados");

            // Lo repuesto al lado de algo que arde se vuelve a prender: hay que esperar a que se corte la cadena de
            // verdad, no un tiempo fijo. Recién ahí la mesa termina de reponerse (con ordenar lo olvidado incluido).
            bool Burning() => Firework.Live.Any(f => f.Current == Firework.State.Active || f.Current == Firework.State.Fusing);
            float waited = 0f;
            for (; waited < 300f && Burning(); waited += Dt) yield return null;
            Debug.Log($"[test] la cadena duró {waited:0} s más");
            Assert.IsFalse(Burning(), "la cadena no se corta nunca");
            yield return Seconds(table.restockSeconds * 3f + 2f);
            AssertNoErrors();

            var missing = new List<string>();
            for (int i = 0; i < table.slots.Length; i++)
            {
                var at = table.slots[i].position;
                if (!Firework.Live.Any(f => f.name.StartsWith(table.prefabs[i].name) && f.Current == Firework.State.Idle
                    && (f.transform.position - at).sqrMagnitude < .36f))
                    missing.Add(table.slots[i].name + " [" + string.Join(" ", Firework.Live
                        .Where(f => (f.transform.position - at).sqrMagnitude < .09f)
                        .Select(f => f.name + ":" + f.Current + " " + Vector3.Distance(f.transform.position, at).ToString("0.00"))) + "]");
            }
            Assert.IsEmpty(missing, "sin reponer: " + string.Join(", ", missing));
        }

        TestHand Grab(Component thing)
        {
            var go = new GameObject("mano de prueba");
            go.transform.position = thing.transform.position;
            var hand = go.AddComponent<TestHand>();
            var manager = Find<XRInteractionManager>();
            hand.interactionManager = manager;
            manager.SelectEnter((IXRSelectInteractor)hand, thing.GetComponent<XRGrabInteractable>());
            return hand;
        }

        /// <summary>Lleva la llama (la mano) a la punta de la mecha y la deja ahí hasta que prende.</summary>
        static IEnumerator LightWith(TestHand hand, Lighter lighter, Fuse fuse, float tilt = 0f)
        {
            var heat = lighter.GetComponentInChildren<HeatSource>();
            var grab = lighter.GetComponent<XRGrabInteractable>();
            grab.activated.Invoke(new ActivateEventArgs());
            Assert.IsTrue(heat.hot, "el gatillo no prende la llama");
            hand.transform.rotation = Quaternion.Euler(tilt, 0f, 0f);
            hand.transform.position += Vector3.up * .25f;
            yield return Seconds(.4f);
            // Con el agarre quieto: dónde queda la llama respecto de la mano.
            var offset = heat.transform.position - hand.transform.position;
            float closest = float.MaxValue, waited = 0f;
            while (!fuse.Lit && waited < fuse.holdToLight + 3f)
            {
                hand.transform.position = fuse.TipPosition - offset;
                yield return null;
                waited += Dt;
                closest = Mathf.Min(closest, Vector3.Distance(fuse.TipPosition, heat.transform.position));
            }
            Assert.Less(Vector3.Angle(lighter.transform.up, Vector3.up), tilt + 3f, "el encendedor no está como se pidió");
            grab.deactivated.Invoke(new DeactivateEventArgs());
            Assert.IsTrue(fuse.Lit, $"no prendió; lo más cerca {closest}, al final {Vector3.Distance(fuse.TipPosition, heat.transform.position)}, caliente {heat.hot}, agarrado {grab.isSelected}");
        }

        static TubeLauncher Cake(string name) =>
            Firework.Live.OfType<TubeLauncher>().First(t => t.name.StartsWith(name));

        [UnityTest]
        public IEnumerator UnaTortaEnteraConElEncendedor()
        {
            Find<StartNotice>().Close();
            var cake = Cake("Torta_Crackling");
            var lighter = Find<Lighter>();
            var hand = Grab(lighter);
            yield return Seconds(.3f);
            yield return LightWith(hand, lighter, cake.GetComponentInChildren<Fuse>());
            hand.transform.position += new Vector3(0f, .3f, -.6f);
            for (float t = 0f; t < 60f && cake != null && cake.Current != Firework.State.Spent; t += Dt) yield return null;
            Assert.AreEqual(Firework.State.Spent, cake.Current);
            Assert.AreEqual(cake.def.shots, cake.Shots);
            AssertNoErrors();
            Object.Destroy(hand.gameObject);
        }

        [UnityTest]
        public IEnumerator BombaAlMorteroPrendidaConElEncendedorEstallaArriba()
        {
            Find<StartNotice>().Close();
            var mortar = Firework.Live.OfType<Mortar>().First();
            var shell = Firework.Live.OfType<MortarShell>().First();
            var body = shell.GetComponent<Rigidbody>();
            body.position = mortar.Mouth + Vector3.up * .02f;
            shell.transform.position = body.position;
            yield return Seconds(1f);
            Assert.AreSame(shell, mortar.Loaded, "la bomba no entró");

            var apexes = new List<float>();
            var effect = shell.effect;
            void Exploded(EffectDef def, Vector3 at)
            {
                if (def == effect) apexes.Add(at.y);
            }
            Projectile.Exploded += Exploded;
            var lighter = Find<Lighter>();
            var hand = Grab(lighter);
            yield return Seconds(.3f);
            yield return LightWith(hand, lighter, shell.fuse);
            hand.transform.position += new Vector3(0f, .3f, -.6f);
            for (float t = 0f; t < 20f && apexes.Count == 0; t += Dt) yield return null;
            Projectile.Exploded -= Exploded;
            Assert.AreEqual(1, apexes.Count);
            Assert.Greater(apexes[0], 55f);
            AssertNoErrors();
            Object.Destroy(hand.gameObject);
        }

        static IEnumerator LightTilted(string name, float tilt)
        {
            Find<StartNotice>().Close();
            yield return Seconds(.5f);
            var firework = Firework.Live.First(f => f.name.StartsWith(name));
            var lighter = Find<Lighter>();
            var test = new IntegrationTests();
            var hand = test.Grab(lighter);
            yield return Seconds(.3f);
            yield return LightWith(hand, lighter, firework.GetComponentInChildren<Fuse>(), tilt);
            Object.Destroy(hand.gameObject);
        }

        // Los tres que pide el diseño y, además, lo más bajo que hay en la mesa.
        static readonly string[] ToLight = { "Torta_Crackling", "Volcan", "Petardo", "Bateria", "Candela", "Estrellita" };

        [UnityTest]
        public IEnumerator ConElEncendedorParadoSePrende([ValueSource(nameof(ToLight))] string name)
        {
            yield return LightTilted(name, 0f);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator ConElEncendedorInclinadoSePrende([ValueSource(nameof(ToLight))] string name)
        {
            yield return LightTilted(name, 30f);
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator PrenderUnPetardoNoPrendeAlVecino([Values(0f, 30f)] float tilt)
        {
            Find<StartNotice>().Close();
            yield return Seconds(.5f);
            var petards = Firework.Live.OfType<Firecracker>().Where(f => f.name.StartsWith("Petardo")).ToArray();
            var chosen = petards[1];
            var near = petards.Where(p => p != chosen && Vector3.Distance(p.transform.position, chosen.transform.position) < .11f)
                .Select(p => p.GetComponentInChildren<Fuse>()).ToArray();
            Assert.IsTrue(near.Any(f => Vector3.Distance(f.TipPosition, chosen.GetComponentInChildren<Fuse>().TipPosition) < .07f),
                "no hay un vecino a 6,5 cm");
            var lighter = Find<Lighter>();
            var hand = Grab(lighter);
            yield return Seconds(.3f);
            var fuse = chosen.GetComponentInChildren<Fuse>();
            yield return LightWith(hand, lighter, fuse, tilt);
            // Un segundo más con la llama encima de la misma punta.
            lighter.GetComponent<XRGrabInteractable>().activated.Invoke(new ActivateEventArgs());
            yield return Seconds(1f);
            Assert.IsEmpty(near.Where(f => f.Lit).Select(f => f.transform.parent.position).ToArray(), "prendió al vecino");
            AssertNoErrors();
            Object.Destroy(hand.gameObject);
        }

        [UnityTest]
        public IEnumerator LosSueltosSinUsarTienenTope()
        {
            Find<StartNotice>().Close();
            yield return Seconds(1f);
            var table = Find<SupplyTable>();
            int onTable = Firework.Live.Count;
            Firework Spawn(string name, int i)
            {
                var prefab = table.prefabs.First(p => p.name == name);
                return Object.Instantiate(prefab, new Vector3(-3f + i % 20 * .3f, .5f, -3f - i / 20 * .3f), Quaternion.identity)
                    .GetComponent<Firework>();
            }
            // Estos son más viejos que todo lo demás y no se pueden sacar.
            var held = Spawn("Petardo", 0);
            var hand = Grab(held);
            var lit = Spawn("Volcan", 1);
            // Lejos: sus chispas prenden lo que tenga al lado.
            lit.transform.position = lit.GetComponent<Rigidbody>().position = new Vector3(6f, .5f, -3f);
            lit.GetComponentInChildren<Fuse>().Light();
            var mortar = Firework.Live.OfType<Mortar>().First();
            mortar.transform.position = mortar.GetComponent<Rigidbody>().position = new Vector3(-4f, .1f, -2f);
            yield return Seconds(1f);
            var loose = new List<Firework>();
            for (int i = 0; i < SupplyTable.MaxLoose; i++) loose.Add(Spawn("Petardo", 2 + i));
            yield return Seconds(1f);
            // El mortero que quedó tirado ya se repuso en su lugar: ahora hay dos y cuenta como suelto.
            yield return Seconds(table.restockSeconds + 1f);
            Assert.IsTrue(mortar == null, "el mortero viejo era el más antiguo de los sueltos");
            Assert.IsTrue(loose.All(f => f != null), "sacó de más");
            var last = Spawn("Petardo", 50);
            yield return Seconds(1f);
            Assert.IsTrue(loose[0] == null, "no sacó el más viejo");
            Assert.IsTrue(loose.Skip(1).All(f => f != null) && last != null);
            Assert.IsTrue(held != null && lit != null, "sacó algo en uso");
            Assert.AreEqual(1, Firework.Live.OfType<Mortar>().Count());
            AssertNoErrors();
            Object.Destroy(hand.gameObject);
        }

        [UnityTest]
        public IEnumerator ElUnicoMorteroNoSeSaca()
        {
            Find<StartNotice>().Close();
            yield return Seconds(1f);
            var table = Find<SupplyTable>();
            var mortar = Firework.Live.OfType<Mortar>().First();
            // Sin reposición, así queda uno solo.
            table.restockSeconds = 1000f;
            mortar.transform.position = mortar.GetComponent<Rigidbody>().position = new Vector3(-4f, .1f, -2f);
            yield return Seconds(1f);
            var prefab = table.prefabs.First(p => p.name == "Petardo");
            for (int i = 0; i < SupplyTable.MaxLoose + 5; i++)
                Object.Instantiate(prefab, new Vector3(-3f + i % 20 * .3f, .5f, -3f - i / 20 * .3f), Quaternion.identity);
            yield return Seconds(1f);
            Assert.IsTrue(mortar != null);
            AssertNoErrors();
        }

        /// <summary>Qué parte de la pantalla se aclara mucho con un estallido visto desde esa distancia.</summary>
        static IEnumerator Covered(float distance, Action<float> result)
        {
            const int Size = 256;
            var cam = Camera.main;
            var target = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = target;
            var eye = cam.gameObject.AddComponent<Photographer>();
            eye.cam = cam;
            cam.transform.position = new Vector3(0f, 1.65f, -6.6f);
            cam.transform.LookAt(cam.transform.position + new Vector3(0f, 1f, 1f));
            IEnumerator Shoot()
            {
                eye.wanted = true;
                while (eye.wanted) yield return null;
            }
            yield return Shoot();
            var before = eye.shot;
            var effect = Find<TownFireworks>().effects.OrderByDescending(e => e.starSize).First();
            SkyFx.Instance.Burst(effect, cam.transform.position + cam.transform.forward * distance, Vector3.zero, 3, FireOwner.Player);
            yield return Seconds(.6f);
            yield return Shoot();
            int bright = 0;
            for (int i = 0; i < before.Length; i++)
                if (eye.shot[i].r + eye.shot[i].g + eye.shot[i].b - before[i].r - before[i].g - before[i].b > 150) bright++;
            Object.Destroy(eye);
            cam.targetTexture = null;
            Object.Destroy(target);
            result((float)bright / before.Length);
        }

        /// <summary>Con la mesa prendida revientan cosas al lado de la cara: no pueden taparlo todo.</summary>
        [UnityTest]
        public IEnumerator UnEstallidoCercaNoTapaLaPantalla()
        {
            Find<StartNotice>().Close();
            yield return Seconds(1f);
            float near = 0f;
            yield return Covered(8f, f => near = f);
            Debug.Log($"[test] cubierto a 8 m: {near:P1}");
            // Sin el recorte por cercanía tapaba un tercio; las estrellas solas llenan bastante menos.
            Assert.Less(near, .2f);
        }

        [UnityTest]
        public IEnumerator LasMechasDeLasTortasEstanSueltasYNoPrendenAOtra()
        {
            Find<StartNotice>().Close();
            yield return Seconds(.5f);
            var all = Firework.Live.ToArray().Select(f => f.GetComponentInChildren<Fuse>()).Where(f => f != null).ToArray();
            var cakes = Firework.Live.Where(f => f.name.StartsWith("Torta_")).Select(f => f.GetComponentInChildren<Fuse>()).ToArray();
            Assert.AreEqual(6, cakes.Length);
            foreach (var fuse in cakes)
            {
                // Hacia quien está frente a la mesa (-z), por delante de la caja.
                var box = fuse.GetComponentInParent<TubeLauncher>().GetComponent<BoxCollider>().bounds;
                Assert.Less(fuse.TipPosition.z, box.min.z - .02f, fuse.transform.parent.name + ": la punta no sale al frente");
                foreach (var other in all.Where(o => o != fuse))
                    Assert.GreaterOrEqual(Vector3.Distance(fuse.TipPosition, other.TipPosition), .05f,
                        fuse.transform.parent.name + " / " + other.transform.parent.name);
            }
            var lighter = Find<Lighter>();
            var hand = Grab(lighter);
            yield return Seconds(.3f);
            var lit = new List<Fuse>();
            foreach (var fuse in cakes)
            {
                yield return LightWith(hand, lighter, fuse, 0f);
                lit.Add(fuse);
                Assert.IsEmpty(all.Where(o => o.Lit && !lit.Contains(o) && !cakes.Contains(o)).Select(o => o.transform.parent.name).ToArray());
                if (lit.Count == 1) Assert.AreEqual(1, all.Count(o => o.Lit), "prendió otra además de la elegida");
                hand.transform.position += new Vector3(0f, .4f, -.3f);
            }
            AssertNoErrors();
            Object.Destroy(hand.gameObject);
        }

        [UnityTest]
        public IEnumerator UnaTortaDejaHumo()
        {
            Find<StartNotice>().Close();
            yield return Seconds(1f);
            // La de perlas no estalla: el humo es el de la torta.
            var cake = Cake("Torta_Perlas");
            int before = SkyFx.Instance.SmokeCount;
            cake.GetComponentInChildren<Fuse>().Light();
            for (float t = 0f; t < 20f && cake.Shots < 2; t += Dt) yield return null;
            yield return null;
            Assert.Greater(SkyFx.Instance.SmokeCount, before);
        }

        [UnityTest]
        public IEnumerator AMedianocheHayBrumaEnLaCalleSinPasarLosTopes()
        {
            Find<StartNotice>().Close();
            yield return Seconds(2f);
            Assert.AreEqual(0, SkyFx.Instance.HazeCount, "antes de las doce no hay bruma");
            NochebuenaClock.Instance.Advance(NochebuenaClock.Instance.secondsToMidnight);
            int most = 0;
            for (int i = 0; i < 1800; i++)
            {
                yield return null;
                most = Mathf.Max(most, SkyFx.Instance.SmokeCount);
            }
            Assert.GreaterOrEqual(SkyFx.Instance.HazeCount, 3);
            Assert.LessOrEqual(SkyFx.Instance.HazeCount, SkyFx.MaxHaze);
            Assert.LessOrEqual(most, SkyFx.MaxPuffs);
            AssertNoErrors();
        }

        /// <summary>Los Update de todo lo propio que está vivo en la escena.</summary>
        static List<(string name, Action run)> OwnUpdates()
        {
            var list = new List<(string, Action)>();
            var runtime = typeof(Firework).Assembly;
            foreach (var b in Resources.FindObjectsOfTypeAll<MonoBehaviour>())
            {
                if (b == null || b.GetType().Assembly != runtime || !b.gameObject.scene.IsValid() || !b.isActiveAndEnabled) continue;
                for (var type = b.GetType(); type != typeof(MonoBehaviour); type = type.BaseType)
                    foreach (var message in new[] { "Update", "LateUpdate", "FixedUpdate" })
                    {
                        var method = type.GetMethod(message, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic
                            | BindingFlags.DeclaredOnly, null, Type.EmptyTypes, null);
                        if (method != null)
                            list.Add((type.Name + "." + message, (Action)Delegate.CreateDelegate(typeof(Action), b, method)));
                    }
            }
            return list;
        }

        static int Allocations(Recorder recorder, Action run)
        {
            recorder.enabled = false;
            recorder.FilterToCurrentThread();
            recorder.enabled = true;
            run();
            recorder.enabled = false;
            recorder.CollectFromAllThreads();
            return recorder.sampleBlockCount;
        }

        /// <summary>Durante esos cuadros corre además cada Update propio midiendo lo que asigna.</summary>
        static IEnumerator Measure(int frames, Dictionary<string, int> found, Func<bool> until = null)
        {
            var recorder = Recorder.Get("GC.Alloc");
            var updates = OwnUpdates();
            for (int i = 0; i < frames && (until == null || !until()); i++)
            {
                yield return null;
                if (i % 30 == 0) updates = OwnUpdates();
                foreach (var (name, run) in updates)
                {
                    if (run.Target is MonoBehaviour b && (b == null || !b.isActiveAndEnabled)) continue;
                    int n = Allocations(recorder, run);
                    if (n <= 0) continue;
                    found.TryGetValue(name, out int before);
                    found[name] = before + n;
                }
            }
        }

        static string List(Dictionary<string, int> found) => string.Join(", ", found.Select(p => p.Key + " x" + p.Value));

        [UnityTest]
        public IEnumerator ElMedidorDeBasuraVeUnaAsignacion()
        {
            var recorder = Recorder.Get("GC.Alloc");
            object kept = null;
            Assert.Greater(Allocations(recorder, () => kept = new byte[64]), 0);
            Assert.AreEqual(0, Allocations(recorder, () => { }));
            Assert.IsNotNull(kept);
            yield return null;
        }

        [UnityTest]
        public IEnumerator EnReposoNingunUpdateAsigna()
        {
            Find<StartNotice>().Close();
            yield return Seconds(5f);
            var found = new Dictionary<string, int>();
            // 30 s: entran varios fuegos sueltos del pueblo.
            yield return Measure(1800, found);
            Assert.IsEmpty(found, List(found));
        }

        [UnityTest]
        public IEnumerator ConElMenuAbiertoNingunUpdateAsigna()
        {
            Find<StartNotice>().Close();
            Find<ExplosiveMenu>().Open();
            yield return Seconds(2f);
            CollectionAssert.Contains(OwnUpdates().Select(u => u.name).ToList(), "ExplosiveMenu.Update");
            var found = new Dictionary<string, int>();
            yield return Measure(300, found);
            Assert.IsEmpty(found, List(found));
        }

        [UnityTest]
        public IEnumerator DuranteUnaTortaNingunUpdateAsigna()
        {
            Find<StartNotice>().Close();
            yield return Seconds(2f);
            var cake = Cake("Torta_Crackling");
            cake.GetComponentInChildren<Fuse>().Light();
            for (float t = 0f; t < 20f && cake.Shots == 0; t += Dt) yield return null;
            Assert.Greater(cake.Shots, 0);
            var measured = OwnUpdates().Select(u => u.name).Distinct().ToList();
            foreach (var name in new[] { "TubeLauncher.Update", "Projectile.Update", "SkyFx.LateUpdate", "SoundField.Update",
                "IgnitionDriver.FixedUpdate", "Villager.Update", "PerfGuard.Update" })
                CollectionAssert.Contains(measured, name);
            var found = new Dictionary<string, int>();
            yield return Measure(3600, found, () => cake.Current == Firework.State.Spent);
            Assert.AreEqual(Firework.State.Spent, cake.Current);
            Assert.IsEmpty(found, List(found));
        }

        [UnityTest]
        public IEnumerator ElReinicioConTodoPrendidoDejaLaCalleLimpia()
        {
            Find<StartNotice>().Close();
            yield return Seconds(1f);
            LightAll();
            yield return Seconds(6f);
            var gesture = Find<ResetGesture>();
            gesture.Tick(true, gesture.holdSeconds + .1f);
            gesture.Tick(false, 0f);
            yield return null;
            yield return null;
            Assert.AreEqual(0, Projectile.InFlight);
            Assert.IsEmpty(Firework.Live.Where(f => f.Current != Firework.State.Idle).Select(f => f.name).ToArray());
            Assert.IsEmpty(Object.FindObjectsByType<Fuse>(FindObjectsSortMode.None).Where(f => f.Lit).Select(f => f.name).ToArray());
            Assert.AreEqual(Find<SupplyTable>().slots.Length, Firework.Live.Count);
            // Las estrellitas de la gente siguen: no son del jugador.
            var left = Object.FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None)
                .Where(p => p.particleCount > 0 && p.GetComponentInParent<DecorSparkler>() == null && p.GetComponentInParent<Lighter>() == null)
                .Select(p => p.transform.parent != null ? p.transform.parent.name + "/" + p.name : p.name).ToArray();
            Assert.IsEmpty(left, "quedaron partículas en el aire: " + string.Join(", ", left));
            AssertNoErrors();
        }

        [UnityTest]
        public IEnumerator ElRecorteNoTocaLoDelJugador()
        {
            var guard = Find<PerfGuard>();
            Assert.IsNotNull(guard);
            Assert.IsNotNull(Find<QualityBoot>());
            yield return Seconds(1f);
            Assert.AreEqual(0, guard.Level, "en el editor no recorta");
            var sky = SkyFx.Instance;
            var town = Find<TownFireworks>();
            var effect = town.effects[0];
            guard.Apply(PerfGovernor.MaxLevel);
            Assert.AreEqual(PerfGovernor.TownPace(PerfGovernor.MaxLevel), town.pace);
            for (int i = 0; i < 40; i++)
                Assert.GreaterOrEqual(sky.Burst(effect, new Vector3(i, 40f, 30f), Vector3.zero, i + 1, FireOwner.Player), 0);
            Assert.AreEqual(40, sky.ActiveCount);
            // URP pisa XRSettings en cada cuadro: la resolución se baja desde el perfil.
            var pipeline = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;
            Assert.AreEqual(.8f, pipeline.renderScale, 1e-4f);
            Assert.LessOrEqual(sky.SmokeCount, Mathf.CeilToInt(SkyFx.MaxPuffs * PerfGovernor.Smoke(PerfGovernor.MaxLevel)));
            guard.Apply(0);
            Assert.AreEqual(1f, town.pace);
            Assert.AreEqual(1f, pipeline.renderScale, 1e-4f);
        }

        [UnityTest]
        public IEnumerator ConUnQuest3HayMasEstrellasSinPasarLosTopes()
        {
            Assert.AreEqual(1f, QualityBoot.StarScaleFor("Oculus Quest"));
            Assert.AreEqual(1.5f, QualityBoot.StarScaleFor("Oculus Quest 3"));
            Assert.AreEqual(1.5f, QualityBoot.StarScaleFor("Meta Quest 3S"));
            yield return Seconds(.5f);
            var sky = SkyFx.Instance;
            var effect = Find<TownFireworks>().effects[0];
            sky.Burst(effect, new Vector3(0f, 50f, 40f), Vector3.zero, 1, FireOwner.Player);
            int plain = sky.ActiveVertices;
            SkyFx.StarScale = 1.5f;
            try
            {
                sky.Burst(effect, new Vector3(0f, 50f, 40f), Vector3.zero, 1, FireOwner.Player);
                Assert.Greater(sky.ActiveVertices - plain, plain);
                for (int i = 0; i < 100; i++) sky.Burst(effect, new Vector3(0f, 50f, 40f), Vector3.zero, i, FireOwner.Player);
                Assert.LessOrEqual(sky.ActiveVertices, SkyFx.MaxVertices);
            }
            finally { SkyFx.StarScale = 1f; }
        }
    }
}
