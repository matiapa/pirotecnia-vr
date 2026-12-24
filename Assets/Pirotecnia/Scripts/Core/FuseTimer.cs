namespace Pirotecnia.Core
{
    /// <summary>Mecha: una vez prendida no se apaga ni se reinicia.</summary>
    public sealed class FuseTimer
    {
        readonly float seconds;
        float left;
        bool burned;

        public FuseTimer(float seconds)
        {
            this.seconds = seconds;
            left = seconds;
        }

        /// <summary>Se prendió alguna vez; sigue en true después de consumirse.</summary>
        public bool Lit { get; private set; }

        /// <summary>1 entera, 0 consumida.</summary>
        public float Remaining01 => burned ? 0f : seconds > 0f ? left / seconds : 1f;

        public void Light() => Lit = true;

        /// <summary>Devuelve true una sola vez, al consumirse.</summary>
        public bool Tick(float dt)
        {
            if (!Lit || burned) return false;
            if (dt > 0f) left -= dt;
            if (left > 0f) return false;
            left = 0f;
            burned = true;
            return true;
        }
    }
}
