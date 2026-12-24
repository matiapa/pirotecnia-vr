using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Lo que dispara una torta (o la candela). effects[finaleEffect] es el de los últimos finaleShots tiros;
    /// los demás se alternan en orden.
    /// </summary>
    public sealed class CakeDef : ScriptableObject
    {
        public int shots;
        public float duration, apexMin, apexMax, spreadDeg;
        public CakePattern pattern;
        public EffectDef[] effects;
        public int finaleShots;
        public int finaleEffect;

        public Shot[] Plan(int seed)
        {
            int count = 0;
            for (int i = 0; i < effects.Length; i++)
                if (finaleShots <= 0 || i != finaleEffect) count++;
            var cycle = new int[count];
            for (int i = 0, n = 0; i < effects.Length; i++)
                if (finaleShots <= 0 || i != finaleEffect) cycle[n++] = i;
            return ShotPlan.Build(shots, duration, pattern, spreadDeg, cycle, finaleShots, finaleEffect, seed);
        }
    }
}
