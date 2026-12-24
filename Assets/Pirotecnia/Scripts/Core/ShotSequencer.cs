using System;
using System.Collections.Generic;

namespace Pirotecnia.Core
{
    /// <summary>Entrega los tiros de un plan ordenado por tiempo, a medida que les llega la hora.</summary>
    public sealed class ShotSequencer
    {
        /// <summary>Paso máximo: tras una pausa (visor sacado) no salen todos los tiros juntos.</summary>
        public const float MaxStep = 0.1f;

        readonly Shot[] shots;
        double elapsed;
        int next;

        public ShotSequencer(Shot[] shots) => this.shots = shots;

        public bool Done => next >= shots.Length;

        /// <summary>Limpia due, la llena con los tiros vencidos y devuelve cuántos son.</summary>
        public int Tick(float dt, List<Shot> due)
        {
            due.Clear();
            elapsed += Math.Max(0f, Math.Min(dt, MaxStep));
            while (next < shots.Length && shots[next].time <= elapsed) due.Add(shots[next++]);
            return due.Count;
        }
    }
}
