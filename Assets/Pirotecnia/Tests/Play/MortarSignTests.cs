using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Pirotecnia.Tests
{
    /// <summary>La ayuda del mortero y la zona que atrapa la bomba, sobre la escena de verdad.</summary>
    public class MortarSignTests
    {
        const float Dt = 1f / 60f;
        MortarSign help;
        Mortar mortar;
        Camera cam;

        [UnitySetUp]
        public IEnumerator Load()
        {
            IgnitionWorld.Reset();
            yield return SceneManager.LoadSceneAsync("Nochebuena", LoadSceneMode.Single);
            Time.captureDeltaTime = Dt;
            yield return Wait(.5f);
            help = Object.FindAnyObjectByType<MortarSign>();
            Assert.IsNotNull(help, "falta la ayuda en la escena");
            mortar = Firework.Live.OfType<Mortar>().First();
            cam = Camera.main;
            Look(5f);
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.captureDeltaTime = 0f;
            var loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("vacia " + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(loaded);
            Projectile.Clear();
            Fx.Clear();
            IgnitionWorld.Reset();
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) yield return null;
        }

        /// <summary>La cabeza a esa distancia del mortero, en planta.</summary>
        void Look(float distance)
        {
            var at = mortar.transform.position;
            cam.transform.position = new Vector3(at.x, 1.65f, at.z - distance);
            cam.transform.LookAt(mortar.Mouth);
        }

        bool Text(MortarSign.Step step) => help.texts[(int)step].activeInHierarchy;
        bool AnyText => help.texts.Any(t => t.activeInHierarchy);

        static MortarShell Shell() => Firework.Live.OfType<MortarShell>().First(s => !s.Launched);

        static TestHand Grab(Component thing)
        {
            var hand = new GameObject("mano de prueba").AddComponent<TestHand>();
            hand.transform.position = thing.transform.position;
            var manager = Object.FindAnyObjectByType<XRInteractionManager>();
            hand.interactionManager = manager;
            manager.SelectEnter((IXRSelectInteractor)hand, thing.GetComponent<XRGrabInteractable>());
            return hand;
        }

        static void Release(TestHand hand, Component thing) => Object.FindAnyObjectByType<XRInteractionManager>()
            .SelectExit((IXRSelectInteractor)hand, thing.GetComponent<XRGrabInteractable>());

        static void Place(MortarShell shell, Vector3 center, Vector3 velocity)
        {
            var body = shell.GetComponent<Rigidbody>();
            var at = center - new Vector3(0f, MortarShell.CenterY, 0f);
            shell.transform.SetPositionAndRotation(at, Quaternion.identity);
            body.position = at;
            body.rotation = Quaternion.identity;
            body.linearVelocity = velocity;
            body.angularVelocity = Vector3.zero;
        }

        IEnumerator Drop(MortarShell shell)
        {
            var hand = Grab(shell);
            yield return null;
            Release(hand, shell);
            Object.Destroy(hand.gameObject);
            yield return null;
            Place(shell, mortar.Mouth + new Vector3(.08f, .18f, 0f), Vector3.zero);
            yield return Wait(.6f);
        }

        [UnityTest]
        public IEnumerator ElRecorridoCompletoYDespuesDelPrimerTiroNoHayMasTexto()
        {
            yield return null;
            Assert.IsFalse(AnyText, "de lejos no molesta");
            int shots = Mortar.PlayerShots;
            Look(2f);
            yield return null;
            yield return null;
            Assert.IsTrue(Text(MortarSign.Step.Fetch));
            Assert.IsFalse(help.ring.gameObject.activeInHierarchy);
            var sign = help.texts[0].transform;
            Assert.Greater(sign.position.y, mortar.Mouth.y + .3f);
            Assert.AreEqual(1f, Vector3.Dot(sign.up, Vector3.up), 1e-3f);

            var shell = Shell();
            var hand = Grab(shell);
            Look(4f);
            yield return Wait(.1f);
            Assert.IsTrue(Text(MortarSign.Step.Drop), "con la bomba en la mano aparece aunque esté lejos");
            Assert.IsTrue(help.ring.gameObject.activeInHierarchy);
            Release(hand, shell);
            yield return null;
            Place(shell, mortar.Mouth + new Vector3(.08f, .18f, 0f), Vector3.zero);
            yield return Wait(.6f);
            Assert.AreSame(shell, mortar.Loaded, "a 8 cm del eje y 18 arriba tiene que entrar");
            Assert.IsTrue(Text(MortarSign.Step.Light));
            Assert.IsTrue(help.spark.gameObject.activeInHierarchy);
            Assert.Less(Vector3.Distance(help.spark.position, shell.fuse.TipPosition), .01f);
            Assert.IsFalse(help.ring.gameObject.activeInHierarchy);

            shell.fuse.seconds = .3f;
            shell.Light();
            yield return Wait(.1f);
            Assert.IsFalse(AnyText || help.spark.gameObject.activeInHierarchy || help.ring.gameObject.activeInHierarchy);
            yield return Wait(.5f);
            Assert.AreEqual(shots + 1, Mortar.PlayerShots);
            Look(2f);
            yield return null;
            Assert.IsFalse(AnyText, "ya aprendió");

            Object.FindAnyObjectByType<SupplyTable>().RestockAll();
            mortar = Firework.Live.OfType<Mortar>().First();
            yield return Wait(.5f);
            Assert.IsFalse(AnyText, "el reinicio no lo vuelve a mostrar");
            var second = Shell();
            var other = Grab(second);
            yield return Wait(.1f);
            Assert.IsFalse(AnyText);
            Assert.IsTrue(help.ring.gameObject.activeInHierarchy, "el aro sigue");
            Release(other, second);
        }

        [UnityTest]
        public IEnumerator LasDeLaMesaNoQuedanAtrapadasNiUnaQuePasaVolando()
        {
            yield return Wait(2f);
            Assert.IsNull(mortar.Loaded);
            var shell = Shell();
            Place(shell, mortar.Mouth + new Vector3(-.085f, .17f, 0f), new Vector3(3f, 0f, 0f));
            yield return Wait(.3f);
            Assert.IsNull(mortar.Loaded, "atrapó una que pasaba");
            yield return Drop(Shell());
            Assert.IsNotNull(mortar.Loaded);
        }

        [UnityTest]
        public IEnumerator SoloElMorteroMasCercano()
        {
            var far = Object.Instantiate(mortar.gameObject, mortar.transform.position + Vector3.left * 1f,
                Quaternion.identity).GetComponent<Mortar>();
            yield return Wait(.3f);
            Look(2f);
            yield return Wait(.1f);
            Assert.AreEqual(mortar.Mouth.x, help.texts[0].transform.position.x, .05f);
            mortar = far;
            Look(1f);
            yield return Wait(.1f);
            Assert.AreEqual(far.Mouth.x, help.texts[0].transform.position.x, .05f);
        }
    }
}
