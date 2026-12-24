namespace Pirotecnia.Core
{
    public struct Voice
    {
        public bool active;
        public float priority;
    }

    public static class VoiceBudget
    {
        /// <summary>Índice de la voz a usar, o -1 para descartar el sonido.</summary>
        public static int Choose(Voice[] voices, float priority)
        {
            int weakest = -1;
            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i].active) return i;
                if (weakest < 0 || voices[i].priority < voices[weakest].priority) weakest = i;
            }
            return weakest >= 0 && voices[weakest].priority < priority ? weakest : -1;
        }
    }
}
