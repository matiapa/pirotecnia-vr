using System.Collections;
using NUnit.Framework;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Pirotecnia.Tests
{
    public class IntensityPlayTests
    {
        const string Key = Explosives.Key;
        bool had;
        int saved;
        readonly System.Collections.Generic.List<GameObject> made = new System.Collections.Generic.List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            had = PlayerPrefs.HasKey(Key);
            saved = PlayerPrefs.GetInt(Key);
            PlayerPrefs.DeleteKey(Key);
            Explosives.Reload();
            IgnitionWorld.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            if (had) PlayerPrefs.SetInt(Key, saved);
            else PlayerPrefs.DeleteKey(Key);
            Explosives.Reload();
            foreach (var go in made) Object.DestroyImmediate(go);
            made.Clear();
            IgnitionWorld.Reset();
        }

        T Make<T>(Vector3 at) where T : Component
        {
            var go = new GameObject(typeof(T).Name);
            go.transform.position = at;
            made.Add(go);
            return go.AddComponent<T>();
        }

        [Test]
        public void ArrancaEnFuerteSeGuardaYSeAplicaAlInstante()
        {
            Assert.AreEqual(ExplosiveIntensity.Default, Explosives.Level);
            Explosives.Level = 4;
            Assert.AreEqual(4.5f, Explosives.Factor);
            Explosives.Reload();
            Assert.AreEqual(4, Explosives.Level, "no quedó guardado");
            Explosives.Level = 40;
            Assert.AreEqual(4, Explosives.Level);
        }

        Vector3 Kick(int level, bool explosive, float power)
        {
            Explosives.Level = level;
            var body = Make<Rigidbody>(new Vector3(100f, 50f, 0f));
            body.gameObject.AddComponent<SphereCollider>().radius = .05f;
            body.useGravity = false;
            body.mass = .1f;
            Physics.SyncTransforms();
            IgnitionWorld.Blast(new BlastInfo { pos = body.position + Vector3.left * .5f, radius = 2f, power = power,
                explosive = explosive });
            var mode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            Physics.Simulate(.02f);
            Physics.simulationMode = mode;
            var v = body.linearVelocity;
            Object.DestroyImmediate(body.gameObject);
            return v;
        }

        [UnityTest]
        public IEnumerator ElEmpujeCreceConLaIntensidadYTieneTope()
        {
            yield return null;
            float before = Kick(1, true, 1f).magnitude, strong = Kick(2, true, 1f).magnitude,
                brutal = Kick(4, true, 3f).magnitude;
            Assert.Greater(strong, before * 1.3f);
            Assert.LessOrEqual(brutal, ExplosiveIntensity.SpeedLimit + .1f);
            Assert.AreEqual(Kick(1, false, 1f).magnitude, Kick(4, false, 1f).magnitude, .01f, "lo que no es explosivo no cambia");
        }

        [UnityTest]
        public IEnumerator UnTiroChicoNoAturdeNiEnBestial()
        {
            Explosives.Level = 4;
            var head = Make<Camera>(Vector3.zero).transform;
            var senses = Make<PlayerSenses>(Vector3.zero);
            senses.head = head;
            yield return null;
            IgnitionWorld.Blast(new BlastInfo { pos = head.position + Vector3.right, radius = .3f, power = .1f, explosive = true });
            Assert.AreEqual(0, senses.Flashes);
            Assert.AreEqual(.675f, senses.LastRumble, .01f, "pero vibra más");
        }

        [UnityTest]
        public IEnumerator LaVozSaleCompensadaYElLimitadorVaJuntoAlOido()
        {
            var ears = Make<AudioListener>(Vector3.zero);
            var field = Make<SoundField>(Vector3.zero);
            // El clic del encendedor es cortito: con un cuadro largo termina antes de poder leerle el volumen.
            Time.captureFramerate = 200;
            yield return null;
            Explosives.Level = 1;
            field.Play(SoundId.Firecracker, new Vector3(0f, 0f, 1f), 1f, 0f);
            field.Play(SoundId.LighterClick, new Vector3(0f, 0f, 1f), 1f, 0f);
            yield return null;
            Assert.IsNotNull(ears.GetComponent<MasterLimiter>());
            float bang = 0f, click = 0f;
            foreach (var source in field.GetComponentsInChildren<AudioSource>())
            {
                if (source.clip == null) continue;
                if (source.clip.name.StartsWith("Firecracker")) bang = Mathf.Max(bang, source.volume);
                else if (source.clip.name.StartsWith("Lighter")) click = source.volume;
            }
            Assert.That(click * SoundField.MasterGain, Is.InRange(.5f, .61f), "lo que no explota queda como estaba");
            Explosives.Level = 4;
            yield return null;
            float louder = 0f;
            foreach (var source in field.GetComponentsInChildren<AudioSource>())
                if (source.clip != null && source.clip.name.StartsWith("Firecracker")) louder = Mathf.Max(louder, source.volume);
            Assert.AreEqual(bang * 4.5f, louder, .02f, "se aplica al instante");
            Time.captureFramerate = 0;
        }
    }
}
