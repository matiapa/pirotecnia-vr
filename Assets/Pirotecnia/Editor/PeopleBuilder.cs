using System.IO;
using Pirotecnia;
using UnityEditor;
using UnityEngine;
using Bone = Pirotecnia.Villager.Bone;

namespace Pirotecnia.EditorTools
{
    /// <summary>
    /// La gente y el perro: cada uno es una sola malla con huesos, con color por vértice y un solo material.
    /// Las medidas se piensan para 1,7 m y se escalan por la estatura. Miran a +Z.
    /// </summary>
    public static class PeopleBuilder
    {
        enum Legs { Pants, Shorts, Skirt }
        enum Hair { Short, Long, Bun, Cap, Bald }

        struct Look
        {
            public string name;
            public float height, girth;
            public bool female, seated, glasses, moustache;
            public int skin, top, bottom, shoes, hair;
            public Legs legs;
            public Hair style;
            public Villager.Habit habit;
            public Vector3 pos, attention;
            public float yaw;
        }

        static Color C(int hex) => new Color(((hex >> 16) & 255) / 255f, ((hex >> 8) & 255) / 255f, (hex & 255) / 255f).linear;
        static Color Dim(int hex, float k)
        {
            var c = C(hex) * k;
            c.a = 1f;
            return c;
        }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        static readonly Vector3[] Joints =
        {
            V(0f, .92f, 0f), V(0f, 1.06f, 0f), V(0f, 1.24f, 0f), V(0f, 1.45f, 0f), V(0f, 1.54f, 0f),
            V(-.195f, 1.39f, 0f), V(-.225f, 1.11f, 0f), V(-.245f, .85f, 0f),
            V(.195f, 1.39f, 0f), V(.225f, 1.11f, 0f), V(.245f, .85f, 0f),
            V(-.095f, .9f, 0f), V(-.1f, .49f, 0f), V(-.105f, .08f, 0f),
            V(.095f, .9f, 0f), V(.1f, .49f, 0f), V(.105f, .08f, 0f)
        };

        static readonly Bone[] Parents =
        {
            Bone.Hips, Bone.Hips, Bone.Spine, Bone.Chest, Bone.Neck,
            Bone.Chest, Bone.ShoulderL, Bone.ElbowL,
            Bone.Chest, Bone.ShoulderR, Bone.ElbowR,
            Bone.Hips, Bone.HipL, Bone.KneeL,
            Bone.Hips, Bone.HipR, Bone.KneeR
        };

