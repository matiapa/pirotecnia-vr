using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Pirotecnia.Tests
{
    public class SoundPlayTests
    {
        GameObject ears, go;
        SoundField field;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            ears = new GameObject("oido", typeof(AudioListener));
            go = new GameObject("sonido");
            field = go.AddComponent<SoundField>();
            for (int i = 0; i < 3; i++) yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(ears);
        }

        [UnityTest]
        public IEnumerator A340MetrosLlegaUnSegundoDespues()
        {
            float heard = -1f;
            field.Started += id => heard = Time.time;
            float t0 = Time.time;
            field.Play(SoundId.ShellBoom, new Vector3(0, 0, 340f));
            while (heard < 0f && Time.time - t0 < 2f) yield return null;
            Assert.That(heard - t0, Is.InRange(.95f, 1.1f));
        }

        [UnityTest]
        public IEnumerator CienPlayNoPasanDe28Voces()
        {
            for (int i = 0; i < 100; i++) field.Play(SoundId.ShellBoom, new Vector3(i, 0, 20f));
            Assert.AreEqual(SoundField.MaxVoices, field.ActiveVoices);
            yield return new WaitForSeconds(.5f);
            Assert.LessOrEqual(field.ActiveVoices, SoundField.MaxVoices);
            Assert.LessOrEqual(go.GetComponentsInChildren<AudioSource>().Length, SoundField.MaxVoices);
        }

        [UnityTest]
        public IEnumerator UnGrilloNoTapaUnEstallidoYDespuesVuelve()
        {
            var bush = new GameObject("pasto");
            int crickets = field.Loop(SoundId.Crickets, bush.transform, 1f);
            yield return null;
            Assert.IsTrue(field.IsSounding(crickets));
            int booms = 0;
            field.Started += id => { if (id == SoundId.ShellBoom) booms++; };
            for (int i = 0; i < 100; i++) field.Play(SoundId.ShellBoom, new Vector3(0, 0, 5f));
            yield return new WaitForSeconds(.2f);
            Assert.IsFalse(field.IsSounding(crickets), "el grillo le ganó la voz al estallido");
            Assert.Greater(booms, 0);
            yield return new WaitForSeconds(7f);
            Assert.IsTrue(field.IsSounding(crickets), "el loop tiene que volver cuando hay lugar");
            Object.DestroyImmediate(bush);
        }

        [UnityTest]
        public IEnumerator StopApagaElLoopYSeguirAlgoDestruidoTambien()
        {
            var a = new GameObject("a");
            var b = new GameObject("b");
            int one = field.Loop(SoundId.FuseHiss, a.transform, 1f);
            int two = field.Loop(SoundId.FountainRoar, b.transform, 1f);
            Assert.AreNotEqual(one, two);
            yield return null;
            Assert.AreEqual(2, field.ActiveVoices);
            field.Stop(one, .1f);
            Object.Destroy(b);
            yield return new WaitForSeconds(.3f);
            Assert.AreEqual(0, field.ActiveVoices);
            field.Stop(one);
            Object.Destroy(a);
        }

        [UnityTest]
        public IEnumerator MuffleTapaYDespuesSeDestapa()
        {
            field.Play(SoundId.ShellBoom, Vector3.forward);
            yield return null;
            field.Muffle(.6f);
            yield return null;
            Assert.Greater(field.Muffling, .5f);
            yield return new WaitForSeconds(.8f);
            Assert.AreEqual(0f, field.Muffling);
        }
    }
}
