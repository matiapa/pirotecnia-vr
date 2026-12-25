using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Ladra con los estallidos; si son muy cerca corre a esconderse bajo el auto y después vuelve.</summary>
    public sealed class Dog : MonoBehaviour
    {
        const float HearRadius = 40f, HideRadius = 10f, RunSpeed = 4f, WalkSpeed = 1f;

        /// <summary>En orden: cuerpo, cabeza, cola, pata delantera izquierda y derecha, trasera izquierda y derecha.</summary>
        public Transform[] bones;
        /// <summary>Puntos para llegar abajo del auto; el último es el escondite.</summary>
        public Vector3[] route;

        public bool Hidden { get; private set; }

        Vector3 home, bodyBind;
        float homeYaw, yaw, barkUntil, nextBark, hideUntil, walk, crouch, speed;
        int leg = -1;
        bool ready;

        void Setup()
        {
            if (ready) return;
            ready = true;
            home = transform.position;
            homeYaw = yaw = transform.eulerAngles.y;
            bodyBind = bones[0].localPosition;
        }

        void Awake() => Setup();
        void OnEnable() => IgnitionWorld.Blasted += Blasted;

        void Start()
        {
            IgnitionWorld.Blasted -= Blasted;
            IgnitionWorld.Blasted += Blasted;
        }

        void OnDisable() => IgnitionWorld.Blasted -= Blasted;

        void Blasted(BlastInfo b)
        {
            float d = Vector3.Distance(transform.position, b.pos);
            if (d >= HearRadius) return;
            barkUntil = Time.time + 4f;
            if (d >= HideRadius || route == null || route.Length == 0) return;
            hideUntil = Time.time + 12f;
            if (!Hidden)
            {
                Hidden = true;
                // Si venía volviendo, sigue desde donde está.
                leg = Mathf.Clamp(leg + 1, 0, route.Length - 1);
            }
        }

        void Update()
        {
            float now = Time.time, dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (Hidden && now > hideUntil && leg >= route.Length)
            {
                Hidden = false;
                leg = route.Length - 2;
            }

            // Escondiéndose avanza por la ruta; volviendo la recorre al revés.
            Vector3? to = null;
            if (Hidden && leg < route.Length) to = route[leg];
            else if (!Hidden && leg < route.Length) to = leg >= 0 ? route[leg] : home;

            speed = 0f;
            var pos = transform.position;
            float target = yaw;
            if (to.HasValue)
            {
                var d = to.Value - pos;
                d.y = 0f;
                float left = d.magnitude;
                if (left > .05f)
                {
                    speed = Hidden ? RunSpeed : WalkSpeed;
                    pos += d / left * Mathf.Min(speed * dt, left);
                    target = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                    var area = Walkable.Instance;
                    pos.y = area != null ? area.GroundY(pos.z) : 0f;
                    transform.position = pos;
                }
                else if (Hidden) leg++;
                else if (leg >= 0) leg--;
                else target = homeYaw;
            }
            yaw = Mathf.MoveTowardsAngle(yaw, target, 500f * dt);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);

            bool under = Hidden && leg >= route.Length;
            crouch = Mathf.MoveTowards(crouch, under ? 1f : 0f, dt * 3f);
            bool barking = now < barkUntil;
            if (barking && now >= nextBark && SoundField.Instance != null)
            {
                nextBark = now + Random.Range(.9f, 1.8f);
                SoundField.Instance.Play(SoundId.DogBark, transform.position + Vector3.up * .4f, under ? .5f : 1f);
            }
            Animate(now, dt, barking);
        }

        void Animate(float now, float dt, bool barking)
        {
            walk = speed > 0f ? walk + speed * dt * 9f : 0f;
            float a = Mathf.Sin(walk) * (speed > 2f ? 40f : 24f);
            bones[0].localPosition = bodyBind + Vector3.down * (crouch * .19f) + Vector3.up * (Mathf.Sin(now * 3f) * .004f);
            float yap = barking ? Mathf.Max(0f, Mathf.Sin(now * 14f)) : 0f;
            bones[1].localRotation = Quaternion.Euler(-yap * 22f + crouch * 14f + Mathf.Sin(now * .7f) * 4f,
                speed > 0f ? 0f : Mathf.Sin(now * .5f) * 18f, 0f);
            bones[2].localRotation = Quaternion.Euler(crouch * -60f, Mathf.Sin(now * (barking ? 11f : 4f)) * (crouch > .5f ? 3f : 24f), 0f);
            for (int i = 0; i < 4; i++)
            {
                float swing = (i == 0 || i == 3) ? a : -a;
                // Echado: las patas quedan estiradas hacia adelante.
                bones[3 + i].localRotation = Quaternion.Euler(Mathf.Lerp(swing, -82f, crouch), 0f, 0f);
            }
        }
    }
}