        static Look[] Cast()
        {
            var table = StreetBuilder.FamilyTable;
            var sky = V(2f, 18f, 20f);
            return new[]
            {
                new Look { name = "abuela", height = 1.56f, girth = 1.18f, female = true, seated = true, glasses = true, skin = 0xd9a583,
                    top = 0xb5607e, bottom = 0x4a4458, shoes = 0x8a6a52, hair = 0xc9c5bd, legs = Legs.Skirt, style = Hair.Bun,
                    habit = Villager.Habit.Relaxed, pos = StreetBuilder.SeatA, yaw = StreetBuilder.SeatAYaw, attention = table + V(0f, 1.3f, 0f) },
                new Look { name = "abuelo", height = 1.68f, girth = 1.14f, seated = true, moustache = true, skin = 0xc98e6a,
                    top = 0xe4e0d4, bottom = 0x6a5c46, shoes = 0x3a2c22, hair = 0xb8b4ac, legs = Legs.Pants, style = Hair.Bald,
                    habit = Villager.Habit.Glass, pos = StreetBuilder.SeatB, yaw = StreetBuilder.SeatBYaw, attention = table + V(0f, 1.3f, 0f) },
                new Look { name = "tia", height = 1.64f, girth = .96f, female = true, skin = 0xe0ae8a, top = 0xe8c440, bottom = 0x2f5f8f,
                    shoes = 0xc8b08a, hair = 0x3a2418, legs = Legs.Shorts, style = Hair.Long, habit = Villager.Habit.HandsOnHips,
                    pos = V(-5.95f, 0f, -6.25f), yaw = 95f, attention = V(-4.9f, 1.6f, -6.15f) },
                new Look { name = "papa", height = 1.79f, girth = 1.06f, skin = 0xbd8260, top = 0x3f7fb5, bottom = 0x8f8264,
                    shoes = 0x4a3a2c, hair = 0x1c140f, legs = Legs.Shorts, style = Hair.Short, habit = Villager.Habit.Glass,
                    pos = V(-4.85f, 0f, -6.1f), yaw = -85f, attention = V(-5.95f, 1.55f, -6.25f) },
                new Look { name = "mama", height = 1.66f, girth = 1f, female = true, skin = 0xd29a76, top = 0xc8402c, bottom = 0xc8402c,
                    shoes = 0xb89868, hair = 0x241710, legs = Legs.Skirt, style = Hair.Long, habit = Villager.Habit.CrossedArms,
                    pos = V(2.95f, 0f, -6.85f), yaw = -32f, attention = sky },
                new Look { name = "nene", height = 1.22f, girth = .92f, skin = 0xcb9370, top = 0x2a9a5a, bottom = 0x27364f,
                    shoes = 0xd8d4cc, hair = 0x2a1a10, legs = Legs.Shorts, style = Hair.Short, habit = Villager.Habit.Sparkler,
                    pos = V(-2.35f, 0f, -5.55f), yaw = 55f, attention = V(-1.2f, .9f, -5f) },
                new Look { name = "nena", height = 1.13f, girth = .9f, female = true, skin = 0xe2b08c, top = 0x8a62b8, bottom = 0x8a62b8,
                    shoes = 0xc84860, hair = 0x6a4222, legs = Legs.Skirt, style = Hair.Long, habit = Villager.Habit.Sparkler,
                    pos = V(2.25f, 0f, -5.45f), yaw = -50f, attention = V(1.2f, .9f, -5f) },
                new Look { name = "tio", height = 1.75f, girth = 1.2f, skin = 0xb87c5c, top = 0x7a2f34, bottom = 0x343a40,
                    shoes = 0x2c2620, hair = 0x2e6b3a, legs = Legs.Pants, style = Hair.Cap, habit = Villager.Habit.HandsOnHips,
                    pos = V(-1.5f, 0f, 5.75f), yaw = 168f, attention = V(1f, 16f, -12f) },
                new Look { name = "vecinito", height = 1.3f, girth = .95f, skin = 0xd8a07c, top = 0xe07a24, bottom = 0x4a6a9a,
                    shoes = 0x303030, hair = 0x1a120c, legs = Legs.Shorts, style = Hair.Cap, habit = Villager.Habit.Relaxed,
                    pos = V(-.55f, 0f, 5.45f), yaw = 185f, attention = V(0f, 14f, -10f) }
            };
        }

        public static void Build(Transform root, Material material, StreetBuilder.Result street)
        {
            Directory.CreateDirectory(StreetBuilder.MeshesFolder);
            var group = new GameObject("gente").transform;
            group.SetParent(root, false);
            var cast = Cast();
            for (int i = 0; i < cast.Length; i++) Person(group, cast[i], i, material);
            Dog(group, material);
        }

        // --- Huesos ---

        static BoneWeight W(Bone bone) => new BoneWeight { boneIndex0 = (int)bone, weight0 = 1f };

        static BoneWeight Mix(Bone a, Bone b, float toB)
        {
            toB = Mathf.Clamp01(toB);
            return new BoneWeight { boneIndex0 = (int)a, weight0 = 1f - toB, boneIndex1 = (int)b, weight1 = toB };
        }

        /// <summary>Entre dos huesos según la altura: en <paramref name="low"/> es de a, en high de b.</summary>
        static System.Func<Vector3, BoneWeight> Band(Bone a, float low, Bone b, float high) =>
            p => Mix(a, b, Mathf.InverseLerp(low, high, p.y));

        // --- Una persona ---

