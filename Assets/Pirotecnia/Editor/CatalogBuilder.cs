using System.Collections.Generic;
using System.IO;
using System.Linq;
using Pirotecnia;
using UnityEditor;
using UnityEngine;

namespace Pirotecnia.EditorTools
{
    /// <summary>Genera el catálogo de efectos. Idempotente: reescribe los mismos assets y conserva los GUID.</summary>
    public static class CatalogBuilder
    {
        public const string EffectsFolder = "Assets/Pirotecnia/Data/Effects";
        const string MaterialsFolder = "Assets/Pirotecnia/Materials/Resources";

        public static readonly string[] Names =
        {
            "Peonia", "Crisantemo", "Sauce", "Palmera", "Crossette",
            "Cracker", "Estrobo", "Anillo", "Perla", "CometaCrackling",
            "CometaDorado", "EstruendoTitanio", "GiratorioPlata", "GiratorioOro", "BombaAzul",
            "BombaRoja", "ColaDeCaballo", "BombaCracker", "CrossetteRoja", "CrossetteVerde"
        };

        static readonly Color Rojo = new Color(1f, .09f, .05f), Verde = new Color(.1f, 1f, .2f), Azul = new Color(.13f, .3f, 1f),
            Amarillo = new Color(1f, .82f, .1f), Violeta = new Color(.68f, .12f, 1f), Blanco = new Color(.92f, .95f, 1f),
            Celeste = new Color(.25f, .75f, 1f), Plata = new Color(.75f, .8f, .9f), Oro = new Color(1f, .62f, .14f),
            Ambar = new Color(1f, .4f, .04f);

        public static EffectDef Load(string name) => AssetDatabase.LoadAssetAtPath<EffectDef>($"{EffectsFolder}/{name}.asset");

