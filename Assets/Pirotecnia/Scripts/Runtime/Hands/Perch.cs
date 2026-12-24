using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Pirotecnia
{
    /// <summary>
    /// Lo que al soltarlo puede quedar fijo en algo (clavado o colgado) hasta que lo agarren.
    /// </summary>
    [RequireComponent(typeof(XRGrabInteractable))]
    public abstract class Perch : MonoBehaviour
    {
        protected Rigidbody Body { get; private set; }
        /// <summary>Está clavado o colgado.</summary>
        public bool Fixed { get; private set; }

        XRGrabInteractable grab;
        int releasedAt = -1;

        protected virtual void Awake()
        {
            Body = GetComponent<Rigidbody>();
            grab = GetComponent<XRGrabInteractable>();
            grab.selectEntered.AddListener(Grabbed);
            grab.selectExited.AddListener(Released);
        }

        protected virtual void OnDestroy()
        {
            if (Fixed) Leave();
            Fixed = false;
        }

        void Grabbed(SelectEnterEventArgs args)
        {
            releasedAt = -1;
            if (!Fixed) return;
            Fixed = false;
            Leave();
        }

        void Released(SelectExitEventArgs args)
        {
            if (args.isCanceled) return;
            // El agarre devuelve el estado de cuando se lo tomó (quizás cinemático): antes de que tire, que vuelva a ser físico.
            Body.isKinematic = false;
            releasedAt = Time.frameCount;
        }

        protected virtual void LateUpdate()
        {
            // Un frame después de soltar, cuando el agarre ya terminó de aplicar el envión.
            if (releasedAt < 0 || Time.frameCount <= releasedAt) return;
            releasedAt = -1;
            if (grab.isSelected || !TryFix()) return;
            Fixed = true;
        }

        /// <summary>Si está en posición, se acomoda (queda cinemático) y devuelve true.</summary>
        protected abstract bool TryFix();

        /// <summary>Deja libre aquello de lo que estaba agarrado.</summary>
        protected virtual void Leave() { }

        /// <summary>Se suelta solo y cae.</summary>
        public void Drop()
        {
            if (!Fixed) return;
            Fixed = false;
            Leave();
            if (!grab.isSelected) Body.isKinematic = false;
        }
    }
}
