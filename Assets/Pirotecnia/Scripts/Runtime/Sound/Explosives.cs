using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>La intensidad elegida en el menú. Se guarda y vale al instante.</summary>
    public static class Explosives
    {
        public const string Key = "pirotecnia.intensidad";

        static int level = -1;

        public static int Level
        {
            get => level >= 0 ? level : level = ExplosiveIntensity.Clamp(PlayerPrefs.GetInt(Key, ExplosiveIntensity.Default));
            set
            {
                level = ExplosiveIntensity.Clamp(value);
                PlayerPrefs.SetInt(Key, level);
                PlayerPrefs.Save();
            }
        }

        public static float Factor => ExplosiveIntensity.Factor(Level);

        /// <summary>Potencia de un destello sobre la calle con la intensidad puesta.</summary>
        public static float Light(float power) =>
            Mathf.Min(power * ExplosiveIntensity.Visual(Factor), Mathf.Max(power, 3.5f));

        /// <summary>Vuelve a leer lo guardado.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reload() => level = -1;
    }
}
