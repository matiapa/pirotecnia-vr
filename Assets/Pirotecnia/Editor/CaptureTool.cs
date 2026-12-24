using System.Collections.Generic;
using System.IO;
using Pirotecnia;
using UnityEngine;

namespace Pirotecnia.EditorTools
{
    public static class CaptureTool
    {
        const int Tile = 512, SheetTile = 400, SheetColumns = 5;

        static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "../captures"));

        /// <summary>
        /// captures/efectos-&lt;nombre&gt;.png (cuadros a 0,3 / 1 / 2 / 3,5 s) y captures/lamina-efectos.png,
        /// con los 20 efectos en el orden de CatalogBuilder.Names, de izquierda a derecha y de arriba abajo.
        /// </summary>
        public static void Effects()
        {
            CatalogBuilder.BuildEffects();
            Directory.CreateDirectory(Folder);
            var go = new GameObject("SkyFx de capturas") { hideFlags = HideFlags.HideAndDontSave };
            var sky = go.AddComponent<SkyFx>();
            var times = new[] { .3f, 1f, 2f, 3.5f };
            int rows = (CatalogBuilder.Names.Length + SheetColumns - 1) / SheetColumns;
            var sheet = new Canvas(SheetColumns * SheetTile, rows * SheetTile);
            using var big = new SkyShot(Tile);
            using var small = new SkyShot(SheetTile);

            for (int n = 0; n < CatalogBuilder.Names.Length; n++)
            {
                var def = CatalogBuilder.Load(CatalogBuilder.Names[n]);
                var strip = new Canvas(Tile * times.Length, Tile);
                for (int i = 0; i < times.Length; i++)
                {
                    var pos = big.Frame(def);
                    sky.RenderAt(def, pos, times[i], 7, big.Camera);
                    strip.Paste(big.Render(), Tile, i * Tile, 0);
                }
                strip.Save(Path.Combine(Folder, $"efectos-{def.name}.png"));

                // En la lámina, el momento en que cada uno se ve entero.
                float best = def.pattern == StarPattern.Salute ? .18f : def.pattern == StarPattern.Crossette ? def.splitTime + .45f : def.crackle01 > 0f ? def.life * (def.IsCarrier ? 1.15f : .85f) : def.life * .5f;
                var at = small.Frame(def);
                sky.RenderAt(def, at, best, 7, small.Camera);
                sheet.Paste(small.Render(), SheetTile, n % SheetColumns * SheetTile, (rows - 1 - n / SheetColumns) * SheetTile);
            }
            sheet.Save(Path.Combine(Folder, "lamina-efectos.png"));
            Object.DestroyImmediate(go);
            Debug.Log("Capturas en " + Folder);
        }

        sealed class Canvas
        {
            readonly int width, height;
            readonly Color32[] px;

            public Canvas(int width, int height)
            {
                this.width = width;
                this.height = height;
                px = new Color32[width * height];
                for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 255);
            }

            /// <summary>Pega un cuadrado; la línea gris separa un cuadro del otro.</summary>
            public void Paste(Color32[] tile, int size, int x, int y)
            {
                for (int row = 0; row < size; row++)
                    for (int col = 0; col < size; col++)
                    {
                        var c = tile[row * size + col];
                        c.a = 255;
                        if (col == 0 || row == 0) c = new Color32(70, 70, 70, 255);
                        px[(y + row) * width + x + col] = c;
                    }
            }

            public void Save(string path)
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.SetPixels32(px);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
            }
        }
    }
}
