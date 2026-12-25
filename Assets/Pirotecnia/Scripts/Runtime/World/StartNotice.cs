using UnityEngine;
using UnityEngine.InputSystem;

namespace Pirotecnia
{
    /// <summary>
    /// El aviso de destellos. Se cierra con el gatillo de cualquier mano (en el editor, también con espacio o
    /// clic) y recién ahí corre el reloj.
    /// </summary>
    public sealed class StartNotice : MonoBehaviour
    {
        /// <summary>Que no lo cierre un gatillo que ya venía apretado al entrar.</summary>
        const float Guard = .4f;

        public NochebuenaClock clock;

        InputAction accept;
        float since;

        void Awake()
        {
            accept = new InputAction("aceptar", InputActionType.Button);
            accept.AddBinding("<XRController>{LeftHand}/{TriggerButton}");
            accept.AddBinding("<XRController>{RightHand}/{TriggerButton}");
            accept.AddBinding("<XRController>{LeftHand}/triggerPressed");
            accept.AddBinding("<XRController>{RightHand}/triggerPressed");
#if UNITY_EDITOR
            accept.AddBinding("<Keyboard>/space");
            accept.AddBinding("<Mouse>/leftButton");
#endif
        }

        void OnEnable()
        {
            since = Time.unscaledTime;
            accept.Enable();
        }

        void OnDisable() => accept.Disable();
        void OnDestroy() => accept.Dispose();

        void Update()
        {
            if (accept.WasPressedThisFrame() && Time.unscaledTime - since > Guard) Close();
        }

        public void Close()
        {
            if (clock == null) clock = NochebuenaClock.Instance;
            if (clock != null) clock.Begin();
            gameObject.SetActive(false);
        }
    }
}
