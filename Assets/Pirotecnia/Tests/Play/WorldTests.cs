using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Pirotecnia.Tests
{
    public class WorldTests
    {
        Scene empty;

        [UnitySetUp]
        public IEnumerator Load()
        {
            IgnitionWorld.Reset();
            IgnitionWorld.Seed(99);
            UnityEngine.Random.InitState(7);
            yield return SceneManager.LoadSceneAsync("Nochebuena", LoadSceneMode.Single);
            Time.captureDeltaTime = .05f;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.captureDeltaTime = 0f;
            var loaded = SceneManager.GetActiveScene();
            var next = SceneManager.CreateScene("vacia " + Time.frameCount);
            SceneManager.SetActiveScene(next);
            yield return SceneManager.UnloadSceneAsync(loaded);
            Projectile.Clear();
            IgnitionWorld.Reset();
        }

        static Villager[] Villagers() => Object.FindObjectsByType<Villager>(FindObjectsSortMode.None);

        static IEnumerator Seconds(float s)
        {
            float end = Time.time + s;
            while (Time.time < end) yield return null;
        }

        [UnityTest]
        public IEnumerator UnEstallidoCercaLosHaceHuirYDespuesVuelven()
        {
            var villager = System.Array.Find(Villagers(), v => v.name == "mama");
            var home = villager.transform.position;
            IgnitionWorld.Blast(new BlastInfo { pos = home + new Vector3(3f, 0f, 0f), radius = .5f, power = 1f, owner = FireOwner.Player });
            yield return Seconds(1.5f);
            Assert.AreEqual(Villager.Mood.Flee, villager.State);
            Assert.Greater(Vector3.Distance(villager.transform.position, home), 1.5f);
            yield return Seconds(14f);
            Assert.Less(Vector3.Distance(villager.transform.position, home), .1f);
        }

        [UnityTest]
        public IEnumerator UnGolpeFlojoSueltoNoLosEspanta()
        {
            var villager = System.Array.Find(Villagers(), v => v.name == "mama");
            var home = villager.transform.position;
            IgnitionWorld.Blast(new BlastInfo { pos = home + new Vector3(3f, 0f, 0f), radius = .25f, power = .1f, owner = FireOwner.Player });
            yield return Seconds(1f);
            Assert.AreEqual(Villager.Mood.CoverEars, villager.State);
            Assert.Less(Vector3.Distance(villager.transform.position, home), .1f);
        }

        [UnityTest]
        public IEnumerator NadieSaleDeLaCuadraNiAtraviesaNada()
        {
            var walk = Walkable.Instance;
            var villagers = Villagers();
            for (int i = 0; i < 20; i++)
            {
                var who = villagers[i % villagers.Length];
                var side = Random.insideUnitCircle.normalized * 2f;
                IgnitionWorld.Blast(new BlastInfo
                {
                    pos = who.transform.position + new Vector3(side.x, 0f, side.y), radius = .5f, power = 1f, owner = FireOwner.Player
                });
                for (int f = 0; f < 12; f++)
                {
                    yield return null;
                    foreach (var v in villagers)
                    {
                        var p = v.transform.position;
                        Assert.IsTrue(walk.area.Contains(new Vector2(p.x, p.z)), v.name + " fuera de la cuadra " + p);
                        Assert.IsFalse(walk.Inside(new Vector2(p.x, p.z)) && Vector3.Distance(p, v.Home) > .8f, v.name + " atraviesa algo " + p);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator LaMedianocheSaleUnaSolaVez()
        {
            var clock = NochebuenaClock.Instance;
            var town = Object.FindAnyObjectByType<TownFireworks>();
            int times = 0;
            clock.Midnight += () => times++;
            Assert.AreEqual(180f, clock.secondsToMidnight);
            Assert.IsFalse(clock.Running, "el reloj espera al cartel");
            var notice = Object.FindAnyObjectByType<StartNotice>();
            notice.Close();
            Assert.IsTrue(clock.Running);
            Assert.IsFalse(notice.gameObject.activeInHierarchy);
            clock.Advance(179f);
            yield return Seconds(2f);
            Assert.AreEqual(1, times);
            yield return Seconds(4f);
            Assert.AreEqual(1, times);
            Assert.Greater(town.intensity, .9f);
            Assert.Greater(SkyFx.Instance.ActiveCount, 3);
            clock.Advance(300f);
            yield return Seconds(25f);
            Assert.AreEqual(1, times);
            Assert.AreEqual(.25f, town.intensity, .01f);
        }

        [UnityTest]
        public IEnumerator ElPerroSeEscondeBajoElAutoYLaAlarmaSuenaDoceSegundos()
        {
            var dog = Object.FindAnyObjectByType<Dog>();
            var car = Object.FindAnyObjectByType<CarAlarm>();
            Assert.IsFalse(car.Sounding);
            IgnitionWorld.Blast(new BlastInfo { pos = car.transform.position + new Vector3(0f, 0f, -3f), radius = .5f, power = 1f });
            IgnitionWorld.Blast(new BlastInfo { pos = dog.transform.position + new Vector3(2f, 0f, 0f), radius = .5f, power = 1f });
            yield return Seconds(6f);
            Assert.IsTrue(car.Sounding);
            var flat = dog.transform.position - car.transform.position;
            flat.y = 0f;
            Assert.Less(flat.magnitude, 1f, "el perro no llegó abajo del auto");
            yield return Seconds(7f);
            Assert.IsFalse(car.Sounding);
        }

        [UnityTest]
        public IEnumerator ConTodoPrendidoCorreDiezSegundosSinErrores()
        {
            var errors = new List<string>();
            void Listen(string message, string stack, LogType type)
            {
                // El editor por consola avisa cosas propias que no son del juego.
                if ((type == LogType.Error || type == LogType.Exception || type == LogType.Assert) && !message.Contains("signed in"))
                    errors.Add(message + "\n" + stack);
            }
            Application.logMessageReceived += Listen;
            Object.FindAnyObjectByType<StartNotice>().Close();
            yield return Seconds(.5f);

            var all = new List<Firework>(Firework.Live);
            int cakes = 0;
            Mortar mortar = null;
            MortarShell shell = null;
            FirecrackerString battery = null;
            foreach (var f in all)
            {
                if (f is TubeLauncher && f.name.StartsWith("Torta") && cakes < 3)
                {
                    cakes++;
                    f.Light();
                }
                if (f is Mortar m) mortar = m;
                if (f is MortarShell s && shell == null) shell = s;
                if (f is FirecrackerString b && battery == null) battery = b;
            }
            Assert.AreEqual(3, cakes);
            Assert.IsNotNull(mortar);
            var body = shell.GetComponent<Rigidbody>();
            body.position = mortar.transform.position + Vector3.up * (mortar.mouthY + .02f);
            shell.transform.position = body.position;
            yield return Seconds(1f);
            shell.Light();
            var rigid = battery.GetComponent<Rigidbody>();
            rigid.position = new Vector3(2.5f, .1f, -6f);
            battery.transform.position = rigid.position;
            battery.Light();

            yield return Seconds(10f);
            Application.logMessageReceived -= Listen;
            Assert.IsEmpty(errors, string.Join("\n---\n", errors));
        }
    }
}
