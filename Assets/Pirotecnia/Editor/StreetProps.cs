using Pirotecnia;
using UnityEngine;

namespace Pirotecnia.EditorTools
{
    /// <summary>Muebles, mesa familiar, auto y el fondo del pueblo.</summary>
    public static partial class StreetBuilder
    {
        /// <summary>Dónde están sentados los dos de la reposera: posición y giro.</summary>
        public static readonly Vector3 SeatA = new Vector3(-5.75f, 0f, -7.75f), SeatB = new Vector3(-3.35f, 0f, -7.85f);
        public const float SeatAYaw = 55f, SeatBYaw = -40f;

        static void PyroTable(Result result)
        {
            var at = TableSpot;
            var cloth = C(0x2d5d7c);
            var metal = C(0x8a8e94);
            float y = TableHeight;
            // Tapa con hule a cuadros y faldón corto.
            const float Cell = .1f;
            for (int i = 0; i < 22; i++)
                for (int j = 0; j < 8; j++)
                {
                    float x0 = at.x - 1.1f + i * Cell, z0 = at.z - .4f + j * Cell;
                    Flat(x0, x0 + Cell, z0, z0 + Cell, y - .001f, 0f, _ => cloth * ((i + j) % 2 == 0 ? 1f : .8f));
                }
            foreach (var side in new[] { -1f, 1f })
            {
                float z = at.z + side * .401f;
                var p0 = V(at.x - 1.1f, y - .09f, z);
                var p1 = V(at.x - 1.1f, y - .001f, z);
                var p2 = V(at.x + 1.1f, y - .001f, z);
                var p3 = V(at.x + 1.1f, y - .09f, z);
                if (side < 0) solid.Quad(p0, p1, p2, p3, cloth * .9f, .3f);
                else solid.Quad(p3, p2, p1, p0, cloth * .9f, .3f);
                float x = at.x + side * 1.101f;
                var a = V(x, y - .09f, at.z + side * -.4f);
                var b = V(x, y - .09f, at.z + side * .4f);
                solid.Quad(a, a + V(0f, .089f, 0f), b + V(0f, .089f, 0f), b, cloth * .9f);
            }
            solid.Box(V(at.x, y - .03f, at.z), V(2.16f, .02f, .76f), metal * .6f);
            foreach (var x in new[] { -.95f, .95f })
            {
                Stick(solid, V(at.x + x, 0f, at.z - .32f), V(at.x + x, y - .04f, at.z + .32f), .018f, metal);
                Stick(solid, V(at.x + x, 0f, at.z + .32f), V(at.x + x, y - .04f, at.z - .32f), .018f, metal);
            }
            // Cartones de las cajas abiertas, debajo de lo suelto.
            Tray(-.74f, -.22f, .68f, .3f);
            Tray(-.2f, -.22f, .34f, .22f);
            Tray(.19f, -.14f, .26f, .5f);
            Tray(.5f, -.14f, .3f, .5f);
            Tray(.77f, -.06f, .18f, .34f);
            Tray(.99f, -.24f, .2f, .26f);
            result.blocked.Add(new Rect(at.x - 1.75f, at.z - .45f, 3.5f, .95f));
        }

        /// <summary>Fondo de caja de cartón sobre la mesa, con el borde bajo (centro en coordenadas de la mesa).</summary>
        static void Tray(float x, float z, float width, float depth)
        {
            var at = TableSpot + V(x, TableHeight, z);
            var card = C(0x9c7a4c);
            Flat(at.x - width * .5f, at.x + width * .5f, at.z - depth * .5f, at.z + depth * .5f, TableHeight, 0f, _ => card);
            solid.Box(at + V(0f, .006f, depth * .5f), V(width, .012f, .006f), card * .8f);
            solid.Box(at + V(0f, .006f, -depth * .5f), V(width, .012f, .006f), card * .8f);
            solid.Box(at + V(width * .5f, .006f, 0f), V(.006f, .012f, depth), card * .8f);
            solid.Box(at + V(-width * .5f, .006f, 0f), V(.006f, .012f, depth), card * .8f);
        }

