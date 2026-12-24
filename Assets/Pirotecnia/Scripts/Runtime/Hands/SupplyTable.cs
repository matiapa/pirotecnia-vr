using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// La mesa: un prefab por lugar (prefabs[i] en slots[i]). Repone cuando lo que había se alejó, se prendió o
    /// ya no existe, y sólo si el lugar está libre.
    /// </summary>
    public sealed class SupplyTable : MonoBehaviour
    {
        const float Away = .6f, Clear = .15f, InPlace = .1f;

        public GameObject[] prefabs;
        public Transform[] slots;
        public float restockSeconds = 4f;

        struct Place
        {
            public GameObject item;
            public Firework firework;
            public float wait;
        }

        readonly Collider[] found = new Collider[32];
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
                if (places[i].wait >= restockSeconds - 1e-3f && !Occupied(i)) Spawn(i);
            }
        }

        /// <summary>Algo en el lugar: aparecer encima haría explotar la física.</summary>
        bool Occupied(int slot)
        {
            var pos = slots[slot].position;
            var live = Firework.Live;
            for (int i = 0; i < live.Count; i++)
                if ((live[i].transform.position - pos).sqrMagnitude < Clear * Clear && !IsNeighbour(live[i].gameObject, slot))
                    return true;

            // Lo demás que sea suelto (el encendedor, partes largas de un artefacto).
            int n = Physics.OverlapSphereNonAlloc(pos, Clear, found, ~0, QueryTriggerInteraction.Ignore);
            bool occupied = false;
            for (int i = 0; i < n; i++)
            {
                var body = found[i].attachedRigidbody;
                found[i] = null;
                if (body != null && !body.isKinematic && !IsNeighbour(body.gameObject, slot)) occupied = true;
            }
            return occupied;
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
                if (Usable(i) && !Occupied(i)) Spawn(i);
        }
    }
}
