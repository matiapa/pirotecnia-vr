using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Pirotecnia.Core;
using Pirotecnia.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Pirotecnia.Tests
{
    public class SkyTests
    {
        static readonly string[] Bombas = { "Peonia", "Crisantemo", "Sauce", "Palmera", "Crossette", "Cracker", "Estrobo", "Anillo" };

        GameObject go;
        SkyFx sky;

        [OneTimeSetUp]
        public void Construir() => CatalogBuilder.BuildEffects();

        [SetUp]
        public void Preparar()
        {
            go = new GameObject("SkyFx");
            sky = go.AddComponent<SkyFx>();
        }

        [TearDown]
        public void Limpiar() => Object.DestroyImmediate(go);

        static List<EffectDef> Efectos() => AssetDatabase.FindAssets("t:EffectDef", new[] { CatalogBuilder.EffectsFolder })
            .Select(g => AssetDatabase.LoadAssetAtPath<EffectDef>(AssetDatabase.GUIDToAssetPath(g))).ToList();

        [Test]
        public void Catalogo_Deja20YConservaLosGuid()
        {
            var antes = AssetDatabase.FindAssets("t:EffectDef", new[] { CatalogBuilder.EffectsFolder }).OrderBy(g => g).ToArray();
            CatalogBuilder.BuildEffects();
            var despues = AssetDatabase.FindAssets("t:EffectDef", new[] { CatalogBuilder.EffectsFolder }).OrderBy(g => g).ToArray();
            Assert.AreEqual(20, antes.Length);
            CollectionAssert.AreEqual(antes, despues);
            Assert.AreEqual(6, CatalogBuilder.Load("Perla").palette.Length);
        }

        [Test]
        public void Mallas_NoPasanDe5000Vertices()
        {
            foreach (var def in Efectos())
                Assert.LessOrEqual(StarMesh.Get(def.pattern, def.stars).vertexCount, StarMesh.MaxVertices, def.name);
        }

        [Test]
        public void Crossette_TieneCuatroHijasPorEstrella()
        {
            var def = CatalogBuilder.Load("Crossette");
            var mesh = StarMesh.Get(def.pattern, def.stars);
            var uv2 = new List<Vector4>();
            var dirs = new List<Vector3>();
            mesh.GetUVs(2, uv2);
            mesh.GetVertices(dirs);
            var uv1 = new List<Vector4>();
            mesh.GetUVs(1, uv1);
            var hijas = new Dictionary<Vector3, HashSet<int>>();
            for (int i = 0; i < dirs.Count; i++)
            {
                if (uv1[i].w != StarMesh.KindHead) continue;
                if (!hijas.TryGetValue(dirs[i], out var set)) hijas[dirs[i]] = set = new HashSet<int>();
                set.Add((int)uv2[i].w);
            }
            Assert.AreEqual(def.stars, hijas.Count);
            Assert.IsTrue(hijas.Values.All(s => s.Count == 4));
        }

        [Test]
        public void SesentaEstallidos_Quedan48()
        {
            var def = CatalogBuilder.Load("Crisantemo");
            for (int i = 0; i < 60; i++) sky.Burst(def, Vector3.up * 60f, Vector3.zero, i, FireOwner.Player);
            Assert.AreEqual(48, sky.ActiveCount);
            Assert.LessOrEqual(sky.ActiveVertices, SkyFx.MaxVertices);
        }

        [Test]
        public void Cola_SePuedeCortar()
        {
            var def = CatalogBuilder.Load("Peonia").rising;
            int h = sky.Tail(def, Vector3.zero, Vector3.up * 40f, .1f, 3f, 1, FireOwner.Player);
            Assert.GreaterOrEqual(h, 0);
            Assert.AreEqual(1, sky.ActiveCount);
            Assert.DoesNotThrow(() => sky.Cut(h));
            Assert.DoesNotThrow(() => sky.Cut(-1));
        }

        [Test]
        public void CadaEfecto_SeVeYDespuesSeApaga()
        {
            using var shot = new SkyShot(512);
            foreach (var def in Efectos())
            {
                var pos = shot.Frame(def);
                sky.RenderAt(def, pos, 1f, 7, shot.Camera);
                Assert.Greater(Encendidos(shot.Render()), 200, def.name + " a 1 s");
                sky.RenderAt(def, pos, def.life + 3f, 7, shot.Camera);
                Assert.AreEqual(0, Encendidos(shot.Render()), def.name + " después de la vida");
            }
        }

        [Test]
        public void LasOchoBombas_SonDistintas()
        {
            using var shot = new SkyShot(512);
            var imagenes = new List<Color32[]>();
            foreach (var nombre in Bombas)
            {
                var def = CatalogBuilder.Load(nombre);
                sky.RenderAt(def, shot.Frame(def), 1.5f, 7, shot.Camera);
                imagenes.Add(shot.Render());
            }
            for (int a = 0; a < Bombas.Length; a++)
                for (int b = a + 1; b < Bombas.Length; b++)
                {
                    double suma = 0;
                    for (int i = 0; i < imagenes[a].Length; i++)
                        suma += Mathf.Abs(imagenes[a][i].r - imagenes[b][i].r) + Mathf.Abs(imagenes[a][i].g - imagenes[b][i].g)
                            + Mathf.Abs(imagenes[a][i].b - imagenes[b][i].b);
                    Assert.Greater(suma / (imagenes[a].Length * 3 * 255.0), .01, Bombas[a] + " vs " + Bombas[b]);
                }
        }

        [Test]
        public void RenderAt_NoDejaHumoNiEstallidos()
        {
            using var shot = new SkyShot(64);
            var def = CatalogBuilder.Load("Peonia");
            sky.RenderAt(def, shot.Frame(def), 1f, 1, shot.Camera);
            Assert.AreEqual(0, sky.ActiveCount);
            Assert.AreEqual(0, sky.SmokeCount);
        }

        [TestCase("Pirotecnia/Star")]
        [TestCase("Pirotecnia/World")]
        [TestCase("Pirotecnia/Smoke")]
        [TestCase("Pirotecnia/NightSky")]
        [TestCase("Pirotecnia/Spark")]
        public void Shader_SinErrores(string nombre)
        {
            var shader = Shader.Find(nombre);
            Assert.IsNotNull(shader, nombre);
            var errores = ShaderUtil.GetShaderMessages(shader)
                .Where(m => m.severity == UnityEditor.Rendering.ShaderCompilerMessageSeverity.Error).Select(m => m.message).ToArray();
            Assert.IsEmpty(errores, string.Join("\n", errores));
        }

        static int Encendidos(Color32[] px) => px.Count(c => c.r > 8 || c.g > 8 || c.b > 8);
    }
}