        static void Person(Transform group, Look l, int index, Material material)
        {
            var go = new GameObject(l.name);
            go.transform.SetParent(group, false);
            float s = l.height / 1.7f;

            var bones = new Transform[(int)Bone.Count];
            for (int i = 0; i < bones.Length; i++)
            {
                bones[i] = new GameObject(((Bone)i).ToString()).transform;
                var parent = i == 0 ? go.transform : bones[(int)Parents[i]];
                bones[i].SetParent(parent, false);
                bones[i].localPosition = i == 0 ? Joints[0] * s : (Joints[i] - Joints[(int)Parents[i]]) * s;
            }

            var kit = new MeshKit { Xform = Matrix4x4.Scale(Vector3.one * s) };
            Torso(kit, l);
            Head(kit, l, s);
            foreach (var side in new[] { -1f, 1f })
            {
                Arm(kit, l, side);
                Leg(kit, l, side);
            }
            if (l.habit == Villager.Habit.Glass)
            {
                kit.Skin = _ => W(Bone.ElbowR);
                // Parado en la mano cuando el antebrazo apunta adelante.
                kit.Tube(V(.232f, .815f, .015f), V(.232f, .815f, .11f), .018f, .025f, 9, Dim(0xd8c060, .9f), true, true);
            }
            Vector3 tip = default;
            if (l.habit == Villager.Habit.Sparkler)
            {
                // El alambre sale de la mano: con el antebrazo hacia adelante queda apuntando arriba.
                var dir = V(0f, -.45f, .89f).normalized;
                var hand = V(.245f, .8f, .02f);
                tip = hand + dir * (.3f / s);
                kit.Skin = _ => W(Bone.ElbowR);
                kit.Tube(hand, hand + dir * (.12f / s), .004f, .004f, 4, C(0x8a8c90), false, false);
                kit.Tube(hand + dir * (.12f / s), tip, .006f, .006f, 5, C(0x5a5652), false, true);
            }

            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * go.transform.localToWorldMatrix;
            var mesh = kit.Save($"{StreetBuilder.MeshesFolder}/persona_{l.name}.asset", bind);

            Skin(go, mesh, material, bones, new Bounds(V(0f, -.1f, 0f), V(2.2f, 2.6f, 2.2f) * Mathf.Max(s, .8f)));

            var villager = go.AddComponent<Villager>();
            villager.bones = bones;
            villager.height = l.height;
            villager.seated = l.seated;
            villager.habit = l.habit;
            villager.phase = index * .73f + .2f;
            villager.attention = l.attention;
            go.transform.SetPositionAndRotation(l.pos, Quaternion.Euler(0f, l.yaw, 0f));

            if (l.habit == Villager.Habit.Sparkler)
            {
                var spark = new GameObject("estrellita").transform;
                spark.SetParent(bones[(int)Bone.HandR], false);
                spark.localPosition = (tip - Joints[(int)Bone.HandR]) * s;
                spark.gameObject.AddComponent<DecorSparkler>().offset = index * 5.3f;
            }

            var body = go.AddComponent<Rigidbody>();
            body.isKinematic = true;
            var capsule = go.AddComponent<CapsuleCollider>();
            float tall = l.seated ? 1.3f : l.height;
            capsule.center = V(0f, tall * .5f, 0f);
            capsule.height = tall;
            capsule.radius = .2f * Mathf.Max(s, .8f);
        }

        static void Skin(GameObject go, Mesh mesh, Material material, Transform[] bones, Bounds bounds)
        {
            var skin = go.AddComponent<SkinnedMeshRenderer>();
            skin.sharedMesh = mesh;
            skin.bones = bones;
            skin.rootBone = bones[0];
            skin.sharedMaterial = material;
            skin.quality = SkinQuality.Bone2;
            skin.updateWhenOffscreen = false;
            skin.localBounds = bounds;
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            skin.receiveShadows = false;
            skin.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            skin.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            skin.skinnedMotionVectors = false;
        }

