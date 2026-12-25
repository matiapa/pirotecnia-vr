using System.Collections;
using NUnit.Framework;
using Pirotecnia.Core;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace Pirotecnia.Tests
{
    /// <summary>El menú de intensidad, en la escena de verdad y con controles XR simulados.</summary>
    public class MenuTests
    {
        XRSimulatedController left, right;
        InputSettings.BackgroundBehavior background;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode view;
#endif
        bool had;
        int saved;
        ExplosiveMenu menu;

        static XRSimulatedController Add(string usage)
        {
            var device = InputSystem.AddDevice<XRSimulatedController>("control de prueba " + usage);
            InputSystem.SetDeviceUsage(device, usage);
            return device;
        }

        static void State(XRSimulatedController device, Vector3 at, Quaternion turn, ControllerButton? button = null)
        {
            var state = new XRSimulatedControllerState { isTracked = true, trackingState = 3, devicePosition = at, deviceRotation = turn };
            if (button.HasValue) state = state.WithButton(button.Value);
            InputSystem.QueueStateEvent(device, state);
        }

        void Menu(bool pressed) => State(left, new Vector3(-.25f, 1.2f, .3f), Quaternion.identity,
            pressed ? ControllerButton.MenuButton : (ControllerButton?)null);

        static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        IEnumerator Hold(float seconds)
        {
            Menu(true);
            yield return Frames(Mathf.RoundToInt(seconds * 72f));
            Menu(false);
            yield return Frames(3);
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            had = PlayerPrefs.HasKey(Explosives.Key);
            saved = PlayerPrefs.GetInt(Explosives.Key);
            PlayerPrefs.DeleteKey(Explosives.Key);
            Explosives.Reload();
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            view = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            Time.captureFramerate = 72;
            yield return Load();
            left = Add(UnityEngine.InputSystem.CommonUsages.LeftHand);
            right = Add(UnityEngine.InputSystem.CommonUsages.RightHand);
            Menu(false);
            State(right, new Vector3(.25f, 1.2f, .3f), Quaternion.identity);
            yield return Frames(30);
        }

        IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Nochebuena", LoadSceneMode.Single);
            yield return null;
            menu = Object.FindAnyObjectByType<ExplosiveMenu>();
            Assert.IsNotNull(menu, "falta el menú en la escena");
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(left);
            InputSystem.RemoveDevice(right);
            Time.captureFramerate = 0;
            InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = view;
#endif
            if (had) PlayerPrefs.SetInt(Explosives.Key, saved);
            else PlayerPrefs.DeleteKey(Explosives.Key);
            Explosives.Reload();
            var loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("vacia " + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(loaded);
            IgnitionWorld.Reset();
        }

        [UnityTest]
        public IEnumerator UnToqueAbreYCierraYMantenerloSoloRepone()
        {
            var table = Object.FindAnyObjectByType<SupplyTable>();
            int restocks = 0;
            table.Restocked += () => restocks++;
            Assert.IsFalse(menu.IsOpen);
            yield return Hold(.2f);
            Assert.IsTrue(menu.IsOpen, "un toque no abrió");
            yield return Hold(.2f);
            Assert.IsFalse(menu.IsOpen, "otro toque no cerró");
            yield return Hold(2.3f);
            Assert.IsFalse(menu.IsOpen, "mantenerlo no tiene que abrir nada");
            Assert.AreEqual(1, restocks);
            yield return Hold(1f);
            Assert.IsFalse(menu.IsOpen);
            Assert.AreEqual(1, restocks);
        }

        [UnityTest]
        public IEnumerator SeAbreDelanteMirandoParaCualquierLado()
        {
            var origin = Object.FindAnyObjectByType<XROrigin>();
            var head = origin.Camera.transform;
            foreach (var turn in new[] { new Vector3(0f, 0f, 0f), new Vector3(0f, 120f, 0f), new Vector3(35f, 250f, 0f),
                new Vector3(-50f, 40f, 0f), new Vector3(89f, 180f, 0f) })
            {
                head.rotation = Quaternion.Euler(turn);
                menu.Open();
                var to = menu.panel.transform.position - head.position;
                var ahead = Quaternion.Euler(0f, turn.y, 0f) * Vector3.forward;
                Assert.AreEqual(1.2f, to.magnitude, .01f, turn.ToString());
                Assert.AreEqual(0f, to.y, .01f, "a la altura de los ojos");
                Assert.Greater(Vector3.Dot(to.normalized, ahead), .99f, "delante " + turn);
                Assert.Greater(Vector3.Dot(menu.panel.transform.forward, ahead), .99f, "mirando al jugador " + turn);
                var fixedAt = menu.panel.transform.position;
                head.rotation = Quaternion.identity;
                yield return null;
                Assert.AreEqual(fixedAt, menu.panel.transform.position, "se queda fijo");
                menu.Close();
            }
        }

        IEnumerator Click(Component button)
        {
            var origin = Object.FindAnyObjectByType<XROrigin>();
            var space = origin.CameraFloorOffsetObject.transform;
            var from = origin.Camera.transform.position + new Vector3(.15f, -.3f, .1f);
            var turn = Quaternion.LookRotation(button.GetComponent<Collider>().bounds.center - from);
            var at = space.InverseTransformPoint(from);
            var local = Quaternion.Inverse(space.rotation) * turn;
            State(right, at, local);
            yield return Frames(30);
            State(right, at, local, ControllerButton.TriggerButton);
            yield return Frames(5);
            State(right, at, local);
            yield return Frames(30);
        }

        [UnityTest]
        public IEnumerator ApuntandoYConElGatilloSeSubeSeBajaSeCierraYQuedaGuardado()
        {
            yield return Hold(.2f);
            Assert.IsTrue(menu.IsOpen);
            Assert.IsTrue(menu.levels[ExplosiveIntensity.Default].activeSelf);
            yield return Click(menu.more);
            Assert.AreEqual(3, Explosives.Level, "el gatillo sobre + no subió");
            Assert.IsTrue(menu.levels[3].activeSelf);
            Assert.IsFalse(menu.levels[2].activeSelf);
            yield return Click(menu.less);
            yield return Click(menu.less);
            Assert.AreEqual(1, Explosives.Level);
            yield return Click(menu.close);
            Assert.IsFalse(menu.IsOpen);
            Explosives.Reload();
            yield return Load();
            Assert.AreEqual(1, Explosives.Level, "no sobrevivió a recargar");
        }
    }
}
