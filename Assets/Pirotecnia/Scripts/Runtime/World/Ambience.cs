using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Grillos, la cumbia que sale de una casa, el murmullo de la familia y el pueblo a lo lejos.</summary>
    public sealed class Ambience : MonoBehaviour
    {
        public Transform[] crickets;
        public Transform music, crowd, town;
        public TownFireworks townFireworks;

        int rumble = -1;

        void Start()
        {
            var field = SoundField.Instance;
            if (field == null) return;
            foreach (var at in crickets) field.Loop(SoundId.Crickets, at, 1f);
            field.Loop(SoundId.MusicMuffled, music, 1f);
            field.Loop(SoundId.CrowdMurmur, crowd, 1f);
            rumble = field.Loop(SoundId.TownRumble, town, .1f);
        }

        void Update()
        {
            if (rumble < 0 || townFireworks == null || SoundField.Instance == null) return;
            SoundField.Instance.SetPower(rumble, .15f + townFireworks.intensity * 1.4f);
        }
    }
}
