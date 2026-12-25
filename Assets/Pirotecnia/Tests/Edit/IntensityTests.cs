using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Pirotecnia.Core;
using Pirotecnia.EditorTools;
using UnityEditor;
using UnityEngine.TestTools.Constraints;
using Is = UnityEngine.TestTools.Constraints.Is;

namespace Pirotecnia.Tests
{
    /// <summary>La intensidad de los explosivos: niveles, limitador y cuánto más fuerte sale, medido sin parlantes.</summary>
    public class IntensityTests
    {
        const int Window = 8820;   // 200 ms
        static SoundBank bank;

        [OneTimeSetUp]
        public void Load() => bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AudioSynth.BankPath);

        [Test]
        public void CincoNivelesYArrancaEnFuerte()
        {
            CollectionAssert.AreEqual(new[] { .6f, 1f, 2f, 3f, 4.5f },
                Enumerable.Range(0, ExplosiveIntensity.Levels).Select(ExplosiveIntensity.Factor));
            Assert.AreEqual("FUERTE", ExplosiveIntensity.Name(ExplosiveIntensity.Default));
            Assert.AreEqual("COMO ANTES", ExplosiveIntensity.Name(1));
            Assert.AreEqual(0, ExplosiveIntensity.Clamp(-3));
            Assert.AreEqual(4, ExplosiveIntensity.Clamp(9));
            Assert.AreEqual(SoundField.MasterGain, ExplosiveIntensity.Factor(4), "si no, un volumen pasa de 1");
        }

        [Test]
        public void LoBajitoPasaIgualYNadaPasaDeUno()
        {
            var limiter = new SoftLimiter();
            var quiet = new[] { .5f / 4.5f, -.3f / 4.5f };
            limiter.Process(quiet, 2, 4.5f);
            Assert.AreEqual(.5f, quiet[0], 1e-5f);
            Assert.AreEqual(-.3f, quiet[1], 1e-5f);
            var loud = Enumerable.Range(0, 4410).Select(i => (float)Math.Sin(i * .05) * 8f).ToArray();
            limiter.Process(loud, 1, 4.5f);
            Assert.LessOrEqual(loud.Max(Math.Abs), 1f);
        }

        [Test]
        public void ElLimitadorNoAsignaMemoria()
        {
            var limiter = new SoftLimiter();
            var data = new float[2048];
            limiter.Process(data, 2, 4.5f);
            Assert.That(() => limiter.Process(data, 2, 4.5f), Is.Not.AllocatingGCMemory());
        }

        /// <summary>La cadena entera fuera de línea: clip, volumen de la voz, ganancia final y limitador.</summary>
        static double Measure(SoundId id, float distance, float power, int level, out float peak)
        {
            double sum = 0;
            int n = 0;
            peak = 0f;
            foreach (var clip in bank.Clips(id))
            {
                var bytes = File.ReadAllBytes(AssetDatabase.GetAssetPath(clip));
                float volume = SoundField.Level(id, distance, power) * ExplosiveIntensity.Factor(level) / SoundField.MasterGain;
                var s = new float[(bytes.Length - 44) / 2];
                for (int i = 0; i < s.Length; i++) s[i] = BitConverter.ToInt16(bytes, 44 + i * 2) / 32768f * volume;
                new SoftLimiter().Process(s, 1, SoundField.MasterGain);
                peak = Math.Max(peak, s.Max(Math.Abs));
                for (int i = 0; i < Window && i < s.Length; i++) sum += (double)s[i] * s[i];
                n += Window;
            }
            return 10.0 * Math.Log10(sum / n);
        }

        [TestCase(SoundId.Firecracker, 5f, 1.2f)]
        [TestCase(SoundId.ShellBoom, 65f, 1f)]
        public void FuerteSuenaAlMenosCincoDecibelesMas(SoundId id, float distance, float power)
        {
            double before = Measure(id, distance, power, 1, out float a);
            double strong = Measure(id, distance, power, 2, out float b);
            double brutal = Measure(id, distance, power, 4, out float c);
            var line = $"{id} a {distance} m: como antes {before:0.0} dB, fuerte {strong:0.0} dB (+{strong - before:0.0}), "
                + $"bestial {brutal:0.0} dB (+{brutal - before:0.0}); picos {a:0.00} {b:0.00} {c:0.00}";
            File.AppendAllText("Logs/decibeles.txt", line + "\n");
            TestContext.WriteLine(line);
            Assert.GreaterOrEqual(strong - before, 5.0, line);
            Assert.Greater(brutal, strong + .5, line);
            Assert.LessOrEqual(Math.Max(a, Math.Max(b, c)), 1f, line);
        }
    }
}
