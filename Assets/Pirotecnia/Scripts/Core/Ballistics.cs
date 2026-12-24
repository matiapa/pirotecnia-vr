using System;
using UnityEngine;

namespace Pirotecnia.Core
{
    /// <summary>
    /// Movimiento con arrastre lineal en forma cerrada. Los shaders usan la misma fórmula:
    /// vt = accel/k, p = p0 + vt·t + (v0 − vt)(1 − e^(−kt))/k; con k &lt; 1e-4, parábola.
    /// </summary>
    public static class Ballistics
    {
        const float MinDrag = 1e-4f;

        public static Vector3 Position(Vector3 p0, Vector3 v0, float drag, Vector3 accel, float t)
        {
            if (drag < MinDrag) return p0 + v0 * t + accel * (.5f * t * t);
            Vector3 vt = accel / drag;
            // En double: con k chico, 1 − e^(−kt) en float pierde casi toda la precisión.
            float decay = (float)((1.0 - Math.Exp(-(double)drag * t)) / drag);
            return p0 + vt * t + (v0 - vt) * decay;
        }

        public static Vector3 Velocity(Vector3 v0, float drag, Vector3 accel, float t)
        {
            if (drag < MinDrag) return v0 + accel * t;
            Vector3 vt = accel / drag;
            return vt + (v0 - vt) * (float)Math.Exp(-(double)drag * t);
        }

        /// <summary>Tiempo hasta el punto más alto. g es positiva.</summary>
        public static float ApexTime(float vy, float drag, float g)
        {
            if (vy <= 0f) return 0f;
            if (drag < MinDrag) return vy / g;
            return (float)(Math.Log(1.0 + (double)drag * vy / g) / drag);
        }

        /// <summary>Velocidad vertical inicial para llegar a la altura pedida. g es positiva.</summary>
        public static float SpeedForApex(float height, float drag, float g)
        {
            if (height <= 0f) return 0f;
            double parabola = Math.Sqrt(2.0 * g * height);
            if (drag < MinDrag) return (float)parabola;

            // La altura crece con la velocidad y no tiene inversa cerrada: bisección.
            double k = drag, lo = parabola, hi = parabola * 2.0;
            while (Apex(hi, k, g) < height) hi *= 2.0;
            for (int i = 0; i < 48; i++)
            {
                double mid = (lo + hi) * .5;
                if (Apex(mid, k, g) < height) lo = mid;
                else hi = mid;
            }
            return (float)((lo + hi) * .5);
        }

        static double Apex(double v, double k, double g) => v / k - g / (k * k) * Math.Log(1.0 + k * v / g);
    }
}
