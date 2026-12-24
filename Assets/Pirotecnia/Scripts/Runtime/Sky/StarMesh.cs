using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace Pirotecnia
{
    /// <summary>
    /// Malla compartida de un estallido. Cada vértice describe de qué estrella es y qué parte dibuja;
    /// las posiciones las calcula Star.shader.
    /// POSITION dirección (su largo escala la velocidad), UV0 azar de la estrella,
    /// UV1 (u o momento de emisión, x, y, tipo), UV2 (azar de la chispa, hija o número de destello),
    /// UV3 (usa colorB, apertura del destello).
    /// </summary>
    public static class StarMesh
    {
        public const int MaxVertices = 5000;
        public const int LodCount = 3;
        public const int PalmArms = 14;
        // Alturas de los brazos: ni los vecinos ni los que quedan espejados desde el costado coinciden.
        static readonly float[] PalmHeights = { .78f, .2f, .55f, -.08f, .7f, .36f, .06f, .86f, .3f, .62f, -.02f, .48f, .12f, .4f };
        public const float KindHead = 0f, KindTrail = 1f, KindSpark = 2f, KindCrackle = 3f, KindFlash = 4f;

        struct Recipe
        {
            public int children, segments, sparks, crackles, looseCrackles;
            public bool flash;
        }

        static readonly Dictionary<(StarPattern, int, int), Mesh> cache = new Dictionary<(StarPattern, int, int), Mesh>();

        static Recipe RecipeFor(StarPattern p)
        {
            var r = new Recipe { children = 1, flash = true };
            switch (p)
            {
                case StarPattern.Peony: r.segments = 3; break;
                case StarPattern.Chrysanthemum: r.segments = 7; r.sparks = 5; break;
                case StarPattern.Willow: r.segments = 10; r.sparks = 9; break;
                case StarPattern.Palm: r.segments = 10; r.sparks = 22; break;
                case StarPattern.Crossette: r.segments = 5; r.children = 4; break;
                case StarPattern.Crackle: r.segments = 3; r.crackles = 6; break;
                case StarPattern.Strobe: r.segments = 0; break;
                case StarPattern.Ring: r.segments = 4; break;
                case StarPattern.Pearl: r.segments = 8; r.sparks = 40; r.flash = false; break;
                case StarPattern.Comet: r.segments = 10; r.sparks = 700; r.looseCrackles = 130; r.flash = false; break;
                case StarPattern.Spinner: r.segments = 12; r.sparks = 320; r.flash = false; break;
                case StarPattern.Horsetail: r.segments = 10; r.sparks = 16; break;
                case StarPattern.Salute: r.segments = 4; r.sparks = 1; break;
            }
            return r;
        }

        /// <param name="lod">0 entera; cada nivel baja a la mitad estrellas y chispas.</param>
        /// <param name="crackling">los portadores sólo llevan destellos sueltos si se piden.</param>
        public static Mesh Get(StarPattern pattern, int stars, int lod = 0, bool crackling = false)
        {
            var key = (pattern, stars, lod * 2 + (crackling ? 1 : 0));
            if (cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            mesh = Build(pattern, stars, lod, crackling);
            cache[key] = mesh;
            return mesh;
        }

        static Mesh Build(StarPattern pattern, int stars, int lod, bool crackling)
        {
            var recipe = RecipeFor(pattern);
            bool carrier = EffectDef.IsCarrierPattern(pattern);
            int div = 1 << lod;
            stars = Mathf.Max(1, stars);
            if (carrier) recipe.sparks /= div;
            else if (lod > 0) recipe.sparks = (recipe.sparks + 1) / 2;
            int loose = carrier && crackling ? recipe.looseCrackles / div : 0;
            // La palmera no pierde brazos al bajar detalle.
            if (!carrier && lod > 0) stars = Mathf.Max(pattern == StarPattern.Palm ? PalmArms : 1, stars / div);
            if (lod > 1 && recipe.segments > 2) recipe.segments /= 2;

            int trail = recipe.segments > 0 ? 2 * (recipe.segments + 1) : 0;
            int perStar = recipe.children * (4 + trail) + recipe.sparks * 4 + recipe.crackles * 4;
            int fixedVerts = (recipe.flash ? 4 : 0) + loose * 4;
            stars = Mathf.Min(stars, (MaxVertices - fixedVerts) / perStar);

            var rng = new Random(1234 + (int)pattern * 97 + stars);
            var b = new Builder();
            for (int i = 0; i < stars; i++)
            {
                Vector3 dir = Direction(pattern, i, stars, rng, out float colorFlag);
                var rand = new Vector4(F(rng), F(rng), F(rng), F(rng));
                if (pattern == StarPattern.Spinner) rand.z = i / (float)stars;
                for (int c = 0; c < recipe.children; c++)
                {
                    b.Quad(dir, rand, 0f, KindHead, new Vector4(F(rng), F(rng), F(rng), c), colorFlag);
                    if (trail > 0) b.Ribbon(dir, rand, recipe.segments, new Vector4(F(rng), F(rng), F(rng), c), colorFlag);
                }
                for (int s = 0; s < recipe.sparks; s++)
                    b.Quad(dir, rand, (s + F(rng)) / recipe.sparks, KindSpark, new Vector4(F(rng), F(rng), F(rng), F(rng)), colorFlag);
                for (int j = 0; j < recipe.crackles; j++)
                    b.Quad(dir, rand, F(rng), KindCrackle, new Vector4(F(rng), F(rng), F(rng), j), colorFlag);
            }
            for (int j = 0; j < loose; j++)
                b.Quad(Vector3.zero, new Vector4(F(rng), F(rng), F(rng), 0f), F(rng), KindCrackle,
                    new Vector4(F(rng), F(rng), F(rng), -1f), 0f, 1f);
            if (recipe.flash) b.Quad(Vector3.zero, Vector4.zero, 0f, KindFlash, Vector4.zero, 0f);
            return b.Build($"Estrellas {pattern} {stars} lod{lod}");
        }

        static Vector3 Direction(StarPattern pattern, int i, int n, Random rng, out float colorFlag)
        {
            colorFlag = 0f;
            switch (pattern)
            {
                case StarPattern.Pearl:
                case StarPattern.Comet:
                case StarPattern.Spinner:
                    return Vector3.zero;

                case StarPattern.Palm:
                {
                    // Brazos repartidos parejo, con algo de azar; en cada uno, unas pocas estrellas juntas en la punta.
                    int arm = i % PalmArms, k = i / PalmArms;
                    // El azar es del brazo, no de la estrella: si no, se desarma.
                    var armRng = new Random(911 + arm);
                    float az = (arm + (F(armRng) - .5f) * .35f) * Mathf.PI * 2f / PalmArms;
                    float y = PalmHeights[arm] + (F(armRng) - .5f) * .1f;
                    float h = Mathf.Sqrt(1f - y * y);
                    var axis = new Vector3(Mathf.Cos(az) * h, y, Mathf.Sin(az) * h);
                    return (axis + Jitter(rng, .012f)).normalized * (1f - .04f * (k % 4));
                }

                case StarPattern.Ring:
                {
                    int ring = n * 2 / 3;
                    if (i < ring)
                    {
                        float a = i * Mathf.PI * 2f / ring;
                        return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    }
                    colorFlag = 1f;
                    return Sphere(i - ring, n - ring, rng) * .36f;
                }

                case StarPattern.Horsetail:
                {
                    // Un penacho hacia arriba que después cae en cascada.
                    float az = i * 2.39996f;
                    float spread = Mathf.Sqrt((i + .5f) / n) * .42f;
                    return new Vector3(Mathf.Cos(az) * spread, 1f - spread * .4f, Mathf.Sin(az) * spread).normalized * (.55f + .45f * F(rng));
                }

                case StarPattern.Salute:
                    return Sphere(i, n, rng) * (.3f + .7f * F(rng));

                default:
                    return (Sphere(i, n, rng) + Jitter(rng, pattern == StarPattern.Willow ? .12f : .06f)).normalized;
            }
        }

        static Vector3 Sphere(int i, int n, Random rng)
        {
            float y = 1f - 2f * (i + .5f) / n;
            float h = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float a = i * 2.39996f;
            return new Vector3(Mathf.Cos(a) * h, y, Mathf.Sin(a) * h);
        }

        static Vector3 Jitter(Random rng, float amount) =>
            new Vector3(F(rng) - .5f, F(rng) - .5f, F(rng) - .5f) * (2f * amount);

        static float F(Random rng) => (float)rng.NextDouble();

        sealed class Builder
        {
            readonly List<Vector3> pos = new List<Vector3>(MaxVertices);
            readonly List<Vector4> uv0 = new List<Vector4>(MaxVertices), uv1 = new List<Vector4>(MaxVertices), uv2 = new List<Vector4>(MaxVertices);
            readonly List<Vector2> uv3 = new List<Vector2>(MaxVertices);
            readonly List<int> tris = new List<int>(MaxVertices * 2);

            void Vertex(Vector3 dir, Vector4 rand, float u, float x, float y, float kind, Vector4 extra, float colorFlag, float spread)
            {
                pos.Add(dir);
                uv0.Add(rand);
                uv1.Add(new Vector4(u, x, y, kind));
                uv2.Add(extra);
                uv3.Add(new Vector2(colorFlag, spread));
            }

            public void Quad(Vector3 dir, Vector4 rand, float u, float kind, Vector4 extra, float colorFlag, float spread = 0f)
            {
                int i = pos.Count;
                Vertex(dir, rand, u, -1f, -1f, kind, extra, colorFlag, spread);
                Vertex(dir, rand, u, 1f, -1f, kind, extra, colorFlag, spread);
                Vertex(dir, rand, u, 1f, 1f, kind, extra, colorFlag, spread);
                Vertex(dir, rand, u, -1f, 1f, kind, extra, colorFlag, spread);
                Triangle(i, i + 1, i + 2);
                Triangle(i, i + 2, i + 3);
            }

            public void Ribbon(Vector3 dir, Vector4 rand, int segments, Vector4 extra, float colorFlag)
            {
                int first = pos.Count;
                for (int s = 0; s <= segments; s++)
                {
                    float u = s / (float)segments;
                    Vertex(dir, rand, u, -1f, 0f, KindTrail, extra, colorFlag, 0f);
                    Vertex(dir, rand, u, 1f, 0f, KindTrail, extra, colorFlag, 0f);
                    if (s == 0) continue;
                    int i = first + (s - 1) * 2;
                    Triangle(i, i + 1, i + 3);
                    Triangle(i, i + 3, i + 2);
                }
            }

            void Triangle(int a, int b, int c)
            {
                tris.Add(a);
                tris.Add(b);
                tris.Add(c);
            }

            public Mesh Build(string name)
            {
                var mesh = new Mesh { name = name, hideFlags = HideFlags.HideAndDontSave };
                mesh.SetVertices(pos);
                mesh.SetUVs(0, uv0);
                mesh.SetUVs(1, uv1);
                mesh.SetUVs(2, uv2);
                mesh.SetUVs(3, uv3);
                mesh.SetTriangles(tris, 0, false);
                // Las posiciones reales salen del shader: límites enormes para que no se recorte.
                mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 2000f);
                return mesh;
            }
        }
    }
}
