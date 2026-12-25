using System;

namespace Pirotecnia.Core
{
    /// <summary>
    /// Decide cuánto recortar según el tiempo de cuadro. Promedia de a medio segundo: con menos de 68 FPS durante
    /// 2 s baja un escalón; llegando a 72 durante 15 s sube uno. Entre los dos umbrales no hace nada. Si al subir
    /// vuelve a caer enseguida, la próxima espera se duplica, para que no oscile.
    /// </summary>
    public sealed class PerfGovernor
    {
        /// <summary>0 nada; 1 menos humo; 2 además menos pueblo; 3 y 4 además resolución .9 y .8.</summary>
        public const int MaxLevel = 4;

        const float LowFps = 68f, HighFps = 71f, DownSeconds = 2f, UpSeconds = 15f, MaxUpSeconds = 120f,
            Window = .5f, Pause = .5f, Relapse = 30f;

        public int Level { get; private set; }

        float windowTime, low, high, upWait = UpSeconds, sinceUp = float.PositiveInfinity;
        int windowFrames;

        /// <summary>Devuelve true si cambió el nivel.</summary>
        public bool Tick(float frameSeconds)
        {
            // Una pausa (visor sacado, menú del sistema) no dice nada del rendimiento.
            if (frameSeconds <= 0f || frameSeconds > Pause) return false;
            windowTime += frameSeconds;
            windowFrames++;
            sinceUp += frameSeconds;
            if (windowTime < Window - 1e-4f) return false;
            float fps = windowFrames / windowTime, span = windowTime;
            windowTime = 0f;
            windowFrames = 0;

            low = fps < LowFps ? low + span : 0f;
            high = fps >= HighFps ? high + span : 0f;
            if (low >= DownSeconds - 1e-3f && Level < MaxLevel)
            {
                upWait = sinceUp < Relapse ? Math.Min(MaxUpSeconds, upWait * 2f) : UpSeconds;
                sinceUp = float.PositiveInfinity;
                Level++;
                low = high = 0f;
                return true;
            }
            if (high < upWait - 1e-3f || Level == 0) return false;
            Level--;
            sinceUp = 0f;
            low = high = 0f;
            return true;
        }

        /// <summary>Fracción del humo (de cielo y de artefactos) que queda.</summary>
        public static float Smoke(int level) => level >= 1 ? .35f : 1f;

        /// <summary>Ritmo de los fuegos del pueblo.</summary>
        public static float TownPace(int level) => level >= 2 ? .35f : 1f;

        public static float RenderScale(int level) => level >= 4 ? .8f : level == 3 ? .9f : 1f;
    }
}