        static void Furniture(Result result)
        {
            DeckChair(SeatA, SeatAYaw, C(0x2f7d4f), C(0xe8dfc0), result);
            DeckChair(SeatB, SeatBYaw, C(0x2d5aa8), C(0xe8dfc0), result);
            PlasticChair(FamilyTable + V(-.2f, 0f, -.75f), 5f);
            PlasticChair(FamilyTable + V(.98f, 0f, -.15f), -95f);
            result.blocked.Add(new Rect(FamilyTable.x - .8f, FamilyTable.z - .95f, 1.9f, 1.4f));
            // La heladerita y el espiral contra los mosquitos.
            var box = FamilyTable + V(1.05f, 0f, .35f);
            solid.Box(box + V(0f, .17f, 0f), V(.45f, .34f, .3f), C(0xc22a24));
            solid.Box(box + V(0f, .36f, 0f), V(.47f, .05f, .32f), C(0xe9e6de));
            var coil = FamilyTable + V(-1f, 0f, .5f);
            solid.Disc(coil + V(0f, .006f, 0f), Vector3.up, .07f, 10, C(0x26401f), .05f);
            glow.Box(coil + V(.06f, .012f, 0f), V(.006f, .006f, .006f), C(0xff5a10));
            // Macetas junto a las puertas.
            foreach (var x in new[] { -8f, -1.9f, 3.9f, 9.5f })
            {
                var pot = V(x, 0f, x < 0 ? -8.4f : 8.45f);
                solid.Tube(pot, pot + V(0f, .26f, 0f), .1f, .16f, 9, C(0xa85a38), false, false);
                for (int i = 0; i < 4; i++)
                    solid.Ellipsoid(pot + V(R(-.08f, .08f), R(.3f, .46f), R(-.06f, .06f)), V(.11f, .1f, .11f), 7, 5,
                        C(0x3d6b2c, R(.8f, 1.2f)));
            }
            // La guirnalda de lamparitas sobre la mesa de pirotecnia, entre dos cañas.
            var left = TableSpot + V(-1.25f, 0f, .48f);
            var right = TableSpot + V(1.25f, 0f, .48f);
            foreach (var p in new[] { left, right }) Stick(solid, p, p + V(0f, 2.22f, 0f), .016f, C(0x8a6d3c));
            var last = left + V(0f, 2.2f, 0f);
            for (int i = 1; i <= 16; i++)
            {
                float k = i / 16f;
                var p = Vector3.Lerp(left, right, k) + V(0f, 2.2f - .22f * 4f * k * (1f - k), 0f);
                Stick(solid, last, p, .004f, C(0x1a1a1a));
                if (i < 16)
                {
                    Stick(solid, p, p + V(0f, -.04f, 0f), .008f, C(0x222222));
                    glow.Ellipsoid(p + V(0f, -.07f, 0f), V(.024f, .032f, .024f), 7, 5, C(0xffd58a));
                }
                last = p;
            }
        }

