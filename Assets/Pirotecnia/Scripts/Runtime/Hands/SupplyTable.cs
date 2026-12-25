using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Pirotecnia
{
    /// <summary>
    /// La mesa: un prefab por lugar (prefabs[i] en slots[i]). Repone cuando lo que había se alejó, se prendió o
    /// ya no existe, y sólo si el lugar está libre. Los restos gastados que nadie tiene en la mano no cuentan:
    /// después de verse un rato se sacan. Lo que queda tirado sin usar tiene un tope: al pasarlo se va lo más viejo.
    /// </summary>
    public sealed class SupplyTable : MonoBehaviour
    {
        const float Away = .6f, Clear = .15f, InPlace = .1f;
        /// <summary>Trabado este tanto de reposiciones, se ordena lo que quedó olvidado encima del lugar.</summary>
        const float TidyAfter = 3f, Still = .05f;

        /// <summary>Sin usar y dejados por ahí, como mucho.</summary>
        public const int MaxLoose = 40;
        const float LooseEvery = .5f;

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
        // En orden de dejado: el primero es el más viejo.
        readonly List<Firework> loose = new List<Firework>(128);
        float looseWait;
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
            looseWait -= Time.deltaTime;
            if (looseWait <= 0f)
            {
                looseWait = LooseEvery;
                LimitLoose();
            }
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
                if (places[i].wait >= restockSeconds - 1e-3f
                    && TryClear(i, places[i].wait >= restockSeconds * TidyAfter)) Spawn(i);
            }
        }

        /// <summary>Lo sin usar que anda suelto no se acumula sin fin: la mesa repone siempre.</summary>
        void LimitLoose()
        {
            for (int i = loose.Count - 1; i >= 0; i--)
                if (loose[i] == null || !IsLoose(loose[i])) loose.RemoveAt(i);
            var live = Firework.Live;
            int mortars = 0;
            for (int i = 0; i < live.Count; i++)
            {
                if (live[i] is Mortar) mortars++;
                if (IsLoose(live[i]) && !loose.Contains(live[i])) loose.Add(live[i]);
            }
            int extra = loose.Count - MaxLoose;
            // El único mortero no se saca ni ocupa lugar en el tope.
            if (mortars == 1)
                for (int i = 0; i < loose.Count; i++)
                    if (loose[i] is Mortar) extra--;
            for (int i = 0; extra > 0 && i < loose.Count;)
            {
                var oldest = loose[i];
                if (oldest is Mortar)
                {
                    if (mortars == 1)
                    {
                        i++;
                        continue;
                    }
                    mortars--;
                }
                loose.RemoveAt(i);
                Firework.Discard(oldest);
                extra--;
            }
        }

        /// <summary>Sin usar, fuera de su lugar de la mesa y sin nada ni nadie que lo sostenga.</summary>
        bool IsLoose(Firework f)
        {
            if (f.Current != Firework.State.Idle) return false;
            // En una mano o en la botella.
            if (f.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected) return false;
            if (f.TryGetComponent(out Perch perch) && perch.Fixed) return false;
            if (f is MortarShell shell && shell.Tube != null) return false;
            if (f is Mortar mortar && mortar.Loaded != null) return false;
            for (int i = 0; i < places.Length; i++)
                if (places[i].item == f.gameObject && slots[i] != null)
                    return (f.transform.position - slots[i].position).sqrMagnitude > Away * Away;
            return true;
        }

        /// <summary>
        /// Deja el lugar libre para reponer, o devuelve false sin borrar nada si hay algo que respetar:
        /// aparecer encima haría explotar la física. Con tidy, además, saca lo que quedó olvidado ahí sin usar (un
        /// vecino corrido por un estallido): si no, el lugar no se repone nunca más.
        /// </summary>
        bool TryClear(int slot, bool tidy = false)
        {
            var pos = slots[slot].position;
            remains.Clear();
            var live = Firework.Live;
            for (int i = 0; i < live.Count; i++)
                if ((live[i].transform.position - pos).sqrMagnitude < Clear * Clear && !IsNeighbour(live[i].gameObject, slot)
                    && !IsOldRemain(live[i]) && !(tidy && IsForgotten(live[i])))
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
                blocked = firework == null || (!IsOldRemain(firework) && !(tidy && IsForgotten(firework)));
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

        /// <summary>Sin usar, quieto y sin nada ni nadie que lo sostenga. Lo anota para sacarlo: la mesa da otro.</summary>
        bool IsForgotten(Firework f)
        {
            if (f.Current != Firework.State.Idle || f is Mortar) return false;
            if (f.TryGetComponent(out XRGrabInteractable grab) && grab.isSelected) return false;
            if (f.TryGetComponent(out Perch perch) && perch.Fixed) return false;
            if (f is MortarShell shell && shell.Tube != null) return false;
            if (f.TryGetComponent(out Rigidbody body) && !body.isKinematic && body.linearVelocity.sqrMagnitude > Still * Still)
                return false;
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
