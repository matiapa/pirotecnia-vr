using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Pirotecnia
{
    /// <summary>
    /// El menú de "intensidad de los explosivos". Un toque del botón de menú izquierdo lo abre delante de la cabeza y
    /// otro lo cierra; mantenerlo es el reinicio de la mesa y no abre nada. Los botones se aprietan apuntando y con el
    /// gatillo, con el agarre o tocándolos. Nada se pausa.
    /// </summary>
    public sealed class ExplosiveMenu : MonoBehaviour
    {
        const float TapSeconds = .5f, Distance = 1.2f, SampleDistance = 8f, Repeat = .25f;

        public GameObject panel;
        /// <summary>El nombre y la barra de cada nivel; se muestra el del nivel puesto.</summary>
        public GameObject[] levels;
        public XRSimpleInteractable less, more, close;

        InputAction menu, left, right;
        float held, lastPress = float.NegativeInfinity;
        bool down;

        public bool IsOpen => panel != null && panel.activeSelf;

        static InputAction Button(string name, string hand, string control, string legacy)
        {
            var action = new InputAction(name, InputActionType.Button);
            action.AddBinding($"<XRController>{{{hand}}}/{control}");
            action.AddBinding($"<XRController>{{{hand}}}/{legacy}");
            return action;
        }

        void Awake()
        {
            menu = Button("menú", "LeftHand", "{MenuButton}", "menuButton");
            left = Button("gatillo izquierdo", "LeftHand", "{TriggerButton}", "triggerPressed");
            right = Button("gatillo derecho", "RightHand", "{TriggerButton}", "triggerPressed");
            Listen(less);
            Listen(more);
            Listen(close);
            if (panel != null) panel.SetActive(false);
        }

        // Con el agarre o tocándolo.
        void Listen(XRSimpleInteractable button)
        {
            if (button != null) button.selectEntered.AddListener(_ => Press(button));
        }

        void OnEnable()
        {
            menu.Enable();
            left.Enable();
            right.Enable();
        }

        void OnDisable()
        {
            menu.Disable();
            left.Disable();
            right.Disable();
        }

        void OnDestroy()
        {
            menu.Dispose();
            left.Dispose();
            right.Dispose();
        }

        void Update()
        {
            Tick(menu.IsPressed(), Time.unscaledDeltaTime);
            if (!IsOpen) return;
            Aim(less);
            Aim(more);
            Aim(close);
        }

        /// <summary>El botón de menú: cuenta como toque si se suelta antes de medio segundo.</summary>
        public void Tick(bool pressed, float dt)
        {
            if (pressed)
            {
                // El cuadro en que se aprieta no cuenta: su dt es de antes.
                if (down) held += dt;
                else held = 0f;
                down = true;
                return;
            }
            if (!down) return;
            down = false;
            if (held < TapSeconds) Toggle();
        }

        void Aim(XRSimpleInteractable button)
        {
            if (button == null) return;
            var hovering = button.interactorsHovering;
            for (int i = 0; i < hovering.Count; i++)
            {
                var hand = hovering[i].handedness;
                if ((hand == InteractorHandedness.Left && left.WasPressedThisFrame())
                    || (hand == InteractorHandedness.Right && right.WasPressedThisFrame()))
                {
                    Press(button);
                    return;
                }
            }
        }

        public void Press(XRSimpleInteractable button)
        {
            if (!IsOpen || Time.unscaledTime - lastPress < Repeat) return;
            lastPress = Time.unscaledTime;
            if (button == close) Close();
            else Change(button == more ? 1 : -1);
        }

        public void Change(int step)
        {
            int level = ExplosiveIntensity.Clamp(Explosives.Level + step);
            if (level == Explosives.Level) return;
            Explosives.Level = level;
            Show();
            Sample();
        }

        /// <summary>Un petardo de muestra a unos metros: sólo sonido y vibración.</summary>
        void Sample()
        {
            var head = Camera.main;
            if (head == null) return;
            var at = head.transform.position + Ahead(head.transform) * SampleDistance;
            if (SoundField.Instance != null) SoundField.Instance.Play(SoundId.Firecracker, at, 1.2f);
            if (PlayerSenses.Instance != null)
                PlayerSenses.Instance.Rumble(head.transform.position, .22f * Explosives.Factor, .15f);
        }

        public void Toggle()
        {
            if (IsOpen) Close();
            else Open();
        }

        public void Open()
        {
            var head = Camera.main;
            if (head == null || panel == null) return;
            var ahead = Ahead(head.transform);
            panel.transform.SetPositionAndRotation(head.transform.position + ahead * Distance, Quaternion.LookRotation(ahead));
            panel.SetActive(true);
            Show();
        }

        public void Close()
        {
            if (panel != null) panel.SetActive(false);
        }

        /// <summary>Hacia dónde mira la cabeza, en horizontal; mirando al piso o al cielo vale la coronilla.</summary>
        static Vector3 Ahead(Transform head)
        {
            var flat = head.forward;
            flat.y = 0f;
            if (flat.sqrMagnitude < .04f)
            {
                flat = head.forward.y < 0f ? head.up : -head.up;
                flat.y = 0f;
            }
            return flat.normalized;
        }

        void Show()
        {
            for (int i = 0; i < levels.Length; i++)
                if (levels[i] != null) levels[i].SetActive(i == Explosives.Level);
        }
    }
}