        static void Torso(MeshKit kit, Look l)
        {
            var top = C(l.top);
            var bottom = C(l.bottom);
            // (alto, medio ancho, medio fondo, corrimiento adelante)
            var rings = l.female
                ? new[] { (.86f, .11f, .085f, 0f), (.93f, .165f, .115f, -.008f), (1.01f, .14f, .1f, 0f), (1.09f, .12f, .088f, 0f),
                    (1.18f, .132f, .098f, .004f), (1.27f, .15f, .12f, .016f), (1.34f, .16f, .105f, .004f), (1.4f, .175f, .09f, 0f),
                    (1.45f, .12f, .07f, 0f), (1.48f, .05f, .05f, 0f) }
                : new[] { (.86f, .11f, .085f, 0f), (.93f, .15f, .11f, -.004f), (1.01f, .14f, .105f, .004f), (1.09f, .136f, .105f, .008f),
                    (1.18f, .15f, .11f, .006f), (1.27f, .17f, .118f, .006f), (1.34f, .185f, .115f, 0f), (1.4f, .2f, .095f, -.004f),
                    (1.45f, .14f, .075f, -.004f), (1.48f, .055f, .055f, 0f) };
            bool dress = l.legs == Legs.Skirt && l.top == l.bottom;
            // El anillo de la cintura va dos veces: así la remera y el pantalón no se funden en un degradé.
            var list = new System.Collections.Generic.List<(float, float, float, float)>(rings);
            list.Insert(3, rings[3]);
            var centres = new Vector3[list.Count];
            var radii = new Vector2[list.Count];
            for (int i = 0; i < list.Count; i++)
            {
                var (y, x, z, off) = list[i];
                float belly = i >= 2 && i <= 4 ? Mathf.Max(0f, l.girth - 1f) : 0f;
                centres[i] = V(0f, y, off + belly * .12f);
                radii[i] = new Vector2(x * l.girth, z * (l.girth + belly));
            }
            kit.Skin = p => p.y < 1.14f ? Mix(Bone.Hips, Bone.Spine, Mathf.InverseLerp(.95f, 1.12f, p.y))
                : Mix(Bone.Spine, Bone.Chest, Mathf.InverseLerp(1.17f, 1.3f, p.y));
            kit.Loft(centres, radii, 16, (r, a) => dress ? top : r < 4 ? bottom : top, true, false);
        }

