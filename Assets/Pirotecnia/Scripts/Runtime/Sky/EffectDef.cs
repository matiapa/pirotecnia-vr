using UnityEngine;

namespace Pirotecnia
{
    public enum StarPattern { Peony, Chrysanthemum, Willow, Palm, Crossette, Crackle, Strobe, Ring, Pearl, Comet, Spinner, Horsetail, Salute }

    /// <summary>
    /// Un efecto de cielo. En los patrones "portadores" (Pearl, Comet, Spinner) el efecto es el proyectil:
    /// se llama SkyFx.Burst en la boca del tubo y la velocidad de salida va en <c>inherited</c>
    /// (sin ella sube derecho a <see cref="speed"/>). No hay que dibujar otro estallido en el apogeo.
    /// </summary>
    public sealed class EffectDef : ScriptableObject
    {
        public StarPattern pattern;
        public Color colorA = Color.white, colorB = Color.white;
        public float colorChange01 = .5f;
        public int stars = 100;
        public float speed, drag, gravityScale = 1f, life = 2f, trailSeconds, starSize = 1f, splitTime, strobeHz, crackle01;
        [Tooltip("Apertura en cruz: velocidad y frenado. En 0, proporcional al estallido.")]
        public float splitSpeed, splitRate;
        public Color flashColor = Color.white;
        public float flashPower;
        public SoundId burstSound;
        public float soundPower = 1f;
        public EffectDef rising;
        public EffectDef[] palette;

        public bool IsCarrier => IsCarrierPattern(pattern);

        public static bool IsCarrierPattern(StarPattern p) =>
            p == StarPattern.Pearl || p == StarPattern.Comet || p == StarPattern.Spinner;
    }
}
