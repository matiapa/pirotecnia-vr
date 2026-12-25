using UnityEngine;
using UnityEngine.InputSystem;

namespace Pirotecnia
{
    /// <summary>Mantener el botón de menú repone la mesa y limpia la calle. Dispara una vez por apretada.</summary>
    public sealed class ResetGesture : MonoBehaviour
    {
        public float holdSeconds = 2f;
        /// <summary>Si queda vacía se busca en la escena.</summary>
        public SupplyTable table;

        InputAction menu;
        float held;
        bool fired;

        void Awake()
        {
            menu = new InputAction("reiniciar", InputActionType.Button);
            menu.AddBinding("<XRController>{LeftHand}/{MenuButton}");
            menu.AddBinding("<XRController>{LeftHand}/menuButton");
        }

        void OnEnable() => menu.Enable();
        void OnDisable() => menu.Disable();
        void OnDestroy() => menu.Dispose();

        void Update() => Tick(menu.IsPressed(), Time.deltaTime);

        public void Tick(bool pressed, float dt)
        {
            if (!pressed)
            {
                held = 0f;
                fired = false;
                return;
            }
            held += dt;
            if (fired || held < holdSeconds - 1e-3f) return;
            fired = true;
            if (table == null) table = FindAnyObjectByType<SupplyTable>();
            if (table != null) table.RestockAll();
            // Los papelitos y el humo que quedaron en el aire.
            Fx.Clear();
        }
    }
}
