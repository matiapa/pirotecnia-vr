using System.Collections.Generic;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Un punto donde colgar la batería (un clavo, un alambre, una rama). Entra una por vez.</summary>
    public sealed class Hook : MonoBehaviour
    {
        static readonly List<Hook> all = new List<Hook>(8);

        /// <summary>Lo que está colgado, o null.</summary>
        public Component Occupant { get; internal set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnLoad() => all.Clear();

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>El libre más cercano a menos de reach, o null.</summary>
        internal static Hook Near(Vector3 pos, float reach)
        {
            Hook best = null;
            float nearest = reach * reach;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Occupant != null) continue;
                float d = (all[i].transform.position - pos).sqrMagnitude;
                if (d >= nearest) continue;
                nearest = d;
                best = all[i];
            }
            return best;
        }
    }
}
