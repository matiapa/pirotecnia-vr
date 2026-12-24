using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Pirotecnia
{
    /// <summary>El pico de la botella: un socket que sólo acepta cañitas sin lanzar.</summary>
    public sealed class BottleHolder : XRSocketInteractor
    {
        public override bool CanHover(IXRHoverInteractable interactable) => base.CanHover(interactable) && Accepts(interactable.transform);

        public override bool CanSelect(IXRSelectInteractable interactable) => base.CanSelect(interactable) && Accepts(interactable.transform);

        static bool Accepts(Transform t) => t.TryGetComponent(out Rocket rocket) && !rocket.Launched;

        protected override void OnSelectEntered(SelectEnterEventArgs args)
        {
            base.OnSelectEntered(args);
            Collide(args.interactableObject.transform, false);
        }

        protected override void OnSelectExited(SelectExitEventArgs args)
        {
            base.OnSelectExited(args);
            if (args.interactableObject != null && args.interactableObject.transform != null)
                Collide(args.interactableObject.transform, true);
        }

        /// <summary>La varilla va adentro del vidrio: sin esto la física la escupe.</summary>
        void Collide(Transform rocket, bool collide)
        {
            var bottle = transform.parent != null ? transform.parent.GetComponentsInChildren<Collider>() : null;
            if (bottle == null) return;
            var stick = rocket.GetComponentsInChildren<Collider>();
            for (int i = 0; i < bottle.Length; i++)
                for (int j = 0; j < stick.Length; j++)
                    if (!bottle[i].isTrigger && bottle[i].enabled && stick[j].enabled)
                        Physics.IgnoreCollision(bottle[i], stick[j], !collide);
        }
    }
}
