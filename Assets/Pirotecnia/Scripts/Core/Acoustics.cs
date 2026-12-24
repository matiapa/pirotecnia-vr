using System;

namespace Pirotecnia.Core
{
    public static class Acoustics
    {
        public const float SoundSpeed = 340f;

        const float OpenHz = 22000f;
        const float FarHz = 1200f;
        const float LowpassFalloff = 120f;   // metros

        /// <summary>Segundos que tarda en llegar el sonido.</summary>
        public static float Delay(float distance) => Math.Max(0f, distance) / SoundSpeed;

        /// <summary>Corte del pasabajos: el aire se come los agudos.</summary>
        public static float LowpassHz(float distance) =>
            FarHz + (OpenHz - FarHz) * (float)Math.Exp(-Math.Max(0f, distance) / LowpassFalloff);

        /// <summary>Ganancia inversa a la distancia; 1 dentro de refDistance.</summary>
        public static float Gain(float distance, float refDistance)
        {
            float r = Math.Max(refDistance, 1e-3f);
            return r / Math.Max(distance, r);
        }
    }
}
