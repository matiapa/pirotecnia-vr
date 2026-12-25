using NUnit.Framework;
using Pirotecnia.Core;

namespace Pirotecnia.Tests
{
    public class PerfTests
    {
        static void Run(PerfGovernor g, float fps, float seconds)
        {
            float dt = 1f / fps;
            for (float t = 0f; t < seconds - 1e-4f; t += dt) g.Tick(dt);
        }

        [Test]
        public void ConCuadrosLentosDosSegundosBajaUnNivel()
        {
            var g = new PerfGovernor();
            Run(g, 60f, 1.4f);
            Assert.AreEqual(0, g.Level);
            Run(g, 60f, 1f);
            Assert.AreEqual(1, g.Level);
        }

        [Test]
        public void UnTironSueltoNoRecorta()
        {
            var g = new PerfGovernor();
            for (int i = 0; i < 20; i++)
            {
                Run(g, 72f, 1f);
                g.Tick(.1f);
            }
            Assert.AreEqual(0, g.Level);
            // Una pausa (visor sacado) tampoco.
            g.Tick(30f);
            Assert.AreEqual(0, g.Level);
        }

        [Test]
        public void NoPasaDelUltimoNivelYRecienSubeAQuinceSegundosDeSobra()
        {
            var g = new PerfGovernor();
            Run(g, 40f, 30f);
            Assert.AreEqual(PerfGovernor.MaxLevel, g.Level);
            Run(g, 72f, 14f);
            Assert.AreEqual(PerfGovernor.MaxLevel, g.Level);
            Run(g, 72f, 2f);
            Assert.AreEqual(PerfGovernor.MaxLevel - 1, g.Level);
        }

        [Test]
        public void EntreLosDosUmbralesSeQuedaQuieto()
        {
            var g = new PerfGovernor();
            Run(g, 60f, 2.2f);
            Run(g, 69.5f, 60f);
            Assert.AreEqual(1, g.Level);
        }

        [Test]
        public void SiAlSubirVuelveACaerEsperaElDobleParaNoOscilar()
        {
            var g = new PerfGovernor();
            Run(g, 60f, 2.2f);
            Run(g, 72f, 16f);
            Assert.AreEqual(0, g.Level);
            Run(g, 60f, 2.2f);
            Assert.AreEqual(1, g.Level);
            Run(g, 72f, 16f);
            Assert.AreEqual(1, g.Level, "todavía no");
            Run(g, 72f, 16f);
            Assert.AreEqual(0, g.Level);
        }

        [Test]
        public void ElOrdenDeRecorteEsHumoPuebloResolucion()
        {
            Assert.AreEqual(1f, PerfGovernor.Smoke(0));
            Assert.Less(PerfGovernor.Smoke(1), 1f);
            Assert.AreEqual(1f, PerfGovernor.TownPace(1));
            Assert.Less(PerfGovernor.TownPace(2), 1f);
            Assert.AreEqual(1f, PerfGovernor.RenderScale(2));
            Assert.AreEqual(.9f, PerfGovernor.RenderScale(3), 1e-4f);
            Assert.AreEqual(.8f, PerfGovernor.RenderScale(PerfGovernor.MaxLevel), 1e-4f);
        }
    }
}
