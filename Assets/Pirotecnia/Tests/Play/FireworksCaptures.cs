using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;

namespace Pirotecnia.Tests
{
    /// <summary>Saca la foto después de que SkyFx encoló los estallidos del frame.</summary>
    [DefaultExecutionOrder(2000)]
    public sealed class Photographer : MonoBehaviour
    {
        public Camera cam;
        public Color32[] shot;
        public bool wanted;

        void LateUpdate()
        {
            if (!wanted) return;
            wanted = false;
            cam.Render();
            var target = cam.targetTexture;
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var pixels = new Texture2D(target.width, target.height, TextureFormat.RGBA32, false);
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            pixels.Apply();
            RenderTexture.active = previous;
            shot = pixels.GetPixels32();
            DestroyImmediate(pixels);
        }
    }

    /// <summary>
    /// captures/mano-*.png y captures/tortas.png. Sólo a pedido: tools/unity.sh play FireworksCaptures.
    /// </summary>
    [Explicit]
    public class FireworksCaptures
    {
        const float Dt = 1f / 60f;
        readonly List<Object> made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            IgnitionWorld.Reset();
            Random.InitState(5);
            Projectile.Clear();
            Time.captureDeltaTime = Dt;
            Make("cielo").AddComponent<SkyFx>();
            Make("luces").AddComponent<FlashLights>();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var f in Object.FindObjectsByType<Firework>(FindObjectsSortMode.None)) Object.DestroyImmediate(f.gameObject);
            Projectile.Clear();
            Fx.Clear();
            foreach (var o in made) if (o != null) Object.DestroyImmediate(o);
            made.Clear();
            IgnitionWorld.Reset();
            Time.captureDeltaTime = 0f;
        }

        GameObject Make(string name)
        {
            var go = new GameObject(name);
            made.Add(go);
            return go;
        }

        GameObject Spawn(string prefab, Vector3 pos, Quaternion rotation)
        {
            var go = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Pirotecnia/Prefabs/{prefab}.prefab"),
                pos, rotation);
            made.Add(go);
            if (go.TryGetComponent(out Rigidbody body)) body.isKinematic = true;
            return go;
        }

        Photographer Camera(Vector3 eye, Vector3 at, float fov, int width, int height)
        {
            var go = Make("cámara");
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(.012f, .016f, .035f);
            cam.fieldOfView = fov;
            cam.nearClipPlane = .02f;
            cam.farClipPlane = 250f;
            var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB)
                { antiAliasing = 4 };
            made.Add(target);
            cam.targetTexture = target;
            go.transform.position = eye;
            go.transform.LookAt(at);
            var photographer = go.AddComponent<Photographer>();
            photographer.cam = cam;
            return photographer;
        }

        void Ground(Vector3 center, float size)
        {
            var quad = Make("piso");
            var mesh = new Mesh();
            var h = size * .5f;
            mesh.vertices = new[] { new Vector3(-h, 0, -h), new Vector3(-h, 0, h), new Vector3(h, 0, h), new Vector3(h, 0, -h) };
            mesh.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            var gray = new Color(.35f, .33f, .3f);
            mesh.colors = new[] { gray, gray, gray, gray };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            made.Add(mesh);
            quad.transform.position = center;
            quad.AddComponent<MeshFilter>().sharedMesh = mesh;
            var material = new Material(Shader.Find("Pirotecnia/World"));
            made.Add(material);
            quad.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds - 1e-4f; t += Dt) yield return null;
        }

        static void Save(string name, List<Color32[]> tiles, int columns, int width, int height)
        {
            int rows = (tiles.Count + columns - 1) / columns;
            var sheet = new Texture2D(columns * width, rows * height, TextureFormat.RGBA32, false);
            for (int n = 0; n < tiles.Count; n++)
            {
                if (tiles[n] == null) continue;
                var tile = tiles[n];
                for (int i = 0; i < tile.Length; i++)
                {
                    tile[i].a = 255;
                    if (i % width == 0 || i < width) tile[i] = new Color32(80, 80, 80, 255);
                }
                sheet.SetPixels32(n % columns * width, (rows - 1 - n / columns) * height, width, height, tile);
            }
            var folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../captures"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        [UnityTest]
        public IEnumerator Estrellita()
        {
            Ground(Vector3.zero, 8f);
            var go = Spawn("Estrellita", new Vector3(-.04f, 1.12f, 0f), Quaternion.Euler(0f, 0f, -20f));
            var flare = go.GetComponent<HandFlare>();
            var photo = Camera(new Vector3(0f, 1.36f, -.55f), new Vector3(0f, 1.24f, 0f), 50f, 700, 700);
            var tiles = new List<Color32[]>();
            yield return null;
            flare.Light();
            yield return Wait(2f);
            yield return Snap(photo, tiles);
            // Dibujando un círculo en el aire.
            for (float t = 0f; t < 1.2f; t += Dt)
            {
                var around = new Vector3(Mathf.Cos(t * 8f) * .11f, Mathf.Sin(t * 8f) * .11f, 0f);
                go.transform.position = new Vector3(0f, 1.03f, 0f) + around;
                yield return null;
            }
            yield return Snap(photo, tiles);
            go.transform.position = new Vector3(-.04f, 1.12f, 0f);
            yield return Wait(22f);
            yield return Snap(photo, tiles);
            yield return Wait(17f);
            yield return Snap(photo, tiles);
            Save("mano-estrellita.png", tiles, 4, 700, 700);
        }

        [UnityTest]
        public IEnumerator Bengala()
        {
            var tiles = new List<Color32[]>();
            Ground(Vector3.zero, 12f);
            var photo = Camera(new Vector3(0f, 1.65f, -1.5f), new Vector3(0f, 1.25f, 0f), 60f, 700, 700);
            // Tres a la vez hasta que salgan los tres colores.
            var seen = new List<Color>();
            for (int tries = 0; tries < 30 && seen.Count < 3; tries++)
            {
                var go = Spawn("Bengala", new Vector3(0f, .9f, 0f), Quaternion.Euler(0f, 0f, -18f));
                var flare = go.GetComponent<HandFlare>();
                if (seen.Contains(flare.Tint))
                {
                    Object.DestroyImmediate(go);
                    continue;
                }
                seen.Add(flare.Tint);
                yield return null;
                flare.Light();
                yield return Wait(4f);
                yield return Snap(photo, tiles);
                Object.DestroyImmediate(go);
                yield return Wait(5f);
            }
            Save("mano-bengala.png", tiles, 3, 700, 700);
        }

        [UnityTest]
        public IEnumerator Volcan()
        {
            Ground(Vector3.zero, 30f);
            var go = Spawn("Volcan", Vector3.zero, Quaternion.identity);
            var fountain = go.GetComponent<Fountain>();
            var photo = Camera(new Vector3(0f, 1.7f, -4.6f), new Vector3(0f, 1.4f, 0f), 55f, 600, 700);
            var tiles = new List<Color32[]>();
            yield return null;
            fountain.fuse.seconds = .1f;
            fountain.Light();
            foreach (var at in new[] { 1.2f, 7f, 13f, 18f, 26f })
            {
                yield return Wait(at - fountain.Age);
                yield return Snap(photo, tiles);
            }
            Save("mano-volcan.png", tiles, 5, 600, 700);
        }

        static IEnumerator Snap(Photographer photo, List<Color32[]> tiles)
        {
            photo.shot = null;
            photo.wanted = true;
            yield return null;
            tiles.Add(photo.shot);
        }

        [UnityTest]
        public IEnumerator Tortas()
        {
            var names = new[]
            {
                "Torta_Perlas", "Torta_Crackling", "Torta_CometasDorados", "Torta_Giratorios", "Torta_ColaDeCaballo", "Torta_Abanico"
            };
            var tiles = new List<Color32[]>();
            foreach (var name in names)
            {
                Ground(Vector3.zero, 80f);
                var cake = Spawn(name, Vector3.zero, Quaternion.identity).GetComponent<TubeLauncher>();
                var photo = Camera(new Vector3(0f, 1.7f, -52f), new Vector3(0f, 22f, 0f), 62f, 500, 560);
                yield return null;
                cake.fuse.seconds = .1f;
                cake.Light();
                float duration = cake.def.duration, t = 0f;
                // El último momento es el final, con el último tiro ya abierto.
                float last = name == "Torta_Perlas" || name == "Torta_Crackling" ? duration - .2f : duration + 2.9f;
                foreach (var at in new[] { 4f, duration * .35f, duration * .65f, last })
                {
                    yield return Wait(at - t);
                    t = at;
                    yield return Snap(photo, tiles);
                }
                Object.DestroyImmediate(cake.gameObject);
                yield return Wait(8f);
            }
            Save("tortas.png", tiles, 4, 500, 560);
        }
    }
}
#endif
