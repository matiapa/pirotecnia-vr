using System.Diagnostics;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace Pirotecnia.Tests
{
    public class SceneTests
    {
        const string ScenePath = "Assets/Pirotecnia/Scenes/Nochebuena.unity";
        Scene scene;

        [OneTimeSetUp]
        public void Open()
        {
            Assert.IsTrue(File.Exists(ScenePath), "falta la escena: correr SceneBuilder.BuildAll");
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [OneTimeTearDown]
        public void Close() => EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        static int Count<T>() where T : Object => Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length;

        [Test]
        public void NadieManejaLosCartelesDelTemplateQueEstanApagados()
        {
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                if (behaviour.GetType().Name == "CalloutGazeController") Assert.IsFalse(behaviour.enabled, behaviour.name);
        }

        [Test]
        public void TieneLoQueTieneQueTener()
        {
            Assert.AreEqual(1, Count<Unity.XR.CoreUtils.XROrigin>());
            Assert.AreEqual(1, Count<SupplyTable>());
            Assert.AreEqual(9, Count<Villager>());
            Assert.AreEqual(1, Count<SkyFx>());
            Assert.AreEqual(1, Count<SoundField>());
            Assert.AreEqual(1, Count<AudioListener>());
            Assert.AreEqual(1, Count<Camera>());
            Assert.AreEqual(1, Count<NochebuenaClock>());
            Assert.AreEqual(1, Count<TownFireworks>());
            Assert.AreEqual(1, Count<StartNotice>());
            Assert.That(Count<Hook>(), Is.InRange(2, 3));
        }

        [Test]
        public void ElAutoNoTieneAlarma()
        {
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                Assert.AreNotEqual("balizas", t.name);
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (behaviour != null) Assert.AreNotEqual("CarAlarm", behaviour.GetType().Name);
            CollectionAssert.DoesNotContain(System.Enum.GetNames(typeof(SoundId)), "CarAlarm");
            Assert.IsNotNull(GameObject.Find("auto"), "el auto se queda");
        }

        [Test]
        public void LaVinetaEstaApagada()
        {
            int found = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name != "TunnelingVignette") continue;
                found++;
                Assert.IsFalse(t.gameObject.activeSelf, "la viñeta oscurece los bordes");
            }
            Assert.AreEqual(1, found);
        }

        static SerializedObject[] Managers()
        {
            var list = new System.Collections.Generic.List<SerializedObject>();
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (behaviour != null && behaviour.GetType().Name == "ControllerInputActionManager")
                    list.Add(new SerializedObject(behaviour));
            Assert.AreEqual(2, list.Count);
            return list.ToArray();
        }

        [Test]
        public void NoHayTeletransporte()
        {
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (behaviour != null)
                {
                    var type = behaviour.GetType().Name;
                    Assert.IsFalse(type == "TeleportationArea" || type == "TeleportationAnchor",
                        behaviour.name + " permite teletransporte");
                }
            foreach (var manager in Managers())
            {
                Assert.IsNull(manager.FindProperty("m_TeleportMode").objectReferenceValue);
                Assert.IsNull(manager.FindProperty("m_TeleportModeCancel").objectReferenceValue);
                var ray = (Component)manager.FindProperty("m_TeleportInteractor").objectReferenceValue;
                if (ray != null) Assert.IsFalse(ray.gameObject.activeSelf, "el rayo de teletransporte está activo");
            }
        }

        [Test]
        public void ElGiroEsContinuoYSeCaminaConElIzquierdo()
        {
            int left = 0, right = 0;
            foreach (var manager in Managers())
            {
                bool motion = manager.FindProperty("m_SmoothMotionEnabled").boolValue;
                if (motion) left++;
                else if (manager.FindProperty("m_SmoothTurnEnabled").boolValue) right++;
            }
            Assert.AreEqual(1, left, "caminar");
            Assert.AreEqual(1, right, "giro continuo");
            var turn = new SerializedObject(Object.FindAnyObjectByType<ContinuousTurnProvider>(FindObjectsInactive.Include));
            Assert.AreEqual(90f, turn.FindProperty("m_TurnSpeed").floatValue);
            Assert.IsFalse(turn.FindProperty("m_EnableTurnAround").boolValue, "atrás no gira 180");
            var move = new SerializedObject(Object.FindAnyObjectByType<ContinuousMoveProvider>(FindObjectsInactive.Include));
            Assert.AreEqual(2.5f, move.FindProperty("m_MoveSpeed").floatValue);
        }

        [Test]
        public void NoHayScriptsFaltantes()
        {
            foreach (var root in scene.GetRootGameObjects())
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    Assert.AreEqual(0, GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject), t.name);
        }

        [Test]
        public void LaMesaEstaCompletaYLasMechasNoSeTocan()
        {
            var table = Object.FindAnyObjectByType<SupplyTable>();
            Assert.AreEqual(table.prefabs.Length, table.slots.Length);
            var names = new System.Collections.Generic.List<string>();
            var tips = new System.Collections.Generic.List<Vector3>();
            foreach (var (prefab, i) in System.Linq.Enumerable.Select(table.prefabs, (p, i) => (p, i)))
            {
                Assert.IsNotNull(prefab, "lugar " + i);
                names.Add(prefab.name);
                var fuse = prefab.GetComponentInChildren<Fuse>();
                if (fuse == null) continue;
                var at = fuse.tip != null ? fuse.tip.position : fuse.transform.position;
                var slot = table.slots[i];
                tips.Add(slot.position + slot.rotation * at);
            }
            foreach (var bomb in Pirotecnia.EditorTools.PrefabBuilder.BombNames) CollectionAssert.Contains(names, "Bomba_" + bomb);
            foreach (var cake in Pirotecnia.EditorTools.CatalogBuilder.CakeNames) CollectionAssert.Contains(names, cake);
            foreach (var other in new[] { "Candela", "Canita", "Estrellita", "Bengala", "Volcan", "Bateria", "Petardo", "Mortero" })
                CollectionAssert.Contains(names, other);
            for (int a = 0; a < tips.Count; a++)
                for (int b = a + 1; b < tips.Count; b++)
                    Assert.Greater(Vector3.Distance(tips[a], tips[b]), .02f, $"mechas {a} y {b}");
        }

        [Test]
        public void ElMundoEntraEnLosTopes()
        {
            var table = Object.FindAnyObjectByType<SupplyTable>();
            int draws = 0, triangles = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None)) Add(r, ref draws, ref triangles);
            int withDraws = draws, withTriangles = triangles;
            foreach (var prefab in table.prefabs)
                foreach (var r in prefab.GetComponentsInChildren<Renderer>()) Add(r, ref withDraws, ref withTriangles);
            UnityEngine.Debug.Log($"TOPES sin mesa: {draws} draws, {triangles} tris; con mesa: {withDraws} draws, {withTriangles} tris");
            TestContext.WriteLine($"sin mesa: {draws} draws, {triangles} tris; con mesa: {withDraws} draws, {withTriangles} tris");
            File.WriteAllText("Logs/topes.txt", $"sin mesa: {draws} draws, {triangles} tris; con mesa: {withDraws} draws, {withTriangles} tris\n");
            Assert.LessOrEqual(draws, 120);
            Assert.LessOrEqual(triangles, 250000);
        }

        static void Add(Renderer r, ref int draws, ref int triangles)
        {
            if (!r.enabled || r is ParticleSystemRenderer) return;
            Mesh mesh = r is SkinnedMeshRenderer skin ? skin.sharedMesh
                : r.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
            draws += r.sharedMaterials.Length;
            if (mesh == null) return;
            for (int i = 0; i < mesh.subMeshCount; i++) triangles += (int)mesh.GetIndexCount(i) / 3;
        }

        [Test]
        public void NingunaMallaTieneLimitesRotos()
        {
            // Un solo vértice NaN hace que Unity descarte la malla entera, sin error.
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (filter.sharedMesh == null) continue;
                var bounds = filter.sharedMesh.bounds;
                Assert.That(float.IsFinite(bounds.center.sqrMagnitude + bounds.extents.sqrMagnitude), Is.True,
                    filter.name + " / " + filter.sharedMesh.name);
            }
        }

        [Test]
        public void NochebuenaEsLaPrimeraYSampleSceneNoSeToco()
        {
            var scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(ScenePath, scenes[0].path);
            foreach (var s in scenes) Assert.IsFalse(s.path.EndsWith("SampleScene.unity"));
            var git = Process.Start(new ProcessStartInfo("git", "diff --quiet HEAD -- Assets/Scenes") { UseShellExecute = false });
            git.WaitForExit();
            Assert.AreEqual(0, git.ExitCode);
        }
    }
}
