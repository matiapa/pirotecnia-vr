using System;
using System.IO;
using Pirotecnia;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Object = UnityEngine.Object;

namespace Pirotecnia.EditorTools
{
    /// <summary>
    /// Genera mallas, etiquetas y prefabs. El origen de cada prefab es su base (o la punta de abajo de su
    /// varilla) y su eje es +Y. Idempotente: reescribe los mismos assets y conserva los GUID.
    /// </summary>
    public static class PrefabBuilder
    {
        public const string PrefabsFolder = "Assets/Pirotecnia/Prefabs";
        public const string MeshesFolder = "Assets/Pirotecnia/Meshes";
        const string MaterialPath = "Assets/Pirotecnia/Materials/Objetos.mat";

        public static readonly string[] BombNames =
            { "Peonia", "Crisantemo", "Sauce", "Palmera", "Crossette", "Cracker", "Estrobo", "Anillo" };

        static readonly Color Wood = new Color(.66f, .47f, .26f), Cardboard = new Color(.55f, .4f, .25f),
            Red = new Color(.72f, .06f, .05f), Dark = new Color(.035f, .03f, .03f), Clay = new Color(.34f, .2f, .12f),
            Metal = new Color(.62f, .64f, .68f), Glass = new Color(.06f, .22f, .1f), Gold = new Color(.8f, .62f, .2f);

        static Material material;

        public static GameObject Load(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsFolder}/{name}.prefab");

        public static string[] Names()
        {
            var names = new System.Collections.Generic.List<string> { "Canita", "Candela", "Mortero" };
            foreach (var b in BombNames) names.Add("Bomba_" + b);
            names.AddRange(CatalogBuilder.CakeNames);
            names.AddRange(new[] { "Estrellita", "Bengala", "Volcan", "Bateria", "Petardo", "Encendedor", "Botella" });
            return names.ToArray();
        }

        public static void BuildAll()
        {
            CatalogBuilder.BuildEffects();
            CatalogBuilder.BuildCakes();
            Directory.CreateDirectory(PrefabsFolder);
            Directory.CreateDirectory(MeshesFolder);
            AssetDatabase.Refresh();
            BuildMaterial();

            BuildRocket();
            BuildCandle();
            BuildMortar();
            foreach (var bomb in BombNames) BuildBomb(bomb);
            Cake("Torta_Perlas", .18f, .18f, .12f, 4f, new Color(.1f, .2f, .5f), 6, 8);
            Cake("Torta_Crackling", .14f, .14f, .13f, 3f, new Color(.08f, .35f, .2f), 4, 5);
            Cake("Torta_CometasDorados", .2f, .2f, .16f, 6f, new Color(.1f, .08f, .1f), 5, 5);
            Cake("Torta_Giratorios", .23f, .23f, .17f, 7.5f, new Color(.3f, .1f, .45f), 6, 6);
            Cake("Torta_ColaDeCaballo", .26f, .24f, .18f, 9f, Red, 7, 7);
            Cake("Torta_Abanico", .38f, .22f, .17f, 10f, new Color(.9f, .7f, .1f), 12, 7);
            BuildSparkler();
            BuildFlare();
            BuildVolcano();
            BuildBattery();
            BuildPetard();
            BuildLighter();
            BuildBottle();
            BuildExtraCakes();
            AssetDatabase.SaveAssets();
            Debug.Log("Prefabs en " + PrefabsFolder);
        }

        /// <summary>Un prefab por cada torta agregada en los datos, con caja y etiqueta comunes.</summary>
        public static void BuildExtraCakes()
        {
            if (material == null) material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            foreach (var name in CatalogBuilder.ExtraCakes())
                Cake(name, .22f, .18f, .16f, 6f, new Color(.05f, .4f, .45f), 5, 5, "Torta_Perlas");
        }

        static void BuildMaterial()
        {
            var atlas = LabelArt.Build();
            material = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Pirotecnia/World"));
                AssetDatabase.CreateAsset(material, MaterialPath);
            }
            material.SetTexture("_BaseMap", atlas);
            // De noche y sobre la mesa hay que poder leer las etiquetas.
            material.SetFloat("_Emission", .05f);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
        }

        // --- Piezas comunes ---

        static GameObject Root(string name, float mass, bool grab = true)
        {
            var go = new GameObject(name);
            var body = go.AddComponent<Rigidbody>();
            body.mass = mass;
            if (grab) go.AddComponent<XRGrabInteractable>();
            return go;
        }