        /// <summary>Reposera de caño y lona, mirando a su +Z local.</summary>
        static void DeckChair(Vector3 at, float yaw, Color canvas, Color stripe, Result result)
        {
            solid.Xform = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            var metal = C(0xb9bec4);
            for (int i = 0; i < 6; i++)
            {
                float x0 = -.27f + i * .09f, x1 = x0 + .09f;
                var colour = i % 2 == 0 ? canvas : stripe;
                // Asiento y respaldo de lona, por las dos caras.
                Vector3 a = V(x0, .4f, .28f), b = V(x0, .385f, -.2f), c = V(x1, .385f, -.2f), d = V(x1, .4f, .28f);
                solid.Quad(a, d, c, b, colour);
                solid.Quad(a, b, c, d, colour * .7f);
                Vector3 e = V(x0, .385f, -.2f), f = V(x0, 1.08f, -.43f), g = V(x1, 1.08f, -.43f), h = V(x1, .385f, -.2f);
                solid.Quad(e, f, g, h, colour);
                solid.Quad(h, g, f, e, colour * .7f);
            }
            foreach (var x in new[] { -.3f, .3f })
            {
                Stick(solid, V(x, .4f, .3f), V(x, .385f, -.2f), .018f, metal);
                Stick(solid, V(x, .385f, -.2f), V(x, 1.1f, -.44f), .018f, metal);
                Stick(solid, V(x, 0f, .34f), V(x, .62f, -.22f), .018f, metal);
                Stick(solid, V(x, 0f, -.36f), V(x, .41f, .28f), .018f, metal);
                solid.Box(V(x * 1.05f, .63f, 0f), V(.06f, .03f, .44f), C(0x8a5a32));
                Stick(solid, V(x, .62f, .2f), V(x, .4f, .24f), .012f, metal);
            }
            solid.Xform = Matrix4x4.identity;
            result.blocked.Add(new Rect(at.x - .42f, at.z - .42f, .84f, .84f));
        }

        static void PlasticChair(Vector3 at, float yaw)
        {
            solid.Xform = Matrix4x4.TRS(at, Quaternion.Euler(0f, yaw, 0f), Vector3.one);
            var white = C(0xe4e2da);
            solid.Box(V(0f, .44f, 0f), V(.44f, .04f, .42f), white);
            foreach (var x in new[] { -.19f, .19f })
            {
                solid.Box(V(x, .22f, .17f), V(.045f, .44f, .045f), white);
                solid.Box(V(x, .44f, -.19f), V(.045f, .88f, .045f), white);
                solid.Box(V(x, .62f, 0f), V(.05f, .035f, .4f), white);
            }
            for (int i = 0; i < 3; i++) solid.Box(V(-.12f + i * .12f, .72f, -.19f), V(.06f, .26f, .025f), white);
            solid.Box(V(0f, .87f, -.19f), V(.42f, .08f, .04f), white);
            solid.Xform = Matrix4x4.identity;
        }

