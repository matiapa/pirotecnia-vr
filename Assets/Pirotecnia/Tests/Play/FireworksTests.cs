using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
#if UNITY_EDITOR
using UnityEditor;

namespace Pirotecnia.Tests
{
    /// <summary>Los nueve artefactos, con sus prefabs de verdad.</summary>
    public class FireworksTests
    {
        const float Dt = 1f / 60f;
        const string Prefabs = "Assets/Pirotecnia/Prefabs/", Cakes = "Assets/Pirotecnia/Data/Cakes/";

        static readonly string[] CakeNames =
        {
            "Torta_Perlas", "Torta_Crackling", "Torta_CometasDorados", "Torta_Giratorios", "Torta_ColaDeCaballo", "Torta_Abanico"
        };
        static readonly int[] CakeShots = { 48, 19, 25, 36, 50, 132 };
        static readonly string[] Bombs =
            { "Peonia", "Crisantemo", "Sauce", "Palmera", "Crossette", "Cracker", "Estrobo", "Anillo" };

        readonly List<GameObject> made = new List<GameObject>();
        readonly List<BlastInfo> blasts = new List<BlastInfo>();
        SkyFx sky;
        SoundField sound;
        XRInteractionManager manager;

        [SetUp]
        public void SetUp()
        {
            IgnitionWorld.Reset();
            IgnitionWorld.Seed(1234);
            Random.InitState(99);
            Projectile.Clear();
            Time.captureDeltaTime = Dt;
            blasts.Clear();
            IgnitionWorld.Blasted += blasts.Add;
            var ear = Make("oido", new Vector3(0f, 1.6f, -10f));
            ear.AddComponent<AudioListener>();
            sky = Make("cielo", Vector3.zero).AddComponent<SkyFx>();
            sound = Make("sonido", Vector3.zero).AddComponent<SoundField>();
            Make("luces", Vector3.zero).AddComponent<FlashLights>();
            manager = Make("manager", Vector3.zero).AddComponent<XRInteractionManager>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var f in Object.FindObjectsByType<Firework>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Object.DestroyImmediate(f.gameObject);
            Projectile.Clear();
            Fx.Clear();
            foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
            IgnitionWorld.Reset();
            Time.captureDeltaTime = 0f;
        }

        GameObject Make(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            go.transform.position = pos;
            made.Add(go);
            return go;
        }

