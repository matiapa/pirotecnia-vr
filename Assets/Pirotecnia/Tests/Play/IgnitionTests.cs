using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.TestTools;

namespace Pirotecnia.Tests
{
    public class IgnitionTests
    {
        readonly List<Object> made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            IgnitionWorld.Reset();
            IgnitionWorld.Seed(1234);
        }

        [TearDown]
        public void TearDown()
        {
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

        /// <summary>Mecha de 4 cm hacia arriba con la base en pos.</summary>
        Fuse MakeFuse(Vector3 pos, float seconds = .3f, float hold = .2f)
        {
            var go = Make("mecha", pos);
            var tip = new GameObject("punta").transform;
            tip.SetParent(go.transform, false);
            tip.localPosition = new Vector3(0f, .04f, 0f);
            var fuse = go.AddComponent<Fuse>();
            fuse.tip = tip;
            fuse.seconds = seconds;
            fuse.holdToLight = hold;
            return fuse;
        }

        HeatSource MakeHeat(Vector3 pos, bool hot = true)
        {
            var heat = Make("llama", pos).AddComponent<HeatSource>();
            heat.hot = hot;
            return heat;
        }

        static IEnumerator Physics_(float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Time.fixedDeltaTime) yield return new WaitForFixedUpdate();
        }

        [UnityTest]
        public IEnumerator CalorSostenidoSobreLaPuntaPrende()
        {
            var fuse = MakeFuse(Vector3.zero, seconds: 5f, hold: .5f);
            MakeHeat(fuse.tip.position);
            yield return Physics_(.4f);
            Assert.IsFalse(fuse.Lit, "prendió antes de tiempo");
            yield return Physics_(.2f);
            Assert.IsTrue(fuse.Lit);
        }

        [UnityTest]
        public IEnumerator CalorCortoApagadoOLejosNoPrende()
        {
            var corto = MakeFuse(Vector3.zero, hold: .5f);
            var frio = MakeFuse(new Vector3(1f, 0f, 0f), hold: .1f);
            var lejos = MakeFuse(new Vector3(2f, 0f, 0f), hold: .1f);
            var heat = MakeHeat(corto.tip.position);
            MakeHeat(frio.tip.position, hot: false);
            MakeHeat(lejos.tip.position + new Vector3(.06f, 0f, 0f));
            yield return Physics_(.3f);
            heat.hot = false;
            yield return Physics_(.5f);
            Assert.IsFalse(corto.Lit);
            Assert.IsFalse(frio.Lit);
            Assert.IsFalse(lejos.Lit);
        }

        [UnityTest]
        public IEnumerator UnaMechaPrendidaPrendeALaQueTocaDespuesDelContacto()
        {
            var prendida = MakeFuse(Vector3.zero, seconds: 20f);
            var tocando = MakeFuse(new Vector3(.015f, 0f, 0f), seconds: 20f, hold: .4f);
            var aDiezCm = MakeFuse(new Vector3(-.1f, 0f, 0f), seconds: 20f, hold: .1f);
            yield return null;
            prendida.Light();
            yield return Physics_(.3f);
            Assert.IsFalse(tocando.Lit, "prendió antes de tiempo");
            yield return Physics_(.2f);
            Assert.IsTrue(tocando.Lit);
            Assert.IsFalse(aDiezCm.Lit);
        }

        [UnityTest]
        public IEnumerator UnaMechaConsumidaYaNoContagia()
        {
            var gastada = MakeFuse(Vector3.zero, seconds: .1f);
            gastada.Light();
            yield return Physics_(.2f);
            // Pegada a donde quedó la punta consumida.
            var nueva = MakeFuse(new Vector3(0f, -.04f, 0f), hold: .1f);
            yield return Physics_(.3f);
            Assert.IsFalse(nueva.Lit);
        }

        [UnityTest]
        public IEnumerator LaMechaSeAcortaYBurnedSaleUnaVez()
        {
            var fuse = MakeFuse(Vector3.zero, seconds: .4f);
            int burned = 0;
            fuse.Burned += () => burned++;
            fuse.Light();
            yield return Physics_(.2f);
            Assert.That(fuse.tip.position.y, Is.InRange(.01f, .03f), "a la mitad, la punta está a mitad de camino");
            Assert.AreEqual(0, burned);
            fuse.Light();
            yield return Physics_(.6f);
            Assert.AreEqual(1, burned);
            Assert.That(fuse.tip.position.magnitude, Is.LessThan(.001f));
            Assert.IsTrue(fuse.Lit);
        }

