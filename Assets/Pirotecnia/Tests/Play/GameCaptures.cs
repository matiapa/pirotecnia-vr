using System.Collections;
using System.IO;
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
    /// <summary>
    /// captures/juego-*.png: el juego corriendo en Nochebuena, sin posar nada, con la cámara del jugador a la altura
    /// de sus ojos. Sólo a pedido: tools/unity.sh play GameCaptures.
    /// </summary>
    [Explicit]
    public class GameCaptures
    {
        const float Dt = 1f / 60f, Eye = 1.65f;
        const int Width = 1400, Height = 1200;

        Camera cam;
        Photographer photographer;
        RenderTexture target;

        [UnitySetUp]
        public IEnumerator Load()
        {
            IgnitionWorld.Reset();
            IgnitionWorld.Seed(99);
            Random.InitState(11);
            yield return SceneManager.LoadSceneAsync("Nochebuena", LoadSceneMode.Single);
            Time.captureDeltaTime = Dt;
            yield return null;
            Object.FindAnyObjectByType<StartNotice>().Close();
            cam = Camera.main;
            target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 4 };
            cam.targetTexture = target;
            photographer = cam.gameObject.AddComponent<Photographer>();
            photographer.cam = cam;
            yield return Wait(1f);
        }

        [UnityTearDown]
        public IEnumerator Unload()
        {
            Time.captureDeltaTime = 0f;
            cam.targetTexture = null;
            var loaded = SceneManager.GetActiveScene();
            var next = SceneManager.CreateScene("vacia " + Time.frameCount);
            SceneManager.SetActiveScene(next);
            yield return SceneManager.UnloadSceneAsync(loaded);
            Object.DestroyImmediate(target);
            Projectile.Clear();
            Fx.Clear();
            IgnitionWorld.Reset();
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) yield return null;
        }

        /// <summary>Pone la cabeza del jugador en ese punto (a la altura de sus ojos), mirando a at.</summary>
        void Look(float x, float z, Vector3 at, float fov = 75f, float eye = Eye)
        {
            cam.fieldOfView = fov;
            cam.transform.position = new Vector3(x, eye, z);
            cam.transform.LookAt(at);
        }

        IEnumerator Shot(string name)
        {
            photographer.wanted = true;
            while (photographer.wanted) yield return null;
            var shot = photographer.shot;
            for (int i = 0; i < shot.Length; i++) shot[i].a = 255;
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.SetPixels32(shot);
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../captures"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"juego-{name}.png"), texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
        }

        static Firework One(string name) => Firework.Live.First(f => f.name.StartsWith(name));

        static void Put(Firework f, Vector3 at)
        {
            var body = f.GetComponent<Rigidbody>();
            body.position = at;
            body.rotation = Quaternion.identity;
            f.transform.SetPositionAndRotation(at, Quaternion.identity);
        }

        [UnityTest]
        public IEnumerator Menu()
        {
            Look(0f, -5.6f, new Vector3(0f, Eye - .25f, 0f));
            cam.transform.position = new Vector3(Object.FindAnyObjectByType<SupplyTable>().transform.position.x, Eye,
                Object.FindAnyObjectByType<SupplyTable>().transform.position.z - .75f);
            cam.transform.rotation = Quaternion.identity;
            yield return null;
            Object.FindAnyObjectByType<ExplosiveMenu>().Open();
            cam.transform.rotation = Quaternion.Euler(8f, 0f, 0f);
            cam.fieldOfView = 80f;
            yield return Wait(.5f);
            yield return Shot("menu");
        }

        [UnityTest]
        public IEnumerator Mortero()
        {
            var mortar = Object.FindAnyObjectByType<Mortar>();
            var at = mortar.transform.position;
            cam.transform.position = new Vector3(at.x + .2f, Eye, at.z - 2f);
            cam.transform.LookAt(mortar.Mouth + Vector3.up * .15f);
            cam.fieldOfView = 70f;
            yield return Wait(.5f);
            yield return Shot("mortero-1-poner");

            var shell = Object.FindObjectsByType<MortarShell>(FindObjectsSortMode.None)[0];
            var body = shell.GetComponent<Rigidbody>();
            var manager = Object.FindAnyObjectByType<XRInteractionManager>();
            var grab = shell.GetComponent<XRGrabInteractable>();
            var hand = new GameObject("mano").AddComponent<TestHand>();
            hand.interactionManager = manager;
            hand.transform.position = mortar.Mouth + new Vector3(.25f, .1f, -.25f);
            manager.SelectEnter((IXRSelectInteractor)hand, grab);
            yield return Wait(.5f);
            yield return Shot("mortero-2-soltar");

            manager.SelectExit((IXRSelectInteractor)hand, grab);
            yield return null;
            var place = mortar.Mouth + new Vector3(0f, .1f - MortarShell.CenterY, 0f);
            shell.transform.SetPositionAndRotation(place, Quaternion.identity);
            body.position = place;
            body.linearVelocity = Vector3.zero;
            yield return Wait(1f);
            yield return Shot("mortero-3-prender");
        }

        [UnityTest]
        public IEnumerator Encendedor()
        {
            var fuse = One("Torta_Crackling").GetComponentInChildren<Fuse>();
            var lighter = Object.FindAnyObjectByType<Lighter>();
            var hand = new GameObject("mano").AddComponent<TestHand>();
            hand.transform.position = lighter.transform.position;
            var manager = Object.FindAnyObjectByType<XRInteractionManager>();
            hand.interactionManager = manager;
            manager.SelectEnter((IXRSelectInteractor)hand, lighter.GetComponent<XRGrabInteractable>());
            yield return Wait(.3f);
            var grab = lighter.GetComponent<XRGrabInteractable>();
            grab.activated.Invoke(new ActivateEventArgs());
            hand.transform.rotation = Quaternion.Euler(15f, 0f, 0f);
            hand.transform.position += Vector3.up * .3f;
            yield return Wait(.4f);
            var heat = lighter.GetComponentInChildren<HeatSource>();
            var offset = heat.transform.position - hand.transform.position;
            var at = fuse.TipPosition;
            Look(at.x + .05f, at.z - .5f, at + Vector3.down * .03f, 60f, 1.4f);
            for (float t = 0f; t < .4f; t += Dt)
            {
                hand.transform.position = fuse.TipPosition - offset;
                yield return null;
            }
            yield return Shot("encendedor-1-arrimando");
            for (float t = 0f; t < 3f && !fuse.Lit; t += Dt)
            {
                hand.transform.position = fuse.TipPosition - offset;
                yield return null;
            }
            yield return Wait(.3f);
            yield return Shot("encendedor-2-prendida");
            Assert.IsTrue(fuse.Lit);
            Object.Destroy(hand.gameObject);
        }

        [UnityTest]
        public IEnumerator Torta()
        {
            var cake = One("Torta_Crackling");
            Put(cake, new Vector3(0f, .01f, 0f));
            yield return Wait(1f);
            Look(0f, -5f, new Vector3(0f, 1.9f, 0f));
            cake.GetComponentInChildren<Fuse>().Light();
            yield return Wait(2f);
            yield return Shot("torta-1-mecha");
            var launcher = (TubeLauncher)cake;
            for (float t = 0f; t < 20f && launcher.Shots < 3; t += Dt) yield return null;
            Look(0f, -5f, new Vector3(0f, 5f, 0f), 80f);
            yield return Wait(.12f);
            yield return Shot("torta-2-saliendo");
            yield return Wait(3f);
            Look(0f, -5f, new Vector3(0f, 14f, 8f), 80f);
            yield return Shot("torta-3-arriba");
            yield return Wait(8f);
            yield return Shot("torta-4-mas-tarde");
        }

        [UnityTest]
        public IEnumerator Bomba()
        {
            var mortar = Firework.Live.OfType<Mortar>().First();
            var shell = Firework.Live.OfType<MortarShell>().First();
            var body = shell.GetComponent<Rigidbody>();
            body.position = mortar.Mouth + Vector3.up * .02f;
            shell.transform.position = body.position;
            yield return Wait(1f);
            Assert.AreSame(shell, mortar.Loaded);
            var burst = Vector3.zero;
            var effect = shell.effect;
            void Exploded(EffectDef def, Vector3 where)
            {
                if (def == effect) burst = where;
            }
            Projectile.Exploded += Exploded;
            var from = mortar.transform.position;
            Look(from.x + 1f, from.z - 1.6f, from + Vector3.up * .5f, 60f);
            shell.fuse.Light();
            yield return Wait(1f);
            yield return Shot("bomba-1-mortero");
            for (float t = 0f; t < 20f && burst == Vector3.zero; t += Dt) yield return null;
            Projectile.Exploded -= Exploded;
            Look(from.x + 1f, from.z - 1.6f, burst, 80f);
            yield return Wait(.5f);
            yield return Shot("bomba-2-abriendo");
            yield return Wait(1f);
            yield return Shot("bomba-3-abierta");
            yield return Wait(1.5f);
            yield return Shot("bomba-4-cayendo");
        }

        [UnityTest]
        public IEnumerator VolcanYBateria()
        {
            var volcano = One("Volcan");
            var battery = One("Bateria");
            Put(volcano, new Vector3(-1f, .01f, -1.5f));
            Put(battery, new Vector3(1f, .03f, -1.8f));
            yield return Wait(1f);
            Look(0f, -5f, new Vector3(0f, .7f, -1.5f), 70f);
            volcano.GetComponentInChildren<Fuse>().Light();
            yield return Wait(8f);
            yield return Shot("volcan");
            battery.GetComponentInChildren<Fuse>().Light();
            yield return Wait(3.6f);
            yield return Shot("bateria-1");
            yield return Wait(1.5f);
            yield return Shot("bateria-2");
        }

        [UnityTest]
        public IEnumerator Medianoche()
        {
            var clock = NochebuenaClock.Instance;
            clock.Advance(clock.secondsToMidnight);
            yield return Wait(5f);
            foreach (var f in Firework.Live.ToArray())
            {
                var fuse = f.GetComponentInChildren<Fuse>();
                if (fuse != null) fuse.Light();
            }
            var table = new Vector3(0f, 1f, -5.6f);
            yield return Wait(5f);
            Look(0f, -6.6f, table, 75f);
            yield return Shot("medianoche-1-mesa");
            Look(0f, -6.9f, new Vector3(0f, 4f, 2f), 90f);
            yield return Shot("medianoche-2-calle");
            yield return Wait(7f);
            yield return Shot("medianoche-3-calle");
            Look(0f, -6.6f, new Vector3(0f, 30f, 20f), 80f);
            yield return Shot("medianoche-4-cielo");
            yield return Wait(12f);
            Look(0f, -6.9f, new Vector3(0f, 4f, 2f), 90f);
            yield return Shot("medianoche-5-humo");
            Look(-3f, -4f, new Vector3(3f, 2.5f, 5f), 80f);
            yield return Shot("medianoche-6-costado");
        }
    }
}
