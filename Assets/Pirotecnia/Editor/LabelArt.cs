using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Pirotecnia.EditorTools
{
    /// <summary>
    /// El atlas de etiquetas: marcas y nombres inventados, pintados con una letra de 5x7 puntos. Cada etiqueta
    /// ocupa 256 px de ancho (256 o 128 de alto); el primer casillero es blanco para todo lo liso.
    /// </summary>
    public static class LabelArt
    {
        public const string Path = "Assets/Pirotecnia/Materials/Etiquetas.png";
        const int Size = 1024, Cell = 256;
        const string Brand = "PIROTECNIA EL CHISPAZO";

        /// <summary>UV de un píxel blanco.</summary>
        public static readonly Vector2 White = new Vector2(.06f, .06f);

        enum Deco { Burst, Dots, Stripes, Fan, Swirl, Rain }

        struct Label
        {
            public string name, title, sub;
            public int x, y, height;
            public Color32 paper, ink, accent;
            public Deco deco;
        }

        static readonly List<Label> Labels = new List<Label>();

        static LabelArt()
        {
            var red = C(178, 24, 28);
            var yellow = C(246, 196, 40);
            var cream = C(240, 228, 196);
            var blue = C(24, 46, 130);
            var green = C(22, 108, 58);
            var black = C(24, 20, 26);
            var violet = C(86, 30, 120);
            var orange = C(226, 104, 24);
            var sky = C(40, 140, 190);
            var white = C(250, 250, 245);

            Add("Torta_Perlas", "LLUVIA DE|PERLAS", "48 TIROS", 1, 0, 256, blue, white, sky, Deco.Dots);
            Add("Torta_Crackling", "LA|CHICHARRA", "19 TIROS", 2, 0, 256, green, yellow, orange, Deco.Burst);
            Add("Torta_CometasDorados", "COMETAS|DE ORO", "25 TIROS", 3, 0, 256, black, yellow, C(150, 110, 30), Deco.Rain);
            Add("Torta_Giratorios", "EL|REMOLINO", "36 TIROS", 0, 1, 256, violet, white, yellow, Deco.Swirl);
            Add("Torta_ColaDeCaballo", "COLA DE|CABALLO", "50 TIROS", 1, 1, 256, red, cream, yellow, Deco.Rain);
            Add("Torta_Abanico", "ABANICO|CRIOLLO", "132 TIROS", 2, 1, 256, yellow, red, green, Deco.Fan);
            Add("Candela", "CANDELA", "10 TIROS", 3, 1, 128, red, yellow, blue, Deco.Stripes);
            Add("Canita", "SILBADORA", "", 3, 1.5f, 128, yellow, red, blue, Deco.Stripes);
            Add("Volcan", "VOLCÁN|LANÍN", "NO ACERCARSE", 0, 2, 256, black, orange, red, Deco.Rain);

            var bombs = new[]
            {
                ("Peonia", "PEONÍA", red), ("Crisantemo", "CRISANTEMO", green), ("Sauce", "SAUCE", orange),
                ("Palmera", "PALMERA", C(120, 90, 20)), ("Crossette", "CRUCETA", violet), ("Cracker", "CHICHARRA", black),
                ("Estrobo", "LUCIÉRNAGA", blue), ("Anillo", "ANILLO", sky)
            };
            var cells = new[] { (1, 2), (2, 2), (3, 2), (0, 3) };
            for (int i = 0; i < bombs.Length; i++)
                Add("Bomba_" + bombs[i].Item1, bombs[i].Item2, "BOMBA 2½", cells[i / 2].Item1, cells[i / 2].Item2 + (i % 2) * .5f, 128,
                    bombs[i].Item3, white, yellow, Deco.Stripes);

            Add("Bateria", "EL TRUENO", "100 PETARDOS", 1, 3, 128, red, yellow, black, Deco.Burst);
            Add("Petardo", "TRUENITO", "", 1, 3.5f, 128, red, yellow, yellow, Deco.Stripes);
            Add("Sidra", "SIDRA LA|ESTRELLA", "", 2, 3, 128, cream, green, red, Deco.Dots);
            Add("Bengala", "LUZ DE NOCHE", "BENGALA", 2, 3.5f, 128, cream, red, green, Deco.Stripes);
        }

        static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

        static void Add(string name, string title, string sub, int cx, float cy, int height, Color32 paper, Color32 ink,
            Color32 accent, Deco deco) => Labels.Add(new Label
        {
            name = name, title = title, sub = sub, x = cx * Cell, y = Mathf.RoundToInt(cy * Cell), height = height,
            paper = paper, ink = ink, accent = accent, deco = deco
        });

        /// <summary>El rectángulo UV de una etiqueta, con un margen para que no sangre la de al lado.</summary>
        public static Rect Uv(string name)
        {
            var l = Labels.First(x => x.name == name);
            return new Rect((l.x + 3f) / Size, (l.y + 3f) / Size, (Cell - 6f) / Size, (l.height - 6f) / Size);
        }

        public static Texture2D Build()
        {
            var px = new Color32[Size * Size];
            var white = C(255, 255, 255);
            for (int i = 0; i < px.Length; i++) px[i] = white;
            foreach (var label in Labels) Paint(px, label);

            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.SetPixels32(px);
            var png = texture.EncodeToPNG();
            Object.DestroyImmediate(texture);
            if (!File.Exists(Path) || !File.ReadAllBytes(Path).SequenceEqual(png))
            {
                File.WriteAllBytes(Path, png);
                AssetDatabase.ImportAsset(Path);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
            var android = importer.GetPlatformTextureSettings("Android");
            if (!android.overridden || android.format != TextureImporterFormat.ASTC_5x5 || importer.maxTextureSize != Size)
            {
                importer.maxTextureSize = Size;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.anisoLevel = 4;
                android.overridden = true;
                android.maxTextureSize = Size;
                android.format = TextureImporterFormat.ASTC_5x5;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(Path);
        }

        static void Fill(Color32[] px, Label l, int x, int y, int w, int h, Color32 c)
        {
            for (int j = Mathf.Max(0, y); j < Mathf.Min(l.height, y + h); j++)
                for (int i = Mathf.Max(0, x); i < Mathf.Min(Cell, x + w); i++)
                    px[(l.y + j) * Size + l.x + i] = c;
        }

        static void Paint(Color32[] px, Label l)
        {
            Fill(px, l, 0, 0, Cell, l.height, l.paper);
            Decorate(px, l);
            // Marco doble.
            foreach (var (inset, thick, color) in new[] { (5, 5, l.accent), (14, 2, l.ink) })
            {
                Fill(px, l, inset, inset, Cell - 2 * inset, thick, color);
                Fill(px, l, inset, l.height - inset - thick, Cell - 2 * inset, thick, color);
                Fill(px, l, inset, inset, thick, l.height - 2 * inset, color);
                Fill(px, l, Cell - inset - thick, inset, thick, l.height - 2 * inset, color);
            }

            var lines = l.title.Split('|');
            bool tall = l.height > 128;
            int scale = tall ? 7 : 6;
            // En las bombas sólo se ve una parte de la vuelta: el nombre va angosto.
            int room = l.name.StartsWith("Bomba_") ? 130 : Cell - 44;
            foreach (var line in lines) scale = Mathf.Max(2, Mathf.Min(scale, room / (line.Length * 6 - 1)));
            if (!tall && lines.Length > 1) scale = Mathf.Min(scale, 4);
            int step = scale * 9;
            int small = 3;
            bool hasSub = l.sub.Length > 0;
            int block = lines.Length * step - 2 * scale + (hasSub ? small * 10 : 0);
            int top = tall ? l.height / 2 + block / 2 + 8 : l.height / 2 + block / 2;
            if (hasSub && l.name.StartsWith("Bomba_")) small = 2;
            for (int i = 0; i < lines.Length; i++)
                Text(px, l, lines[i], top - i * step - 7 * scale, scale, l.ink);
            if (hasSub) Text(px, l, l.sub, top - lines.Length * step + 2 * scale - 10 * small, small, l.ink);
            if (tall) Text(px, l, Brand, 24, 1 + (Brand.Length * 12 < Cell - 40 ? 1 : 0), l.ink);
        }

        static void Decorate(Color32[] px, Label l)
        {
            var rng = new System.Random(l.name.Length * 977 + l.x + l.y);
            int cx = Cell / 2, cy = l.height / 2;
            for (int j = 0; j < l.height; j++)
                for (int i = 0; i < Cell; i++)
                {
                    float dx = i - cx, dy = j - cy, d = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx);
                    bool on = false;
                    switch (l.deco)
                    {
                        case Deco.Burst: on = d > l.height * .32f && Mathf.Repeat(a * 14f / Mathf.PI, 2f) < .7f; break;
                        case Deco.Stripes: on = (j < 30 || j > l.height - 31) && (i + j) % 28 < 14; break;
                        case Deco.Swirl: on = d > 50f && Mathf.Repeat(d * .06f + a * 1.6f, 1f) < .22f; break;
                        case Deco.Fan:
                        {
                            float fa = Mathf.Atan2(j + 20f, dx);
                            on = j > l.height * .62f && Mathf.Repeat(fa * 18f / Mathf.PI, 2f) < 1f;
                            break;
                        }
                    }
                    if (on) px[(l.y + j) * Size + l.x + i] = l.accent;
                }
            if (l.deco == Deco.Dots || l.deco == Deco.Rain)
                for (int n = 0; n < 70; n++)
                {
                    int x = rng.Next(20, Cell - 24), y = rng.Next(20, l.height - 24);
                    if (l.deco == Deco.Dots) Fill(px, l, x, y, 5, 5, l.accent);
                    else Fill(px, l, x, y, 3, 10 + rng.Next(14), l.accent);
                }
        }

        static void Text(Color32[] px, Label l, string text, int y, int scale, Color32 color)
        {
            int width = (text.Length * 6 - 1) * scale;
            int x = (Cell - width) / 2;
            var shadow = C(0, 0, 0);
            bool dark = color.r + color.g + color.b < 300;
            foreach (var pass in new[] { 0, 1 })
            {
                if (pass == 0 && (dark || scale < 3)) continue;
                for (int i = 0; i < text.Length; i++)
                {
                    char c = text[i];
                    int accent = "ÁÉÍÓÚ".IndexOf(c);
                    if (accent >= 0) c = "AEIOU"[accent];
                    bool enie = c == 'Ñ';
                    if (enie) c = 'N';
                    if (!Font.TryGetValue(c, out var rows)) continue;
                    int left = x + i * 6 * scale + (pass == 0 ? scale / 2 : 0), bottom = y - (pass == 0 ? scale / 2 : 0);
                    var ink = pass == 0 ? shadow : color;
                    for (int r = 0; r < 7; r++)
                        for (int k = 0; k < 5; k++)
                            if (rows[r * 6 + k] == '#') Fill(px, l, left + k * scale, bottom + (6 - r) * scale, scale, scale, ink);
                    if (accent >= 0) Fill(px, l, left + 2 * scale, bottom + 7 * scale + scale / 2, 2 * scale, scale, ink);
                    if (enie) Fill(px, l, left + scale, bottom + 7 * scale + scale / 2, 3 * scale, scale, ink);
                }
            }
        }

        /// <summary>Los puntos de una letra, para los carteles de la calle. Null si es un espacio.</summary>
        internal static string Glyph(char c, out bool acute, out bool tilde)
        {
            int accent = "ÁÉÍÓÚ".IndexOf(c);
            acute = accent >= 0;
            if (acute) c = "AEIOU"[accent];
            tilde = c == 'Ñ';
            if (tilde) c = 'N';
            return Font.TryGetValue(c, out var rows) ? rows : null;
        }

        // 7 filas de 5 puntos, separadas por '.' o espacio.
        static readonly Dictionary<char, string> Font = new Dictionary<char, string>
        {
            { 'A', ".###. #...# #...# ##### #...# #...# #...#" }, { 'B', "####. #...# #...# ####. #...# #...# ####." },
            { 'C', ".#### #.... #.... #.... #.... #.... .####" }, { 'D', "####. #...# #...# #...# #...# #...# ####." },
            { 'E', "##### #.... #.... ####. #.... #.... #####" }, { 'F', "##### #.... #.... ####. #.... #.... #...." },
            { 'G', ".#### #.... #.... #.### #...# #...# .####" }, { 'H', "#...# #...# #...# ##### #...# #...# #...#" },
            { 'I', "##### ..#.. ..#.. ..#.. ..#.. ..#.. #####" }, { 'J', "..### ...#. ...#. ...#. ...#. #..#. .##.." },
            { 'L', "#.... #.... #.... #.... #.... #.... #####" }, { 'M', "#...# ##.## #.#.# #.#.# #...# #...# #...#" },
            { 'N', "#...# ##..# #.#.# #..## #...# #...# #...#" }, { 'O', ".###. #...# #...# #...# #...# #...# .###." },
            { 'P', "####. #...# #...# ####. #.... #.... #...." }, { 'R', "####. #...# #...# ####. #.#.. #..#. #...#" },
            { 'S', ".#### #.... #.... .###. ....# ....# ####." }, { 'T', "##### ..#.. ..#.. ..#.. ..#.. ..#.. ..#.." },
            { 'U', "#...# #...# #...# #...# #...# #...# .###." }, { 'V', "#...# #...# #...# #...# #...# .#.#. ..#.." },
            { 'Y', "#...# #...# .#.#. ..#.. ..#.. ..#.. ..#.." }, { 'Z', "##### ....# ...#. ..#.. .#... #.... #####" },
            { '0', ".###. #...# #..## #.#.# ##..# #...# .###." }, { '1', "..#.. .##.. ..#.. ..#.. ..#.. ..#.. .###." },
            { '2', ".###. #...# ....# ...#. ..#.. .#... #####" }, { '3', "####. ....# ....# .###. ....# ....# ####." },
            { '4', "...#. ..##. .#.#. #..#. ##### ...#. ...#." }, { '5', "##### #.... ####. ....# ....# #...# .###." },
            { '6', ".###. #.... #.... ####. #...# #...# .###." }, { '8', ".###. #...# #...# .###. #...# #...# .###." },
            { '9', ".###. #...# #...# .#### ....# ....# .###." }, { '½', "#...# #..#. ..#.. .#.## #...# ...#. ..###" },
            // Sólo para los carteles de la calle: las etiquetas no las usan.
            { 'K', "#...# #..#. #.#.. ##... #.#.. #..#. #...#" }, { 'Q', ".###. #...# #...# #...# #.#.# #..#. .##.#" },
            { 'X', "#...# #...# .#.#. ..#.. .#.#. #...# #...#" }, { '7', "##### ....# ...#. ..#.. .#... .#... .#..." },
            { '.', "..... ..... ..... ..... ..... .##.. .##.." }, { ',', "..... ..... ..... ..... .##.. ..#.. .#..." },
            { '!', "..#.. ..#.. ..#.. ..#.. ..#.. ..... ..#.." }, { '-', "..... ..... ..... .###. ..... ..... ....." },
            { '+', "..... ..#.. ..#.. ##### ..#.. ..#.. ....." },
        };
    }
}