        static void Head(MeshKit kit, Look l, float s)
        {
            var skin = C(l.skin);
            var hair = C(l.hair);
            // Los chicos tienen la cabeza grande respecto del cuerpo.
            float big = l.height < 1.45f ? 1.16f : 1f;
            var chin = V(0f, 1.52f, 0f);
            var was = kit.Xform;
            kit.Skin = Band(Bone.Neck, 1.5f, Bone.Head, 1.56f);
            kit.Tube(V(0f, 1.44f, -.005f), V(0f, 1.57f, .004f), .052f * l.girth, .045f, 10, skin, false, false);
            kit.Xform = was * Matrix4x4.Translate(chin) * Matrix4x4.Scale(Vector3.one * big) * Matrix4x4.Translate(-chin);
            kit.Skin = _ => W(Bone.Head);

            var centre = V(0f, 1.62f, .006f);
            // Cabeza con mentón: se angosta hacia abajo.
            var levels = new[] { (-.098f, .03f, .034f, .026f), (-.085f, .052f, .06f, .018f), (-.055f, .072f, .08f, .008f),
                (-.02f, .086f, .09f, .002f), (.02f, .09f, .097f, 0f), (.058f, .084f, .093f, -.004f), (.088f, .065f, .072f, -.006f),
                (.105f, .035f, .04f, -.006f), (.11f, .008f, .01f, -.006f) };
            var centres = new Vector3[levels.Length];
            var radii = new Vector2[levels.Length];
            for (int i = 0; i < levels.Length; i++)
            {
                centres[i] = centre + V(0f, levels[i].Item1, levels[i].Item4);
                radii[i] = new Vector2(levels[i].Item2, levels[i].Item3);
            }
            kit.Loft(centres, radii, 16, (r, a) => skin, true, true);

            var white = Dim(0xe8e4dc, .8f);
            var dark = C(0x241812);
            foreach (var side in new[] { -1f, 1f })
            {
                kit.Ellipsoid(centre + V(side * .032f, .006f, .09f), V(.015f, .0095f, .007f), 7, 4, white);
                kit.Ellipsoid(centre + V(side * .031f, .006f, .0965f), V(.0068f, .0072f, .003f), 6, 4, dark);
                kit.Box(centre + V(side * .033f, .028f, .095f), V(.032f, .007f, .006f), Color.Lerp(hair, dark, .4f));
                kit.Ellipsoid(centre + V(side * .091f, -.004f, -.004f), V(.012f, .026f, .017f), 6, 4, skin * .9f);
            }
            kit.Ellipsoid(centre + V(0f, -.016f, .098f), V(.013f, .022f, .016f), 7, 5, Color.Lerp(skin, C(0xb05040), .15f));
            kit.Ellipsoid(centre + V(0f, -.052f, .088f), V(.026f, l.female ? .0085f : .006f, .008f), 8, 4,
                l.female ? C(0xa8303a) : C(0x8a4840));
            if (l.moustache) kit.Ellipsoid(centre + V(0f, -.039f, .092f), V(.036f, .009f, .011f), 9, 4, hair);
            if (l.glasses)
            {
                var frame = C(0x2a2426);
                foreach (var side in new[] { -1f, 1f })
                {
                    var eye = centre + V(side * .032f, .006f, .101f);
                    kit.Box(eye + V(0f, .016f, 0f), V(.042f, .004f, .004f), frame);
                    kit.Box(eye + V(0f, -.016f, 0f), V(.042f, .004f, .004f), frame);
                    kit.Box(eye + V(-.021f, 0f, 0f), V(.004f, .032f, .004f), frame);
                    kit.Box(eye + V(.021f, 0f, 0f), V(.004f, .032f, .004f), frame);
                    kit.Box(centre + V(side * .088f, .02f, .052f), V(.004f, .004f, .095f), frame);
                }
                kit.Box(centre + V(0f, .012f, .103f), V(.024f, .004f, .004f), frame);
            }

            switch (l.style)
            {
                case Hair.Bald:
                    HairShell(kit, centre, hair, a => .03f, a => Mathf.Lerp(-.035f, .03f, Mathf.Clamp01(a * 2f + .3f)), 1.045f);
                    break;
                case Hair.Cap:
                    HairShell(kit, centre, C(0x1c1410), a => .03f, a => a > .2f ? .03f : -.04f, 1.04f);
                    var cloth = C(l.hair == 0x1a120c ? 0x2856b0 : l.hair);
                    HairShell(kit, centre, cloth, a => .2f, a => Mathf.Lerp(.025f, .052f, Mathf.Clamp01(a)), 1.1f);
                    for (int i = 0; i < 1; i++)
                    {
                        kit.Quad(centre + V(-.065f, .052f, .085f), centre + V(-.04f, .045f, .175f), centre + V(.04f, .045f, .175f),
                            centre + V(.065f, .052f, .085f), cloth * .85f);
                        kit.Quad(centre + V(.065f, .052f, .085f), centre + V(.04f, .045f, .175f), centre + V(-.04f, .045f, .175f),
                            centre + V(-.065f, .052f, .085f), cloth * .7f);
                    }
                    break;
                default:
                    bool longer = l.style == Hair.Long;
                    // a = 1 adelante, -1 atrás.
                    HairShell(kit, centre, hair, a => .2f,
                        a => a > .55f ? .058f : longer ? (a > .15f ? -.03f : -.17f) : a > 0f ? .01f : -.055f, 1.14f);
                    if (l.style == Hair.Bun) kit.Ellipsoid(centre + V(0f, .06f, -.1f), V(.052f, .048f, .045f), 10, 7, hair);
                    break;
            }
            kit.Xform = was;
        }

        /// <summary>Casquete de pelo: llega, en cada dirección, hasta la altura que diga <paramref name="bottom"/>.</summary>
        static void HairShell(MeshKit kit, Vector3 head, Color color, System.Func<float, float> topOffset,
            System.Func<float, float> bottom, float puff)
        {
            const int Sides = 18, Rows = 7;
            const float Crown = .117f;
            Vector3 P(int i, int row)
            {
                float a = i * Mathf.PI * 2f / Sides;
                float forward = Mathf.Sin(a);
                float low = bottom(forward);
                // Más filas arriba: con filas parejas la cuerda corta por dentro y asoma la coronilla.
                float y = Mathf.Lerp(low, Crown, Mathf.Sin(row / (float)Rows * Mathf.PI * .5f));
                // Sigue el contorno de la cabeza; por debajo de las orejas cae derecho.
                float k = Mathf.Clamp01(1f - Mathf.Pow(Mathf.Max(0f, y - .0f) / Crown, 2.2f));
                float r = Mathf.Sqrt(k) * puff;
                if (y < 0f) r = puff * (1f + Mathf.Min(.1f, -y * .5f));
                return head + new Vector3(Mathf.Cos(a) * .09f * r, y, forward * .097f * r - .006f);
            }
            for (int i = 0; i < Sides; i++)
                for (int row = 0; row < Rows; row++)
                {
                    var shade = color * (i % 2 == 0 ? 1f : .86f);
                    shade.a = 1f;
                    Vector3 a = P(i, row), b = P(i, row + 1), c = P(i + 1, row + 1), d = P(i + 1, row);
                    kit.Quad(a, b, c, d, shade);
                    // La cara de adentro, para que el pelo largo no desaparezca de costado.
                    if (a.y < head.y) kit.Quad(d, c, b, a, shade * .7f);
                }
        }

