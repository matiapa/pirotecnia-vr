using System;

namespace Pirotecnia.Core
{
    public enum CakePattern { Straight, Fan, ZSweep, Random }

    /// <summary>Un tiro de torta o candela. tilt y lean en grados.</summary>
    public struct Shot
    {
        public float time;
        public float tilt;
        public float lean;
        public int effect;
    }

    public static class ShotPlan
    {
        /// <summary>Tiros por fila en el barrido en Z.</summary>
        public const int SweepRow = 12;

        const int FanTubes = 5;
        const float FinaleSpeedup = 3f;
        const float TimeJitter = .2f;   // fracción del intervalo hasta el tiro siguiente
        const float MaxLean = 1.5f;

        /// <param name="shots">Total de tiros, final incluido.</param>
        /// <param name="spreadDeg">Apertura total: tilt queda en ±spreadDeg/2.</param>
        public static Shot[] Build(int shots, float duration, CakePattern pattern,
            float spreadDeg, int[] effectCycle, int finaleShots, int finaleEffect, int seed)
        {
            if (shots <= 0) return Array.Empty<Shot>();

            var rng = new Random(seed);
            var plan = new Shot[shots];
            int main = shots - Math.Max(0, Math.Min(finaleShots, shots));
            float half = Math.Abs(spreadDeg) * .5f;

            // Intervalos en unidades del intervalo normal; el final sale más seguido.
            float total = 0f;
            for (int i = 1; i < shots; i++) total += Gap(i, main);
            float unit = total > 0f ? duration / total : 0f;

            float at = 0f;
            for (int i = 0; i < shots; i++)
            {
                if (i > 0) at += Gap(i, main) * unit;
                float jitter = i < shots - 1 ? Next(rng) * TimeJitter * Gap(i + 1, main) * unit : 0f;

                plan[i].time = i == shots - 1 && i > 0 ? duration : Math.Min(at + jitter, duration);
                plan[i].tilt = Tilt(pattern, i, half, rng);
                plan[i].lean = pattern == CakePattern.Straight ? 0f : (Next(rng) * 2f - 1f) * MaxLean;
                plan[i].effect = i >= main ? finaleEffect
                    : effectCycle != null && effectCycle.Length > 0 ? effectCycle[i % effectCycle.Length] : 0;
            }
            return plan;
        }

        /// <summary>Intervalo anterior al tiro i.</summary>
        static float Gap(int i, int main) => main > 0 && i > main ? 1f / FinaleSpeedup : 1f;

        static float Next(Random rng) => (float)rng.NextDouble();

        static float Tilt(CakePattern pattern, int i, float half, Random rng)
        {
            switch (pattern)
            {
                case CakePattern.Fan:
                {
                    // Del centro hacia afuera, alternando lados: 0, +1, −1, +2, −2.
                    int k = i % FanTubes;
                    int step = (k + 1) / 2 * (k % 2 == 1 ? 1 : -1);
                    return half * step / (FanTubes / 2);
                }
                case CakePattern.ZSweep:
                {
                    float u = (i % SweepRow) / (float)(SweepRow - 1);
                    float dir = (i / SweepRow) % 2 == 0 ? 1f : -1f;
                    return dir * half * (2f * u - 1f);
                }
                case CakePattern.Random:
                    return (Next(rng) * 2f - 1f) * half;
                default:
                    return 0f;
            }
        }
    }
}