        /// <summary>Alto y angosto: molde de papel, copa apenas más ancha, glaseado chorreado, frutas y almendras.</summary>
        static void PanDulce(MeshKit kit, Vector3 at)
        {
            Vector2 Round(float r) => new Vector2(r, r);
            var paper = C(0x7a4a26);
            var cream = C(0xe6d3a4);
            // El papel plisado, con su guarda clara y lunares.
            const int Sides = 24;
            kit.Loft(new[] { at, at + V(0f, .125f, 0f) }, new[] { Round(.066f), Round(.072f) }, Sides,
                (r, a) => Mathf.RoundToInt(a * Sides / (Mathf.PI * 2f)) % 2 == 0 ? paper : paper * .72f, true, false);
            kit.Tube(at + V(0f, .035f, 0f), at + V(0f, .075f, 0f), .0692f, .0711f, Sides, cream, false, false);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6f;
                kit.Ellipsoid(at + V(Mathf.Cos(a) * .0705f, .055f, Mathf.Sin(a) * .0705f), V(.007f, .007f, .007f), 6, 4, C(0xa8231e));
            }
            var crust = C(0x9c5a22);
            kit.Loft(new[] { at + V(0f, .118f, 0f), at + V(0f, .14f, 0f), at + V(0f, .166f, 0f), at + V(0f, .188f, 0f), at + V(0f, .2f, 0f) },
                new[] { Round(.072f), Round(.081f), Round(.071f), Round(.045f), Round(.012f) }, Sides, (r, a) => crust, false, true);
            // Glaseado: un casquete apenas por fuera de la masa y gotas de distinto largo.
            var icing = C(0xf4f0e6);
            kit.Loft(new[] { at + V(0f, .167f, 0f), at + V(0f, .19f, 0f), at + V(0f, .203f, 0f) },
                new[] { Round(.0725f), Round(.046f), Round(.012f) }, Sides, (r, a) => icing, false, true);
            for (int i = 0; i < 11; i++)
            {
                float a = i * Mathf.PI * 2f / 11f, drop = .01f + .005f * ((i * 5) % 4);
                kit.Ellipsoid(at + V(Mathf.Cos(a) * .0725f, .168f - drop * .7f, Mathf.Sin(a) * .0725f), V(.009f, drop, .009f), 7, 5, icing);
            }
            var fruit = new[] { C(0xc4201c), C(0x3f8a2a), C(0xe8a020) };
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, d = .012f + .042f * ((i * 4) % 9) / 9f;
                float h = Mathf.Lerp(.206f, .187f, d / .05f);
                var spot = at + V(Mathf.Cos(a) * d, h, Mathf.Sin(a) * d);
                if (i % 3 == 2) kit.Ellipsoid(spot, V(.012f, .005f, .007f), 7, 4, C(0xc99a62));
                else kit.Box(spot, V(.011f, .01f, .011f), fruit[(i / 3 + i) % 3]);
            }
        }

        /// <summary>La mesa de la familia: mantel, sidra, pan dulce, turrón, copas y platos.</summary>
        static void Feast(MeshKit kit)
        {
            const float Top = .77f;
            kit.Xform = Matrix4x4.Translate(FamilyTable);
            var white = C(0xece7dc);
            var red = C(0xb3201e);
            var wood = C(0x6b4a2c);
            foreach (var x in new[] { -.66f, .66f })
                foreach (var z in new[] { -.32f, .32f })
                    kit.Box(V(x, .37f, z), V(.05f, .74f, .05f), wood);
            for (int i = 0; i < 15; i++)
                for (int j = 0; j < 8; j++)
                {
                    float x0 = -.75f + i * .1f, z0 = -.4f + j * .1f;
                    var c = (i + j) % 2 == 0 ? red : white;
                    kit.Quad(V(x0, Top, z0), V(x0, Top, z0 + .1f), V(x0 + .1f, Top, z0 + .1f), V(x0 + .1f, Top, z0), c);
                }
            // El mantel cae a los costados.
            for (int i = 0; i < 15; i++)
            {
                float x0 = -.75f + i * .1f, x1 = x0 + .1f;
                var c = i % 2 == 0 ? red : white;
                kit.Quad(V(x0, Top - .2f, -.415f), V(x0, Top, -.4f), V(x1, Top, -.4f), V(x1, Top - .2f, -.415f), c);
                kit.Quad(V(x1, Top - .2f, .415f), V(x1, Top, .4f), V(x0, Top, .4f), V(x0, Top - .2f, .415f), c);
            }
            foreach (var side in new[] { -1f, 1f })
                for (int j = 0; j < 8; j++)
                {
                    float z0 = -.4f + j * .1f, z1 = z0 + .1f, x = side * .75f, low = side * .765f;
                    var c = j % 2 == 0 ? red : white;
                    if (side > 0) kit.Quad(V(low, Top - .2f, z0), V(x, Top, z0), V(x, Top, z1), V(low, Top - .2f, z1), c);
                    else kit.Quad(V(low, Top - .2f, z1), V(x, Top, z1), V(x, Top, z0), V(low, Top - .2f, z0), c);
                }

            // Sidra: dos botellas con etiqueta.
            var glass = C(0x1f5a2c);
            var gold = C(0xc9a13c);
            foreach (var at in new[] { V(-.36f, Top, .08f), V(.46f, Top, .17f) })
            {
                var profile = new[]
                {
                    new Vector2(.038f, 0f), new Vector2(.043f, .008f), new Vector2(.043f, .17f), new Vector2(.037f, .2f),
                    new Vector2(.017f, .235f), new Vector2(.0145f, .28f), new Vector2(.0165f, .3f)
                };
                for (int i = 0; i + 1 < profile.Length; i++)
                    kit.Tube(at + V(0f, profile[i].y, 0f), at + V(0f, profile[i + 1].y, 0f), profile[i].x, profile[i + 1].x, 12,
                        glass, i == 0, i == profile.Length - 2);
                kit.Tube(at + V(0f, .06f, 0f), at + V(0f, .14f, 0f), .0437f, .0437f, 18, Color.white, false, false,
                    LabelArt.Uv("Sidra"), 3);
                kit.Tube(at + V(0f, .245f, 0f), at + V(0f, .301f, 0f), .0175f, .017f, 12, gold, false, true);
            }
            PanDulce(kit, V(.05f, Top, -.02f));
            // Turrón, garrapiñada y una ensalada de fruta.
            for (int i = 0; i < 5; i++) kit.Box(V(.3f + i * .034f, Top + .014f, -.2f), V(.028f, .028f, .11f), C(0xf2e8cf));
            kit.Box(V(.37f, Top + .002f, -.2f), V(.24f, .004f, .15f), C(0x9aa0a6));
            var fruit = new[] { C(0xd42a20), C(0x3f8a2a), C(0xf0d060) };
            var bowl = V(-.08f, Top, .22f);
            kit.Tube(bowl, bowl + V(0f, .07f, 0f), .06f, .12f, 16, C(0xb8ccd4), true, false);
            kit.Disc(bowl + V(0f, .055f, 0f), Vector3.up, .108f, 16, C(0xe08a2a));
            for (int i = 0; i < 14; i++)
                kit.Box(bowl + V(Mathf.Cos(i * 1.9f) * (.02f + .005f * i), .065f, Mathf.Sin(i * 1.9f) * (.02f + .005f * i)),
                    V(.022f, .018f, .022f), fruit[i % 3]);
            // Platos y copas.
            foreach (var at in new[] { V(-.52f, Top, -.2f), V(-.2f, Top, -.22f), V(.55f, Top, -.06f), V(-.55f, Top, .2f), V(.22f, Top, .24f) })
            {
                kit.Tube(at + V(0f, .002f, 0f), at + V(0f, .014f, 0f), .07f, .1f, 16, C(0xf4f4f0), true, false);
                kit.Disc(at + V(0f, .008f, 0f), Vector3.up, .078f, 16, C(0xdcdcd4));
                var cup = at + V(.13f, 0f, .07f);
                kit.Disc(cup + V(0f, .002f, 0f), Vector3.up, .028f, 10, C(0xc6d6dc));
                kit.Tube(cup, cup + V(0f, .07f, 0f), .004f, .004f, 6, C(0xc6d6dc), false, false);
                kit.Tube(cup + V(0f, .07f, 0f), cup + V(0f, .15f, 0f), .016f, .03f, 10, C(0xd8c060), false, false);
            }
            kit.Xform = Matrix4x4.identity;
        }

        // --- El auto ---

        static void Car(Transform world, Result result)
        {
            var go = new GameObject("auto");
            go.transform.SetParent(world, false);
            go.transform.position = CarSpot;
            result.car = go.transform;

            var body = new MeshKit();
            var lamps = new MeshKit();
            var paint = C(0x6f9ab4);
            var dark = C(0x111419);
            var chrome = C(0xb8bcc2);
            const float Half = .78f, Low = .4f, Belt = .9f, Roof = 1.42f;

            // Carrocería baja: capot, puertas y baúl.
            Prism(body, new[] { new Vector2(-2f, Low), new Vector2(-2.02f, .8f), new Vector2(-1.85f, Belt), new Vector2(1.1f, Belt),
                new Vector2(1.95f, .8f), new Vector2(2.02f, Low) }, Half, Half, paint);
            // Habitáculo: se angosta hacia el techo.
            Prism(body, new[] { new Vector2(-1.2f, Belt), new Vector2(-.82f, Roof), new Vector2(.5f, Roof), new Vector2(1.08f, Belt) },
                Half - .03f, Half - .14f, paint);
            foreach (var side in new[] { -1f, 1f })
            {
                Vector3 P(float x, float y) => V(x, y, side * (Mathf.Lerp(Half - .03f, Half - .14f, (y - Belt) / (Roof - Belt)) + .004f));
                void Glass(float a, float b, float c, float d)
                {
                    var p0 = P(a, Belt + .05f);
                    var p1 = P(b, Roof - .07f);
                    var p2 = P(c, Roof - .07f);
                    var p3 = P(d, Belt + .05f);
                    if (side < 0) body.Quad(p0, p1, p2, p3, dark);
                    else body.Quad(p3, p2, p1, p0, dark);
                }
                Glass(-1.06f, -.76f, -.2f, -.2f);
                Glass(-.1f, -.1f, .46f, .9f);
                // Zócalo, manijas y moldura.
                body.Box(V(0f, .62f, side * (Half + .005f)), V(3.9f, .04f, .012f), chrome);
                body.Box(V(-.35f, .76f, side * (Half + .008f)), V(.14f, .03f, .012f), chrome);
                body.Box(V(.55f, .76f, side * (Half + .008f)), V(.14f, .03f, .012f), chrome);
                foreach (var x in new[] { -1.32f, 1.32f })
                {
                    body.Disc(V(x, .42f, side * (Half + .002f)), V(0f, 0f, side), .4f, 18, dark);
                    body.Tube(V(x, .32f, side * .62f), V(x, .32f, side * (Half + .05f)), .32f, .32f, 18, C(0x17171a));
                    body.Disc(V(x, .32f, side * (Half + .055f)), V(0f, 0f, side), .17f, 14, chrome);
                    body.Disc(V(x, .32f, side * (Half + .058f)), V(0f, 0f, side), .06f, 8, chrome * .5f);
                }
                lamps.Box(V(2.02f, .7f, side * .55f), V(.03f, .12f, .24f), C(0xcfd2c8, .25f));
                lamps.Box(V(-2.03f, .7f, side * .55f), V(.03f, .1f, .26f), C(0x8a1410, .6f));
            }
            body.Box(V(2.04f, .48f, 0f), V(.08f, .12f, 1.62f), chrome);
            body.Box(V(-2.04f, .48f, 0f), V(.08f, .12f, 1.62f), chrome);
            body.Box(V(2.03f, .68f, 0f), V(.02f, .2f, .7f), dark);
            lamps.Box(V(-2.085f, .5f, 0f), V(.01f, .11f, .34f), C(0x1a1a1a));
            lamps.Text("RN 1987", V(-2.095f, .5f, 0f), V(0f, 0f, -1f), Vector3.up, .006f, C(0xe8e8e8, .4f));
            Renderer(go.transform, "carroceria", Save(body, "auto"), result.world);
            Renderer(go.transform, "opticas", Save(lamps, "auto_opticas"), result.glow);

            var hazards = new MeshKit();
            foreach (var x in new[] { -2.05f, 2.05f })
                foreach (var z in new[] { -.72f, .72f })
                    hazards.Box(V(x, .72f, z), V(.04f, .1f, .12f), C(0xffa010));
            result.hazards = Renderer(go.transform, "balizas", Save(hazards, "auto_balizas"), result.glow, false);
            result.hazards.enabled = false;

            var box = go.AddComponent<BoxCollider>();
            box.center = V(0f, .92f, 0f);
            box.size = V(4.1f, 1.04f, 1.6f);
            var alarm = go.AddComponent<CarAlarm>();
            alarm.hazards = result.hazards;
            alarm.halfSize = new Vector2(2.05f, .82f);
            result.blocked.Add(new Rect(CarSpot.x - 2.1f, CarSpot.z - .85f, 4.2f, 1.7f));
        }

        /// <summary>Perfil lateral (x, y) de atrás hacia adelante, extruido a lo ancho; arriba puede ser más angosto.</summary>
        static void Prism(MeshKit kit, Vector2[] profile, float halfLow, float halfHigh, Color color)
        {
            float min = float.MaxValue, max = float.MinValue;
            foreach (var p in profile)
            {
                min = Mathf.Min(min, p.y);
                max = Mathf.Max(max, p.y);
            }
            Vector3 P(int i, float side) =>
                V(profile[i].x, profile[i].y, side * Mathf.Lerp(halfLow, halfHigh, Mathf.InverseLerp(min, max, profile[i].y)));
            int n = profile.Length;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                kit.Quad(P(i, -1f), P(i, 1f), P(j, 1f), P(j, -1f), color);
            }
            for (int i = 1; i + 1 < n; i++)
            {
                kit.Triangle(P(0, -1f), P(i, -1f), P(i + 1, -1f), color);
                kit.Triangle(P(0, 1f), P(i + 1, 1f), P(i, 1f), color);
            }
        }

        // --- El fondo ---

        static void Backdrop()
        {
            // Cortinas de álamos detrás de las dos manos y en las puntas de la calle.
            foreach (var side in new[] { -1f, 1f })
                for (float x = -62f; x < 62f; x += R(1.5f, 3.6f))
                {
                    // Cada tanto un claro por donde se ve más cielo.
                    if (Noise(x, side * 7f, .09f) < .38f) continue;
                    Poplar(V(x, 0f, side * R(21f, 27f)), R(7f, 11.5f), R(.7f, 1.2f));
                }
            foreach (var end in new[] { -1f, 1f })
                for (int i = 0; i < 16; i++)
                {
                    float z = R(6f, 40f) * (i % 2 == 0 ? 1f : -1f);
                    Poplar(V(end * R(56f, 90f), 0f, z), R(9f, 15f), R(1f, 1.6f));
                }
            // Casas más lejos, con alguna ventana prendida, y más tanques.
            for (int i = 0; i < 46; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                var at = i < 36 ? V(R(-70f, 70f), 0f, side * R(31f, 62f)) : V(side * R(54f, 85f), 0f, R(-16f, 16f));
                if (i >= 36 && Mathf.Abs(at.z) < 8f) at.z = 9f * Mathf.Sign(at.z + .1f);
                float w = R(6f, 11f), h = R(2.6f, 3.6f);
                var wall = C(0x6e6557, R(.5f, .9f));
                solid.Box(at + V(0f, h * .5f, 0f), V(w, h, 6f), wall);
                if (i % 3 == 0) solid.Box(at + V(w * .25f, h + .55f, 0f), V(1f, 1.1f, 1f), wall * .7f);
                if (rng.NextDouble() < .6)
                {
                    var face = at + V(R(-w * .3f, w * .3f), 1.6f, -side * 3.02f);
                    if (i >= 36) face = at + V(-side * (w * .5f + .02f), 1.6f, R(-1.5f, 1.5f));
                    var right = i >= 36 ? V(0f, 0f, -side) : V(side, 0f, 0f);
                    glow.Quad(face - right * .5f - V(0f, .35f, 0f), face - right * .5f + V(0f, .35f, 0f),
                        face + right * .5f + V(0f, .35f, 0f), face + right * .5f - V(0f, .35f, 0f), C(0xd09a50, R(.45f, .8f)));
                }
            }
        }

        static void Poplar(Vector3 at, float height, float radius)
        {
            var leaf = C(0x2c4a2a, R(.7f, 1f));
            solid.Tube(at, at + V(0f, 1.4f, 0f), .16f, .12f, 5, C(0x2a2018), false, false);
            const int Rings = 11;
            var centres = new Vector3[Rings];
            var radii = new Vector2[Rings];
            for (int i = 0; i < Rings; i++)
            {
                float k = i / (Rings - 1f);
                float r = radius * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(Mathf.PI * (.1f + .9f * k))), .75f) * R(.72f, 1.18f) + .04f;
                centres[i] = at + V(R(-.15f, .15f), .9f + k * (height - .9f), R(-.15f, .15f));
                radii[i] = new Vector2(r, r);
            }
            solid.Loft(centres, radii, 8, (r, a) => leaf * (.8f + .4f * Noise(a * 3f, r * 1.7f, 1f)), true, false);
        }
    }
}
