using System;
using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Mecha. El objeto que la tiene va en la base (donde sale del cuerpo) y tip, hijo suyo, es la punta:
    /// ahí hay que acercar la llama. Una vez prendida el cordón se acorta hacia la base y no se apaga.
    /// Arma sola su cordón, sus chispas y su siseo.
    /// </summary>
    public sealed class Fuse : MonoBehaviour
    {
        const int Rings = 9, Sides = 5, MaxSparks = 36, MaxEmbers = 4, MaxLitFuses = 2;
        const float Radius = .0016f, Bend = .1f, LightPower = .35f;

        static readonly Color Cord = new Color(.36f, .5f, .3f), Stripe = new Color(.7f, .72f, .55f),
            Charred = new Color(.035f, .028f, .025f), Glow = new Color(1f, .55f, .18f);

        public float seconds = 3f;
        public Transform tip;
        public float holdToLight = .5f;

        static Material cordMaterial, sparkMaterial;
        static int litLights;

        public event Action Burned;

        public bool Lit => timer != null;

        FuseTimer timer;
        bool ready, done, effects;
        float contact;
        Vector3 end, side;
        Mesh mesh;
        MeshRenderer cord;
        Vector3[] vertices, normals;
        Color[] colors;
        Transform sparkRoot;
        ParticleSystem sparks, ember;
        SoundField field;
        FlashLights lights;
        int hiss = -1, light = -1;

        /// <summary>Prendida y sin consumirse: su brasa contagia.</summary>
        internal bool Burning => Lit && !done;

        /// <summary>Dónde está la punta ahora: ahí hay que acercar la llama.</summary>
        public Vector3 TipPosition => tip != null ? tip.position : transform.position;

        internal static void ResetLights() => litLights = 0;

        void OnEnable()
        {
            IgnitionWorld.Register(this);
            if (Lit && !done) StartEffects();
        }

        void Start() => Setup();

        void OnDisable()
        {
            IgnitionWorld.Unregister(this);
            StopEffects();
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        public void Light()
        {
            if (Lit) return;
            Setup();
            timer = new FuseTimer(seconds);
            timer.Light();
            if (isActiveAndEnabled) StartEffects();
        }

        /// <summary>Contacto con calor. Al separarse se enfría al doble de velocidad: el pulso no arruina el intento.</summary>
        internal void Heat(bool touching, float dt)
        {
            Setup();
            contact = touching ? contact + dt : Mathf.Max(0f, contact - 2f * dt);
            if (touching && contact >= holdToLight - 1e-4f) Light();
        }

        internal void Burn(float dt)
        {
            if (done) return;
            bool finished = timer.Tick(dt);
            Shape(timer.Remaining01);
            if (light >= 0 && lights != null) lights.Move(light, TipPosition, LightPower * UnityEngine.Random.Range(.8f, 1.2f));
            if (!finished) return;
            done = true;
            StopEffects();
            // Al final: quien escucha puede destruir este objeto.
            Burned?.Invoke();
        }

        void Setup()
        {
            if (ready) return;
            ready = true;
            if (tip == null || tip == transform) return;
            end = transform.InverseTransformPoint(tip.position);
            float length = end.magnitude;
            if (length < 1e-4f) return;
            var axis = end / length;
            side = Vector3.Cross(axis, Mathf.Abs(axis.z) < .9f ? Vector3.forward : Vector3.right).normalized * (length * Bend);
            BuildCord();
            Shape(1f);
        }

        /// <summary>Punto del cordón: 0 en la base, 1 en la punta original.</summary>
        Vector3 Along(float s) => end * s + side * Mathf.Sin(s * Mathf.PI);

        void BuildCord()
        {
            var go = new GameObject("cordón");
            go.transform.SetParent(transform, false);
            go.layer = gameObject.layer;
            mesh = new Mesh { name = "mecha" };
            mesh.MarkDynamic();
            int count = Rings * Sides + 1;
            vertices = new Vector3[count];
            normals = new Vector3[count];
            colors = new Color[count];
            var triangles = new int[(Rings - 1) * Sides * 6 + Sides * 3];
            int t = 0;
            for (int r = 0; r < Rings - 1; r++)
                for (int s = 0; s < Sides; s++)
                {
                    int a = r * Sides + s, b = r * Sides + (s + 1) % Sides;
                    triangles[t++] = a; triangles[t++] = a + Sides; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = a + Sides; triangles[t++] = b + Sides;
                }
            for (int s = 0; s < Sides; s++)
            {
                int top = (Rings - 1) * Sides;
                triangles[t++] = top + s; triangles[t++] = count - 1; triangles[t++] = top + (s + 1) % Sides;
            }
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(end * .5f, Vector3.one * (end.magnitude * 1.5f + Radius * 2f));
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            cord = go.AddComponent<MeshRenderer>();
            cord.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            cord.receiveShadows = false;
            if (cordMaterial == null) cordMaterial = Resources.Load<Material>("Mecha");
            cord.sharedMaterial = cordMaterial;
            cord.enabled = cordMaterial != null;
        }

        /// <summary>Rehace el cordón con lo que queda y lleva la punta (y lo que va con ella) a su lugar.</summary>
        void Shape(float left)
        {
            if (mesh == null) return;
            if (tip != null) tip.position = transform.TransformPoint(Along(left));
            if (sparkRoot != null)
            {
                sparkRoot.localPosition = Along(left);
                var forward = Along(left) - Along(Mathf.Max(0f, left - .1f));
                if (forward.sqrMagnitude < 1e-10f) forward = end;
                sparkRoot.localRotation = Quaternion.LookRotation(forward);
            }

            if (left <= 0f)
            {
                cord.enabled = false;
                return;
            }

            var axis = end.normalized;
            var u = side.normalized;
            var v = Vector3.Cross(axis, u);
            for (int r = 0; r < Rings; r++)
            {
                float k = r / (Rings - 1f), s = left * k;
                var centre = Along(s);
                for (int i = 0; i < Sides; i++)
                {
                    int n = r * Sides + i;
                    float angle = i * Mathf.PI * 2f / Sides;
                    var normal = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                    normals[n] = normal;
                    vertices[n] = centre + normal * Radius;
                    // Hilo claro en espiral; si está prendida, el último tramo queda carbonizado.
                    var color = (i + r) % Sides == 0 ? Stripe : Cord;
                    colors[n] = Lit && r >= Rings - 2 ? Charred : color;
                }
            }
            int top = vertices.Length - 1;
            vertices[top] = Along(left);
            normals[top] = axis;
            colors[top] = Lit ? Charred : Stripe;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.colors = colors;
        }

        void StartEffects()
        {
            if (effects) return;
            effects = true;
            if (sparkRoot == null) BuildSparks();
            Shape(timer.Remaining01);
            sparks.Play();
            ember.Play();
            field = SoundField.Instance;
            if (field != null) hiss = field.Loop(SoundId.FuseHiss, tip != null ? tip : transform, 1f);
            lights = FlashLights.Instance;
            if (lights != null && litLights < MaxLitFuses)
            {
                light = lights.Hold(TipPosition, Glow, LightPower);
                if (light >= 0) litLights++;
            }
        }

        void StopEffects()
        {
            if (!effects) return;
            effects = false;
            if (sparks != null) sparks.Stop(false, ParticleSystemStopBehavior.StopEmitting);
            if (ember != null) ember.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            if (field != null) field.Stop(hiss, .05f);
            hiss = -1;
            if (light >= 0)
            {
                if (lights != null) lights.Release(light);
                litLights = Mathf.Max(0, litLights - 1);
                light = -1;
            }
        }

        void BuildSparks()
        {
            sparkRoot = new GameObject("chispas").transform;
            sparkRoot.SetParent(transform, false);
            sparkRoot.localPosition = end;
            sparkRoot.gameObject.layer = gameObject.layer;
            if (sparkMaterial == null) sparkMaterial = Resources.Load<Material>("Chispa");

            sparks = BuildSystem(sparkRoot.gameObject, MaxSparks, 110f, ParticleSystemSimulationSpace.World);
            var main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.06f, .26f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(.15f, .65f);
            main.startSize = new ParticleSystem.MinMaxCurve(.0014f, .0034f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .93f, .7f), new Color(1f, .62f, .2f));
            main.gravityModifier = .35f;
            var shape = sparks.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 40f;
            shape.radius = .001f;
            var fade = sparks.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, .55f, .25f), 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, .5f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 2.5f;
            renderer.velocityScale = .022f;

            var core = new GameObject("brasa");
            core.transform.SetParent(sparkRoot, false);
            core.layer = gameObject.layer;
            ember = BuildSystem(core, MaxEmbers, 40f, ParticleSystemSimulationSpace.Local);
            main = ember.main;
            main.startLifetime = .08f;
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(.01f, .017f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, .75f, .4f), new Color(1f, .4f, .12f));
        }

        static ParticleSystem BuildSystem(GameObject go, int max, float rate, ParticleSystemSimulationSpace space)
        {
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = max;
            main.simulationSpace = space;
            var emission = system.emission;
            emission.rateOverTime = rate;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = sparkMaterial;
            renderer.enabled = sparkMaterial != null;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.minParticleSize = .0015f;
            return system;
        }
    }
}
