using System.Collections.Generic;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// La mesa: un prefab por lugar (prefabs[i] en slots[i]). Repone cuando lo que había se alejó, se prendió o
    /// ya no existe, y sólo si el lugar está libre. Los restos gastados que nadie tiene en la mano no cuentan:
    /// después de verse un rato se sacan.
    /// </summary>
    public sealed class SupplyTable : MonoBehaviour
    {
        const float Away = .6f, Clear = .15f, InPlace = .1f;

        public GameObject[] prefabs;
        public Transform[] slots;
        public float restockSeconds = 4f;
        /// <summary>Se reinició todo: lo que no sale de la mesa vuelve a su lugar.</summary>
        public event System.Action Restocked;

        struct Place
        {
            public GameObject item;
            public Firework firework;
            public float wait;
        }

        readonly Collider[] found = new Collider[32];
        readonly List<Firework> remains = new List<Firework>(32);
        Place[] places;

        void Start()
        {
            if (places != null) return;
            Setup();
            for (int i = 0; i < places.Length; i++)
                if (Usable(i)) Spawn(i);
        }

        void Setup()
        {
            int n = prefabs != null && slots != null ? Mathf.Min(prefabs.Length, slots.Length) : 0;
            if (places == null || places.Length != n) places = new Place[n];
        }

        bool Usable(int i) => prefabs[i] != null && slots[i] != null;

        void Spawn(int i)
        {
            var item = Instantiate(prefabs[i], slots[i].position, slots[i].rotation);
            places[i] = new Place { item = item, firework = item.GetComponent<Firework>() };
        }

        void Update()
        {
            if (places == null) return;
            for (int i = 0; i < places.Length; i++)
            {
                if (!Usable(i)) continue;
                var item = places[i].item;
                bool gone = item == null
                    || (places[i].firework != null && places[i].firework.Current != Firework.State.Idle)
                    || (item.transform.position - slots[i].position).sqrMagnitude > Away * Away;
                if (!gone)
                {
                    places[i].wait = 0f;
                    continue;
                }
                places[i].wait += Time.deltaTime;
                if (places[i].wait >= restockSeconds - 1e-3f && TryClear(i)) Spawn(i);
            }
        }

        /// <summary>
        /// Deja el lugar libre para reponer, o devuelve false sin borrar nada si hay algo que respetar:
        /// aparecer encima haría explotar la física.
        /// </summary>
        bool TryClear(int slot)
        {
            var pos = slots[slot].position;
            remains.Clear();
            var live = Firework.Live;
            for (int i = 0; i < live.Count; i++)
                if ((live[i].transform.position - pos).sqrMagnitude < Clear * Clear && !IsNeighbour(live[i].gameObject, slot)
                    && !IsOldRemain(live[i]))
                    return false;

            // Lo demás que sea suelto (el encendedor, partes largas de un artefacto).
            int n = Physics.OverlapSphereNonAlloc(pos, Clear, found, ~0, QueryTriggerInteraction.Ignore);
            bool blocked = false;
            for (int i = 0; i < n; i++)
            {
                var body = found[i].attachedRigidbody;
                found[i] = null;
                if (blocked || body == null || body.isKinematic || IsNeighbour(body.gameObject, slot)) continue;
                var firework = body.GetComponentInParent<Firework>();
                blocked = firework == null || !IsOldRemain(firework);
            }
            if (blocked) return false;

            for (int i = 0; i < remains.Count; i++) Firework.Discard(remains[i]);
            remains.Clear();
            return true;
        }

        /// <summary>Gastado hace rato y sin mano que lo tenga. Lo anota para sacarlo.</summary>
        bool IsOldRemain(Firework f)
        {
            if (f.Current != Firework.State.Spent || f.Held || Time.time - f.SpentAt < restockSeconds - 1e-3f) return false;
            if (!remains.Contains(f)) remains.Add(f);
            return true;
        }

        /// <summary>Lo de otro lugar que sigue sin tocar: con lugares juntos no tiene que bloquear.</summary>
        bool IsNeighbour(GameObject go, int slot)
        {
            for (int i = 0; i < places.Length; i++)
            {
                if (i == slot || places[i].item != go || slots[i] == null) continue;
                if (places[i].firework != null && places[i].firework.Current != Firework.State.Idle) return false;
                return (go.transform.position - slots[i].position).sqrMagnitude < InPlace * InPlace;
            }
            return false;
        }

        /// <summary>Borra todo lo que no esté en una mano, usado o no, y llena la mesa.</summary>
        public void RestockAll()
        {
            Setup();
            var live = Firework.Live;
            for (int i = live.Count - 1; i >= 0; i--)
                if (!live[i].Held) Firework.Discard(live[i]);
            // Lo que quedó agarrado deja de ser de su lugar.
            System.Array.Clear(places, 0, places.Length);
            for (int i = 0; i < places.Length; i++)
                if (Usable(i) && TryClear(i)) Spawn(i);
            Restocked?.Invoke();
        }
    }
}
