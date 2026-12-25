using System.Collections.Generic;
using System.IO;
using Pirotecnia;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace Pirotecnia.EditorTools
{
    /// <summary>
    /// La cuadra: calzada, veredas, doce casas, postes, faroles, álamos, muebles y el auto. La calle corre a lo
    /// largo de X; el jugador está en la vereda sur (z negativa) mirando al norte. Las mallas van combinadas por
    /// material. Todo sale de azar con semilla fija: correrlo de nuevo da lo mismo.
    /// </summary>
    public static partial class StreetBuilder
    {
        public const string MeshesFolder = "Assets/Pirotecnia/Meshes/Mundo";
        public const string MaterialsFolder = "Assets/Pirotecnia/Materials";

        public const float RoadHalf = 4.5f, RoadDrop = .1f, FacadeZ = 8.8f, TableHeight = .8f;
        public static readonly Vector3 PlayerSpot = new Vector3(0f, 0f, -6.6f), TableSpot = new Vector3(0f, 0f, -5.6f),
            FamilyTable = new Vector3(-4.6f, 0f, -7.25f), CarSpot = new Vector3(5.6f, -RoadDrop, -3.45f),
            ClockSpot = new Vector3(-7.1f, 2.2f, FacadeZ - .09f);

        public static readonly Vector3[] HookSpots =
            { new Vector3(-2.45f, 1.7f, -4.95f), new Vector3(4.6f, 1.52f, -5.05f), new Vector3(1.7f, 1.55f, -8.52f) };

        static readonly float[] LampX = { -8.5f, 16f, -38f, 9f, -22f, 36f };
        static readonly float[] LampSide = { 1f, 1f, 1f, -1f, -1f, -1f };

        public sealed class Result
        {
            public Lamps lamps;
            public Renderer[] twinkle;
            public Renderer hazards;
            public readonly List<Rect> blocked = new List<Rect>();
            public Transform car;
            public Material world, glow;
        }

        static MeshKit solid, glow, lightsA, lightsB;
        static Random rng;

        static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f).linear;
        static Color C(int hex, float k)
        {
            var c = C(hex) * k;
            c.a = 1f;
            return c;
        }
        static float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Material Material(string name, float emission, Color ambient)
        {
            var path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Pirotecnia/World"));
                AssetDatabase.CreateAsset(material, path);
            }
            material.SetFloat("_Emission", emission);
            material.SetColor("_Ambient", ambient);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        public static MeshRenderer Renderer(Transform parent, string name, Mesh mesh, Material material, bool isStatic = true)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            if (isStatic) GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
            return r;
        }

        static Mesh Save(MeshKit kit, string name) => kit.Save($"{MeshesFolder}/{name}.asset");

        public static Result Build(Transform root)
        {
            Directory.CreateDirectory(MeshesFolder);
            AssetDatabase.Refresh();
            rng = new Random(1987);
            var night = new Color(.17f, .22f, .38f);
            var result = new Result
            {
                world = Material("Mundo", 0f, night),
                glow = Material("Brillo", 1f, night)
            };
            var lights = Material("Luces", 1.8f, night);
            var objects = AssetDatabase.LoadAssetAtPath<Material>("Assets/Pirotecnia/Materials/Objetos.mat");

            var world = new GameObject("calle").transform;
            world.SetParent(root, false);
            glow = new MeshKit();
            lightsA = new MeshKit();
            lightsB = new MeshKit();

            solid = new MeshKit();
            Ground();
            Renderer(world, "suelo", Save(solid, "suelo"), result.world);

            solid = new MeshKit();
            Houses(1f, result);
            Renderer(world, "casas norte", Save(solid, "casas_norte"), result.world);
            solid = new MeshKit();
            Houses(-1f, result);
            Renderer(world, "casas sur", Save(solid, "casas_sur"), result.world);

            solid = new MeshKit();
            Poles(result);
            Banner();
            Tree(result);
            Hooks(result);
            Renderer(world, "postes", Save(solid, "postes"), result.world);

            solid = new MeshKit();
            PyroTable(result);
            Furniture(result);
            Renderer(world, "muebles", Save(solid, "muebles"), result.world);

            var labelled = new MeshKit();
            Feast(labelled);
            Renderer(world, "mesa familiar", Save(labelled, "mesa_familiar"), objects);

            solid = new MeshKit();
            Backdrop();
            Renderer(world, "fondo", Save(solid, "fondo"), result.world);

            Car(world, result);

            Renderer(world, "brillos", Save(glow, "brillos"), result.glow);
            result.twinkle = new Renderer[]
            {
                Renderer(world, "luces a", Save(lightsA, "luces_a"), lights, false),
                Renderer(world, "luces b", Save(lightsB, "luces_b"), lights, false)
            };

            result.lamps = BuildLamps(world);
            Colliders(world);
            return result;
        }

        // --- Suelo ---

        static float Noise(float x, float z, float scale) => Mathf.PerlinNoise(x * scale + 31.7f, z * scale + 12.3f);

        static void Flat(float x0, float x1, float z0, float z1, float y, float cell, System.Func<Vector3, Color> paint) =>
            solid.Quad(V(x0, y, z0), V(x0, y, z1), V(x1, y, z1), V(x1, y, z0), Color.white, cell, paint);

        static void Ground()
        {
            // Campo alrededor, hasta perderse.
            Flat(-170f, 170f, -130f, -RoadHalf, -.13f, 12f, p => C(0x3a3527, .5f + .25f * Noise(p.x, p.z, .07f)));
            Flat(-170f, 170f, RoadHalf, 150f, -.13f, 12f, p => C(0x3a3527, .5f + .25f * Noise(p.x, p.z, .07f)));
            // Calzada: asfalto gastado con parches y ripio en los bordes.
            Flat(-50f, 50f, -RoadHalf, RoadHalf, -RoadDrop, .9f, p =>
            {
                var c = C(0x4a4844, .75f + .4f * Noise(p.x, p.z, .55f));
                if (Noise(p.x, p.z, .16f) > .66f) c *= .72f;
                if (Mathf.Abs(p.z) > RoadHalf - .9f) c = Color.Lerp(c, C(0x8a785c), .3f + .5f * Noise(p.x, p.z, 1.3f));
                c.a = 1f;
                return c;
            });
            // La calle sigue hacia los costados, a oscuras.
            foreach (var side in new[] { -1f, 1f })
                Flat(side < 0 ? -120f : 50f, side < 0 ? -50f : 120f, -RoadHalf, RoadHalf, -RoadDrop, 6f, p => C(0x3f3d39, .7f));

            // Veredas de tierra y pasto.
            foreach (var side in new[] { -1f, 1f })
            {
                float a = side * RoadHalf, b = side * 10.9f;
                Flat(-50f, 50f, Mathf.Min(a, b), Mathf.Max(a, b), 0f, .55f, p =>
                {
                    float grass = Mathf.SmoothStep(0f, 1f, (Noise(p.x, p.z, .42f) - .42f) * 5f);
                    var dirt = C(0x9a8160, .72f + .45f * Noise(p.x, p.z, 1.9f));
                    var green = C(0x5c7a34, .65f + .7f * Noise(p.z, p.x, 2.3f));
                    var c = Color.Lerp(dirt, green, grass);
                    c.a = 1f;
                    return c;
                });
                // Cordón.
                for (float x = -50f; x < 50f; x += 1f)
                {
                    var concrete = C(0x9c988c, R(.8f, 1.05f));
                    solid.Box(V(x + .5f, -.045f, side * (RoadHalf + .06f)), V(.985f, .13f, .16f), concrete);
                }
                // Matas de pasto.
                for (int i = 0; i < 520; i++)
                {
                    float x = i < 200 ? R(-12f, 12f) : R(-49f, 49f), z = side * R(RoadHalf + .25f, 8.5f);
                    if (Noise(x, z, .42f) < .47f) continue;
                    var tip = C(0x7d9a45, R(.7f, 1.1f));
                    var low = C(0x3f5524);
                    for (int k = 0; k < 3; k++)
                    {
                        float dx = R(-.05f, .05f), dz = R(-.05f, .05f), h = R(.04f, .09f);
                        var basePoint = V(x + dx, 0f, z + dz);
                        var top = basePoint + V(R(-.03f, .03f), h, R(-.03f, .03f));
                        solid.Triangle(basePoint + V(-.012f, 0f, 0f), top, basePoint + V(.012f, 0f, 0f), k == 0 ? low : tip);
                        solid.Triangle(basePoint + V(.012f, 0f, 0f), top, basePoint + V(-.012f, 0f, 0f), tip);
                    }
                }
                // Piedritas.
                for (int i = 0; i < 260; i++)
                {
                    float x = R(-14f, 14f), z = side * R(3.4f, 5.4f);
                    float y = Mathf.Abs(z) < RoadHalf ? -RoadDrop : 0f;
                    var at = V(x, y, z);
                    float s = R(.01f, .022f);
                    var c = C(0x6e6456, R(.6f, 1f));
                    solid.Triangle(at + V(-s, 0f, -s), at + V(0f, s * .45f, 0f), at + V(s, 0f, -s), c);
                    solid.Triangle(at + V(s, 0f, -s), at + V(0f, s * .45f, 0f), at + V(0f, 0f, s), c);
                    solid.Triangle(at + V(0f, 0f, s), at + V(0f, s * .45f, 0f), at + V(-s, 0f, -s), c);
                }
            }
        }

        // --- Casas ---

        enum Wall { Plaster, Brick, Sheet }

        struct House
        {
            public float x, width, body, height, setback;
            public Wall wall;
            public int color;
            public bool gabled, tank, lights, lit, kiosk;
        }

        static House H(float x, float width, float body, float height, Wall wall, int color, float setback = 0f, bool gabled = false,
            bool tank = false, bool lights = false, bool lit = true) => new House
        {
            x = x, width = width, body = body, height = height, wall = wall, color = color, setback = setback,
            gabled = gabled, tank = tank, lights = lights, lit = lit
        };

        static void Houses(float side, Result result)
        {
            var houses = side > 0
                ? new[]
                {
                    H(-41f, 18f, 11f, 3.1f, Wall.Plaster, 0xd9c08f, tank: true),
                    H(-24f, 16f, 10.5f, 2.8f, Wall.Sheet, 0x6f8f96, gabled: true),
                    H(-8.5f, 15f, 11f, 3.3f, Wall.Plaster, 0xcf9a86, lights: true),
                    H(7f, 16f, 10f, 3f, Wall.Brick, 0xa85a3c, 1.6f, true, lights: true),
                    H(24f, 18f, 12f, 3.4f, Wall.Plaster, 0xbfc7a2, tank: true),
                    H(41.5f, 17f, 11f, 2.9f, Wall.Brick, 0x98553c, 1.6f, lit: false)
                }
                : new[]
                {
                    H(-42f, 16f, 11f, 2.9f, Wall.Brick, 0x9c5a40, lit: false),
                    H(-25.5f, 17f, 11.5f, 3.2f, Wall.Plaster, 0xb9c4cc, 1.6f),
                    H(-9f, 16f, 11f, 3f, Wall.Plaster, 0xe0d3b4, tank: true, lights: true),
                    H(7.5f, 17f, 11f, 3.1f, Wall.Plaster, 0xd2a25c, lights: true),
                    H(24.5f, 17f, 10f, 2.8f, Wall.Sheet, 0x8a8f86, gabled: true),
                    H(41.5f, 17f, 11.5f, 3.2f, Wall.Plaster, 0xc48d8d, 1.6f, tank: true)
                };

            foreach (var h in houses)
            {
                var rotation = side > 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f);
                var place = Matrix4x4.TRS(V(h.x, 0f, side * (FacadeZ + h.setback)), rotation, Vector3.one);
                solid.Xform = glow.Xform = lightsA.Xform = lightsB.Xform = place;
                var house = h;
                house.kiosk = side > 0 && h.x > -10f && h.x < 0f;
                BuildHouse(house);
                if (house.kiosk) Kiosk(house, place);
            }
            solid.Xform = glow.Xform = lightsA.Xform = lightsB.Xform = Matrix4x4.identity;
        }

        /// <summary>Rectángulo pegado a un frente (mira a −Z local).</summary>
        static void Panel(MeshKit kit, float x0, float x1, float y0, float y1, float z, Color color, float cell = 0f) =>
            kit.Quad(V(x0, y0, z), V(x0, y1, z), V(x1, y1, z), V(x1, y0, z), color, cell);

        static void BuildHouse(House h)
        {
            float half = h.body * .5f, top = h.height;
            var wall = C(h.color);
            // El cuerpo va corrido a un lado del lote; en el resto, tapial y portón.
            float shift = -(h.width - h.body) * .5f;
            float left = shift - half, right = shift + half;

            switch (h.wall)
            {
                case Wall.Plaster:
                    solid.Quad(V(left, 0f, 0f), V(left, top, 0f), V(right, top, 0f), V(right, 0f, 0f), wall, 1f,
                        p => wall * (.93f + .14f * Noise(p.x, p.y, 1.7f)));
                    break;
                case Wall.Brick:
                    Panel(solid, left, right, 0f, top, 0f, C(0x8d8578), 1f);
                    int row = 0;
                    for (float y = .02f; y < top - .1f; y += .17f, row++)
                        for (float x = left + (row % 2 == 0 ? 0f : -.24f); x < right; x += .48f)
                            Panel(solid, Mathf.Max(left, x + .015f), Mathf.Min(right, x + .48f), y, y + .15f, -.006f,
                                C(h.color, R(.75f, 1.15f)));
                    break;
                case Wall.Sheet:
                    for (float x = left; x < right - .01f; x += .14f)
                    {
                        float x1 = Mathf.Min(right, x + .07f), x2 = Mathf.Min(right, x + .14f);
                        solid.Quad(V(x, 0f, 0f), V(x, top, 0f), V(x1, top, -.03f), V(x1, 0f, -.03f), wall * 1.08f, 1.6f);
                        solid.Quad(V(x1, 0f, -.03f), V(x1, top, -.03f), V(x2, top, 0f), V(x2, 0f, 0f), wall * .8f, 1.6f);
                    }
                    break;
            }
            // Costados.
            solid.Quad(V(left, 0f, 6f), V(left, top, 6f), V(left, top, 0f), V(left, 0f, 0f), wall * .85f, 1.5f);
            solid.Quad(V(right, 0f, 0f), V(right, top, 0f), V(right, top, 6f), V(right, 0f, 6f), wall * .85f, 1.5f);
            // Zócalo.
            Panel(solid, left, right, 0f, .45f, -.04f, wall * .55f, 1f);

            if (h.gabled)
            {
                var sheet = C(0x7c8388);
                float ridge = top + 1.15f;
                for (float x = left - .2f; x < right + .19f; x += .3f)
                {
                    float x1 = Mathf.Min(x + .3f, right + .2f);
                    var shade = sheet * (((int)((x - left) / .3f)) % 2 == 0 ? 1f : .78f);
                    shade.a = 1f;
                    solid.Quad(V(x, top - .05f, -.35f), V(x, ridge, 3f), V(x1, ridge, 3f), V(x1, top - .05f, -.35f), shade);
                    solid.Quad(V(x, ridge, 3f), V(x, top - .05f, 6.3f), V(x1, top - .05f, 6.3f), V(x1, ridge, 3f), shade * .8f);
                }
                solid.Triangle(V(left, top, 0f), V(left, ridge, 3f), V(left, top, 6f), wall * .8f);
                solid.Triangle(V(left, top, 6f), V(left, ridge, 3f), V(left, top, 0f), wall * .8f);
                solid.Triangle(V(right, top, 0f), V(right, ridge, 3f), V(right, top, 6f), wall * .8f);
                solid.Triangle(V(right, top, 6f), V(right, ridge, 3f), V(right, top, 0f), wall * .8f);
                solid.Box(V(shift, top - .08f, -.36f), V(h.body + .45f, .07f, .05f), C(0x5b5f62));
            }
            else
            {
                // Losa con cornisa.
                solid.Box(V(shift, top + .1f, -.02f), V(h.body + .14f, .2f, .2f), wall * 1.12f);
                solid.Quad(V(left, top, .08f), V(left, top, 6f), V(right, top, 6f), V(right, top, .08f), C(0x55504a), 2f);
                Panel(solid, left, right, top, top + .02f, .08f, wall);
            }

            if (h.tank) Tank(V(right - 1.3f, top, 2.2f));
            // Antena de televisión.
            var antenna = V(left + .8f, top + (h.gabled ? .6f : 0f), 2.4f);
            solid.Box(antenna + V(0f, .8f, 0f), V(.03f, 1.6f, .03f), C(0x6a6e72));
            for (int i = 0; i < 4; i++) solid.Box(antenna + V(0f, 1.15f + i * .14f, 0f), V(.55f - i * .08f, .018f, .018f), C(0x6a6e72));

            // Puerta y ventanas.
            float door = shift + half * .12f;
            var wood = C(h.wall == Wall.Sheet ? 0x3f6b58 : 0x6b4428);
            Panel(solid, door - .57f, door + .57f, 0f, 2.22f, -.05f, C(0xd8d0bc));
            Panel(solid, door - .47f, door + .47f, 0f, 2.12f, -.06f, wood);
            for (int i = 0; i < 2; i++) Panel(solid, door - .33f, door + .33f, .3f + i * .85f, .95f + i * .85f, -.066f, wood * .75f);
            solid.Box(V(door + .33f, 1.05f, -.09f), V(.05f, .05f, .05f), C(0xc9a640));
            glow.Ellipsoid(V(door, 2.45f, -.1f), V(.07f, .09f, .07f), 8, 5, C(0xffdc9a));
            // Caminito de baldosas hasta el cordón.
            float walkLength = 4.15f + h.setback;
            for (float z = 0f; z < walkLength - .2f; z += .45f)
                for (int i = -1; i <= 0; i++)
                    solid.Quad(V(door + i * .45f + .01f, .006f, -z - .45f), V(door + i * .45f + .01f, .006f, -z - .01f),
                        V(door + i * .45f + .44f, .006f, -z - .01f), V(door + i * .45f + .44f, .006f, -z - .45f),
                        C(0x8f877c, R(.75f, 1.05f)));

            Window(shift - half * .56f, h.lit, h);
            if (!h.kiosk) Window(shift + half * .62f, h.lit && rng.NextDouble() < .45, h);

            // Tapial y portón en el resto del lote (a la altura de la línea municipal).
            float from = right, to = h.width * .5f, front = -h.setback;
            var tapia = C(h.wall == Wall.Brick ? 0xb8ae9a : 0xc9bfa6, R(.8f, 1f));
            float gate = from + 2.4f;
            solid.Quad(V(gate, 0f, front), V(gate, 1.95f, front), V(to, 1.95f, front), V(to, 0f, front), tapia, .9f);
            solid.Box(V((gate + to) * .5f, 2f, front + .03f), V(to - gate, .09f, .2f), tapia * .8f);
            Bars(from + .05f, gate - .05f, .05f, 1.75f, front, .13f, C(0x23262b));
            solid.Box(V(from, .95f, front), V(.2f, 1.9f, .22f), tapia);
            // Fondo del pasillo, para que no se vea el vacío.
            Panel(solid, from, gate, 0f, 2.2f, 5.5f, C(0x2c281f));

            if (h.setback > 0f)
            {
                // Jardín con verja baja.
                solid.Box(V((left + right) * .5f, .18f, front), V(h.body, .36f, .14f), wall * .75f);
                Bars(left, door - .6f, .36f, 1.25f, front, .16f, C(0x2a2d33));
                Bars(door + .6f, right, .36f, 1.25f, front, .16f, C(0x2a2d33));
                for (int i = 0; i < 7; i++)
                {
                    var at = V(R(left + .4f, door - .9f), .18f, R(front + .35f, -.3f));
                    solid.Ellipsoid(at, V(R(.18f, .32f), R(.16f, .34f), R(.18f, .3f)), 8, 5, C(0x3f6a30, R(.7f, 1.1f)));
                    if (i % 2 == 0) solid.Ellipsoid(at + V(.05f, .26f, -.12f), V(.05f, .05f, .05f), 6, 4, C(0xd2566a));
                }
            }

            if (h.lights)
            {
                // Luces de colores por la cornisa y colgando en guirnalda.
                float line = top - .06f;
                int n = 0;
                for (float x = left + .1f; x < right; x += .26f, n++)
                    Bulb(n, V(x, line - Mathf.Abs(Mathf.Sin((x - left) * 2.2f)) * .22f, -.12f), .035f);
                for (float y = .5f; y < line - .2f; y += .26f, n++)
                {
                    Bulb(n, V(left + .06f, y, -.06f), .03f);
                    Bulb(n + 2, V(right - .06f, y, -.06f), .03f);
                }
            }
        }

        static readonly int[] BulbColors = { 0xff3020, 0x30e050, 0x3070ff, 0xffc020, 0xff50b0 };

        static void Bulb(int n, Vector3 at, float size)
        {
            var kit = n % 2 == 0 ? lightsA : lightsB;
            var color = C(BulbColors[n % BulbColors.Length]);
            var up = at + V(0f, size * 1.3f, 0f);
            var down = at - V(0f, size * 1.3f, 0f);
            var ring = new[] { at + V(size, 0f, 0f), at + V(0f, 0f, -size), at + V(-size, 0f, 0f), at + V(0f, 0f, size) };
            for (int i = 0; i < 4; i++)
            {
                kit.Triangle(ring[i], up, ring[(i + 1) % 4], color);
                kit.Triangle(ring[(i + 1) % 4], down, ring[i], color);
            }
        }

        static void Window(float x, bool lit, House h)
        {
            const float W = 1.5f, Low = .95f, High = 2.15f;
            Panel(solid, x - W * .5f - .09f, x + W * .5f + .09f, Low - .09f, High + .09f, -.045f, C(0xded7c4));
            if (lit)
            {
                glow.Quad(V(x - W * .5f, Low, -.055f), V(x - W * .5f, High, -.055f), V(x + W * .5f, High, -.055f),
                    V(x + W * .5f, Low, -.055f), C(0x9a7440));
                // Cortinas.
                var curtain = C(rng.NextDouble() < .5 ? 0xb8673e : 0x8f9a62);
                Panel(glow, x - W * .5f, x - W * .26f, Low, High, -.058f, curtain * .7f);
                Panel(glow, x + W * .26f, x + W * .5f, Low, High, -.058f, curtain * .7f);
                Panel(glow, x - W * .5f, x + W * .5f, High - .18f, High, -.059f, curtain * .8f);
            }
            else Panel(solid, x - W * .5f, x + W * .5f, Low, High, -.055f, C(0x243044));
            solid.Box(V(x, (Low + High) * .5f, -.065f), V(.04f, High - Low, .01f), C(0xded7c4));
            solid.Box(V(x, Low - .1f, -.09f), V(W + .28f, .08f, .14f), C(0xc4bca8));
            // Rejas.
            Bars(x - W * .5f - .02f, x + W * .5f + .02f, Low - .03f, High + .03f, -.13f, .17f, C(0x1d2024));
        }

        /// <summary>Barrotes de hierro entre x0 y x1.</summary>
        static void Bars(float x0, float x1, float y0, float y1, float z, float gap, Color color)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt((x1 - x0) / gap));
            for (int i = 0; i <= n; i++)
            {
                float x = Mathf.Lerp(x0, x1, i / (float)n);
                Stick(solid, V(x, y0, z), V(x, y1, z), .011f, color);
            }
            Stick(solid, V(x0, y0 + .08f, z), V(x1, y0 + .08f, z), .014f, color);
            Stick(solid, V(x0, y1 - .08f, z), V(x1, y1 - .08f, z), .014f, color);
        }

        /// <summary>Un caño fino de tres lados.</summary>
        static void Stick(MeshKit kit, Vector3 a, Vector3 b, float radius, Color color) =>
            kit.Tube(a, b, radius, radius, 3, color, false, false);

        static void Tank(Vector3 at)
        {
            var legs = C(0x6d6a62);
            foreach (var (x, z) in new[] { (-.45f, -.45f), (.45f, -.45f), (-.45f, .45f), (.45f, .45f) })
                solid.Box(at + V(x, .45f, z), V(.09f, .9f, .09f), legs);
            solid.Box(at + V(0f, .92f, 0f), V(1.2f, .08f, 1.2f), legs);
            var tank = C(0x9aa0a0);
            solid.Tube(at + V(0f, .96f, 0f), at + V(0f, 2f, 0f), .55f, .55f, 14, tank, false, false);
            solid.Tube(at + V(0f, 2f, 0f), at + V(0f, 2.22f, 0f), .55f, .12f, 14, tank * .85f, false, true);
            solid.Tube(at + V(0f, 1.3f, 0f), at + V(0f, 1.36f, 0f), .565f, .565f, 14, tank * .7f, false, false);
        }

        /// <summary>El kiosco de enfrente, con el reloj luminoso.</summary>
        static void Kiosk(House h, Matrix4x4 place)
        {
            var local = place.inverse.MultiplyPoint3x4(ClockSpot);
            float x = local.x;
            solid.Box(V(x, 2.93f, -.12f), V(2.5f, .6f, .1f), C(0x1c3f8f));
            glow.Text("KIOSCO", V(x, 2.93f, -.175f), Vector3.right, Vector3.up, .05f, C(0xffe9a0));
            solid.Box(V(x, local.y, -.04f), V(2.5f, .72f, .06f), C(0x0a0a0c));
            // Ventanilla iluminada con la persiana a medio bajar.
            Panel(glow, x - .9f, x + .9f, 1f, 1.72f, -.08f, C(0xa88a52));
            for (float y = 1.55f; y < 1.74f; y += .06f) Panel(solid, x - .92f, x + .92f, y, y + .045f, -.14f, C(0x8c8f92));
            solid.Box(V(x, .96f, -.18f), V(2f, .07f, .24f), C(0x6b4428));
            for (int i = 0; i < 6; i++)
                glow.Tube(V(x - .7f + i * .28f, 1f, -.19f), V(x - .7f + i * .28f, 1.18f + (i % 2) * .05f, -.19f), .045f, .02f, 8,
                    C(new[] { 0x2f7a3c, 0x8a2f22, 0x2f7a3c, 0xc99a2a, 0x8a2f22, 0x2b5fa8 }[i], .55f));
        }

        // --- Postes, cables y pasacalle ---

        static void Poles(Result result)
        {
            var concrete = C(0x8d877a);
            var wire = C(0x15161a);
            foreach (var side in new[] { -1f, 1f })
            {
                var xs = new List<float> { -52f, 52f };
                for (int i = 0; i < LampX.Length; i++) if (LampSide[i] == side) xs.Add(LampX[i]);
                xs.Add(7.4f);
                if (side > 0) xs.Add(-24f);
                else xs.Add(21f);
                xs.Sort();
                float z = side * 4.85f;
                foreach (var x in xs)
                {
                    solid.Tube(V(x, 0f, z), V(x, 3f, z), .14f, .12f, 10, concrete, false, false);
                    solid.Tube(V(x, 3f, z), V(x, 6.2f, z), .12f, .085f, 10, concrete, false, true);
                    solid.Box(V(x, 5.95f, z), V(.07f, .07f, .9f), C(0x5a4a38));
                    result.blocked.Add(new Rect(x - .18f, z - .18f, .36f, .36f));
                }
                for (int i = 0; i + 1 < xs.Count; i++)
                    foreach (var (dz, y) in new[] { (-.38f, 6f), (.38f, 6f), (0f, 5.45f) })
                        Wire(V(xs[i], y, z + dz), V(xs[i + 1], y, z + dz), .35f, .009f, wire);
                // Acometidas a las casas.
                foreach (var x in xs)
                    if (Mathf.Abs(x) < 50f) Wire(V(x, 5.3f, z), V(x + 3.5f, 3.25f, side * FacadeZ), .2f, .007f, wire);
            }
            for (int i = 0; i < LampX.Length; i++)
            {
                float x = LampX[i], side = LampSide[i];
                var metal = C(0x55585c);
                Stick(solid, V(x, 5.5f, side * 4.85f), V(x, 5.72f, side * 4.2f), .035f, metal);
                Stick(solid, V(x, 5.72f, side * 4.2f), V(x, 5.6f, side * 3.6f), .035f, metal);
                solid.Tube(V(x, 5.6f, side * 3.55f), V(x, 5.44f, side * 3.55f), .07f, .24f, 12, metal, true, false);
                glow.Ellipsoid(V(x, 5.41f, side * 3.55f), V(.15f, .09f, .15f), 10, 6, C(0xffb54a));
            }
        }

        static void Wire(Vector3 a, Vector3 b, float sag, float radius, Color color)
        {
            const int Steps = 8;
            var last = a;
            for (int i = 1; i <= Steps; i++)
            {
                float k = i / (float)Steps;
                var p = Vector3.Lerp(a, b, k) + Vector3.down * (sag * 4f * k * (1f - k));
                Stick(solid, last, p, radius, color);
                last = p;
            }
        }

        static void Banner()
        {
            const float X = 7.4f;
            var cloth = C(0xf1ead8);
            float Y(float z) => 4.35f - .22f * (1f - z * z / (4.3f * 4.3f));
            for (float z = -4.3f; z < 4.29f; z += .43f)
            {
                float z1 = z + .43f;
                foreach (var face in new[] { -1f, 1f })
                {
                    var p0 = V(X + face * .004f, Y(z) - .42f, z);
                    var p1 = V(X + face * .004f, Y(z) + .42f, z);
                    var q0 = V(X + face * .004f, Y(z1) - .42f, z1);
                    var q1 = V(X + face * .004f, Y(z1) + .42f, z1);
                    if (face < 0) glow.Quad(q0, q1, p1, p0, cloth * .16f);
                    else glow.Quad(p0, p1, q1, q0, cloth * .16f);
                }
            }
            var red = C(0xc01818);
            var line = "FELICES FIESTAS";
            const float Pixel = .082f;
            // Letra por letra, siguiendo la panza de la tela.
            float width = (line.Length * 6 - 1) * Pixel;
            foreach (var face in new[] { -1f, 1f })
                for (int i = 0; i < line.Length; i++)
                {
                    float along = -width * .5f + (i * 6 + 2.5f) * Pixel;
                    float z = face * along;
                    solid.Text(line[i].ToString(), V(X + face * .012f, Y(z), z), V(0f, 0f, face), Vector3.up, Pixel, red);
                }
            foreach (var side in new[] { -1f, 1f })
                foreach (var dy in new[] { -.42f, .42f })
                    Stick(solid, V(X, Y(4.3f) + dy, side * 4.3f), V(X, 4.55f + dy * .5f, side * 4.85f), .008f, C(0x222222));
        }

        static void Tree(Result result)
        {
            var bark = C(0x5a4632);
            var at = V(-3.35f, 0f, -4.95f);
            solid.Tube(at, at + V(.04f, 1.5f, 0f), .13f, .1f, 10, bark, false, false);
            solid.Tube(at + V(.04f, 1.5f, 0f), at + V(-.1f, 2.7f, .05f), .1f, .07f, 10, bark);
            // La rama baja donde se puede colgar.
            var hook = HookSpots[0];
            solid.Tube(at + V(.05f, 1.55f, 0f), V(hook.x - .35f, 1.78f, hook.z), .06f, .035f, 8, bark);
            solid.Tube(V(hook.x - .35f, 1.78f, hook.z), V(hook.x + .18f, hook.y + .04f, hook.z), .035f, .02f, 8, bark);
            var crown = at + V(-.25f, 3.3f, 0f);
            for (int i = 0; i < 16; i++)
            {
                var offset = V(R(-.9f, .8f), R(-.5f, .6f), R(-.75f, .75f));
                solid.Ellipsoid(crown + offset, V(R(.2f, .36f), R(.15f, .26f), R(.2f, .36f)), 8, 5, C(0x2a441a, R(.6f, 1.1f)));
                Stick(solid, at + V(-.1f, 2.6f, .05f), crown + offset, .018f, bark);
            }
            // Hojas sueltas para que la copa no sea de bolas.
            for (int i = 0; i < 1300; i++)
            {
                var dir = V(R(-1f, 1f), R(-1f, 1f), R(-1f, 1f)).normalized;
                var p = crown + Vector3.Scale(dir, V(1.25f, .9f, 1.15f)) * R(.75f, 1.08f);
                var a = V(R(-.09f, .09f), R(-.05f, .05f), R(-.09f, .09f));
                var b = V(R(-.06f, .06f), R(-.09f, .09f), R(-.06f, .06f));
                var leaf = C(0x4a7030, R(.6f, 1.15f));
                solid.Triangle(p - a, p + b, p + a, leaf);
                solid.Triangle(p + a, p + b, p - a, leaf);
            }
            result.blocked.Add(new Rect(at.x - .2f, at.z - .2f, .4f, .4f));
        }

        static void Hooks(Result result)
        {
            // Alambre entre dos estacas.
            var wire = HookSpots[1];
            foreach (var x in new[] { wire.x - .75f, wire.x + .75f })
            {
                solid.Tube(V(x, 0f, wire.z), V(x, wire.y + .12f, wire.z), .04f, .035f, 8, C(0x6b5238));
                result.blocked.Add(new Rect(x - .08f, wire.z - .08f, .16f, .16f));
            }
            Stick(solid, V(wire.x - .75f, wire.y + .06f, wire.z), V(wire.x + .75f, wire.y + .06f, wire.z), .006f, C(0x9a9ea4));
            // La verja de atrás.
            var fence = HookSpots[2];
            Bars(fence.x - .8f, fence.x + .8f, 0f, 1.75f, -FacadeZ + .13f, .14f, C(0x2a2d33));
            Stick(solid, V(fence.x, fence.y + .03f, -FacadeZ + .13f), V(fence.x, fence.y + .03f, fence.z), .012f, C(0x9a9ea4));

            // Cada gancho: un fierro amarillo y una cinta roja, para que se vea que ahí se cuelga.
            foreach (var at in HookSpots)
            {
                glow.Tube(at + V(0f, .07f, 0f), at + V(0f, -.005f, 0f), .006f, .006f, 6, C(0xffd23a, .7f));
                glow.Tube(at + V(0f, -.005f, 0f), at + V(.032f, -.005f, 0f), .006f, .006f, 6, C(0xffd23a, .7f));
                glow.Tube(at + V(.032f, -.005f, 0f), at + V(.032f, .022f, 0f), .006f, .004f, 6, C(0xffd23a, .7f));
                foreach (var dx in new[] { -.045f, .02f })
                {
                    var top = at + V(-.012f, .06f, 0f);
                    var low = at + V(dx - .012f, -.1f, .006f);
                    glow.Quad(low, top, top + V(.022f, 0f, 0f), low + V(.022f, 0f, 0f), C(0xd8201c, .55f));
                    glow.Quad(low + V(.022f, 0f, 0f), top + V(.022f, 0f, 0f), top, low, C(0xd8201c, .55f));
                }
            }
        }

        // --- Faroles y colisiones ---

        static Lamps BuildLamps(Transform parent)
        {
            var go = new GameObject("faroles");
            go.transform.SetParent(parent, false);
            var lamps = go.AddComponent<Lamps>();
            var positions = new List<Vector3>();
            var colors = new List<Color>();
            var ranges = new List<float>();
            for (int i = 0; i < LampX.Length; i++)
            {
                positions.Add(V(LampX[i], 5.2f, LampSide[i] * 3.4f));
                colors.Add(new Color(1f, .47f, .13f) * 1.25f);
                ranges.Add(4.6f);
            }
            // La guirnalda sobre la mesa de pirotecnia: hay que poder elegir.
            foreach (var x in new[] { -.6f, .6f })
            {
                positions.Add(V(x, 2.05f, TableSpot.z + .05f));
                colors.Add(new Color(1f, .72f, .42f) * .85f);
                ranges.Add(1.15f);
            }
            lamps.positions = positions.ToArray();
            lamps.colors = colors.ToArray();
            lamps.ranges = ranges.ToArray();
            lamps.Publish();
            return lamps;
        }

        static BoxCollider Box(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        static void Colliders(Transform world)
        {
            var root = new GameObject("colisiones").transform;
            root.SetParent(world, false);
            // Nada se cae del mundo.
            Box(root, "fondo del mundo", V(0f, -.62f, 0f), V(140f, 1f, 90f));
            Box(root, "calzada", V(0f, -RoadDrop - .25f, 0f), V(100f, .5f, RoadHalf * 2f));
            foreach (var side in new[] { -1f, 1f })
            {
                var walk = Box(root, side > 0 ? "vereda norte" : "vereda sur", V(0f, -.25f, side * 7.7f), V(100f, .5f, 6.4f));
                walk.gameObject.AddComponent<Soil>();
                Box(root, "limite frente " + (side > 0 ? "norte" : "sur"), V(0f, 3f, side * 8.72f), V(101f, 6f, .2f));
                Box(root, "limite punta " + (side > 0 ? "este" : "oeste"), V(side * 50.25f, 4f, 0f), V(.5f, 8f, 18f));
            }
            foreach (var (name, x, z, h, r) in new[] { ("arbol", -3.35f, -4.95f, 2.6f, .13f) })
                Box(root, name, V(x, h * .5f, z), V(r * 2f, h, r * 2f));
            for (int i = 0; i < LampX.Length; i++)
                Box(root, "poste " + i, V(LampX[i], 3f, LampSide[i] * 4.85f), V(.24f, 6f, .24f));
            Box(root, "mesa de pirotecnia", V(TableSpot.x, TableHeight - .02f, TableSpot.z), V(2.2f, .04f, .8f));
            Box(root, "mesa familiar", V(FamilyTable.x, .74f, FamilyTable.z), V(1.5f, .05f, .8f));
        }
    }
}
