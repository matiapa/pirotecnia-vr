using System;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace Pirotecnia
{
    /// <summary>
    /// La cañita. El origen es la punta de abajo de la varilla y el eje es +Y. En la mano o en la botella sale
    /// por su eje; suelta, para cualquier lado. Vuela por su cuenta (sin física de Unity): rebota o se arrastra
    /// contra lo que toca y nunca baja del piso.
    /// </summary>
    public sealed class Rocket : Firework
    {
        const float G = 9.81f, Drag = .35f, Floor = .012f, BounceKeep = .4f, MinApex = 32f, MaxApex = 38f, MaxFlight = 4.5f,
            RemainSeconds = 6f, FreeTilt = 14f, FreeWobble = 1.6f, HeldWobble = .12f;

        public EffectDef bang;
        public float motorSeconds = 1.1f;
        /// <summary>Alto de la carga sobre el origen.</summary>
        public float headY = .41f;

        public bool Launched { get; private set; }

        readonly RaycastHit[] hits = new RaycastHit[8];
        Rigidbody body;
        ParticleSystem trail, smoke, glow;
        Vector3 velocity, axis, position, wander;
        Transform ignored;
        float age, thrust, ignoreUntil;
        bool flying, free;
        int light = -1;

        Vector3 Head => position + axis * headY;

        protected override void Awake()
        {
            base.Awake();
            TryGetComponent(out body);
        }

        protected override void Start()
        {
            base.Start();
            if (body != null) body.centerOfMass = new Vector3(0f, headY * .75f, 0f);
        }

        protected override void OnDestroy()
        {
            Release();
            base.OnDestroy();
        }

        protected override void OnBurned()
        {
            if (Launched) return;
            Launched = true;
            bool held = Held;
            var bottle = default(BottleHolder);
            if (TryGetComponent(out XRGrabInteractable grab))
            {
                if (grab.isSelected) bottle = grab.firstInteractorSelecting as BottleHolder;
                // Se le suelta solo a la mano o a la botella.
                grab.enabled = false;
            }
            free = !held && bottle == null;
            if (bottle != null)
            {
                ignored = bottle.transform.root;
                ignoreUntil = .4f;
            }
            if (body != null) body.isKinematic = true;
            var colliders = GetComponentsInChildren<Collider>();
            for (int i = 0; i < colliders.Length; i++) colliders[i].enabled = false;

            position = transform.position;
            axis = transform.up;
            if (free) axis = Quaternion.AngleAxis(UnityEngine.Random.Range(-FreeTilt, FreeTilt), UnityEngine.Random.onUnitSphere) * axis;
            velocity = axis * 1.5f;
            thrust = ThrustFor(UnityEngine.Random.Range(MinApex, MaxApex));
            flying = true;

            BuildTrail();
            if (SoundField.Instance != null) SoundField.Instance.Play(SoundId.Whistle, Head, 1f);
            if (FlashLights.Instance != null) light = FlashLights.Instance.Hold(Head, new Color(1f, .75f, .45f), .8f);
            if (held && PlayerSenses.Instance != null) PlayerSenses.Instance.Rumble(position, .7f, .3f);
            IgnitionWorld.Sparks(position + axis * (headY - .06f), .25f, 4f, 1f);
        }

        /// <summary>Empuje con el que, derecha hacia arriba, llega a esa altura.</summary>
        float ThrustFor(float apex)
        {
            float lo = G, hi = 200f;
            for (int i = 0; i < 30; i++)
            {
                float mid = (lo + hi) * .5f;
                var accel = new Vector3(0f, mid - G, 0f);
                float y = Ballistics.Position(Vector3.zero, Vector3.zero, Drag, accel, motorSeconds).y;
                float v = Ballistics.Velocity(Vector3.zero, Drag, accel, motorSeconds).y;
                float coast = v / Drag - G / (Drag * Drag) * Mathf.Log(1f + Drag * v / G);
                if (y + coast < apex) lo = mid;
                else hi = mid;
            }
            return lo;
        }

        void Update()
        {
            if (!flying) return;
            float dt = Mathf.Min(Time.deltaTime, .05f);
            if (dt <= 0f) return;
            age += dt;
            bool motor = age < motorSeconds;

            if (motor)
            {
                wander = Vector3.ClampMagnitude(wander + UnityEngine.Random.insideUnitSphere * (dt * 12f), 1f);
                axis = (axis + wander * ((free ? FreeWobble : HeldWobble) * dt)).normalized;
            }
            // Sin motor la varilla la endereza con el viento de la marcha.
            else if (velocity.sqrMagnitude > 1f) axis = Vector3.Slerp(axis, velocity.normalized, dt * 4f).normalized;

            var accel = new Vector3(0f, -G, 0f) - velocity * Drag;
            if (motor) accel += axis * thrust;
            velocity += accel * dt;
            Move(dt);

            transform.SetPositionAndRotation(position, Quaternion.FromToRotation(Vector3.up, axis));
            if (light >= 0 && FlashLights.Instance != null) FlashLights.Instance.Move(light, Head - axis * .08f, motor ? .8f : .3f);
            if (!motor)
            {
                if (trail != null) Rate(trail, 25f);
                if (glow != null && glow.isEmitting) glow.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
                if (smoke != null && smoke.isEmitting) smoke.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                if (velocity.y < 2f || age > MaxFlight) Burst();
            }
        }

        static void Rate(ParticleSystem system, float perSecond)
        {
            var emission = system.emission;
            emission.rateOverTime = perSecond;
        }

        void Move(float dt)
        {
            var from = Head;
            var step = velocity * dt;
            float length = step.magnitude;
            if (length > 1e-5f && Hit(from, step / length, length, out var hit))
            {
                var normal = hit.normal;
                float into = Vector3.Dot(velocity, normal);
                if (into < 0f)
                {
                    // De frente rebota; de refilón se arrastra.
                    if (-into > velocity.magnitude * .35f) velocity = Vector3.Reflect(velocity, normal) * BounceKeep;
                    else velocity = (velocity - normal * into) * .92f;
                    if (velocity.sqrMagnitude > .25f) axis = velocity.normalized;
                }
                position += hit.point + normal * .02f - from;
            }
            else position += step;

            // La carga y la cola de la varilla quedan sobre el piso.
            float low = Mathf.Min(position.y, Head.y);
            if (low >= Floor) return;
            position.y += Floor - low;
            if (velocity.y < 0f)
            {
                float speed = velocity.magnitude;
                if (-velocity.y > speed * .35f) velocity.y = -velocity.y * BounceKeep;
                else velocity.y = 0f;
                velocity.x *= .9f;
                velocity.z *= .9f;
            }
            if (axis.y < 0f)
            {
                // Se acuesta y sigue arrastrándose.
                var flat = new Vector3(axis.x, 0f, axis.z);
                if (flat.sqrMagnitude < 1e-3f) flat = new Vector3(UnityEngine.Random.value - .5f, 0f, UnityEngine.Random.value - .5f);
                axis = (flat.normalized + Vector3.up * .05f).normalized;
            }
        }

        bool Hit(Vector3 from, Vector3 dir, float length, out RaycastHit best)
        {
            best = default;
            int n = Physics.RaycastNonAlloc(from, dir, hits, length + .02f, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                var t = hits[i].collider.transform;
                if (hits[i].distance >= nearest || t.IsChildOf(transform)) continue;
                if (age < ignoreUntil && ignored != null && t.IsChildOf(ignored)) continue;
                nearest = hits[i].distance;
                best = hits[i];
            }
            return nearest < float.MaxValue;
        }

        void Burst()
        {
            flying = false;
            var at = Head;
            Release();
            var renderers = GetComponentsInChildren<MeshRenderer>();
            for (int i = 0; i < renderers.Length; i++) renderers[i].enabled = false;
            if (trail != null) trail.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (glow != null) glow.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (smoke != null) smoke.Stop(false, ParticleSystemStopBehavior.StopEmitting);

            if (bang != null)
            {
                if (SkyFx.Instance != null) SkyFx.Instance.Burst(bang, at, velocity * .2f, UnityEngine.Random.Range(0, int.MaxValue), owner);
                if (SoundField.Instance != null) SoundField.Instance.Play(bang.burstSound, at, bang.soundPower);
            }
            if (at.y < 6f)
            {
                Fx.Bang(at, 1.2f, new Color(.7f, .72f, .8f), 20);
                IgnitionWorld.Blast(new BlastInfo { pos = at, radius = 2f, power = 1f, owner = owner, explosive = true });
            }
            Finish();
            Destroy(gameObject, RemainSeconds);
        }

        void Release()
        {
            if (light >= 0 && FlashLights.Instance != null) FlashLights.Instance.Release(light);
            light = -1;
        }

        /// <summary>Cola plateada, brillo en la tobera y humo.</summary>
        void BuildTrail()
        {
            var nozzle = new GameObject("tobera").transform;
            nozzle.SetParent(transform, false);
            nozzle.localPosition = new Vector3(0f, headY - .06f, 0f);
            // Las formas emiten hacia +Z: para atrás de la cañita.
            nozzle.localRotation = Quaternion.LookRotation(Vector3.down);

            trail = Fx.Build(nozzle, "cola", Fx.Spark, 260);
            var main = trail.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(.02f, .055f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(.95f, .97f, 1f), new Color(.55f, .65f, .85f));
            main.gravityModifier = .35f;
            Fx.Cone(trail, 16f, .006f);
            Fx.FadeOut(trail, new Color(.6f, .6f, .75f), .35f);
            Fx.Stretch(trail, 2f, .03f);
            var renderer = trail.GetComponent<ParticleSystemRenderer>();
            renderer.minParticleSize = .0022f;
            var emission = trail.emission;
            emission.rateOverDistance = 7f;
            Rate(trail, 130f);

            glow = Fx.Build(nozzle, "brillo", Fx.Spark, 8, ParticleSystemSimulationSpace.Local);
            main = glow.main;
            main.startLifetime = .06f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.09f, .16f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .95f, .85f), new Color(1f, .75f, .5f));
            glow.GetComponent<ParticleSystemRenderer>().minParticleSize = .006f;
            Rate(glow, 60f);

            smoke = Fx.BuildSmoke(nozzle, 24, 2.5f, .45f, .25f, .4f);
            Rate(smoke, 14f);

            trail.Play();
            glow.Play();
            smoke.Play();
        }
    }
}
