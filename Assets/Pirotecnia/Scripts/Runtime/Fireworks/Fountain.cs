using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// El volcán: fuente por el up del objeto durante 30 s. Arranca chico y crece a 3 m en dorado, pasa a colores
    /// y termina crepitando. Tope de 400 partículas entre todo: de cerca lo caro es la superposición.
    /// </summary>
    public sealed class Fountain : Firework
    {
        public const int MaxSpray = 260, MaxCore = 50, MaxCrackle = 90;
        const float G = 9.81f, GrowSeconds = 6f, ColorFrom = 12f, CrackleFrom = 22f, SparkRadius = 1.5f, SparkChance = .35f;

        static readonly Color Gold = new Color(1f, .64f, .18f), White = new Color(1f, .9f, .68f);
        static readonly Color[] Phases =
        {
            new Color(1f, .1f, .06f), new Color(.12f, 1f, .25f), new Color(.2f, .4f, 1f), new Color(.75f, .15f, 1f)
        };

        public float seconds = 30f;
        public float height = 3f;
        public float mouthHeight = .165f;

        ParticleSystem spray, core, crackle, smoke;
        Transform nozzle;
        float age, crackleIn, soundIn, popIn;
        bool burning;
        int loop = -1, light = -1;

        Vector3 Mouth => transform.TransformPoint(new Vector3(0f, mouthHeight, 0f));
        public float Age => age;

        protected override void Start()
        {
            base.Start();
            if (TryGetComponent(out Rigidbody body)) body.centerOfMass = new Vector3(0f, mouthHeight * .25f, 0f);
        }

        protected override void OnBurned()
        {
            Build();
            burning = true;
            if (SoundField.Instance != null) loop = SoundField.Instance.Loop(SoundId.FountainRoar, nozzle, .5f);
            if (FlashLights.Instance != null) light = FlashLights.Instance.Hold(Mouth + Vector3.up * .3f, Gold, .8f);
            spray.Play();
            core.Play();
            crackle.Play();
            smoke.Play();
            Apply();
        }

        protected override void OnDestroy()
        {
            Quiet();
            base.OnDestroy();
        }

        void OnDisable() => Quiet();

        void Update()
        {
            if (!burning) return;
            float dt = Time.deltaTime;
            age += dt;
            if (age >= seconds)
            {
                burning = false;
                Quiet();
                Finish();
                return;
            }
            Apply();
            IgnitionWorld.Sparks(Mouth + transform.up * .15f, SparkRadius, SparkChance, dt);
            if (age > CrackleFrom) Crackle(dt);
        }

        void Apply()
        {
            float grow = Mathf.SmoothStep(0f, 1f, age / GrowSeconds);
            float fade = Mathf.Clamp01((seconds - age) / 2.5f);
            float reach = Mathf.Lerp(.35f, height, grow) * Mathf.Lerp(.35f, 1f, fade);
            if (age > CrackleFrom) reach *= .75f;

            var color = Gold;
            var tip = White;
            if (age >= ColorFrom && age < CrackleFrom)
            {
                float each = (CrackleFrom - ColorFrom) / Phases.Length;
                color = Phases[Mathf.Min(Phases.Length - 1, (int)((age - ColorFrom) / each))];
                tip = Color.Lerp(color, Color.white, .45f);
            }

            // Sin arrastre: la velocidad para llegar a la altura es la de la parábola.
            float speed = Mathf.Sqrt(2f * G * reach);
            var main = spray.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .55f, speed);
            main.startColor = new ParticleSystem.MinMaxGradient(color, tip);
            var emission = spray.emission;
            emission.rateOverTime = Mathf.Lerp(110f, 250f, grow) * Mathf.Lerp(.3f, 1f, fade);
            main = core.main;
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * .08f, speed * .3f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(color, Color.white, .5f), color);

            if (light >= 0 && FlashLights.Instance != null)
            {
                FlashLights.Instance.Release(light);
                // El color de una luz sostenida no se cambia: se pide de nuevo.
                light = FlashLights.Instance.Hold(Mouth + transform.up * (reach * .35f), color,
                    Mathf.Lerp(.6f, 1.5f, grow) * fade * Random.Range(.85f, 1.1f));
            }
        }

        void Crackle(float dt)
        {
            float fade = Mathf.Clamp01((seconds - age) / 1.5f);
            var up = transform.up;
            var from = Mouth;
            crackleIn += dt * 130f * fade;
            var e = new ParticleSystem.EmitParams();
            while (crackleIn >= 1f)
            {
                crackleIn -= 1f;
                var at = from + up * Random.Range(.4f, height * .8f) + Random.insideUnitSphere * .55f;
                e.position = at;
                e.velocity = Vector3.zero;
                e.startColor = Color.Lerp(White, Color.white, Random.value);
                e.startSize = Random.Range(.08f, .17f);
                e.startLifetime = Random.Range(.05f, .11f);
                crackle.Emit(e, 1);
                // La crucecita de chispas de cada chasquido.
                e.startSize = .02f;
                e.startLifetime = .12f;
                for (int i = 0; i < 2; i++)
                {
                    e.velocity = Random.onUnitSphere * .9f;
                    crackle.Emit(e, 1);
                }
            }
            soundIn -= dt;
            if (soundIn > 0f) return;
            soundIn = Random.Range(.5f, .9f);
            if (SoundField.Instance != null) SoundField.Instance.Play(SoundId.Crackle, from + up * 1.5f, .5f);
        }

        void Quiet()
        {
            burning = false;
            if (spray != null) spray.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (core != null) core.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (crackle != null) crackle.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (smoke != null) smoke.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (loop >= 0 && SoundField.Instance != null) SoundField.Instance.Stop(loop, .5f);
            loop = -1;
            if (light >= 0 && FlashLights.Instance != null) FlashLights.Instance.Release(light);
            light = -1;
        }

        void Build()
        {
            nozzle = new GameObject("boca").transform;
            nozzle.SetParent(transform, false);
            nozzle.localPosition = new Vector3(0f, mouthHeight, 0f);
            nozzle.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);

            spray = Fx.Build(nozzle, "chorro", Fx.Spark, MaxSpray);
            var main = spray.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.6f, 1.15f);
            main.startSize = new ParticleSystem.MinMaxCurve(.018f, .036f);
            main.gravityModifier = 1f;
            Fx.Cone(spray, 9f, .012f);
            Fx.FadeOut(spray, new Color(1f, .6f, .35f), .65f);
            // La estela larga es lo que hace ver denso con pocas partículas.
            Fx.Stretch(spray, 2f, .075f);

            core = Fx.Build(nozzle, "corazon", Fx.Spark, MaxCore);
            main = core.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.12f, .3f);
            main.startSize = new ParticleSystem.MinMaxCurve(.06f, .13f);
            Fx.Cone(core, 12f, .012f);
            Fx.FadeOut(core, new Color(1f, .5f, .2f), .2f);
            var emission = core.emission;
            emission.rateOverTime = 90f;

            crackle = Fx.Build(nozzle, "chasquidos", Fx.Spark, MaxCrackle);
            // Sin estirar: los fogonazos están quietos y estirados por velocidad no se verían.

            smoke = Fx.BuildSmoke(nozzle, 24, 5f, 1.1f, .22f, .9f);
            main = smoke.main;
            var rate = smoke.emission;
            rate.rateOverTime = 4f;
        }
    }
}
