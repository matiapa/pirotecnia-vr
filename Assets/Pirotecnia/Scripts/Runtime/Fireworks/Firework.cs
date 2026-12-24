using System.Collections.Generic;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Pirotecnia
{
    /// <summary>
    /// Base de todo artefacto. Idle → Fusing (mecha prendida) → Active (OnBurned) → Spent (Finish).
    /// La mecha es opcional: lo que no tiene pasa a Active con Activate(). Las subclases que definan Awake,
    /// Start u OnDestroy tienen que llamar a la base.
    /// </summary>
    public abstract class Firework : MonoBehaviour
    {
        public enum State { Idle, Fusing, Active, Spent }

        /// <summary>Restos (gastados) que quedan en la calle como mucho.</summary>
        public const int MaxSpent = 40;

        static readonly List<Firework> live = new List<Firework>(128);
        // En orden de gastado: el primero es el más viejo.
        static readonly List<Firework> spent = new List<Firework>(64);

        /// <summary>Todos los artefactos que existen.</summary>
        public static IReadOnlyList<Firework> Live => live;

        /// <summary>Si queda vacía se busca en el objeto y sus hijos.</summary>
        public Fuse fuse;
        public FireOwner owner = FireOwner.Player;

        State state;
        XRGrabInteractable grab;

        /// <summary>Time.time en que quedó gastado.</summary>
        internal float SpentAt { get; private set; }

        public State Current => state == State.Idle && fuse != null && fuse.Lit ? State.Fusing : state;

        /// <summary>En una mano. Estar puesto en un socket no cuenta.</summary>
        public bool Held
        {
            get
            {
                if (grab == null && !TryGetComponent(out grab)) return false;
                return grab.isSelected && !(grab.firstInteractorSelecting is XRSocketInteractor);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnLoad()
        {
            live.Clear();
            spent.Clear();
        }

        /// <summary>Cómo se agarra todo: queda en la mano como se lo tomó, se pasa de mano y se tira.</summary>
        public static void SetUpGrab(XRGrabInteractable grab)
        {
            grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
            grab.selectMode = InteractableSelectMode.Single;
            grab.useDynamicAttach = true;
            grab.matchAttachPosition = true;
            grab.matchAttachRotation = true;
            grab.snapToColliderVolume = true;
            grab.throwOnDetach = true;
            grab.retainTransformParent = false;
            if (!grab.TryGetComponent(out Rigidbody body)) return;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        /// <summary>Prende el artefacto como lo haría una llama. Lo que no tiene mecha no hace nada.</summary>
        public virtual void Light()
        {
            if (fuse != null) fuse.Light();
        }

        protected virtual void Awake() => live.Add(this);

        protected virtual void Start()
        {
            if (fuse == null) fuse = GetComponentInChildren<Fuse>(true);
            if (fuse != null) fuse.Burned += Burn;
            if (TryGetComponent(out grab)) SetUpGrab(grab);
        }

        protected virtual void OnDestroy()
        {
            live.Remove(this);
            spent.Remove(this);
            if (fuse != null) fuse.Burned -= Burn;
        }

        void Burn()
        {
            if (state == State.Spent) return;
            state = State.Active;
            OnBurned();
        }

        /// <summary>La mecha se consumió.</summary>
        protected abstract void OnBurned();

        /// <summary>Pasa a Active sin mecha (estrellita, bengala).</summary>
        protected void Activate()
        {
            if (state != State.Spent) state = State.Active;
        }

        /// <summary>Ya no hace nada más: queda como resto.</summary>
        protected void Finish()
        {
            if (state == State.Spent) return;
            state = State.Spent;
            SpentAt = Time.time;
            spent.Add(this);
            // El recién gastado nunca se va.
            for (int i = 0; i < spent.Count - 1 && spent.Count > MaxSpent; i++)
                if (!spent[i].Held) Discard(spent[i--]);
        }

        /// <summary>Saca un artefacto del mundo ya mismo (Destroy recién actúa al final del frame).</summary>
        internal static void Discard(Firework f)
        {
            live.Remove(f);
            spent.Remove(f);
            f.gameObject.SetActive(false);
            Destroy(f.gameObject);
        }
    }
}
