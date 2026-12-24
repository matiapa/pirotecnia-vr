using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Le da el paso de física a IgnitionWorld. Se crea solo; no va en la escena.</summary>
    sealed class IgnitionDriver : MonoBehaviour
    {
        void FixedUpdate() => IgnitionWorld.Step(Time.fixedDeltaTime);
    }
}
