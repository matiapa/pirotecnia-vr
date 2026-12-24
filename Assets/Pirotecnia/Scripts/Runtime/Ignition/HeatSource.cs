using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Algo que prende mechas por contacto (llama, punta de una estrellita). Vale mientras hot sea true.</summary>
    public sealed class HeatSource : MonoBehaviour
    {
        public float radius = .025f;
        public bool hot;

        void OnEnable() => IgnitionWorld.Register(this);
        void OnDisable() => IgnitionWorld.Unregister(this);
    }
}
