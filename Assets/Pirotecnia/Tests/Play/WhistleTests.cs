#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pirotecnia.Core;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Pirotecnia.Tests
{
    /// <summary>El "fiuuu" de lo que sube: acompaña al tiro, se corta al abrir y no se amontona.</summary>
    public class WhistleTests
    {
        const float Dt = 1f / 60f;
        readonly List<GameObject> made = new List<GameObject>();
        SoundField sound;

        [SetUp]
        public void SetUp()
        {
            IgnitionWorld.Reset();
            Projectile.Clear();
            Random.InitState(5);
            Time.captureDeltaTime = Dt;
            Make("oido", new Vector3(0f, 1.6f, -5f)).AddComponent<AudioListener>();
            Make("cielo", Vector3.zero).AddComponent<SkyFx>();
            sound = Make("sonido", Vector3.zero).AddComponent<SoundField>();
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

        GameObject Spawn(string prefab, Vector3 pos)
        {
            var go = Object.Instantiate(
                AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Pirotecnia/Prefabs/{prefab}.prefab"), pos, Quaternion.identity);
            if (go.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            made.Add(go);
            return go;
        }

        static EffectDef Bomb => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Pirotecnia/Prefabs/Bomba_Peonia.prefab")
            .GetComponent<MortarShell>().effect;

        /// <summary>Alturas de los silbidos que están sonando.</summary>
        List<AudioSource> Whistling() => sound.GetComponentsInChildren<AudioSource>()
            .Where(s => s.clip != null && s.clip.name.StartsWith("ShellWhistle") && s.volume > 0f).ToList();

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) yield return null;
        }

        [UnityTest]
        public IEnumerator ArrancaConElTiroLoSigueYSeCortaAlAbrir()
        {
            Projectile.Launch(Bomb, Vector3.up, Vector3.up * 30f, 1.5f, FireOwner.Player, whistle: 1f);
            yield return null;
            Assert.AreEqual(1, Projectile.Whistling(FireOwner.Player));
            var source = Whistling().Single();
            float low = source.transform.position.y;
            Assert.AreEqual(0, source.timeSamples, 4410, "arranca desde el principio");
            Assert.IsFalse(source.loop);
            yield return Wait(1f);
            Assert.Greater(source.transform.position.y, low + 10f, "no sigue al proyectil");
            yield return Wait(.65f);
            Assert.AreEqual(0, Projectile.InFlight);
            Assert.AreEqual(0, Whistling().Count, "siguió después del estallido");
        }

        [UnityTest]
        public IEnumerator SiSeCancelaElTiroSeCorta()
        {
            var owner = Make("artefacto", new Vector3(50f, 0f, 0f)).transform;
            Projectile.Launch(Bomb, Vector3.up, Vector3.up * 30f, 3f, FireOwner.Player, owner, whistle: 1f);
            yield return Wait(.3f);
            Assert.AreEqual(1, Whistling().Count);
            Projectile.Cancel(owner);
            yield return Wait(.2f);
            Assert.AreEqual(0, Whistling().Count);
        }

        [UnityTest]
        public IEnumerator ElMorteroSiempreSilba()
        {
            for (int i = 0; i < 6; i++) Projectile.Launch(Bomb, Vector3.up, Vector3.up * 30f, 3f, FireOwner.Player, whistle: 1f);
            yield return null;
            var mortar = Spawn("Mortero", Vector3.zero).GetComponent<Mortar>();
            var shell = Spawn("Bomba_Sauce", new Vector3(5f, 1f, 0f)).GetComponent<MortarShell>();
            yield return null;
            shell.transform.position = mortar.Mouth - new Vector3(0f, MortarShell.CenterY, 0f);
            yield return Wait(.2f);
            Assert.AreSame(shell, mortar.Loaded);
            shell.fuse.seconds = .05f;
            shell.Light();
            yield return Wait(.2f);
            Assert.AreEqual(7, Projectile.Whistling(FireOwner.Player));
        }

        [UnityTest]
        public IEnumerator UnaTortaNoJuntaMasDeCuatroYCambiaLaAltura()
        {
            var cake = Spawn("Torta_Abanico", new Vector3(0f, 0f, 0f)).GetComponent<TubeLauncher>();
            var heard = new HashSet<AudioSource>();
            var names = new List<string>();
            cake.fuse.seconds = .05f;
            cake.Light();
            int most = 0;
            bool first = false;
            for (float t = 0f; t < 60f && cake.Current != Firework.State.Spent; t += Dt)
            {
                yield return null;
                if (cake.Shots == 1 && !first) first = Projectile.Whistling(FireOwner.Player) == 1;
                most = Mathf.Max(most, Projectile.Whistling(FireOwner.Player));
            }
            Assert.IsTrue(first, "el primer tiro tiene que silbar");
            Assert.That(most, Is.InRange(2, 4));
        }

        [UnityTest]
        public IEnumerator LaCandelaSilbaUnoDeCadaTresYMasBajito()
        {
            var candle = Spawn("Candela", new Vector3(0f, 1f, 0f)).GetComponent<TubeLauncher>();
            int whistled = 0, shots = 0;
            candle.Fired += _ => shots++;
            candle.fuse.seconds = .05f;
            candle.Light();
            var before = 0;
            float loudest = 0f;
            for (float t = 0f; t < 60f && candle.Current != Firework.State.Spent; t += Dt)
            {
                yield return null;
                int now = Projectile.Whistling(FireOwner.Player);
                if (now > before) whistled += now - before;
                before = now;
                foreach (var s in Whistling()) loudest = Mathf.Max(loudest, s.volume * SoundField.MasterGain);
            }
            Assert.Greater(shots, 4);
            Assert.AreEqual((shots + 2) / 3, whistled);
            Assert.Less(loudest, .3f);
        }

        [UnityTest]
        public IEnumerator ElPuebloSilbaAlgunosYNuncaMasDeDos()
        {
            var town = Make("pueblo", Vector3.zero).AddComponent<TownFireworks>();
            town.effects = new[] { Bomb };
            town.intensity = 1f;
            town.maxPerSecond = 20f;
            int most = 0;
            for (float t = 0f; t < 25f; t += Dt)
            {
                yield return null;
                most = Mathf.Max(most, town.Whistles());
            }
            Assert.That(most, Is.InRange(1, 2));
        }

        [UnityTest]
        public IEnumerator ElSilbidoNoLeSacaLaVozAUnEstallido()
        {
            for (int i = 0; i < SoundField.MaxVoices; i++) sound.Play(SoundId.ShellBoom, new Vector3(0f, 200f, 200f), .2f);
            yield return null;
            Projectile.Launch(Bomb, Vector3.up, Vector3.up * 30f, 2f, FireOwner.Player, whistle: 1f);
            yield return Wait(.2f);
            Assert.AreEqual(0, Whistling().Count);
            Assert.AreEqual(SoundField.MaxVoices, sound.ActiveVoices);
        }
    }
}
#endif