        static void Arm(MeshKit kit, Look l, float side)
        {
            var upper = side < 0 ? Bone.ShoulderL : Bone.ShoulderR;
            var fore = side < 0 ? Bone.ElbowL : Bone.ElbowR;
            var skin = C(l.skin);
            var top = C(l.top);
            float g = Mathf.Lerp(1f, l.girth, .7f) * (l.female ? .9f : 1f);
            Vector3 At(float y, float x, float z = 0f) => V(side * x, y, z);

            // De abajo hacia arriba: codo, manga corta y hombro.
            kit.Skin = p => p.y < 1.15f ? Mix(fore, upper, Mathf.InverseLerp(1.08f, 1.15f, p.y))
                : p.y > 1.38f ? Mix(upper, Bone.Chest, Mathf.InverseLerp(1.38f, 1.44f, p.y) * .6f) : W(upper);
            var centres = new[] { At(1.09f, .226f), At(1.13f, .224f), At(1.23f, .217f), At(1.2301f, .217f), At(1.32f, .208f),
                At(1.39f, .192f), At(1.435f, .168f) };
            var radii = new[] { R(.033f), R(.037f), R(.042f), R(.052f), R(.055f), R(.056f), R(.02f) };
            Vector2 R(float r) => new Vector2(r * g, r * g);
            kit.Loft(centres, radii, 10, (ring, a) => ring >= 3 ? top : skin, false, true);

            kit.Skin = p => p.y > 1.07f ? Mix(fore, upper, Mathf.InverseLerp(1.07f, 1.14f, p.y)) : W(fore);
            kit.Loft(new[] { At(.845f, .246f), At(.92f, .241f), At(1.02f, .232f), At(1.09f, .226f), At(1.125f, .224f) },
                new[] { R(.022f), R(.027f), R(.037f), R(.034f), R(.03f) }, 10, (ring, a) => skin, false, false);

            // Mano: palma, dedos y pulgar.
            kit.Skin = _ => W(fore);
            kit.Ellipsoid(At(.8f, .248f, .004f), V(.019f, .05f, .034f) * g, 9, 6, skin);
            kit.Ellipsoid(At(.755f, .247f, .01f), V(.014f, .034f, .027f) * g, 7, 5, skin * .95f);
            kit.Tube(At(.825f, .236f, .022f), At(.775f, .225f, .045f), .012f * g, .008f * g, 6, skin, false, true);
        }

