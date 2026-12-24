using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Estrellita y bengala. Se prenden con cualquier fuego en la punta (una mecha interna de casi nada) y la
    /// brasa baja por el cuerpo hasta consumirlo. La brasa prende otras mechas.
    /// </summary>
    public sealed class HandFlare : Firework
    {
        const int Rings = 28, Sides = 5;

        static readonly Color Gold = new Color(1f, .66f, .2f), Ember = new Color(1f, .45f, .1f);
        static readonly Color[] FlareColors = { new Color(1f, .07f, .04f), new Color(.1f, 1f, .2f), new Color(.85f, .9f, 1f) };
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public bool sparkler = true;
        public float burnSeconds = 40f;
        /// <summary>Alto de la punta, donde se prende, y hasta dónde llega la brasa.</summary>
        public float tipY = .2f, endY = .085f;
        /// <summary>Radios del alambre pelado (o el palito) y de la pasta sin quemar.</summary>
        public float wireRadius = .0009f, coatRadius = .0034f;
        public Color coat = new Color(.36f, .34f, .33f), burnt = new Color(.42f, .42f, .44f);
        public MeshFilter rod;
        /// <summary>La banda que muestra de qué color es la bengala.</summary>
        public Renderer band;
        public Material material;

        public Color Tint { get; private set; } = Color.white;
        /// <summary>0 entera, 1 consumida.</summary>
        public float Burnt01 => Mathf.Clamp01(age / burnSeconds);
        public Vector3 EmberPosition => transform.TransformPoint(new Vector3(0f, EmberY, 0f));

        float EmberY => Mathf.Lerp(tipY, endY, Burnt01);

        readonly Vector3[] vertices = new Vector3[Rings * Sides], normals = new Vector3[Rings * Sides];
        readonly Color[] colors = new Color[Rings * Sides];
        Mesh mesh;
        HeatSource heat;
        Transform emberRoot;
        ParticleSystem core, halo, spray, smoke;
        TrailRenderer streak;
        float age, shaped = -1f;
        bool started, over;
        int loop = -1, light = -1;

        protected override void Awake()
        {
            base.Awake();
            var point = new GameObject("brasa");
            point.transform.SetParent(transform, false);
            point.transform.localPosition = new Vector3(0f, tipY, 0f);
            heat = point.AddComponent<HeatSource>();
            heat.radius = sparkler ? .025f : .035f;
            emberRoot = point.transform;
            if (!sparkler)
            {
                Tint = FlareColors[Random.Range(0, FlareColors.Length)];
                if (band != null)
                {
                    var block = new MaterialPropertyBlock();
                    block.SetColor(BaseColor, Tint);
                    band.SetPropertyBlock(block);
                }
            }
            BuildRod();
        }

        protected override void OnBurned() { }

        protected override void OnDestroy()
        {
            Quiet();
            if (mesh != null) Destroy(mesh);
            base.OnDestroy();
        }

        void OnDisable() => Quiet();

        void Update()
        {
            if (over) return;
            if (!started)
            {
                if (fuse == null || !fuse.Lit) return;
                Begin();
            }
            age += Time.deltaTime;
            if (age >= burnSeconds)
            {
                over = true;
                Shape(1f);
                Quiet();
                Finish();
                return;
            }
            float k = Burnt01;
            // Alcanza con rehacer la malla cuando la brasa se movió medio milímetro.
            if ((k - shaped) * (tipY - endY) > .0005f) Shape(k);
            emberRoot.localPosition = new Vector3(0f, EmberY, 0f);
            if (light >= 0 && FlashLights.Instance != null)
                FlashLights.Instance.Move(light, emberRoot.position + Vector3.up * .03f,
                    sparkler ? Random.Range(.35f, .6f) : Random.Range(1.5f, 1.75f));
        }

        void Begin()
        {
            started = true;
            Activate();
            heat.hot = true;
            if (sparkler) BuildSparkler();
            else BuildFlare();
            if (SoundField.Instance != null)
                loop = SoundField.Instance.Loop(sparkler ? SoundId.SparklerFizz : SoundId.FlareBurn, emberRoot, 1f);
            if (FlashLights.Instance != null)
                light = FlashLights.Instance.Hold(emberRoot.position, sparkler ? Gold : Tint, sparkler ? .5f : 1.6f);
            Shape(0f);
        }

        void Quiet()
        {
            if (heat != null) heat.hot = false;
            if (core != null) core.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (halo != null) halo.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (spray != null) spray.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (smoke != null) smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            if (streak != null) streak.emitting = false;
            if (loop >= 0 && SoundField.Instance != null) SoundField.Instance.Stop(loop);
            loop = -1;
            if (light >= 0 && FlashLights.Instance != null) FlashLights.Instance.Release(light);
            light = -1;
        }

        void BuildSparkler()
        {
            core = Fx.Build(emberRoot, "nucleo", Fx.Spark, 10, ParticleSystemSimulationSpace.Local);
            var main = core.main;
            main.startLifetime = .07f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.022f, .034f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .9f, .65f), Ember);
            var emission = core.emission;
            emission.rateOverTime = 70f;

            // Hebras finas que salen en todas direcciones y, al morir, se ramifican en un segundo chispazo.
            spray = Fx.Build(emberRoot, "chispas", Fx.Spark, 80);
            main = spray.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.07f, .2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, .95f);
            main.startSize = new ParticleSystem.MinMaxCurve(.0028f, .005f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .97f, .85f), new Color(1f, .74f, .32f));
            main.gravityModifier = .25f;
            var shape = spray.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .002f;
            emission = spray.emission;
            emission.rateOverTime = 260f;
            Fx.FadeOut(spray, new Color(1f, .6f, .25f), .7f);
            Fx.Stretch(spray, 2f, .045f);

            var fork = Fx.Build(spray.transform, "ramas", Fx.Spark, 260);
            main = fork.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.03f, .09f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.12f, .4f);
            main.startSize = new ParticleSystem.MinMaxCurve(.0022f, .004f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .93f, .7f), new Color(1f, .65f, .25f));
            shape = fork.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .001f;
            emission = fork.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 3, 5) });
            Fx.Stretch(fork, 1.5f, .05f);
            var sub = spray.subEmitters;
            sub.enabled = true;
            sub.AddSubEmitter(fork, ParticleSystemSubEmitterType.Death, ParticleSystemSubEmitterProperties.InheritNothing);

            smoke = Fx.BuildSmoke(emberRoot, 10, 1.8f, .09f, .12f, .12f);
            var rate = smoke.emission;
            rate.rateOverTime = 5f;

            Streak(new Color(1f, .7f, .3f), .007f, .35f);
            core.Play();
            spray.Play();
            smoke.Play();
        }

        void BuildFlare()
        {
            var up = new GameObject("llama").transform;
            up.SetParent(emberRoot, false);
            up.localRotation = Quaternion.LookRotation(Vector3.up);

            core = Fx.Build(up, "nucleo", Fx.Spark, 40, ParticleSystemSimulationSpace.Local);
            var main = core.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.08f, .18f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.1f, .45f);
            main.startSize = new ParticleSystem.MinMaxCurve(.05f, .12f);
            main.startColor = new ParticleSystem.MinMaxGradient(Tint, Color.Lerp(Tint, Color.white, .55f));
            Fx.Cone(core, 14f, .006f);
            var emission = core.emission;
            emission.rateOverTime = 150f;
            Fx.FadeOut(core, Tint, .3f);

            halo = Fx.Build(up, "halo", Fx.Spark, 8, ParticleSystemSimulationSpace.Local);
            main = halo.main;
            main.startLifetime = .1f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.3f, .42f);
            main.startColor = new Color(Tint.r, Tint.g, Tint.b, .4f);
            emission = halo.emission;
            emission.rateOverTime = 45f;
            halo.Play();

            spray = Fx.Build(up, "chispas", Fx.Spark, 50);
            main = spray.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.15f, .55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.4f, 1.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(.003f, .007f);
            main.startColor = new ParticleSystem.MinMaxGradient(Color.Lerp(Tint, Color.white, .7f), Tint);
            main.gravityModifier = .5f;
            Fx.Cone(spray, 28f, .006f);
            emission = spray.emission;
            emission.rateOverTime = 45f;
            Fx.FadeOut(spray, Tint);
            Fx.Stretch(spray, 2f, .03f);

            smoke = Fx.BuildSmoke(up, 40, 3.5f, .34f, .5f, .45f);
            main = smoke.main;
            var tinted = Color.Lerp(Tint, Color.white, .25f);
            tinted.a = .55f;
            main.startColor = tinted;
            emission = smoke.emission;
            emission.rateOverTime = 11f;

            core.Play();
            spray.Play();
            smoke.Play();
        }

        /// <summary>El trazo que queda al dibujar en el aire.</summary>
        void Streak(Color color, float width, float seconds)
        {
            var go = new GameObject("trazo");
            go.transform.SetParent(emberRoot, false);
            streak = go.AddComponent<TrailRenderer>();
            streak.sharedMaterial = Fx.Spark;
            streak.time = seconds;
            streak.minVertexDistance = .008f;
            streak.widthMultiplier = width;
            streak.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, .1f);
            streak.startColor = color;
            streak.endColor = new Color(color.r, color.g * .5f, color.b * .3f, 0f);
            streak.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            streak.receiveShadows = false;
        }

        /// <summary>La arma al despertar; las capturas del editor la piden a mano.</summary>
        public void BuildRod()
        {
            if (rod == null) return;
            mesh = new Mesh { name = "vara" };
            mesh.MarkDynamic();
            var triangles = new int[(Rings - 1) * Sides * 6];
            int t = 0;
            for (int r = 0; r < Rings - 1; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = r * Sides + s, b = r * Sides + (s + 1) % Sides;
                    triangles[t++] = a; triangles[t++] = a + Sides; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = a + Sides; triangles[t++] = b + Sides;
                }
            Shape(0f);
            mesh.triangles = triangles;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < uv.Length; i++) uv[i] = new Vector2(.06f, .06f);
            mesh.uv = uv;
            mesh.bounds = new Bounds(new Vector3(0f, tipY * .5f, 0f), new Vector3(.05f, tipY + .02f, .05f));
            rod.sharedMesh = mesh;
        }

        /// <summary>
        /// De abajo hacia arriba: alambre pelado, pasta sin quemar hasta la brasa y, pasada la brasa, lo quemado,
        /// gris y retorcido.
        /// </summary>
        void Shape(float k)
        {
            if (mesh == null) return;
            shaped = k;
            float ember = Mathf.Lerp(tipY, endY, k);
            float burntFrom = k > 0f ? ember : tipY + 1f;
            for (int r = 0; r < Rings; r++)
            {
                // Anillos fijos: 4 en la parte pelada de abajo, el resto entre el final de la pasta y la punta.
                float y = r < 4 ? endY * r / 3f : endY + (tipY - endY) * (r - 4f) / (Rings - 5f);
                bool gone = y >= burntFrom - 1e-5f && k > 0f;
                bool paste = y >= endY - 1e-5f && !gone && r >= 4;
                float radius = paste ? coatRadius : wireRadius;
                var color = paste ? coat : gone ? burnt : new Color(.55f, .55f, .58f);
                var centre = new Vector3(0f, y, 0f);
                if (gone)
                {
                    float along = (y - burntFrom) / Mathf.Max(.001f, tipY - endY);
                    float bend = sparkler ? .009f : .004f;
                    centre.x = Mathf.Sin(y * 190f) * .0022f + along * along * bend;
                    centre.z = Mathf.Sin(y * 310f + 1.7f) * .0018f;
                    radius = wireRadius * (sparkler ? 1.5f : 1f) * (1f + .35f * Mathf.Sin(y * 700f));
                    if (y - burntFrom < .006f) color = Color.Lerp(Ember * 3f, color, (y - burntFrom) / .006f);
                }
                for (int s = 0; s < Sides; s++)
                {
                    int n = r * Sides + s;
                    float a = s * Mathf.PI * 2f / Sides;
                    var normal = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                    normals[n] = normal;
                    vertices[n] = centre + normal * radius;
                    colors[n] = color;
                }
            }
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.colors = colors;
        }
    }
}
