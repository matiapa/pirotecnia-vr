using System;

namespace Pirotecnia.Core
{
    /// <summary>Los cinco niveles de "intensidad de los explosivos" y lo que sale de cada factor.</summary>
    public static class ExplosiveIntensity
    {
        public const int Levels = 5, Default = 2;
        /// <summary>Lo más rápido que sale volando algo, para que no atraviese el piso ni se vaya del mundo.</summary>
        public const float SpeedLimit = 16f;

        static readonly float[] Factors = { .6f, 1f, 2f, 3f, 4.5f };
        static readonly string[] Names = { "SUAVE", "COMO ANTES", "FUERTE", "MUY FUERTE", "BESTIAL" };

        public static int Clamp(int level) => Math.Max(0, Math.Min(Levels - 1, level));
        public static float Factor(int level) => Factors[Clamp(level)];
        public static string Name(int level) => Names[Clamp(level)];
        /// <summary>El alcance crece mucho menos que la fuerza.</summary>
        public static float Reach(float factor) => (float)Math.Pow(factor, 1.0 / 3.0);
        /// <summary>Destello y tamaño del fogonazo: crecen, pero sin llenar la vista.</summary>
        public static float Visual(float factor) => (float)Math.Sqrt(factor);
    }
}
