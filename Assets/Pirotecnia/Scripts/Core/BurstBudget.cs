namespace Pirotecnia.Core
{
    public enum FireOwner { Player, Town }

    public struct BurstSlot
    {
        public bool active;
        public FireOwner owner;
        public float startTime;
    }

    public static class BurstBudget
    {
        const int TownPercent = 60;

        /// <summary>
        /// Índice del lugar para un estallido, o -1 para descartarlo. El pueblo no entra si ya hay
        /// 60 % ocupado; el jugador siempre entra, pisando primero lo del pueblo.
        /// </summary>
        public static int Choose(BurstSlot[] slots, FireOwner owner)
        {
            int free = -1, active = 0, oldestTown = -1, oldestPlayer = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].active)
                {
                    if (free < 0) free = i;
                    continue;
                }
                active++;
                if (slots[i].owner == FireOwner.Town) oldestTown = Older(slots, oldestTown, i);
                else oldestPlayer = Older(slots, oldestPlayer, i);
            }

            if (owner == FireOwner.Town)
                return active * 100 >= slots.Length * TownPercent ? -1 : free;
            if (free >= 0) return free;
            return oldestTown >= 0 ? oldestTown : oldestPlayer;
        }

        static int Older(BurstSlot[] slots, int best, int i) =>
            best < 0 || slots[i].startTime < slots[best].startTime ? i : best;
    }
}
