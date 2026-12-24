using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Pirotecnia;
using UnityEditor;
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

        /// <summary>
        /// captures/objetos.png: todos los prefabs sobre una mesa, con luz neutra. Fila de atrás, las tortas.
        /// captures/objetos-chicos.png: de cerca, los de mano y las bombas.
        /// </summary>
        public static void Props()
        {
            PrefabBuilder.BuildAll();
            Directory.CreateDirectory(Folder);
            var scene = new List<GameObject>();

            var ground = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ground.transform.localScale = new Vector3(2.6f, .02f, 1.5f);
            ground.transform.position = new Vector3(0f, -.01f, .15f);
            var table = new Material(Shader.Find("Pirotecnia/World"));
            table.SetColor("_BaseColor", new Color(.62f, .62f, .64f));
            table.SetColor("_Ambient", new Color(.55f, .55f, .55f));
            ground.GetComponent<MeshRenderer>().sharedMaterial = table;
            // La malla del cubo no trae color de vértice.
            var cube = Object.Instantiate(ground.GetComponent<MeshFilter>().sharedMesh);
            var white = new Color[cube.vertexCount];
            for (int i = 0; i < white.Length; i++) white[i] = Color.white;
            cube.colors = white;
            ground.GetComponent<MeshFilter>().sharedMesh = cube;
            scene.Add(ground);

            // Luz neutra: ambiente parejo y un foco alto adelante, sólo para estas fotos.
            var neutral = new Dictionary<Material, Material>();
            var lampPos = new Vector4[8];
            var lampColor = new Vector4[8];
            lampPos[0] = new Vector4(-1.5f, 2.2f, -1.6f, 1f / 25f);
            lampColor[0] = new Vector4(1.1f, 1.08f, 1.05f, 0f);
            Shader.SetGlobalVectorArray("_LampPos", lampPos);
            Shader.SetGlobalVectorArray("_LampColor", lampColor);
            Shader.SetGlobalVectorArray("_FlashPos", new Vector4[4]);
            Shader.SetGlobalVectorArray("_FlashColor", new Vector4[4]);

            GameObject Put(string name, float x, float z, Quaternion? rotation = null, float y = 0f)
            {
                var go = (GameObject)PrefabUtility.InstantiatePrefab(PrefabBuilder.Load(name));
                go.transform.SetPositionAndRotation(new Vector3(x, y, z), rotation ?? Quaternion.identity);
                foreach (var flare in go.GetComponentsInChildren<HandFlare>()) flare.BuildRod();
                // El cordón de la mecha se arma al despertar; acá se pide a mano.
                foreach (var fuse in go.GetComponentsInChildren<Fuse>())
                    typeof(Fuse).GetMethod("Setup", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(fuse, null);
                foreach (var renderer in go.GetComponentsInChildren<MeshRenderer>())
                {
                    var source = renderer.sharedMaterial;
                    if (source == null) continue;
                    if (!neutral.TryGetValue(source, out var copy))
                    {
                        copy = new Material(source);
                        copy.SetColor("_Ambient", new Color(.55f, .55f, .55f));
                        copy.SetFloat("_Emission", 0f);
                        neutral[source] = copy;
                    }
                    renderer.sharedMaterial = copy;
                }
                scene.Add(go);
                return go;
            }

            var lying = Quaternion.Euler(0f, 0f, -90f);
            float cx = -.95f;
            foreach (var name in CatalogBuilder.CakeNames)
            {
                float width = PrefabBuilder.Load(name).GetComponent<BoxCollider>().size.x;
                Put(name, cx + width * .5f, .5f);
                cx += width + .07f;
            }
            for (int i = 0; i < PrefabBuilder.BombNames.Length; i++)
                Put("Bomba_" + PrefabBuilder.BombNames[i], -.95f + i * .12f, .2f, Quaternion.Euler(0f, 20f, 0f));
            Put("Mortero", .15f, .22f);
            Put("Volcan", .4f, .2f);
            Put("Botella", .62f, .22f);
            Put("Canita", .62f, .22f, Quaternion.Euler(0f, 30f, 0f), .14f);
            Put("Candela", .82f, .22f);
            Put("Canita", -.95f, -.08f, lying, .02f);
            Put("Candela", -.95f, -.16f, lying, .022f);
            Put("Estrellita", -.42f, -.08f, lying, .006f);
            Put("Estrellita", -.42f, -.13f, lying, .006f);
            Put("Bengala", -.42f, -.2f, lying, .012f);
            Put("Bateria", .2f, -.1f);
            Put("Petardo", .55f, -.12f);
            Put("Petardo", .6f, -.08f, lying, .011f);
            Put("Encendedor", .75f, -.12f, null, .043f);

            Shot("objetos.png", new Vector3(0f, 1.15f, -1.35f), new Vector3(0f, 0f, .2f), 48f, 2000, 1200);
            Shot("objetos-chicos.png", new Vector3(-.5f, .48f, -.55f), new Vector3(-.5f, 0f, .05f), 46f, 1600, 1000);
            Shot("objetos-chicos2.png", new Vector3(.45f, .5f, -.55f), new Vector3(.45f, .06f, .05f), 46f, 1600, 1000);
            Shot("objetos-tortas.png", new Vector3(-.2f, .65f, -.35f), new Vector3(-.15f, .06f, .55f), 55f, 2000, 900);

            foreach (var go in scene) Object.DestroyImmediate(go);
            foreach (var m in neutral.Values) Object.DestroyImmediate(m);
            Object.DestroyImmediate(table);
            Object.DestroyImmediate(cube);
            Shader.SetGlobalVectorArray("_LampPos", new Vector4[8]);
            Shader.SetGlobalVectorArray("_LampColor", new Vector4[8]);
            Debug.Log("Capturas en " + Folder);
        }

        static void Shot(string file, Vector3 eye, Vector3 at, float fov, int width, int height)
        {
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 4 };
            var go = new GameObject("cámara");
            var camera = go.AddComponent<Camera>();
            camera.enabled = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(.18f, .2f, .24f);
            camera.fieldOfView = fov;
            camera.nearClipPlane = .02f;
            camera.targetTexture = target;
            go.transform.position = eye;
            go.transform.LookAt(at);
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            RenderTexture.active = previous;
            File.WriteAllBytes(Path.Combine(Folder, file), pixels.EncodeToPNG());
            camera.targetTexture = null;
            Object.DestroyImmediate(go);
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(pixels);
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