        [UnityTest]
        public IEnumerator BlastPrendeCercaYNoLejos()
        {
            var cerca = MakeFuse(new Vector3(.6f, 0f, 0f), seconds: 5f);
            var lejos = MakeFuse(new Vector3(4f, 0f, 0f), seconds: 5f);
            BlastInfo heard = default;
            IgnitionWorld.Blasted += b => heard = b;
            yield return null;
            IgnitionWorld.Blast(new BlastInfo { pos = cerca.tip.position - new Vector3(.6f, 0f, 0f), radius = 2f, power = 1f, owner = FireOwner.Player });
            Assert.IsTrue(cerca.Lit);
            Assert.IsFalse(lejos.Lit);
            Assert.AreEqual(2f, heard.radius);
        }

        [UnityTest]
        public IEnumerator EntreMedioRadioYElBordeEsAzar()
        {
            var fuses = new List<Fuse>();
            for (int i = 0; i < 200; i++) fuses.Add(MakeFuse(new Vector3(1.5f, 0f, 0f), seconds: 5f));
            yield return null;
            IgnitionWorld.Blast(new BlastInfo { pos = fuses[0].tip.position - new Vector3(1.5f, 0f, 0f), radius = 2f, power = 1f });
            Assert.That(fuses.FindAll(f => f.Lit).Count, Is.InRange(70, 130));
        }

        [UnityTest]
        public IEnumerator BlastEmpujaCuerposUnaSolaVezPorCuerpo()
        {
            var uno = Make("uno", new Vector3(.5f, 0f, 0f));
            uno.AddComponent<BoxCollider>().size = Vector3.one * .1f;
            var one = uno.AddComponent<Rigidbody>();
            var dos = Make("dos", new Vector3(-.5f, 0f, 0f));
            dos.AddComponent<BoxCollider>().size = Vector3.one * .1f;
            dos.AddComponent<SphereCollider>().radius = .05f;
            var two = dos.AddComponent<Rigidbody>();
            one.useGravity = two.useGravity = false;
            yield return new WaitForFixedUpdate();
            IgnitionWorld.Blast(new BlastInfo { pos = Vector3.zero, radius = 2f, power = 1f });
            yield return new WaitForFixedUpdate();
            Assert.Greater(one.linearVelocity.x, .3f);
            Assert.Less(two.linearVelocity.x, -.3f);
            Assert.That(-two.linearVelocity.x, Is.EqualTo(one.linearVelocity.x).Within(.1f), "dos colliders no empujan doble");
        }

        [UnityTest]
        public IEnumerator SparksPrendeSoloDentroDelRadio()
        {
            var cerca = MakeFuse(new Vector3(.5f, 0f, 0f), seconds: 5f);
            var lejos = MakeFuse(new Vector3(3f, 0f, 0f), seconds: 5f);
            yield return null;
            for (int i = 0; i < 200; i++) IgnitionWorld.Sparks(Vector3.zero, 1.5f, .8f, .02f);
            Assert.IsTrue(cerca.Lit);
            Assert.IsFalse(lejos.Lit);
        }

        [UnityTest]
        public IEnumerator DestruirUnaMechaPrendidaNoTira()
        {
            var fuse = MakeFuse(Vector3.zero, seconds: 1f);
            var suicida = MakeFuse(Vector3.right, seconds: .1f);
            var vecina = MakeFuse(Vector3.right * 2f, seconds: .1f);
            suicida.Burned += () => { Object.DestroyImmediate(suicida.gameObject); Object.DestroyImmediate(vecina.gameObject); };
            var ultima = MakeFuse(Vector3.right * 3f, seconds: .2f);
            bool llego = false;
            ultima.Burned += () => llego = true;
            fuse.Light();
            suicida.Light();
            vecina.Light();
            ultima.Light();
            yield return Physics_(.06f);
            Object.Destroy(fuse.gameObject);
            yield return Physics_(.4f);
            Assert.IsTrue(llego);
        }

        [UnityTest]
        public IEnumerator CuarentaMechasApiladasEnCadena()
        {
            var fuses = new List<Fuse>();
            int burned = 0, blasts = 0, depth = 0, deepest = 0;
            IgnitionWorld.Blasted += b => { blasts++; deepest = Mathf.Max(deepest, ++depth); depth--; };
            for (int i = 0; i < 40; i++)
            {
                var fuse = MakeFuse(Vector3.zero, seconds: .06f);
                fuses.Add(fuse);
                int n = i;
                fuse.Burned += () =>
                {
                    burned++;
                    IgnitionWorld.Blast(new BlastInfo { pos = fuse.tip.position, radius = 2f, power = 1f });
                    if (n % 2 == 0) Object.DestroyImmediate(fuse.gameObject);
                };
            }
            yield return null;
            fuses[0].Light();
            yield return Physics_(.6f);
            Assert.AreEqual(40, burned);
            Assert.AreEqual(40, blasts);
            Assert.AreEqual(1, deepest);
        }

