using System.Collections.Generic;
using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Pirotecnia
{
    /// <summary>
    /// Las partículas de los artefactos. Lo que pasa de golpe (fogonazos, humo de salida, papelitos) sale de
    /// unos pocos sistemas compartidos con tope; lo continuo lo arma cada artefacto con Build.
    /// </summary>
    public static class Fx
    {
        public const int MaxFlashes = 64, MaxSparks = 400, MaxSmoke = 48, MaxPaper = 500;

        static ParticleSystem flashes, sparks, smoke, paper;
        static Material sparkMaterial, smokeMaterial, paperMaterial;
        static Mesh paperMesh;

        static readonly List<(ParticleSystem system, int max)> smokes = new List<(ParticleSystem, int)>(32);
        static float smokeScale = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnLoad()
        {
            smokes.Clear();
            smokeScale = 1f;
        }

        /// <summary>Fracción del humo de los artefactos; la baja el cuidado de rendimiento.</summary>
        public static float SmokeScale
        {
            get => smokeScale;
            set
            {
                smokeScale = value;
                for (int i = smokes.Count - 1; i >= 0; i--)
                {
                    if (smokes[i].system == null) smokes.RemoveAt(i);
                    else Limit(smokes[i].system, smokes[i].max);
                }
            }
        }

        static void Limit(ParticleSystem system, int max)
        {
            var main = system.main;
            main.maxParticles = Mathf.Max(1, Mathf.RoundToInt(max * smokeScale));
        }

        /// <summary>Arma los sistemas compartidos antes de que hagan falta.</summary>
        public static void Prewarm() => Setup();

        public static Material Spark => sparkMaterial != null ? sparkMaterial : sparkMaterial = Resources.Load<Material>("Chispa");
        public static Material Smoke => smokeMaterial != null ? smokeMaterial : smokeMaterial = Resources.Load<Material>("HumoParticulas");

        /// <summary>Un sistema quieto, sin emisión ni forma: cada uno lo completa.</summary>
        public static ParticleSystem Build(Transform parent, string name, Material material, int max,
            ParticleSystemSimulationSpace space = ParticleSystemSimulationSpace.World)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            if (parent != null) go.layer = parent.gameObject.layer;
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = true;
            main.maxParticles = max;
            main.simulationSpace = space;
            // La escala del objeto no tiene que estirar las partículas.
            main.scalingMode = ParticleSystemScalingMode.Shape;
            var emission = system.emission;
            emission.rateOverTime = 0f;
            var shape = system.shape;
            shape.enabled = false;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.enabled = material != null;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 3f;
            return system;
        }

        public static void Cone(ParticleSystem system, float angle, float radius)
        {
            var shape = system.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = angle;
            shape.radius = radius;
        }

        /// <summary>Se apaga en la última parte de la vida.</summary>
        public static void FadeOut(ParticleSystem system, Color end, float from = .5f)
        {
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(end, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, from), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
        }

        public static void Stretch(ParticleSystem system, float length, float velocity)
        {
            var renderer = system.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = length;
            renderer.velocityScale = velocity;
        }

        /// <summary>Humo: pocas nubes grandes y suaves que suben y se abren.</summary>
        public static ParticleSystem BuildSmoke(Transform parent, int max, float life, float size, float alpha, float rise)
        {
            var system = Build(parent, "humo", Smoke, max);
            var main = system.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * .7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(rise * .5f, rise);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .6f, size);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
            main.startColor = new Color(1f, 1f, 1f, alpha);
            main.gravityModifier = -.015f;
            Cone(system, 18f, .02f);
            var grow = system.sizeOverLifetime;
            grow.enabled = true;
            grow.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, .35f, 1f, 1.7f));
            var limit = system.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.drag = 1.2f;
            var fade = system.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, .12f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            smokes.Add((system, max));
            Limit(system, max);
            return system;
        }

        /// <summary>
        /// Un estampido a la vista. size 1 es un petardo; paperColor con papers &gt; 0 tira papelitos.
        /// </summary>
        public static void Bang(Vector3 pos, float size, Color paperColor, int papers)
        {
            // Todo lo que pasa por acá es un estallido: crece con la intensidad.
            size *= ExplosiveIntensity.Visual(Explosives.Factor);
            Setup();
            var e = new ParticleSystem.EmitParams
            {
                position = pos + Vector3.up * .03f, startColor = new Color(1f, .82f, .55f), startSize = .45f * size,
                startLifetime = .09f, velocity = Vector3.zero
            };
            flashes.Emit(e, 1);
            e.startSize = .15f * size;
            e.startColor = Color.white;
            flashes.Emit(e, 1);
            int count = Mathf.Clamp(Mathf.RoundToInt(18f * size), 6, 90);
            for (int i = 0; i < count; i++)
            {
                e.position = pos;
                e.velocity = Random.onUnitSphere * (Random.Range(2f, 7f) * Mathf.Sqrt(size));
                e.velocity = new Vector3(e.velocity.x, Mathf.Abs(e.velocity.y), e.velocity.z);
                e.startColor = Color.Lerp(new Color(1f, .9f, .6f), new Color(1f, .45f, .1f), Random.value);
                e.startSize = Random.Range(.008f, .018f);
                e.startLifetime = Random.Range(.08f, .3f);
                sparks.Emit(e, 1);
            }
            Puff(pos + Vector3.up * .08f, Vector3.up * .25f, .35f * size, .4f, size > 1.5f ? 4 : 2);
            e.startColor = paperColor;
            for (int i = 0; i < papers; i++)
            {
                e.position = pos + Random.insideUnitSphere * .02f;
                var v = Random.onUnitSphere * Random.Range(.8f, 3.5f);
                v.y = Mathf.Abs(v.y) + .5f;
                e.velocity = v;
                e.startSize = Random.Range(.008f, .022f);
                e.startLifetime = Random.Range(7f, 11f);
                e.rotation3D = new Vector3(Random.Range(0f, 360f), Random.Range(0f, 360f), Random.Range(0f, 360f));
                paper.Emit(e, 1);
            }
        }

        /// <summary>El fogonazo y el humo que salen de la boca de un tubo.</summary>
        public static void Muzzle(Vector3 pos, Vector3 dir, float size)
        {
            Setup();
            var e = new ParticleSystem.EmitParams
            {
                position = pos + dir * .03f, startColor = new Color(1f, .7f, .35f), startSize = .16f * size,
                startLifetime = .1f, velocity = Vector3.zero
            };
            flashes.Emit(e, 1);
            int count = Mathf.RoundToInt(10f * size);
            for (int i = 0; i < count; i++)
            {
                e.position = pos;
                e.velocity = dir * Random.Range(1.5f, 5f) + Random.insideUnitSphere * .8f;
                e.startColor = Color.Lerp(new Color(1f, .9f, .6f), new Color(1f, .45f, .1f), Random.value);
                e.startSize = Random.Range(.006f, .014f);
                e.startLifetime = Random.Range(.1f, .4f);
                sparks.Emit(e, 1);
            }
            Puff(pos + dir * .05f, dir * .5f, .22f * size, .3f, 2);
        }

        public static void Puff(Vector3 pos, Vector3 velocity, float size, float alpha, int count)
        {
            Setup();
            count = Mathf.Max(1, Mathf.RoundToInt(count * smokeScale));
            var e = new ParticleSystem.EmitParams { startColor = new Color(1f, 1f, 1f, alpha) };
            for (int i = 0; i < count; i++)
            {
                e.position = pos + Random.insideUnitSphere * (size * .2f);
                e.velocity = velocity * Random.Range(.4f, 1.2f) + Random.insideUnitSphere * (size * .25f);
                e.startSize = size * Random.Range(.8f, 1.2f);
                e.startLifetime = Random.Range(2.5f, 4.5f);
                e.rotation = Random.Range(0f, 360f);
                smoke.Emit(e, 1);
            }
        }

        /// <summary>Borra lo que está en el aire (reinicio y tests).</summary>
        public static void Clear()
        {
            if (flashes != null) flashes.Clear();
            if (sparks != null) sparks.Clear();
            if (smoke != null) smoke.Clear();
            if (paper != null) paper.Clear();
        }

        static void Setup()
        {
            if (flashes != null) return;
            var root = new GameObject("efectos").transform;
            if (Application.isPlaying) Object.DontDestroyOnLoad(root.gameObject);

            flashes = Build(root, "fogonazos", Spark, MaxFlashes);
            FadeOut(flashes, new Color(1f, .5f, .2f), .2f);

            sparks = Build(root, "chispas", Spark, MaxSparks);
            var main = sparks.main;
            main.gravityModifier = .8f;
            FadeOut(sparks, new Color(1f, .5f, .2f));
            Stretch(sparks, 2f, .02f);

            smoke = BuildSmoke(root, MaxSmoke, 4f, 1f, .4f, 0f);

            if (paperMaterial == null) paperMaterial = Resources.Load<Material>("Papel");
            paper = Build(root, "papelitos", paperMaterial, MaxPaper);
            main = paper.main;
            main.gravityModifier = 1f;
            main.startRotation3D = true;
            var limit = paper.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.drag = 2.5f;
            limit.multiplyDragByParticleSize = false;
            var spin = paper.rotationOverLifetime;
            spin.enabled = true;
            spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-4f, 4f);
            spin.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var floor = new GameObject("piso").transform;
            floor.SetParent(root, false);
            floor.position = new Vector3(0f, .004f, 0f);
            var collision = paper.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.Planes;
            collision.SetPlane(0, floor);
            collision.bounce = 0f;
            collision.dampen = 1f;
            collision.radiusScale = .1f;
            var renderer = paper.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Mesh;
            renderer.mesh = PaperMesh();
            renderer.alignment = ParticleSystemRenderSpace.World;
            renderer.enableGPUInstancing = false;

            flashes.Play();
            sparks.Play();
            smoke.Play();
            paper.Play();
        }

        /// <summary>Un papelito de dos caras.</summary>
        static Mesh PaperMesh()
        {
            if (paperMesh != null) return paperMesh;
            var v = new[]
            {
                new Vector3(-.5f, 0f, -.35f), new Vector3(-.5f, 0f, .35f), new Vector3(.5f, 0f, .35f), new Vector3(.5f, 0f, -.35f)
            };
            paperMesh = new Mesh { name = "papelito", hideFlags = HideFlags.HideAndDontSave };
            paperMesh.vertices = new[] { v[0], v[1], v[2], v[3], v[0], v[1], v[2], v[3] };
            paperMesh.normals = new[]
            {
                Vector3.up, Vector3.up, Vector3.up, Vector3.up, Vector3.down, Vector3.down, Vector3.down, Vector3.down
            };
            var white = Color.white;
            paperMesh.colors = new[] { white, white, white, white, white, white, white, white };
            // El píxel blanco del atlas.
            var uv = new Vector2[8];
            for (int i = 0; i < 8; i++) uv[i] = new Vector2(.06f, .06f);
            paperMesh.uv = uv;
            paperMesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 4, 6, 5, 4, 7, 6 };
            return paperMesh;
        }
    }
}
