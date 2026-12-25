using System;
using System.Collections.Generic;
using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// El fuego del mundo: sabe qué mechas y fuentes de calor hay, prende por contacto, por chispas y por
    /// explosiones. Todo por distancia a la punta de la mecha, sin colliders.
    /// Una mecha prendida por acá recién se consume en un paso de física posterior, así las cadenas no son recursivas.
    /// </summary>
    public static class IgnitionWorld
    {
        const int MaxBlastsPerStep = 64, MaxPending = 256, MaxColliders = 256;
        const float Impulse = 1.2f, MaxSpeedChange = 8f, EmberRadius = .02f;

        public static event Action<BlastInfo> Blasted;

        // Mientras se recorren, dar de baja sólo deja el lugar en null; se compacta después.
        static readonly List<Fuse> fuses = new List<Fuse>(128);
        static readonly List<HeatSource> heats = new List<HeatSource>(32);
        static readonly Queue<BlastInfo> pending = new Queue<BlastInfo>(MaxPending);
        static readonly Collider[] found = new Collider[MaxColliders];
        // Puntas encendidas al empezar el paso: lo que se prende en este paso contagia recién en el siguiente.
        static readonly List<Vector3> embers = new List<Vector3>(128);
        static readonly HashSet<Rigidbody> pushed = new HashSet<Rigidbody>();
        static System.Random random = new System.Random();
        static IgnitionDriver driver;
        static int iterating, blastsThisStep;
        static bool blasting, holes;

        /// <summary>Fija el azar (tests).</summary>
        public static void Seed(int seed) => random = new System.Random(seed);

        /// <summary>Vacía todo, incluidos los suscriptores de Blasted.</summary>
        public static void Reset()
        {
            fuses.Clear();
            heats.Clear();
            pending.Clear();
            pushed.Clear();
            embers.Clear();
            Array.Clear(found, 0, found.Length);
            Blasted = null;
            iterating = blastsThisStep = 0;
            blasting = holes = false;
            random = new System.Random();
            Fuse.ResetLights();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnLoad()
        {
            Reset();
            driver = null;
        }

        public static void Register(Fuse f)
        {
            if (f == null || fuses.Contains(f)) return;
            fuses.Add(f);
            EnsureDriver();
        }

        public static void Register(HeatSource h)
        {
            if (h == null || heats.Contains(h)) return;
            heats.Add(h);
            EnsureDriver();
        }

        public static void Unregister(Fuse f) => Remove(fuses, f);
        public static void Unregister(HeatSource h) => Remove(heats, h);

        static void Remove<T>(List<T> list, T item) where T : class
        {
            int i = list.IndexOf(item);
            if (i < 0) return;
            if (iterating == 0) list.RemoveAt(i);
            else
            {
                list[i] = null;
                holes = true;
            }
        }

        static void Compact()
        {
            if (iterating != 0 || !holes) return;
            for (int i = fuses.Count - 1; i >= 0; i--) if ((object)fuses[i] == null) fuses.RemoveAt(i);
            for (int i = heats.Count - 1; i >= 0; i--) if ((object)heats[i] == null) heats.RemoveAt(i);
            holes = false;
        }

        static void EnsureDriver()
        {
            if (driver != null || !Application.isPlaying) return;
            var go = new GameObject("fuego") { hideFlags = HideFlags.HideInHierarchy };
            UnityEngine.Object.DontDestroyOnLoad(go);
            driver = go.AddComponent<IgnitionDriver>();
        }

        /// <summary>
        /// Empuja cuerpos, prende mechas (seguro hasta medio radio, cada vez menos probable hasta el borde) y avisa.
        /// Un Blast pedido desde adentro de otro se encola; pasado el tope del paso, sale en el siguiente.
        /// </summary>
        public static void Blast(BlastInfo b)
        {
            if (pending.Count >= MaxPending) return;
            pending.Enqueue(b);
            EnsureDriver();
            // Sin juego corriendo no hay pasos de física que renueven el tope.
            if (!Application.isPlaying) blastsThisStep = 0;
            Drain();
        }

        static void Drain()
        {
            if (blasting) return;
            blasting = true;
            try
            {
                while (pending.Count > 0 && blastsThisStep < MaxBlastsPerStep)
                {
                    blastsThisStep++;
                    Apply(pending.Dequeue());
                }
            }
            finally { blasting = false; }
        }

        static void Apply(BlastInfo b)
        {
            if (b.radius <= 0f) return;
            Push(b);
            float sure = b.radius * .5f;
            iterating++;
            try
            {
                int n = fuses.Count;
                for (int i = 0; i < n && i < fuses.Count; i++)
                {
                    var f = fuses[i];
                    if (f == null || f.Lit) continue;
                    float d = Vector3.Distance(f.TipPosition, b.pos);
                    if (d >= b.radius) continue;
                    if (d <= sure || random.NextDouble() < (b.radius - d) / (b.radius - sure)) f.Light();
                }
            }
            finally
            {
                iterating--;
                Compact();
            }
            Blasted?.Invoke(b);
        }

        static void Push(in BlastInfo b)
        {
            float factor = b.explosive ? Explosives.Factor : 1f;
            float radius = b.radius * ExplosiveIntensity.Reach(factor);
            float maxChange = Mathf.Min(MaxSpeedChange * factor, ExplosiveIntensity.SpeedLimit);
            int n = Physics.OverlapSphereNonAlloc(b.pos, radius, found, ~0, QueryTriggerInteraction.Ignore);
            pushed.Clear();
            for (int i = 0; i < n; i++)
            {
                var body = found[i].attachedRigidbody;
                found[i] = null;
                if (body == null || body.isKinematic || !pushed.Add(body)) continue;
                // Lo liviano sale volando, pero no como una bala.
                float impulse = Mathf.Min(Impulse * b.power * factor, body.mass * maxChange);
                // Varios estallidos juntos se suman: el tope vale también para la suma.
                body.maxLinearVelocity = ExplosiveIntensity.SpeedLimit;
                body.AddExplosionForce(impulse, b.pos, radius, .15f, ForceMode.Impulse);
            }
        }

        /// <summary>Lluvia de chispas: cada mecha a menos de radius tiene esa probabilidad por segundo de prenderse.</summary>
        public static void Sparks(Vector3 pos, float radius, float chancePerSecond, float dt)
        {
            double chance = chancePerSecond * dt;
            float r2 = radius * radius;
            iterating++;
            try
            {
                int n = fuses.Count;
                for (int i = 0; i < n && i < fuses.Count; i++)
                {
                    var f = fuses[i];
                    if (f == null || f.Lit || (f.TipPosition - pos).sqrMagnitude > r2) continue;
                    if (random.NextDouble() < chance) f.Light();
                }
            }
            finally
            {
                iterating--;
                Compact();
            }
        }

        internal static void Step(float dt)
        {
            blastsThisStep = 0;
            Drain();
            iterating++;
            try
            {
                int n = fuses.Count;
                bool fire = FindFire();
                for (int i = 0; i < n && i < fuses.Count; i++)
                {
                    var f = fuses[i];
                    if (f == null) continue;
                    try
                    {
                        if (!f.Lit) f.Heat(fire && Touching(f.TipPosition), dt);
                        else f.Burn(dt);
                    }
                    // Un Burned que falla no puede frenar las demás mechas.
                    catch (Exception e) { Debug.LogException(e, f); }
                }
            }
            finally
            {
                iterating--;
                Compact();
            }
        }

        /// <summary>Junta las brasas y dice si hay algún fuego; si no hay, no se mide ninguna distancia.</summary>
        static bool FindFire()
        {
            embers.Clear();
            for (int i = 0; i < fuses.Count; i++)
            {
                var f = fuses[i];
                if (f != null && f.Burning) embers.Add(f.TipPosition);
            }
            if (embers.Count > 0) return true;
            for (int i = 0; i < heats.Count; i++)
                if (heats[i] != null && heats[i].hot) return true;
            return false;
        }

        // Sólo se pregunta por mechas apagadas, así que ninguna se toca a sí misma.
        static bool Touching(Vector3 tip)
        {
            for (int i = 0; i < heats.Count; i++)
            {
                var h = heats[i];
                if (h == null || !h.hot) continue;
                if ((h.transform.position - tip).sqrMagnitude <= h.radius * h.radius) return true;
            }
            for (int i = 0; i < embers.Count; i++)
                if ((embers[i] - tip).sqrMagnitude <= EmberRadius * EmberRadius) return true;
            return false;
        }
    }
}