        static void Leg(MeshKit kit, Look l, float side)
        {
            var thigh = side < 0 ? Bone.HipL : Bone.HipR;
            var shin = side < 0 ? Bone.KneeL : Bone.KneeR;
            var foot = side < 0 ? Bone.FootL : Bone.FootR;
            var skin = C(l.skin);
            var cloth = C(l.bottom);
            float g = Mathf.Lerp(1f, l.girth, .7f);
            Vector3 At(float y, float x, float z = 0f) => V(side * x, y, z);
            Vector2 R(float x, float z = -1f) => new Vector2(x * g, (z < 0f ? x : z) * g);

            float hem = l.legs == Legs.Pants ? -1f : l.legs == Legs.Shorts ? .6f : 2f;
            float loose = l.legs == Legs.Pants ? 1.08f : 1f;

            kit.Skin = p => p.y < .54f ? Mix(shin, thigh, Mathf.InverseLerp(.44f, .54f, p.y))
                : p.y > .84f ? Mix(thigh, Bone.Hips, Mathf.InverseLerp(.84f, .97f, p.y) * .7f) : W(thigh);
            var centres = new[] { At(.45f, .1f), At(.5f, .1f, .004f), At(.599f, .1f), At(.6f, .1f), At(.75f, .098f), At(.87f, .092f),
                At(.95f, .08f) };
            var radii = new[] { R(.042f * loose), R(.047f * loose), R(.056f * loose), R(.062f), R(.072f), R(.082f), R(.05f) };
            kit.Loft(centres, radii, 11, (ring, a) => centres[ring].y >= hem ? cloth : skin, false, true);

            kit.Skin = p => p.y > .45f ? Mix(shin, thigh, Mathf.InverseLerp(.45f, .55f, p.y))
                : p.y < .09f ? Mix(shin, foot, Mathf.InverseLerp(.09f, .05f, p.y)) : W(shin);
            var lower = l.legs == Legs.Pants ? cloth : skin;
            var cuff = l.legs == Legs.Pants ? 1.18f : 1f;
            kit.Loft(new[] { At(.06f, .105f), At(.1f, .105f), At(.22f, .104f, -.004f), At(.36f, .102f, -.012f), At(.45f, .1f), At(.53f, .1f) },
                new[] { R(.032f * cuff * cuff), R(.031f * cuff * cuff), R(.038f * cuff), R(.05f * cuff), R(.042f * loose), R(.043f) }, 11,
                (ring, a) => lower, false, false);

            kit.Skin = _ => W(foot);
            var shoe = C(l.shoes);
            kit.Loft(new[] { At(0f, .107f, .045f), At(.018f, .107f, .045f), At(.05f, .107f, .04f), At(.078f, .106f, .02f), At(.092f, .105f, 0f) },
                new[] { R(.048f, .118f), R(.052f, .124f), R(.048f, .112f), R(.038f, .075f), R(.03f, .038f) }, 12,
                (ring, a) => ring < 2 ? Dim(l.shoes, .45f) : shoe, true, true);

            // La sombra de contacto bajo cada pie: sin ella de noche parecen flotar.
            kit.Disc(At(.004f, .112f, .035f), Vector3.up, .1f, 10, Dim(0x2a2216, .8f));

            if (l.legs != Legs.Skirt) return;
            // La pollera: media para cada pierna, así sentada acompaña los muslos.
            float hemY = l.female && l.top == 0x8a62b8 ? .62f : .52f;
            kit.Skin = p =>
            {
                float k = Mathf.InverseLerp(1.02f, .8f, p.y);
                float follow = k * Mathf.Clamp01(.6f + side * p.x * 4f);
                return Mix(Bone.Hips, thigh, follow);
            };
            const int Sides = 9, Rows = 6;
            Vector3 P(int row, int i)
            {
                float k = row / (float)Rows;
                float y = Mathf.Lerp(hemY, 1.05f, k);
                float a = (side < 0 ? 90f + i * 180f / Sides : -90f + i * 180f / Sides) * Mathf.Deg2Rad;
                // Ancha hasta la cadera: si se angosta antes, el muslo la atraviesa.
                float rx = Mathf.Lerp(.235f, .128f, Mathf.Pow(k, 2.2f)) * l.girth;
                float rz = Mathf.Lerp(.18f, .094f, Mathf.Pow(k, 2.2f)) * l.girth;
                float fold = 1f + (i % 2 == 0 ? .045f : -.02f) * (1f - k);
                return new Vector3(Mathf.Cos(a) * rx * fold, y, Mathf.Sin(a) * rz * fold);
            }
            for (int row = 0; row < Rows; row++)
                for (int i = 0; i < Sides; i++)
                {
                    var shade = cloth * (i % 2 == 0 ? 1f : .85f);
                    shade.a = 1f;
                    Vector3 a = P(row, i), b = P(row + 1, i), c = P(row + 1, i + 1), d = P(row, i + 1);
                    kit.Quad(a, b, c, d, shade);
                    kit.Quad(d, c, b, a, shade * .5f);
                }
        }

        // --- El perro ---

