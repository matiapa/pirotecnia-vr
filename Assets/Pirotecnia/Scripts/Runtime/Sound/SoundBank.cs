using System;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Los clips de cada SoundId. Lo genera AudioSynth.BuildAll.</summary>
    public sealed class SoundBank : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public SoundId id;
            public AudioClip[] clips;
        }

        public Entry[] entries = Array.Empty<Entry>();

        /// <summary>Variantes del sonido, o null si no hay.</summary>
        public AudioClip[] Clips(SoundId id)
        {
            for (int i = 0; i < entries.Length; i++)
                if (entries[i].id == id) return entries[i].clips;
            return null;
        }

        /// <summary>Los que están pensados para sonar en continuo, sin costura.</summary>
        public static bool IsLoop(SoundId id)
        {
            switch (id)
            {
                case SoundId.FuseHiss:
                case SoundId.SparklerFizz:
                case SoundId.FlareBurn:
                case SoundId.FountainRoar:
                case SoundId.Crickets:
                case SoundId.CarAlarm:
                case SoundId.CrowdMurmur:
                case SoundId.TownRumble:
                case SoundId.MusicMuffled:
                    return true;
                default:
                    return false;
            }
        }
    }
}