        static MeshRenderer Part(Transform parent, string name, MeshKit kit, string meshName)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = kit.Save($"{MeshesFolder}/{meshName}.asset");
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return renderer;
        }

        static Fuse AddFuse(Transform parent, Vector3 at, Vector3 tip, float seconds, float hold = .5f)
        {
            var go = new GameObject("mecha");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = at;
            var fuse = go.AddComponent<Fuse>();
            fuse.seconds = seconds;
            fuse.holdToLight = hold;
            if (tip != Vector3.zero)
            {
                var point = new GameObject("punta").transform;
                point.SetParent(go.transform, false);
                point.localPosition = tip;
                fuse.tip = point;
            }
            return fuse;
        }

        static BoxCollider AddBox(GameObject go, Vector3 center, Vector3 size)
        {
            var c = go.AddComponent<BoxCollider>();
            c.center = center;
            c.size = size;
            return c;
        }

        static CapsuleCollider AddCapsule(GameObject go, Vector3 center, float radius, float height, int direction = 1)
        {
            var c = go.AddComponent<CapsuleCollider>();
            c.center = center;
            c.radius = radius;
            c.height = height;
            c.direction = direction;
            return c;
        }

        static void Save(GameObject go)
        {
            // Los colliders del agarre van explícitos: ningún trigger hijo tiene que contar.
            if (go.TryGetComponent(out XRGrabInteractable grab))
            {
                grab.colliders.Clear();
                foreach (var c in go.GetComponentsInChildren<Collider>())
                    if (!c.isTrigger) grab.colliders.Add(c);
            }
            PrefabUtility.SaveAsPrefabAsset(go, $"{PrefabsFolder}/{go.name}.prefab");
            Object.DestroyImmediate(go);
        }

        // --- Los artefactos ---

        static void BuildRocket()
        {
            var go = Root("Canita", .045f);
            var kit = new MeshKit();
            kit.Box(new Vector3(0f, .215f, 0f), new Vector3(.006f, .43f, .006f), Wood);
            // La carga va atada al costado de la varilla.
            var label = LabelArt.Uv("Canita");
            kit.Tube(new Vector3(.015f, .355f, 0f), new Vector3(.015f, .465f, 0f), .013f, .013f, 10, Red, true, true, label, 2, vertical: true);
            kit.Tube(new Vector3(.015f, .465f, 0f), new Vector3(.015f, .505f, 0f), .0145f, .001f, 10, new Color(.1f, .2f, .55f));
            kit.Tube(new Vector3(.004f, .375f, 0f), new Vector3(.004f, .381f, 0f), .014f, .014f, 8, Dark);
            kit.Tube(new Vector3(.004f, .43f, 0f), new Vector3(.004f, .436f, 0f), .014f, .014f, 8, Dark);
            Part(go.transform, "modelo", kit, "canita");
            AddCapsule(go, new Vector3(0f, .2f, 0f), .006f, .4f);
            AddCapsule(go, new Vector3(.01f, .43f, 0f), .018f, .16f);
            var rocket = go.AddComponent<Rocket>();
            rocket.bang = CatalogBuilder.LoadRocketBang();
            rocket.motorSeconds = 1.1f;
            rocket.headY = .43f;
            rocket.fuse = AddFuse(go.transform, new Vector3(.02f, .356f, 0f), new Vector3(.03f, -.04f, 0f), 3f);
            var attach = new GameObject("agarre").transform;
            attach.SetParent(go.transform, false);
            attach.localPosition = new Vector3(0f, .16f, 0f);
            go.GetComponent<XRGrabInteractable>().attachTransform = attach;
            Save(go);
        }

        static void BuildCandle()
        {
            var go = Root("Candela", .16f);
            var kit = new MeshKit();
            var label = LabelArt.Uv("Candela");
            kit.Tube(Vector3.zero, new Vector3(0f, .05f, 0f), .02f, .02f, 10, new Color(.1f, .15f, .4f));
            kit.Tube(new Vector3(0f, .05f, 0f), new Vector3(0f, .22f, 0f), .017f, .017f, 12, Red, false, false);
            kit.Tube(new Vector3(0f, .22f, 0f), new Vector3(0f, .34f, 0f), .0172f, .0172f, 12, Red, false, false, label, 2, vertical: true);
            kit.Tube(new Vector3(0f, .34f, 0f), new Vector3(0f, .4f, 0f), .017f, .017f, 12, Red, false, false);
            kit.Disc(new Vector3(0f, .4f, 0f), Vector3.up, .017f, 12, Cardboard, .012f);
            kit.Disc(new Vector3(0f, .398f, 0f), Vector3.up, .012f, 12, Dark);
            var model = Part(go.transform, "modelo", kit, "candela").transform;
            AddCapsule(go, new Vector3(0f, .2f, 0f), .019f, .4f);
            // Una base chata para que se pare sola.
            AddBox(go, new Vector3(0f, .008f, 0f), new Vector3(.044f, .016f, .044f));
            var launcher = go.AddComponent<TubeLauncher>();
            launcher.def = CatalogBuilder.LoadCake("Candela");
            launcher.tail = CatalogBuilder.Load("Peonia").rising;
            launcher.mouthHeight = .405f;
            launcher.mouthArea = Vector2.zero;
            launcher.handheld = true;
            launcher.model = model;
            go.AddComponent<Stake>();
            launcher.fuse = AddFuse(go.transform, new Vector3(.006f, .398f, 0f), new Vector3(.02f, .055f, 0f), 4f);
            Save(go);
        }

        static void BuildMortar()
        {
            const float Inner = .0325f, Outer = .038f, Top = .4f, Base = .022f;
            var go = Root("Mortero", 1.6f);
            var kit = new MeshKit();
            kit.Box(new Vector3(0f, Base * .5f, 0f), new Vector3(.17f, Base, .17f), Wood);
            var tube = new Color(.09f, .1f, .12f);
            kit.Tube(new Vector3(0f, Base, 0f), new Vector3(0f, Top, 0f), Outer, Outer, 16, tube, false, false);
            kit.Tube(new Vector3(0f, Base, 0f), new Vector3(0f, Top, 0f), Inner, Inner, 16, Dark, false, false, inside: true);
            kit.Disc(new Vector3(0f, Top, 0f), Vector3.up, Outer, 16, new Color(.3f, .32f, .36f), Inner);
            kit.Disc(new Vector3(0f, Base + .004f, 0f), Vector3.up, Inner, 16, Dark);
            kit.Tube(new Vector3(0f, Base, 0f), new Vector3(0f, .07f, 0f), Outer + .006f, Outer + .002f, 16, Metal);
            kit.Tube(new Vector3(0f, .3f, 0f), new Vector3(0f, .325f, 0f), Outer + .0015f, Outer + .0015f, 16,
                new Color(.85f, .65f, .05f), false, false);
            Part(go.transform, "modelo", kit, "mortero");
            AddBox(go, new Vector3(0f, Base * .5f, 0f), new Vector3(.17f, Base, .17f));
            // Paredes huecas: un anillo de tablitas.
            for (int i = 0; i < 8; i++)
            {
                var wall = new GameObject("pared " + i).transform;
                wall.SetParent(go.transform, false);
                wall.localRotation = Quaternion.Euler(0f, i * 45f, 0f);
                wall.localPosition = wall.localRotation * new Vector3(0f, (Top + Base) * .5f, (Inner + Outer) * .5f);
                AddBox(wall.gameObject, Vector3.zero, new Vector3(.031f, Top - Base, Outer - Inner + .001f));
            }
            var mortar = go.AddComponent<Mortar>();
            mortar.mouthY = Top;
            mortar.bottomY = Base + .006f;
            mortar.rimRadius = Outer;
            Save(go);
        }

        static void BuildBomb(string effect)
        {
            var go = Root("Bomba_" + effect, .13f);
            var def = CatalogBuilder.Load(effect);
            var kit = new MeshKit();
            var label = LabelArt.Uv("Bomba_" + effect);
            var wrap = Color.Lerp(Cardboard, def.colorA, .25f);
            // Carga de impulsión abajo, bola envuelta arriba.
            kit.Tube(Vector3.zero, new Vector3(0f, .022f, 0f), .022f, .026f, 12, Cardboard);
            kit.Ball(new Vector3(0f, MortarShell.CenterY, 0f), .031f, 16, 8, wrap, label);
            kit.Tube(new Vector3(0f, .076f, 0f), new Vector3(0f, .083f, 0f), .008f, .006f, 8, Cardboard);
            Part(go.transform, "modelo", kit, "bomba_" + effect.ToLowerInvariant());
            var sphere = go.AddComponent<SphereCollider>();
            sphere.center = new Vector3(0f, MortarShell.CenterY, 0f);
            sphere.radius = .031f;
            AddBox(go, new Vector3(0f, .011f, 0f), new Vector3(.036f, .022f, .036f));
            var shell = go.AddComponent<MortarShell>();
            shell.effect = def;
            // Mecha larga, colgando hacia un costado.
            shell.fuse = AddFuse(go.transform, new Vector3(0f, .083f, 0f), new Vector3(.085f, -.012f, 0f), 5f);
            Save(go);
        }

        static void Cake(string name, float width, float depth, float height, float mass, Color colour, int columns, int rows,
            string labelName = null)
        {
            var go = Root(name, mass);
            var kit = new MeshKit();
            var label = LabelArt.Uv(labelName ?? name);
            var top = Color.Lerp(colour, Color.white, .08f);
            kit.Box(new Vector3(0f, height * .5f, 0f), new Vector3(width, height, depth), colour, label, top);
            // Zócalo de cartón y bocas de los tubos.
            kit.Box(new Vector3(0f, .006f, 0f), new Vector3(width + .006f, .012f, depth + .006f), Cardboard);
            float radius = Mathf.Min(width / (columns + .5f), depth / (rows + .5f)) * .42f;
            for (int c = 0; c < columns; c++)
                for (int r = 0; r < rows; r++)
                {
                    var at = new Vector3((c + .5f) / columns * width * .9f - width * .45f, height + .0008f,
                        (r + .5f) / rows * depth * .9f - depth * .45f);
                    kit.Disc(at, Vector3.up, radius, 8, Cardboard, radius * .72f);
                    kit.Disc(at + Vector3.down * .0003f, Vector3.up, radius * .72f, 8, Dark);
                }
            // Faja de papel donde sale la mecha: arriba y a la derecha del frente, para quien está ante la mesa.
            kit.Box(new Vector3(width * .5f - .022f, height - .012f, -depth * .5f - .0012f), new Vector3(.03f, .022f, .002f), Gold);
            Part(go.transform, "modelo", kit, name.ToLowerInvariant());
            AddBox(go, new Vector3(0f, height * .5f, 0f), new Vector3(width + .006f, height, depth + .006f));
            var launcher = go.AddComponent<TubeLauncher>();
            launcher.def = CatalogBuilder.LoadCake(name);
            launcher.tail = CatalogBuilder.Load("Peonia").rising;
            launcher.mouthHeight = height + .005f;
            launcher.mouthArea = new Vector2(width * .9f, depth * .9f);
            launcher.fuse = AddFuse(go.transform, new Vector3(width * .5f - .022f, height - .008f, -depth * .5f - .003f),
                new Vector3(.002f, .02f, -.054f), 5f);
            Save(go);
        }

        static HandFlare Flare(GameObject go, bool sparkler, float tipY, float endY, float wire, float coat, Color coating, float seconds)
        {
            var rodGo = new GameObject("vara");
            rodGo.transform.SetParent(go.transform, false);
            var filter = rodGo.AddComponent<MeshFilter>();
            var renderer = rodGo.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            var flare = go.AddComponent<HandFlare>();
            flare.sparkler = sparkler;
            flare.burnSeconds = seconds;
            flare.tipY = tipY;
            flare.endY = endY;
            flare.wireRadius = wire;
            flare.coatRadius = coat;
            flare.coat = coating;
            flare.rod = filter;
            flare.material = material;
            flare.fuse = AddFuse(go.transform, new Vector3(0f, tipY, 0f), Vector3.zero, .05f, 1f);
            return flare;
        }

        static void BuildSparkler()
        {
            var go = Root("Estrellita", .02f);
            Flare(go, true, .2f, .085f, .0011f, .0036f, new Color(.3f, .28f, .27f), 40f);
            AddCapsule(go, new Vector3(0f, .1f, 0f), .006f, .2f);
            Save(go);
        }

        static void BuildFlare()
        {
            var go = Root("Bengala", .07f);
            var flare = Flare(go, false, .3f, .13f, .004f, .0095f, new Color(.62f, .55f, .42f), 45f);
            var kit = new MeshKit();
            kit.Tube(new Vector3(0f, .1f, 0f), new Vector3(0f, .128f, 0f), .011f, .011f, 10, Color.white);
            flare.band = Part(go.transform, "banda", kit, "bengala_banda");
            var label = new MeshKit();
            label.Tube(new Vector3(0f, .03f, 0f), new Vector3(0f, .097f, 0f), .0055f, .0055f, 10, Wood, true, false,
                LabelArt.Uv("Bengala"));
            label.Tube(Vector3.zero, new Vector3(0f, .03f, 0f), .0052f, .0052f, 8, Wood);
            Part(go.transform, "mango", label, "bengala_mango");
            AddCapsule(go, new Vector3(0f, .15f, 0f), .01f, .3f);
            Save(go);
        }

        static void BuildVolcano()
        {
            const float Height = .165f;
            var go = Root("Volcan", .45f);
            var kit = new MeshKit();
            var label = LabelArt.Uv("Volcan");
            kit.Tube(Vector3.zero, new Vector3(0f, .012f, 0f), .078f, .076f, 18, Cardboard);
            kit.Tube(new Vector3(0f, .012f, 0f), new Vector3(0f, .15f, 0f), .072f, .029f, 18, Red, false, false, label, 3);
            kit.Tube(new Vector3(0f, .15f, 0f), new Vector3(0f, Height, 0f), .029f, .025f, 18, Gold, false, false);
            kit.Disc(new Vector3(0f, Height, 0f), Vector3.up, .025f, 18, Gold, .017f);
            kit.Tube(new Vector3(0f, Height - .012f, 0f), new Vector3(0f, Height, 0f), .017f, .017f, 18, Cardboard, false, false,
                inside: true);
            // Tierra seca en el fondo de la boca.
            kit.Disc(new Vector3(0f, Height - .009f, 0f), Vector3.up, .017f, 18, Clay);
            kit.Tube(new Vector3(.004f, Height - .009f, .003f), new Vector3(.004f, Height - .006f, .003f), .006f, .002f, 5, Clay * 1.3f);
            kit.Tube(new Vector3(-.006f, Height - .009f, -.004f), new Vector3(-.006f, Height - .0065f, -.004f), .005f, .002f, 5, Clay * .7f);
            Part(go.transform, "modelo", kit, "volcan");
            AddBox(go, new Vector3(0f, .025f, 0f), new Vector3(.13f, .05f, .13f));
            AddCapsule(go, new Vector3(0f, .09f, 0f), .042f, .15f);
            var fountain = go.AddComponent<Fountain>();
            fountain.mouthHeight = Height;
            fountain.fuse = AddFuse(go.transform, new Vector3(.018f, Height - .002f, 0f), new Vector3(.045f, .012f, 0f), 3f);
            Save(go);
        }

        static void BuildBattery()
        {
            const int Pairs = 50;
            const float Spacing = .0088f, Length = Pairs * Spacing, Radius = .0042f;
            var go = Root("Bateria", .28f);
            var crackers = new MeshKit();
            int perCracker = 0;
            // El primero en la malla es el primero que revienta: desde la punta de la mecha.
            for (int i = 0; i < Pairs * 2; i++)
            {
                int pair = i / 2;
                float side = i % 2 == 0 ? 1f : -1f;
                float x = -Length * .5f + (pair + .5f) * Spacing;
                float wave = Mathf.Sin(pair * .9f) * .002f;
                var inner = new Vector3(x, Radius + .001f, side * .003f);
                var outer = new Vector3(x + .006f * side * .3f, Radius + .001f + Mathf.Abs(wave), side * .038f + wave);
                int before = crackers.VertexCount;
                var colour = pair % 9 == 4 ? new Color(.85f, .62f, .12f) : Red * (pair % 2 == 0 ? 1f : .8f);
                colour.a = 1f;
                crackers.Tube(inner, outer, Radius, Radius, 5, colour, true, true);
                perCracker = crackers.VertexCount - before;
            }
            var braid = new MeshKit();
            braid.Box(new Vector3(0f, .005f, 0f), new Vector3(Length + .02f, .005f, .007f), new Color(.55f, .5f, .4f));
            braid.Box(new Vector3(Length * .5f + .022f, .006f, 0f), new Vector3(.03f, .012f, .05f), Red, LabelArt.Uv("Bateria"));
            braid.Face(new Vector3(Length * .5f + .022f, .0125f, 0f), Vector3.up, Vector3.left, .05f, .03f, Color.white,
                LabelArt.Uv("Bateria"));
            var renderer = Part(go.transform, "petardos", crackers, "bateria_petardos");
            Part(go.transform, "trenza", braid, "bateria_trenza");
            AddBox(go, new Vector3(.018f, .006f, 0f), new Vector3(Length + .045f, .012f, .08f));
            go.AddComponent<Hanger>().top = new Vector3(Length * .5f + .037f, .006f, 0f);
            var battery = go.AddComponent<FirecrackerString>();
            battery.count = Pairs * 2;
            battery.seconds = 8f;
            battery.vertsPerCracker = perCracker;
            battery.crackers = renderer.GetComponent<MeshFilter>();
            battery.fuse = AddFuse(go.transform, new Vector3(-Length * .5f - .01f, .005f, 0f), new Vector3(-.045f, .008f, .012f), 3f);
            Save(go);
        }

        static void BuildPetard()
        {
            var go = Root("Petardo", .02f);
            var kit = new MeshKit();
            kit.Tube(new Vector3(0f, .004f, 0f), new Vector3(0f, .061f, 0f), .0095f, .0095f, 12, Red, false, false,
                LabelArt.Uv("Petardo"), 2, vertical: true);
            kit.Tube(Vector3.zero, new Vector3(0f, .004f, 0f), .0102f, .0102f, 12, Cardboard);
            kit.Tube(new Vector3(0f, .061f, 0f), new Vector3(0f, .066f, 0f), .0102f, .0102f, 12, Cardboard);
            Part(go.transform, "modelo", kit, "petardo");
            AddCapsule(go, new Vector3(0f, .033f, 0f), .0102f, .066f);
            var petard = go.AddComponent<Firecracker>();
            petard.centerY = .033f;
            petard.fuse = AddFuse(go.transform, new Vector3(0f, .066f, 0f), new Vector3(.008f, .034f, 0f), 3f);
            Save(go);
        }

        static void BuildLighter()
        {
            var go = Root("Encendedor", .035f);
            var kit = new MeshKit();
            var plastic = new Color(.1f, .35f, .75f);
            kit.Box(new Vector3(0f, -.008f, 0f), new Vector3(.026f, .066f, .013f), plastic);
            kit.Box(new Vector3(0f, .028f, 0f), new Vector3(.0265f, .008f, .0135f), Metal);
            kit.Box(new Vector3(-.008f, .038f, 0f), new Vector3(.01f, .013f, .0135f), Metal);
            kit.Tube(new Vector3(.006f, .035f, -.0045f), new Vector3(.006f, .035f, .0045f), .0052f, .0052f, 10, Dark);
            kit.Box(new Vector3(.012f, .033f, 0f), new Vector3(.007f, .004f, .008f), Red);
            Part(go.transform, "modelo", kit, "encendedor");
            AddBox(go, new Vector3(0f, 0f, 0f), new Vector3(.028f, .085f, .016f));
            var lighter = go.AddComponent<Lighter>();
            lighter.flamePoint = new Vector3(0f, .045f, 0f);
            Save(go);
        }

        static void BuildBottle()
        {
            var go = Root("Botella", .65f);
            var kit = new MeshKit();
            kit.Lathe(new[]
            {
                new Vector2(.038f, 0f), new Vector2(.043f, .008f), new Vector2(.043f, .17f), new Vector2(.037f, .2f),
                new Vector2(.017f, .235f), new Vector2(.0145f, .28f), new Vector2(.0165f, .284f), new Vector2(.0165f, .3f)
            }, 16, Glass);
            kit.Disc(Vector3.zero, Vector3.down, .038f, 16, Glass * .6f);
            kit.Disc(new Vector3(0f, .3f, 0f), Vector3.up, .0165f, 16, Glass * 1.6f, .011f);
            kit.Disc(new Vector3(0f, .299f, 0f), Vector3.up, .011f, 16, Dark);
            kit.Tube(new Vector3(0f, .06f, 0f), new Vector3(0f, .14f, 0f), .0436f, .0436f, 18, Color.white, false, false,
                LabelArt.Uv("Sidra"), 3);
            kit.Tube(new Vector3(0f, .245f, 0f), new Vector3(0f, .275f, 0f), .0158f, .0152f, 16, Gold, false, false);
            Part(go.transform, "modelo", kit, "botella");
            AddCapsule(go, new Vector3(0f, .1f, 0f), .043f, .2f);
            AddCapsule(go, new Vector3(0f, .25f, 0f), .017f, .1f);
            AddBox(go, new Vector3(0f, .006f, 0f), new Vector3(.064f, .012f, .064f));

            var neck = new GameObject("pico");
            neck.transform.SetParent(go.transform, false);
            neck.transform.localPosition = new Vector3(0f, .3f, 0f);
            var trigger = neck.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = .06f;
            var holder = neck.AddComponent<BottleHolder>();
            var attach = new GameObject("encastre").transform;
            attach.SetParent(neck.transform, false);
            holder.attachTransform = attach;
            holder.showInteractableHoverMeshes = false;
            holder.recycleDelayTime = .5f;
            Save(go);
        }
    }
}
