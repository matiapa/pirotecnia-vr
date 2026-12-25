using System;

namespace Pirotecnia.Core
{
    /// <summary>
    /// La ganancia final con limitador suave: hasta el umbral pasa igual; de ahí para arriba se redondea hacia 1
    /// sin pasarlo. Si la suma se va muy lejos (varias explosiones juntas) primero baja la ganancia y la suelta
    /// de a poco, para no hacer puré. No asigna memoria: corre en el hilo de audio.
    /// </summary>
    public sealed class SoftLimiter
    {
        const float Threshold = .94f, Ceiling = 3f;
        /// <summary>Lo que queda del pico por muestra: cae a un tercio en unos 0,2 s a 44,1 kHz.</summary>
        const float Release = .999887f;

        float envelope;

        public void Process(float[] data, int channels, float gain)
        {
            if (channels < 1) return;
            for (int i = 0; i + channels <= data.Length; i += channels)
            {
                float peak = 0f;
                for (int c = 0; c < channels; c++) peak = Math.Max(peak, Math.Abs(data[i + c] * gain));
                envelope = Math.Max(peak, envelope * Release);
                float k = envelope > Ceiling ? gain * Ceiling / envelope : gain;
                for (int c = 0; c < channels; c++) data[i + c] = Shape(data[i + c] * k);
            }
        }

        static float Shape(float x)
        {
            float a = Math.Abs(x);
            if (a <= Threshold) return x;
            float over = Threshold + (1f - Threshold) * (float)Math.Tanh((a - Threshold) / (1f - Threshold));
            return x < 0f ? -over : over;
        }
    }
}