        public static void BuildEffects()
        {
            Directory.CreateDirectory(EffectsFolder);
            Directory.CreateDirectory(MaterialsFolder);
            AssetDatabase.Refresh();
            BuildMaterial("Estrella", "Pirotecnia/Star");
            BuildMaterial("Humo", "Pirotecnia/Smoke");
            BuildMaterial("Chispa", "Pirotecnia/Spark");
            // La mecha brilla un poco sola: de noche hay que poder encontrarle la punta.
            var mecha = BuildMaterial("Mecha", "Pirotecnia/World");
            mecha.SetFloat("_Emission", .45f);
            EditorUtility.SetDirty(mecha);

            var subida = BuildSub("Peonia", "Subida", d =>
            {
                Set(d, StarPattern.Comet, Oro, Oro, 2f, 1, life: 2.5f, trail: .7f, size: .55f);
                d.speed = 45f;
                d.drag = .2f;
                d.burstSound = SoundId.MortarThump;
            });

            // Las 8 bombas de mortero.
            Bomb("Peonia", StarPattern.Peony, Rojo, Azul, .5f, 170, diameter: 45, life: 2.2f, drag: 2.4f, gravity: .55f,
                trail: .14f, size: 1.05f, subida);
            Bomb("Crisantemo", StarPattern.Chrysanthemum, Verde, Plata, .58f, 135, 50, 2.8f, 2.2f, .55f, .55f, .9f, subida);
            Bomb("Sauce", StarPattern.Willow, Oro, Ambar, .6f, 78, 40, 6f, 1.6f, 1.15f, 2.8f, .7f, subida);
            Bomb("Palmera", StarPattern.Palm, Oro, Verde, .68f, 42, 45, 3f, 1.9f, .75f, 2.2f, 1.15f, subida);
            var crossette = Bomb("Crossette", StarPattern.Crossette, Violeta, Amarillo, .4f, 48, 32, 2.4f, 2.2f, .55f, .3f, .95f, subida);
            crossette.splitTime = .9f;
            var cracker = Bomb("Cracker", StarPattern.Crackle, Rojo, new Color(1f, .7f, .25f), .65f, 100, 40, 3f, 2.3f, .6f, .2f, .9f, subida);
            cracker.crackle01 = 1f;
            cracker.burstSound = SoundId.Crackle;
            var estrobo = Bomb("Estrobo", StarPattern.Strobe, Blanco, Blanco, 1f, 150, 40, 4f, 2.2f, .35f, 0f, 1f, subida);
            estrobo.strobeHz = 9f;
            Bomb("Anillo", StarPattern.Ring, Celeste, Rojo, 2f, 144, 45, 2.2f, 2.4f, .45f, .08f, 1.15f, subida);

            // Portadores: el efecto es el proyectil; la velocidad normal la pone quien lo dispara.
            var perlas = new[] { ("Roja", Rojo), ("Verde", Verde), ("Azul", Azul), ("Amarilla", Amarillo), ("Violeta", Violeta), ("Blanca", Blanco) }
                .Select(c => BuildSub("Perla", c.Item1, d => Pearl(d, c.Item2))).ToArray();
            var perla = Build("Perla", d => Pearl(d, Rojo));
            perla.palette = perlas;

            var cometas = new[] { ("Rojo", Rojo), ("Verde", Verde), ("Azul", Azul), ("Violeta", Violeta) }
                .Select(c => BuildSub("CometaCrackling", c.Item1, d => Crackling(d, c.Item2))).ToArray();
            var crackling = Build("CometaCrackling", d => Crackling(d, Rojo));
            crackling.palette = cometas;

            Build("CometaDorado", d => Carrier(d, StarPattern.Comet, new Color(1f, .75f, .3f), Oro, height: 34, life: 2.4f, drag: .5f,
                trail: 1.6f, size: 1.5f, stars: 1));
            Build("GiratorioPlata", d => Carrier(d, StarPattern.Spinner, Blanco, Plata, 32, 2.5f, .55f, 1f, 1.25f, 3));
            Build("GiratorioOro", d => Carrier(d, StarPattern.Spinner, new Color(1f, .8f, .35f), Oro, 32, 2.5f, .55f, 1f, 1.25f, 3));

            Build("EstruendoTitanio", d =>
            {
                Set(d, StarPattern.Salute, Blanco, Plata, .6f, 130, life: 1.4f, trail: .1f, size: .65f);
                d.drag = 6f;
                d.speed = Speed(22, 1.4f, 6f);
                d.gravityScale = .5f;
                Light(d, Blanco, 3f, SoundId.Salute, 1f);
            });

            Small("BombaAzul", StarPattern.Peony, Azul, Celeste, .7f, 130, 22, 1.8f, .14f, .8f);
            Small("BombaRoja", StarPattern.Peony, Rojo, new Color(1f, .3f, .1f), .7f, 130, 22, 1.8f, .14f, .8f);
            var cola = Build("ColaDeCaballo", d =>
            {
                Set(d, StarPattern.Horsetail, new Color(1f, .72f, .25f), Ambar, .7f, 48, life: 4.2f, trail: 2.2f, size: .65f);
                d.drag = 1.5f;
                d.speed = 36f;
                d.gravityScale = 1.3f;
                Light(d, Oro, 2f, SoundId.SmallBoom, .7f);
            });
            var bombaCracker = Small("BombaCracker", StarPattern.Crackle, Amarillo, new Color(1f, .75f, .35f), .5f, 70, 20, 1.6f, .12f, .7f);
            bombaCracker.crackle01 = 1f;
            bombaCracker.burstSound = SoundId.Crackle;
            // Chicas pero legibles: pocas estrellas grandes y una cruz que se abre temprano y de golpe.
            // Los 18 m son de las estrellas madre; con los brazos el conjunto queda en unos 20 a 22.
            SmallCross("CrossetteRoja", Rojo, new Color(1f, .12f, .12f));
            SmallCross("CrossetteVerde", Verde, new Color(.55f, 1f, .4f));

            foreach (var name in Names)
            {
                var asset = Load(name);
                foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(asset))) EditorUtility.SetDirty(o);
            }
            AssetDatabase.SaveAssets();
        }

        /// <summary>Velocidad inicial para que con ese arrastre el estallido llegue a ese diámetro al morir.</summary>
        static float Speed(float diameter, float life, float drag) => diameter * .5f * drag / (1f - Mathf.Exp(-drag * life));

        static EffectDef Bomb(string name, StarPattern pattern, Color a, Color b, float change, int stars, float diameter, float life,
            float drag, float gravity, float trail, float size, EffectDef rising) => Build(name, d =>
        {
            Set(d, pattern, a, b, change, stars, life, trail, size);
            d.drag = drag;
            d.speed = Speed(diameter, life, drag);
            d.gravityScale = gravity;
            d.rising = rising;
            Light(d, Color.Lerp(a, Color.white, .15f), 3f, SoundId.ShellBoom, 1f);
        });

        static EffectDef Small(string name, StarPattern pattern, Color a, Color b, float change, int stars, float diameter, float life,
            float trail, float size) => Build(name, d =>
        {
            Set(d, pattern, a, b, change, stars, life, trail, size);
            d.drag = 2.6f;
            d.speed = Speed(diameter, life, d.drag);
            d.gravityScale = .55f;
            Light(d, Color.Lerp(a, Color.white, .15f), 2f, SoundId.SmallBoom, .7f);
        });

        static void SmallCross(string name, Color a, Color b)
        {
            var d = Small(name, StarPattern.Crossette, a, b, .5f, 10, 18, 2.4f, .35f, 1.15f);
            d.splitTime = .45f;
            d.splitSpeed = 19f;
            d.splitRate = 4.2f;
        }

        static void Pearl(EffectDef d, Color color)
        {
            Carrier(d, StarPattern.Pearl, color, color, 18, 1.8f, .45f, .3f, 2f, 1);
            Light(d, color, 1.2f, SoundId.TubePop, .5f);
        }

        static void Crackling(EffectDef d, Color color)
        {
            Carrier(d, StarPattern.Comet, color, new Color(1f, .7f, .3f), 30, 2.2f, .5f, 1.1f, 1.4f, 1);
            d.crackle01 = 1f;
            d.burstSound = SoundId.TubePop;
        }

        static void Carrier(EffectDef d, StarPattern pattern, Color head, Color sparks, float height, float life, float drag,
            float trail, float size, int stars)
        {
            Set(d, pattern, head, pattern == StarPattern.Pearl ? head : sparks, pattern == StarPattern.Pearl ? 1f : 2f, stars, life, trail, size);
            // La cabeza usa sólo colorA (el cambio queda fuera de rango); colorB pinta las chispas.
            d.colorChange01 = 2f;
            d.drag = drag;
            d.gravityScale = 1f;
            d.speed = Pirotecnia.Core.Ballistics.SpeedForApex(height, drag, 9.81f);
            Light(d, Color.Lerp(head, Color.white, .1f), 1.2f, SoundId.TubePop, .5f);
        }

        static void Set(EffectDef d, StarPattern pattern, Color a, Color b, float change, int stars, float life, float trail, float size)
        {
            d.pattern = pattern;
            d.colorA = a;
            d.colorB = b;
            d.colorChange01 = change;
            d.stars = stars;
            d.life = life;
            d.trailSeconds = trail;
            d.starSize = size;
            d.speed = 0f;
            d.drag = 1f;
            d.gravityScale = 1f;
            d.splitTime = d.splitSpeed = d.splitRate = d.strobeHz = d.crackle01 = 0f;
            d.flashColor = a;
            d.flashPower = 0f;
            d.burstSound = SoundId.SmallBoom;
            d.soundPower = .7f;
            d.rising = null;
            d.palette = new EffectDef[0];
        }

        static void Light(EffectDef d, Color color, float power, SoundId sound, float soundPower)
        {
            d.flashColor = color;
            d.flashPower = power;
            d.burstSound = sound;
            d.soundPower = soundPower;
        }

        static EffectDef Build(string name, System.Action<EffectDef> fill)
        {
            string path = $"{EffectsFolder}/{name}.asset";
            var def = AssetDatabase.LoadAssetAtPath<EffectDef>(path);
            if (def == null)
            {
                def = ScriptableObject.CreateInstance<EffectDef>();
                def.name = name;
                fill(def);
                AssetDatabase.CreateAsset(def, path);
            }
            else fill(def);
            EditorUtility.SetDirty(def);
            return def;
        }

        /// <summary>Variante guardada dentro del asset de otro efecto (colores de paleta, cola de subida).</summary>
        static EffectDef BuildSub(string parent, string name, System.Action<EffectDef> fill)
        {
            string path = $"{EffectsFolder}/{parent}.asset";
            // El principal tiene que existir antes de colgarle variantes.
            if (AssetDatabase.LoadAssetAtPath<EffectDef>(path) == null) Build(parent, d => { });
            var sub = AssetDatabase.LoadAllAssetsAtPath(path).OfType<EffectDef>()
                .FirstOrDefault(d => d.name == name && AssetDatabase.IsSubAsset(d));
            if (sub == null)
            {
                sub = ScriptableObject.CreateInstance<EffectDef>();
                sub.name = name;
                fill(sub);
                AssetDatabase.AddObjectToAsset(sub, path);
            }
            else fill(sub);
            EditorUtility.SetDirty(sub);
            return sub;
        }

        static Material BuildMaterial(string name, string shader)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shader));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }
    }
}
