using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Pirotecnia
{
    /// <summary>Algo suelto de la escena (una botella) que el reinicio devuelve a donde estaba.</summary>
    public sealed class HomeSpot : MonoBehaviour
    {
        public SupplyTable table;
        Vector3 pos;
        Quaternion rot;

        void Awake()
        {
            pos = transform.position;
            rot = transform.rotation;
        }

        void OnEnable()
        {
            if (table != null) table.Restocked += Return;
        }

        void OnDisable()
        {
            if (table != null) table.Restocked -= Return;
        }

        public void Return()
        {
            if (TryGetComponent(out XRGrabInteractable grab) && grab.isSelected) return;
            transform.SetPositionAndRotation(pos, rot);
            if (!TryGetComponent(out Rigidbody body)) return;
            body.position = pos;
            body.rotation = rot;
            if (body.isKinematic) return;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }
    }
}
