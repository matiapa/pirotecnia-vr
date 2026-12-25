using System;
using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Los proyectiles en el aire. No tienen objeto propio: lo que se ve lo dibuja SkyFx con la misma fórmula
    /// cerrada (Ballistics) que acá se simula para chocar, rebotar y estallar. Lugares fijos, sin asignaciones.
    /// Los portadores (perlas, cometas, giratorios) son el proyectil; el resto sube con una cola y estalla.
    /// </summary>
    public sealed class Projectile : MonoBehaviour
    {
        public const int Max = 256;
        const float G = 9.81f, BounceKeep = .4f, BounceSeconds = .3f, FloorY = .03f, LowAir = 6f;

        /// <summary>Cuando uno termina: efecto y lugar.</summary>
        public static event Action<EffectDef, Vector3> Exploded;

        struct Flight
        {
            public bool active, bounced;
            public EffectDef def, tail;
            public Vector3 p0, v0, last;
            public float drag, start, seconds;
            public int handle, seed, whistle;
            public FireOwner owner;
            public Component source;
        }

        static readonly Flight[] flights = new Flight[Max];
        static readonly RaycastHit[] hits = new RaycastHit[8];
        static Projectile driver;
        static int seeds, variant;

        /// <summary>Tiros del jugador que no entraron (no tiene que pasar nunca).</summary>
        public static int RejectedPlayer { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnLoad()
        {
            Array.Clear(flights, 0, Max);
            Exploded = null;
            driver = null;
            RejectedPlayer = 0;
        }

        public static int InFlight
        {
            get
            {
                int n = 0;
                for (int i = 0; i < Max; i++) if (flights[i].active) n++;
                return n;
            }
        }

        public static int InFlightFrom(Component source)
        {
            int n = 0;
            for (int i = 0; i < Max; i++)
                if (flights[i].active && ReferenceEquals(flights[i].source, source)) n++;
            return n;
        }

        /// <summary>
        /// burstTime: segundos de vuelo. source: quién lo tiró; no choca con él y si lo destruyen el tiro se corta.
        /// tail: la cola de subida de lo que no es portador. whistle: volumen del silbido; 0, no silba.
        /// </summary>
        public static void Launch(EffectDef def, Vector3 pos, Vector3 vel, float burstTime, FireOwner owner,
            Component source = null, EffectDef tail = null, float whistle = 0f)
        {
            if (def == null) return;
            EnsureDriver();
            int i = Free(owner);
            if (i < 0)
            {
                if (owner == FireOwner.Player) RejectedPlayer++;
                return;
            }
            if (tail == null) tail = def.rising;
            flights[i] = new Flight
            {
                active = true, def = def, tail = tail, owner = owner, source = source, seed = ++seeds * 7919
            };
            Begin(ref flights[i], pos, vel, burstTime);
            // El golpe de salida de los portadores es su propio sonido.
            if (def.IsCarrier) Sound(def.burstSound, pos, def.soundPower);
            if (whistle <= 0f || SoundField.Instance == null) return;
            // Dos tiros seguidos nunca salen con la misma altura.
            variant = (variant + UnityEngine.Random.Range(1, 4)) % 4;
            flights[i].whistle = SoundField.Instance.PlayMoving(SoundId.ShellWhistle, pos, variant, whistle);
        }

        /// <summary>Tiros de ese dueño que vienen silbando.</summary>
        public static int Whistling(FireOwner owner)
        {
            var field = SoundField.Instance;
            if (field == null) return 0;
            int n = 0;
            for (int i = 0; i < Max; i++)
                if (flights[i].active && flights[i].owner == owner && field.Playing(flights[i].whistle)) n++;
            return n;
        }

        static void Hush(int handle)
        {
            if (handle > 0 && SoundField.Instance != null) SoundField.Instance.Stop(handle, .05f);
        }

        /// <summary>Corta lo que tiró ese artefacto, sin estallido.</summary>
        public static void Cancel(Component source)
        {
            for (int i = 0; i < Max; i++)
                if (flights[i].active && ReferenceEquals(flights[i].source, source)) Drop(i);
        }

        public static void Clear()
        {
            for (int i = 0; i < Max; i++) if (flights[i].active) Drop(i);
        }

        static void Drop(int i)
        {
            if (SkyFx.Instance != null) SkyFx.Instance.Cut(flights[i].handle);
            Hush(flights[i].whistle);
            flights[i] = default;
        }

        static int Free(FireOwner owner)
        {
            for (int i = 0; i < Max; i++) if (!flights[i].active) return i;
            if (owner == FireOwner.Town) return -1;
            for (int i = 0; i < Max; i++)
                if (flights[i].owner == FireOwner.Town)
                {
                    Drop(i);
                    return i;
                }
            return -1;
        }

        static void Begin(ref Flight f, Vector3 pos, Vector3 vel, float seconds)
        {
            if (vel.sqrMagnitude < .01f) vel = Vector3.up * .1f;
            f.p0 = f.last = pos;
            f.v0 = vel;
            f.start = Time.time;
            f.seconds = Mathf.Max(0f, seconds);
            f.drag = f.def.IsCarrier ? f.def.drag : f.tail != null ? f.tail.drag : .2f;
            f.handle = -1;
            var sky = SkyFx.Instance;
            if (sky == null) return;
            if (f.def.IsCarrier) f.handle = sky.Burst(f.def, pos, vel, f.seed, f.owner);
            else if (f.tail != null) f.handle = sky.Tail(f.tail, pos, vel, f.drag, Mathf.Max(.05f, f.seconds), f.seed, f.owner);
        }

        static void EnsureDriver()
        {
            if (driver != null || !Application.isPlaying) return;
            var go = new GameObject("proyectiles") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            driver = go.AddComponent<Projectile>();
        }

        void Update()
        {
            float now = Time.time;
            var gravity = new Vector3(0f, -G, 0f);
            for (int i = 0; i < Max; i++)
            {
                if (!flights[i].active) continue;
                ref var f = ref flights[i];
                float age = now - f.start;
                bool due = age >= f.seconds;
                float t = due ? f.seconds : age;
                var next = Ballistics.Position(f.p0, f.v0, f.drag, gravity, t);
                if (Hit(f.last, next, f.source, out var point, out var normal))
                {
                    var velocity = Ballistics.Velocity(f.v0, f.drag, gravity, t);
                    if (SkyFx.Instance != null) SkyFx.Instance.Cut(f.handle);
                    Hush(f.whistle);
                    f.whistle = 0;
                    point += normal * .04f;
                    if (f.bounced || due) End(i, point, Vector3.zero);
                    else
                    {
                        f.bounced = true;
                        Begin(ref f, point, Vector3.Reflect(velocity, normal) * BounceKeep, BounceSeconds);
                    }
                    continue;
                }
                f.last = next;
                if (f.whistle > 0 && SoundField.Instance != null) SoundField.Instance.Move(f.whistle, next);
                if (!due) continue;
                // Un portador que rebotó sigue encendido: hay que apagarlo.
                if (f.bounced && SkyFx.Instance != null) SkyFx.Instance.Cut(f.handle);
                End(i, next, Ballistics.Velocity(f.v0, f.drag, gravity, t));
            }
        }

        static bool Hit(Vector3 from, Vector3 to, Component source, out Vector3 point, out Vector3 normal)
        {
            point = to;
            normal = Vector3.up;
            var step = to - from;
            float length = step.magnitude;
            if (length < 1e-5f) return false;
            var own = source != null ? source.transform : null;
            int n = Physics.RaycastNonAlloc(from, step / length, hits, length, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance >= best || (own != null && hits[i].collider.transform.IsChildOf(own))) continue;
                best = hits[i].distance;
                point = hits[i].point;
                normal = hits[i].normal;
            }
            if (best < float.MaxValue) return true;
            // El piso de la calle está en y = 0 aunque no haya collider.
            if (to.y > FloorY || to.y >= from.y) return false;
            point = Vector3.Lerp(from, to, Mathf.InverseLerp(from.y, to.y, 0f));
            point.y = Mathf.Max(0f, point.y);
            return true;
        }

        static void End(int i, Vector3 pos, Vector3 velocity)
        {
            var f = flights[i];
            Hush(f.whistle);
            flights[i] = default;
            var def = f.def;
            bool low = pos.y < LowAir;
            if (def.IsCarrier)
            {
                if (def.crackle01 > 0f) Sound(SoundId.Crackle, pos, def.soundPower);
                // Una brasa que cae cerca alcanza para prender una mecha.
                if (low) IgnitionWorld.Blast(new BlastInfo { pos = pos, radius = .6f, power = .25f, owner = f.owner });
            }
            else
            {
                if (SkyFx.Instance != null) SkyFx.Instance.Burst(def, pos, velocity * .3f, f.seed, f.owner);
                Sound(def.burstSound, pos, def.soundPower);
                if (low)
                {
                    Fx.Bang(pos, 2.5f, default, 0);
                    IgnitionWorld.Blast(new BlastInfo { pos = pos, radius = 4f, power = 2f, owner = f.owner,
                        explosive = true });
                }
            }
            Exploded?.Invoke(def, pos);
        }

        static void Sound(SoundId id, Vector3 pos, float power)
        {
            if (SoundField.Instance != null) SoundField.Instance.Play(id, pos, power);
        }
    }
}