        static void Dog(Transform group, Material material)
        {
            var go = new GameObject("perro");
            go.transform.SetParent(group, false);
            var names = new[] { "cuerpo", "cabeza", "cola", "pata di", "pata dd", "pata ti", "pata td" };
            var joints = new[]
            {
                V(0f, .36f, 0f), V(0f, .43f, .24f), V(0f, .41f, -.27f),
                V(-.085f, .32f, .19f), V(.085f, .32f, .19f), V(-.085f, .32f, -.19f), V(.085f, .32f, -.19f)
            };
            var bones = new Transform[joints.Length];
            for (int i = 0; i < joints.Length; i++)
            {
                bones[i] = new GameObject(names[i]).transform;
                bones[i].SetParent(i == 0 ? go.transform : bones[0], false);
                bones[i].localPosition = i == 0 ? joints[0] : joints[i] - joints[0];
            }

            var fur = C(0x9a6a38);
            var light = C(0xd8b888);
            var dark = C(0x3a2618);
            var kit = new MeshKit();
            // El tronco se arma parado y se acuesta sobre +Z.
            kit.Skin = _ => new BoneWeight { boneIndex0 = 0, weight0 = 1f };
            kit.Xform = Matrix4x4.TRS(V(0f, .36f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one);
            kit.Loft(new[] { V(0f, -.3f, .01f), V(0f, -.24f, 0f), V(0f, -.1f, .01f), V(0f, .08f, -.008f), V(0f, .2f, -.006f), V(0f, .28f, -.02f) },
                new[] { new Vector2(.05f, .055f), new Vector2(.11f, .11f), new Vector2(.095f, .095f), new Vector2(.12f, .128f),
                    new Vector2(.105f, .115f), new Vector2(.05f, .06f) }, 12,
                (r, a) => Mathf.Sin(a) > .55f ? light : r < 2 && Mathf.Sin(a) < -.6f ? dark : fur);
            kit.Xform = Matrix4x4.identity;

            kit.Skin = _ => new BoneWeight { boneIndex0 = 1, weight0 = 1f };
            kit.Tube(V(0f, .38f, .2f), V(0f, .49f, .3f), .07f, .055f, 9, fur, false, false);
            kit.Ellipsoid(V(0f, .515f, .325f), V(.082f, .078f, .085f), 11, 8, fur);
            kit.Tube(V(0f, .5f, .37f), V(0f, .485f, .465f), .045f, .028f, 9, light, false, true);
            kit.Ellipsoid(V(0f, .495f, .468f), V(.02f, .016f, .015f), 7, 5, dark);
            foreach (var side in new[] { -1f, 1f })
            {
                kit.Ellipsoid(V(side * .034f, .538f, .395f), V(.012f, .012f, .008f), 6, 4, C(0x120c08));
                // Orejas paradas de perro de la calle.
                Vector3 a = V(side * .025f, .575f, .31f), b = V(side * .082f, .545f, .3f), c = V(side * .085f, .64f, .3f);
                kit.Triangle(a, b, c, dark);
                kit.Triangle(a, c, b, dark);
            }

            kit.Skin = _ => new BoneWeight { boneIndex0 = 2, weight0 = 1f };
            kit.Tube(V(0f, .41f, -.27f), V(0f, .51f, -.37f), .032f, .024f, 7, fur, false, false);
            kit.Tube(V(0f, .51f, -.37f), V(0f, .61f, -.385f), .024f, .008f, 7, light, false, true);

            for (int i = 3; i < 7; i++)
            {
                int bone = i;
                kit.Skin = _ => new BoneWeight { boneIndex0 = bone, weight0 = 1f };
                var hip = joints[i];
                kit.Tube(V(hip.x, .035f, hip.z + .01f), hip + V(0f, .03f, 0f), .026f, .048f, 8, fur, false, false);
                kit.Ellipsoid(V(hip.x, .025f, hip.z + .028f), V(.032f, .025f, .045f), 8, 5, light);
            }

            var bind = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) bind[i] = bones[i].worldToLocalMatrix * go.transform.localToWorldMatrix;
            var mesh = kit.Save($"{StreetBuilder.MeshesFolder}/perro.asset", bind);
            Skin(go, mesh, material, bones, new Bounds(Vector3.zero, V(1.2f, 1.2f, 1.2f)));

            go.transform.SetPositionAndRotation(V(-1.9f, 0f, -7.7f), Quaternion.Euler(0f, 20f, 0f));
            var dog = go.AddComponent<Dog>();
            dog.bones = bones;
            var car = StreetBuilder.CarSpot;
            dog.route = new[] { V(.9f, 0f, -7.7f), V(4.3f, 0f, -6.2f), V(5.6f, 0f, -4.75f), V(car.x, car.y, car.z) };
        }
    }
}
