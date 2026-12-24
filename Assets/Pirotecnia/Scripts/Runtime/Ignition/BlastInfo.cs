using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Una explosión a ras del mundo. radius en metros; power alrededor de 1 para un petardo.</summary>
    public struct BlastInfo
    {
        public Vector3 pos;
        public float radius, power;
        public FireOwner owner;
    }
}