        [UnityTest]
        public IEnumerator UnBlastedQueVuelveAExplotarTieneTope()
        {
            int blasts = 0;
            IgnitionWorld.Blasted += b => { blasts++; IgnitionWorld.Blast(b); };
            yield return new WaitForFixedUpdate();
            IgnitionWorld.Blast(new BlastInfo { pos = Vector3.zero, radius = 1f, power = 1f });
            Assert.That(blasts, Is.InRange(1, 64));
            int before = blasts;
            yield return Physics_(.04f);
            Assert.Greater(blasts, before, "lo encolado sale en el paso siguiente");
            IgnitionWorld.Reset();
            before = blasts;
            yield return Physics_(.04f);
            Assert.AreEqual(before, blasts, "Reset limpia suscriptores y cola");
        }

        [UnityTest]
        public IEnumerator SiseaYChispeaConTopeYSeCalla()
        {
            var ears = Make("oido", Vector3.zero);
            ears.AddComponent<AudioListener>();
            var sound = Make("sonido", Vector3.zero).AddComponent<SoundField>();
            Make("luces", Vector3.zero).AddComponent<FlashLights>();
            var fuse = MakeFuse(Vector3.zero, seconds: 1f);
            yield return null;
            fuse.Light();
            yield return Physics_(.6f);
            Assert.AreEqual(1, sound.ActiveVoices);
            int particles = 0, max = 0;
            foreach (var ps in fuse.GetComponentsInChildren<ParticleSystem>())
            {
                particles += ps.particleCount;
                max += ps.main.maxParticles;
                Assert.IsNotNull(ps.GetComponent<ParticleSystemRenderer>().sharedMaterial, "falta Chispa.mat");
            }
            Assert.Greater(particles, 0);
            Assert.LessOrEqual(max, 40);
            yield return Physics_(1f);
            Assert.AreEqual(0, sound.ActiveVoices);
            foreach (var ps in fuse.GetComponentsInChildren<ParticleSystem>()) Assert.AreEqual(0, ps.particleCount);
        }

        /// <summary>captures/mecha.png: a la izquierda entera, a la derecha prendida a la mitad.</summary>
        [UnityTest]
        public IEnumerator CapturaDeLaMecha()
        {
            const int W = 1200, H = 800;
            Time.captureDeltaTime = 1f / 60f;
            Make("luces", Vector3.zero).AddComponent<FlashLights>();
            var material = new Material(Shader.Find("Pirotecnia/World"));
            made.Add(material);
            material.SetColor("_BaseColor", new Color(.55f, .08f, .07f));
            material.SetFloat("_Emission", .5f);
            var fuses = new Fuse[2];
            for (int i = 0; i < 2; i++)
            {
                float x = i == 0 ? -.045f : .035f;
                var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                made.Add(body);
                body.transform.position = new Vector3(x, -.04f, 0f);
                body.transform.localScale = new Vector3(.035f, .04f, .035f);
                body.GetComponent<Renderer>().sharedMaterial = material;
                fuses[i] = MakeFuse(new Vector3(x, 0f, 0f), seconds: 3f);
                fuses[i].tip.localPosition = new Vector3(.012f, .06f, 0f);
            }
            var camera = Make("cámara", new Vector3(0f, .025f, -.19f)).AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.012f, .016f, .035f);
            camera.fieldOfView = 50f;
            camera.nearClipPlane = .01f;
            var target = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            made.Add(target);
            camera.targetTexture = target;
            yield return null;
            fuses[1].Light();
            for (int i = 0; i < 90; i++) yield return null;
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var pixels = new Texture2D(W, H, TextureFormat.RGB24, false);
            made.Add(pixels);
            pixels.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            RenderTexture.active = previous;
            camera.targetTexture = null;
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../captures"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "mecha.png"), pixels.EncodeToPNG());
            int bright = 0;
            foreach (var c in pixels.GetPixels32()) if (c.r > 220 && c.g > 120) bright++;
            Assert.Greater(bright, 20, "no se ve la brasa");
        }
    }
}