        GameObject Spawn(string prefab, Vector3 pos, Quaternion? rotation = null, bool loose = false)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + prefab + ".prefab");
            Assert.IsNotNull(asset, "falta el prefab " + prefab);
            var go = Object.Instantiate(asset, pos, rotation ?? Quaternion.identity);
            go.name = prefab;
            made.Add(go);
            // Quieto donde se lo puso, salvo que el test quiera física.
            if (!loose && go.TryGetComponent(out Rigidbody body))
            {
                body.useGravity = false;
                body.constraints = RigidbodyConstraints.FreezeAll;
            }
            return go;
        }

        T Spawn<T>(string prefab, Vector3 pos, Quaternion? rotation = null, bool loose = false) where T : Component =>
            Spawn(prefab, pos, rotation, loose).GetComponent<T>();

        static void Move(Component thing, Vector3 pos, Quaternion rotation)
        {
            thing.transform.SetPositionAndRotation(pos, rotation);
            var body = thing.GetComponent<Rigidbody>();
            body.position = pos;
            body.rotation = rotation;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) yield return null;
        }

        /// <summary>Espera a que se cumpla, con tope. No falla solo.</summary>
        static IEnumerator Until(System.Func<bool> done, float seconds)
        {
            for (float t = 0f; t < seconds && !done(); t += Dt) yield return null;
        }

        static bool Spent(Firework f) => f == null || f.Current == Firework.State.Spent;

        sealed class Running
        {
            public string name;
            public Firework firework;
            public float limit, took = -1f;
        }

        /// <summary>Todos a la vez y separados: cada uno se gasta a tiempo, y las tortas tiran lo que dicen.</summary>
        [UnityTest]
        public IEnumerator CadaPrefabSeGastaATiempoYCadaTortaTiraLoSuyoAunVolcada()
        {
            var names = new List<string> { "Canita", "Candela", "Estrellita", "Bengala", "Volcan", "Bateria", "Petardo" };
            names.AddRange(Bombs.Select(b => "Bomba_" + b));
            names.AddRange(CakeNames);
            var running = new List<Running>();
            var tipped = new List<TubeLauncher>();
            var mean = new Vector3[CakeNames.Length];
            var sum = new float[CakeNames.Length];
            float maxBursts = 0f, maxVoices = 0f;

            for (int i = 0; i < names.Count; i++)
            {
                var f = Spawn<Firework>(names[i], new Vector3(i * 40f, 1f, 0f));
                running.Add(new Running { name = names[i], firework = f });
            }
            for (int i = 0; i < CakeNames.Length; i++)
            {
                var cake = Spawn<TubeLauncher>(CakeNames[i], new Vector3(i * 40f, 1f, 200f), Quaternion.Euler(0f, 0f, 90f));
                int k = i;
                cake.Fired += v =>
                {
                    mean[k] += v;
                    sum[k] += v.magnitude;
                };
                tipped.Add(cake);
            }
            yield return null;
            foreach (var r in running)
            {
                var launcher = r.firework as TubeLauncher;
                float duration = launcher != null ? launcher.def.duration
                    : r.firework is HandFlare flare ? flare.burnSeconds
                    : r.firework is Fountain fountain ? fountain.seconds
                    : r.firework is FirecrackerString battery ? battery.seconds
                    : r.firework is Rocket ? 4.5f : 0f;
                r.limit = duration + (r.firework.fuse != null ? r.firework.fuse.seconds : 0f) + 8f;
                r.firework.Light();
            }
            foreach (var cake in tipped) cake.Light();

            var shots = new int[CakeNames.Length];
            float start = Time.time;
            while (Time.time - start < 75f && (running.Any(r => r.took < 0f) || tipped.Any(c => !Spent(c))))
            {
                yield return null;
                maxBursts = Mathf.Max(maxBursts, sky.ActiveCount);
                maxVoices = Mathf.Max(maxVoices, sound.ActiveVoices);
                for (int i = 0; i < running.Count; i++)
                {
                    var r = running[i];
                    if (r.firework is TubeLauncher t)
                    {
                        int c = System.Array.IndexOf(CakeNames, r.name);
                        if (c >= 0) shots[c] = t.Shots;
                    }
                    if (r.took < 0f && Spent(r.firework)) r.took = Time.time - start;
                }
            }

            foreach (var r in running)
            {
                Assert.GreaterOrEqual(r.took, 0f, r.name + " no se gastó");
                Assert.LessOrEqual(r.took, r.limit, r.name);
            }
            CollectionAssert.AreEqual(CakeShots, shots);
            for (int i = 0; i < CakeNames.Length; i++)
            {
                Assert.AreEqual(CakeShots[i], tipped[i].Shots, CakeNames[i] + " volcada");
                Assert.Less(Mathf.Abs(mean[i].y / CakeShots[i]), .35f * sum[i] / CakeShots[i], CakeNames[i] + " volcada sale de costado");
            }
            Assert.LessOrEqual(maxBursts, SkyFx.MaxBursts);
            Assert.LessOrEqual(maxVoices, SoundField.MaxVoices);
        }

        [UnityTest]
        public IEnumerator ElMorteroSoloTiraConBombaYLaBocaManda()
        {
            var exploded = new List<Vector3>();
            System.Action<EffectDef, Vector3> note = (def, pos) => exploded.Add(pos);
            Projectile.Exploded += note;

            var mortar = Spawn<Mortar>("Mortero", new Vector3(0f, 0f, 0f));
            yield return null;
            // Vacío: ni el fuego en la boca ni Light() hacen nada.
            mortar.Light();
            IgnitionWorld.Blast(new BlastInfo { pos = mortar.Mouth, radius = 1f, power = .1f });
            yield return Wait(1f);
            Assert.AreEqual(0, Projectile.InFlight);
            Assert.AreEqual(Firework.State.Idle, mortar.Current);

            // Al revés y ya prendida: entra, y sale por la boca.
            var first = Spawn<MortarShell>("Bomba_Peonia", new Vector3(5f, 1f, 0f), null, true);
            yield return null;
            first.Light();
            yield return Wait(.3f);
            var upside = Quaternion.Euler(180f, 0f, 0f);
            Move(first, mortar.Mouth + Vector3.up * .05f - upside * new Vector3(0f, MortarShell.CenterY, 0f), upside);
            yield return Wait(.2f);
            Assert.AreSame(first, mortar.Loaded);

            var second = Spawn<MortarShell>("Bomba_Sauce", new Vector3(8f, 1f, 0f));
            yield return null;
            Move(second, mortar.Mouth, Quaternion.identity);
            yield return Wait(.5f);
            Assert.AreSame(first, mortar.Loaded, "no entran dos");
            Assert.Greater(first.Center.y, -.01f);
            Assert.Less(first.Center.y, .2f, "se deslizó al fondo");
            Assert.Greater(Vector3.Distance(first.fuse.tip.position, mortar.transform.position), .03f);
            Assert.Greater(new Vector2(first.fuse.tip.position.x, first.fuse.tip.position.z).magnitude, .038f, "la mecha asoma");
            // Fuera del camino para que no la prenda el golpe.
            Move(second, new Vector3(20f, 1f, 0f), Quaternion.identity);

            yield return Until(() => Projectile.InFlight > 0, 6f);
            Assert.AreEqual(1, Projectile.InFlight);
            Assert.IsNull(mortar.Loaded);
            yield return Until(() => exploded.Count > 0, 6f);
            Assert.AreEqual(1, exploded.Count);
            Assert.That(exploded[0].y, Is.InRange(58f, 72f));
            Assert.Less(new Vector2(exploded[0].x, exploded[0].z).magnitude, 6f, "con el tubo derecho sube derecho");
            Assert.AreEqual(Firework.State.Idle, mortar.Current, "se recarga");
            Assert.IsFalse(Spent(second));

            // Fuera del tubo explota en el piso con un Blast grande.
            blasts.Clear();
            second.Light();
            yield return Wait(5.5f);
            Assert.IsTrue(Spent(second));
            Assert.IsTrue(blasts.Any(b => b.radius >= 4f && Vector3.Distance(b.pos, new Vector3(20f, 1f, 0f)) < 1f));

            // Volcado tira al ras.
            Move(mortar, new Vector3(0f, .1f, 0f), Quaternion.Euler(0f, 0f, -92f));
            var third = Spawn<MortarShell>("Bomba_Anillo", new Vector3(9f, 1f, 0f), null, true);
            yield return null;
            var body = mortar.GetComponent<Rigidbody>();
            Assert.IsNotNull(body);
            // Volcado la boca no junta: se carga derecho y se acuesta después.
            Move(mortar, new Vector3(0f, .1f, 0f), Quaternion.identity);
            yield return Wait(.1f);
            Move(third, mortar.Mouth, Quaternion.identity);
            yield return Wait(.5f);
            Assert.AreSame(third, mortar.Loaded);
            Move(mortar, new Vector3(0f, .1f, 0f), Quaternion.Euler(0f, 0f, -92f));
            exploded.Clear();
            third.Light();
            yield return Until(() => exploded.Count > 0, 10f);
            Assert.AreEqual(1, exploded.Count);
            Assert.Less(exploded[0].y, 6f);
            Projectile.Exploded -= note;
        }

        [UnityTest]
        public IEnumerator LaCanitaNuncaAtraviesaElPisoYSaleDeLaBotellaPorSuEje()
        {
            var floor = Make("piso", new Vector3(0f, -.5f, 0f));
            floor.AddComponent<BoxCollider>().size = new Vector3(400f, 1f, 400f);

            var down = Spawn<Rocket>("Canita", new Vector3(0f, .8f, 0f), Quaternion.Euler(180f, 0f, 20f));
            var lying = Spawn<Rocket>("Canita", new Vector3(30f, .02f, 0f), Quaternion.Euler(0f, 0f, 90f));
            var bottle = Spawn("Botella", new Vector3(60f, 0f, 0f));
            var holder = bottle.GetComponentInChildren<BottleHolder>();
            var seated = Spawn<Rocket>("Canita", new Vector3(60f, .14f, 0f), null, true);
            var petard = Spawn("Petardo", new Vector3(63f, 1f, 0f));
            yield return Wait(.2f);
            Assert.IsFalse(holder.CanSelect((IXRSelectInteractable)petard.GetComponent<XRGrabInteractable>()), "sólo cañitas");
            manager.SelectEnter((IXRSelectInteractor)holder, (IXRSelectInteractable)seated.GetComponent<XRGrabInteractable>());
            yield return Wait(.5f);
            Assert.IsFalse(seated.Held);
            Assert.Less(Vector3.Distance(seated.transform.position, new Vector3(60f, .14f, 0f)), .08f, "se asienta en el pico");

            down.Light();
            lying.Light();
            seated.Light();
            float highest = 0f, sideways = 0f;
            var rockets = new[] { down, lying, seated };
            for (float t = 0f; t < 11f; t += Dt)
            {
                yield return null;
                foreach (var r in rockets)
                {
                    if (r == null) continue;
                    var p = r.transform.position;
                    Assert.IsFalse(float.IsNaN(p.x) || float.IsNaN(p.y) || float.IsNaN(p.z), "posición NaN");
                    Assert.GreaterOrEqual(p.y, -.05f, r.name);
                }
                if (seated != null && seated.Launched && !Spent(seated))
                {
                    var p = seated.transform.position;
                    if (p.y > highest)
                    {
                        highest = p.y;
                        sideways = new Vector2(p.x - 60f, p.z).magnitude;
                    }
                }
            }
            foreach (var r in rockets) Assert.IsTrue(Spent(r));
            Assert.That(highest, Is.InRange(27f, 43f));
            Assert.Less(sideways, highest * .2f);
        }

        [UnityTest]
        public IEnumerator EstrellitasYBengalasSeContagianYLaBateriaYElPetardoEstallan()
        {
            var first = Spawn<HandFlare>("Estrellita", new Vector3(0f, 1f, 0f));
            var second = Spawn<HandFlare>("Estrellita", new Vector3(3f, 1f, 0f));
            var flare = Spawn<HandFlare>("Bengala", new Vector3(10f, 1f, 0f));
            var petard = Spawn<Firecracker>("Petardo", new Vector3(20f, 1f, 0f));
            var near = Spawn<Firecracker>("Petardo", new Vector3(20.5f, 1f, 0f));
            var battery = Spawn<FirecrackerString>("Bateria", new Vector3(40f, 1f, 0f));
            yield return null;
            first.Light();
            yield return Wait(.3f);
            Assert.AreEqual(Firework.State.Active, first.Current);
            Assert.AreEqual(Firework.State.Idle, second.Current);
            Move(second, first.EmberPosition + new Vector3(.01f, -.2f, 0f), Quaternion.identity);
            yield return Wait(.6f);
            Assert.AreEqual(Firework.State.Idle, second.Current, "hace falta un segundo de contacto");
            yield return Wait(.8f);
            Assert.AreEqual(Firework.State.Active, second.Current);
            yield return Wait(1f);
            Assert.Less(first.EmberPosition.y, 1.2f - .004f, "la brasa baja");

            // Una explosión también prende la bengala.
            IgnitionWorld.Blast(new BlastInfo { pos = flare.EmberPosition + Vector3.right * .2f, radius = 1f, power = .1f });
            yield return Wait(.2f);
            Assert.AreEqual(Firework.State.Active, flare.Current);

            blasts.Clear();
            petard.Light();
            yield return Wait(3.1f);
            Assert.IsTrue(Spent(petard));
            Assert.IsTrue(blasts.Any(b => Mathf.Approximately(b.radius, 2f)));
            Assert.IsTrue(near.fuse.Lit, "el de al lado se prende");

            blasts.Clear();
            battery.Light();
            yield return Wait(12f);
            Assert.AreEqual(100, battery.Bangs);
            Assert.AreEqual(100, blasts.Count(b => Vector3.Distance(b.pos, battery.transform.position) < 2f));
            Assert.IsTrue(Spent(battery));
        }

        [UnityTest]
        public IEnumerator LaTortaEnLaManoSigueTirando()
        {
            var cake = Spawn<TubeLauncher>("Torta_Crackling", new Vector3(0f, 1f, 0f), null, true);
            var candle = Spawn<TubeLauncher>("Candela", new Vector3(3f, 1f, 0f), null, true);
            var hands = new[] { MakeHand(cake.transform.position), MakeHand(candle.transform.position) };
            var senses = Make("sentidos", Vector3.zero).AddComponent<PlayerSenses>();
            senses.head = Make("cabeza", new Vector3(1f, 1.6f, 0f)).transform;
            yield return null;
            manager.SelectEnter((IXRSelectInteractor)hands[0], (IXRSelectInteractable)cake.GetComponent<XRGrabInteractable>());
            manager.SelectEnter((IXRSelectInteractor)hands[1], (IXRSelectInteractable)candle.GetComponent<XRGrabInteractable>());
            yield return Wait(.2f);
            Assert.IsTrue(cake.Held);
            cake.fuse.seconds = .2f;
            candle.fuse.seconds = .2f;
            cake.Light();
            candle.Light();
            yield return Until(() => candle.Shots > 0, 2f);
            Assert.AreEqual(.3f, senses.LastRumble, .2f);
            yield return Wait(6f);
            Assert.Greater(cake.Shots, 3);
            Assert.Greater(candle.Shots, 3);
            Assert.IsTrue(cake.Held);

            // La cañita en la mano se suelta sola y sale por su eje; el petardo explota en la mano.
            var rocket = Spawn<Rocket>("Canita", new Vector3(8f, 1.2f, 0f), Quaternion.Euler(0f, 0f, -30f), true);
            var petard = Spawn<Firecracker>("Petardo", new Vector3(12f, 1.2f, 0f), null, true);
            var others = new[] { MakeHand(rocket.transform.position), MakeHand(petard.transform.position) };
            yield return null;
            manager.SelectEnter((IXRSelectInteractor)others[0], (IXRSelectInteractable)rocket.GetComponent<XRGrabInteractable>());
            manager.SelectEnter((IXRSelectInteractor)others[1], (IXRSelectInteractable)petard.GetComponent<XRGrabInteractable>());
            yield return Wait(.2f);
            rocket.fuse.seconds = .2f;
            petard.fuse.seconds = .2f;
            rocket.Light();
            petard.Light();
            yield return Wait(.3f);
            Assert.IsTrue(rocket.Launched);
            Assert.IsFalse(rocket.Held);
            var from = rocket.transform.position;
            yield return Wait(.6f);
            var path = rocket.transform.position - from;
            Assert.Less(Vector3.Angle(path, new Vector3(.5f, .866f, 0f)), 15f, "sale por el eje con el que se la tenía");
            Assert.IsTrue(Spent(petard));
        }

        TestHand MakeHand(Vector3 pos)
        {
            var hand = Make("mano", pos).AddComponent<TestHand>();
            hand.interactionManager = manager;
            return hand;
        }

        [UnityTest]
        public IEnumerator ElReinicioEnPlenoDisparoNoDejaNadaColgado()
        {
            var mortar = Spawn<Mortar>("Mortero", new Vector3(0f, 0f, 2f));
            var shell = Spawn<MortarShell>("Bomba_Sauce", new Vector3(5f, 1f, 0f), null, true);
            var list = new Firework[]
            {
                Spawn<Firework>("Torta_Abanico", new Vector3(10f, 1f, 0f)),
                Spawn<Firework>("Candela", new Vector3(13f, 1f, 0f)),
                Spawn<Firework>("Volcan", new Vector3(16f, 1f, 0f)),
                Spawn<Firework>("Bengala", new Vector3(19f, 1f, 0f)),
                Spawn<Firework>("Estrellita", new Vector3(22f, 1f, 0f)),
                Spawn<Firework>("Bateria", new Vector3(25f, 1f, 0f)),
                Spawn<Firework>("Canita", new Vector3(28f, 1f, 0f))
            };
            yield return null;
            Move(shell, mortar.Mouth, Quaternion.identity);
            yield return Wait(.5f);
            foreach (var f in list)
            {
                f.Light();
                if (f.fuse != null && f.fuse.seconds > 1f) f.fuse.seconds = 1f;
            }
            shell.fuse.seconds = 2f;
            shell.Light();
            yield return Wait(2.4f);
            Assert.Greater(Projectile.InFlight, 0);
            Assert.Greater(sound.ActiveVoices, 0);

            var table = Make("mesa", new Vector3(0f, -50f, 0f)).AddComponent<SupplyTable>();
            table.RestockAll();
            yield return null;
            Assert.AreEqual(0, Projectile.InFlight);
            Assert.AreEqual(0, Firework.Live.Count);
            // Sólo quedan en el aire los sonidos y estallidos que ya habían salido.
            yield return Wait(9f);
            Assert.AreEqual(0, sound.ActiveVoices, "algo quedó sonando");
            Assert.AreEqual(0, sky.ActiveCount, "quedó una estela o estrellas colgadas");
            foreach (var color in Shader.GetGlobalVectorArray("_FlashColor"))
                Assert.AreEqual(Vector4.zero, color, "quedó una luz retenida");
        }

        [UnityTest]
        public IEnumerator DiezTortasALaVezEntranEnLosTopes()
        {
            var cakes = new List<TubeLauncher>();
            for (int i = 0; i < 10; i++)
                cakes.Add(Spawn<TubeLauncher>(i % 2 == 0 ? "Torta_Abanico" : "Torta_ColaDeCaballo", new Vector3(i * 2f, 1f, 30f)));
            yield return null;
            foreach (var cake in cakes)
            {
                cake.fuse.seconds = .1f;
                cake.Light();
            }
            int bursts = 0, verts = 0, voices = 0;
            for (float t = 0f; t < 12f; t += Dt)
            {
                yield return null;
                bursts = Mathf.Max(bursts, sky.ActiveCount);
                verts = Mathf.Max(verts, sky.ActiveVertices);
                voices = Mathf.Max(voices, sound.ActiveVoices);
                Assert.LessOrEqual(sky.SmokeCount, SkyFx.MaxPuffs);
            }
            Assert.LessOrEqual(bursts, SkyFx.MaxBursts);
            Assert.LessOrEqual(verts, SkyFx.MaxVertices);
            Assert.LessOrEqual(voices, SoundField.MaxVoices);
            Assert.Greater(bursts, 20);
        }
    }
}
#endif
