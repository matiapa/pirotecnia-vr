using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Va junto al AudioListener: la ganancia final y el limitador de toda la mezcla.</summary>
    public sealed class MasterLimiter : MonoBehaviour
    {
        readonly SoftLimiter limiter = new SoftLimiter();

        void OnAudioFilterRead(float[] data, int channels) => limiter.Process(data, channels, SoundField.MasterGain);
    }
}
