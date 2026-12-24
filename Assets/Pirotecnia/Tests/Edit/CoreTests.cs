using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia.Tests
{
    public class BallisticsTests
    {
        const float G = 9.81f;

        [Test]
        public void SpeedForApex_LlegaALaAlturaPedida()
        {
            float v = Ballistics.SpeedForApex(65f, .15f, G);
            float t = Ballistics.ApexTime(v, .15f, G);
            Assert.AreEqual(65f, Ballistics.Position(Vector3.zero, Vector3.up * v, .15f, Vector3.down * G, t).y, .05f);
            Assert.AreEqual(0f, Ballistics.Velocity(Vector3.up * v, .15f, Vector3.down * G, t).y, .01f);
        }

        [Test]
        public void SinArrastre_EsUnaParabola()
        {
            var p = Ballistics.Position(Vector3.zero, Vector3.up * 10f, 0f, Vector3.down * G, 1f);
            Assert.AreEqual(5.095f, p.y, 1e-3f);
            Assert.AreEqual(0.19f, Ballistics.Velocity(Vector3.up * 10f, 0f, Vector3.down * G, 1f).y, 1e-3f);
            Assert.AreEqual(10f / G, Ballistics.ApexTime(10f, 0f, G), 1e-4f);
            Assert.AreEqual(Mathf.Sqrt(2f * G * 20f), Ballistics.SpeedForApex(20f, 0f, G), 1e-3f);
        }

        [Test]
        public void ArrastreCasiNulo_CoincideConLaParabola()
        {
            var v0 = new Vector3(3f, 20f, -1f);
            var a = Vector3.down * G;
            var parabola = Ballistics.Position(Vector3.one, v0, 0f, a, 2f);
            var casi = Ballistics.Position(Vector3.one, v0, 2e-4f, a, 2f);
            Assert.Less(Vector3.Distance(parabola, casi), .05f);
        }

        [Test]
        public void TiroHaciaAbajo_NoTieneSubida()
        {
            Assert.AreEqual(0f, Ballistics.ApexTime(-5f, .15f, G));
            Assert.AreEqual(0f, Ballistics.SpeedForApex(0f, .15f, G));
        }
    }

    public class FuseTimerTests
    {
        [Test]
        public void SinPrender_NoSeConsume()
        {
            var f = new FuseTimer(3f);
            Assert.IsFalse(f.Tick(10f));
            Assert.IsFalse(f.Lit);
            Assert.AreEqual(1f, f.Remaining01);
        }

        [Test]
        public void Prendida_AvisaUnaSolaVez()
        {
            var f = new FuseTimer(3f);
            f.Light();
            Assert.IsTrue(f.Lit);
            Assert.IsFalse(f.Tick(2f));
            Assert.AreEqual(1f / 3f, f.Remaining01, 1e-4f);
            Assert.IsTrue(f.Tick(1.1f));
            Assert.IsFalse(f.Tick(1f));
            Assert.AreEqual(0f, f.Remaining01);
        }

        [Test]
        public void PrenderDeNuevo_NoReinicia()
        {
            var f = new FuseTimer(3f);
            f.Light();
            f.Tick(2f);
            f.Light();
            Assert.IsTrue(f.Tick(1.1f));
            f.Light();
            Assert.IsFalse(f.Tick(10f));
        }
    }

    public class ShotPlanTests
    {
        static Shot[] Abanico(int seed = 7) =>
            ShotPlan.Build(132, 38f, CakePattern.ZSweep, 50f, new[] { 0, 1 }, 12, 2, seed);

        [Test]
        public void Abanico_TieneTodosLosTirosDentroDeLaDuracion()
        {
            var s = Abanico();
            Assert.AreEqual(132, s.Length);
            Assert.GreaterOrEqual(s[0].time, 0f);
            Assert.LessOrEqual(s[^1].time, 38f);
        }

        [Test]
        public void Tiempos_NoDecrecen_EnTodosLosPatrones()
        {
            foreach (CakePattern p in Enum.GetValues(typeof(CakePattern)))
            {
                var s = ShotPlan.Build(50, 45f, p, 35f, new[] { 0 }, 8, 1, 3);
                for (int i = 1; i < s.Length; i++) Assert.GreaterOrEqual(s[i].time, s[i - 1].time, $"{p} {i}");
                Assert.LessOrEqual(s[^1].time, 45f);
            }
        }

        [Test]
        public void Inclinacion_QuedaDentroDeMediaApertura()
        {
            foreach (CakePattern p in Enum.GetValues(typeof(CakePattern)))
                foreach (var shot in ShotPlan.Build(132, 38f, p, 50f, new[] { 0 }, 0, 0, 7))
                {
                    Assert.LessOrEqual(Mathf.Abs(shot.tilt), 25f, p.ToString());
                    Assert.LessOrEqual(Mathf.Abs(shot.lean), 2f, p.ToString());
                }
        }

        [Test]
        public void Straight_SaleDerecho()
        {
            foreach (var shot in ShotPlan.Build(10, 5f, CakePattern.Straight, 50f, new[] { 0 }, 0, 0, 1))
                Assert.AreEqual(0f, shot.tilt);
        }

        [Test]
        public void ZSweep_InvierteElBarridoEnCadaFila()
        {
            var s = Abanico();
            for (int row = 0; row * ShotPlan.SweepRow < s.Length; row++)
            {
                int start = row * ShotPlan.SweepRow;
                float dir = row % 2 == 0 ? 1f : -1f;
                for (int i = start + 1; i < start + ShotPlan.SweepRow && i < s.Length; i++)
                    Assert.Greater((s[i].tilt - s[i - 1].tilt) * dir, 0f, $"fila {row}, tiro {i}");
            }
        }

        [Test]
        public void Final_UsaSuEfectoYSaleMasRapido()
        {
            var s = Abanico();
            for (int i = 0; i < 120; i++) Assert.AreEqual(i % 2, s[i].effect);
            for (int i = 120; i < 132; i++) Assert.AreEqual(2, s[i].effect);
            Assert.Less(s[^1].time - s[120].time, (s[119].time - s[0].time) / 119f * 11f * .6f);
        }

        [Test]
        public void MismaSemilla_MismoPlan()
        {
            CollectionAssert.AreEqual(Abanico(), Abanico());
            var random = ShotPlan.Build(48, 25f, CakePattern.Random, 20f, new[] { 0 }, 0, 0, 1);
            var otro = ShotPlan.Build(48, 25f, CakePattern.Random, 20f, new[] { 0 }, 0, 0, 2);
            CollectionAssert.AreNotEqual(random, otro);
        }

        [Test]
        public void CasosDeBorde_NoRompen()
        {
            Assert.AreEqual(0, ShotPlan.Build(0, 10f, CakePattern.Fan, 30f, new[] { 0 }, 0, 0, 1).Length);
            var uno = ShotPlan.Build(1, 10f, CakePattern.ZSweep, 30f, null, 0, 0, 1);
            Assert.AreEqual(1, uno.Length);
            Assert.AreEqual(0f, uno[0].time);
            var todoFinal = ShotPlan.Build(3, 10f, CakePattern.Fan, 30f, new[] { 0 }, 9, 4, 1);
            Assert.IsTrue(todoFinal.All(x => x.effect == 4));
        }
    }

    public class ShotSequencerTests
    {
        static Shot[] Plan() => ShotPlan.Build(132, 38f, CakePattern.ZSweep, 50f, new[] { 0, 1 }, 12, 2, 7);

        [Test]
        public void PasoGigante_AvanzaSoloElMaximo()
        {
            var shots = new[] { new Shot { time = 0f }, new Shot { time = .1f }, new Shot { time = .2f }, new Shot { time = 3f } };
            var seq = new ShotSequencer(shots);
            var due = new List<Shot>();
            Assert.AreEqual(2, seq.Tick(5f, due));
            Assert.AreEqual(2, due.Count);
            Assert.IsFalse(seq.Done);
        }

        [Test]
        public void PasosChicos_EntreganCadaTiroUnaVez()
        {
            var plan = Plan();
            var seq = new ShotSequencer(plan);
            var due = new List<Shot>();
            var all = new List<Shot>();
            for (int i = 0; i < 1000 && !seq.Done; i++)
            {
                seq.Tick(.05f, due);
                all.AddRange(due);
            }
            Assert.IsTrue(seq.Done);
            CollectionAssert.AreEqual(plan, all);
        }

        [Test]
        public void Tick_LimpiaLaListaRecibida()
        {
            var seq = new ShotSequencer(new[] { new Shot { time = 1f } });
            var due = new List<Shot> { new Shot() };
            Assert.AreEqual(0, seq.Tick(.05f, due));
            Assert.AreEqual(0, due.Count);
        }
    }

    public class AcousticsTests
    {
        [Test]
        public void Retardo_ALaVelocidadDelSonido()
        {
            Assert.AreEqual(1f, Acoustics.Delay(340f), 1e-4f);
            Assert.AreEqual(0f, Acoustics.Delay(0f));
        }

        [Test]
        public void Lejos_SuenaMasApagado_SinPasarDelPiso()
        {
            Assert.Greater(Acoustics.LowpassHz(10f), Acoustics.LowpassHz(300f));
            Assert.GreaterOrEqual(Acoustics.LowpassHz(400f), 1200f);
            Assert.LessOrEqual(Acoustics.LowpassHz(0f), 22000f);
        }

        [Test]
        public void Ganancia_CaeConLaDistancia()
        {
            Assert.AreEqual(1f, Acoustics.Gain(0f, 10f));
            Assert.AreEqual(1f, Acoustics.Gain(10f, 10f));
            Assert.AreEqual(.5f, Acoustics.Gain(20f, 10f), 1e-4f);
        }
    }

    public class VoiceBudgetTests
    {
        static Voice On(float p) => new Voice { active = true, priority = p };

        [Test]
        public void UsaLaVozLibre() =>
            Assert.AreEqual(1, VoiceBudget.Choose(new[] { On(0f), default, On(0f) }, .1f));

        [Test]
        public void SinLibres_PisaLaDeMenorPrioridad() =>
            Assert.AreEqual(1, VoiceBudget.Choose(new[] { On(3f), On(1f), On(2f) }, 5f));

        [Test]
        public void SinLibres_DescartaSiNoSuperaALaMenor()
        {
            Assert.AreEqual(-1, VoiceBudget.Choose(new[] { On(3f), On(1f) }, 1f));
            Assert.AreEqual(-1, VoiceBudget.Choose(new[] { On(3f), On(1f) }, .5f));
        }
    }

    public class BurstBudgetTests
    {
        static BurstSlot Used(FireOwner o, float t) => new BurstSlot { active = true, owner = o, startTime = t };

        static BurstSlot[] Slots(int total, int used)
        {
            var s = new BurstSlot[total];
            for (int i = 0; i < used; i++) s[i] = Used(FireOwner.Player, i);
            return s;
        }

        [Test]
        public void Pueblo_EntraMientrasHayaMenosDel60PorCiento() =>
            Assert.AreEqual(5, BurstBudget.Choose(Slots(10, 5), FireOwner.Town));

        [Test]
        public void Pueblo_SeDescartaCon60PorCientoOcupado()
        {
            Assert.AreEqual(-1, BurstBudget.Choose(Slots(10, 6), FireOwner.Town));
            Assert.AreEqual(28, BurstBudget.Choose(Slots(48, 28), FireOwner.Town));
            Assert.AreEqual(-1, BurstBudget.Choose(Slots(48, 29), FireOwner.Town));
        }

        [Test]
        public void Jugador_UsaElLibre() =>
            Assert.AreEqual(9, BurstBudget.Choose(Slots(10, 9), FireOwner.Player));

        [Test]
        public void Jugador_Lleno_PisaElDelPuebloMasViejo()
        {
            var s = new[] { Used(FireOwner.Player, 0f), Used(FireOwner.Town, 5f), Used(FireOwner.Town, 2f) };
            Assert.AreEqual(2, BurstBudget.Choose(s, FireOwner.Player));
        }

        [Test]
        public void Jugador_LlenoDeJugador_PisaElMasViejo()
        {
            var s = new[] { Used(FireOwner.Player, 4f), Used(FireOwner.Player, 1f), Used(FireOwner.Player, 9f) };
            Assert.AreEqual(1, BurstBudget.Choose(s, FireOwner.Player));
        }
    }
}
