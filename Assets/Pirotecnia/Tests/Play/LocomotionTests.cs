using System.Collections;
using NUnit.Framework;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

namespace Pirotecnia.Tests
{
    /// <summary>Los sticks de un control XR simulado: caminar y girar continuos, sin teletransporte.</summary>
    public class LocomotionTests
    {
        XRSimulatedController left, right;
        InputSettings.BackgroundBehavior background;
        XROrigin origin;

        static void Stick(XRSimulatedController device, float side, Vector2 stick)
        {
            InputSystem.QueueStateEvent(device, new XRSimulatedControllerState
            {
                primary2DAxis = stick,
                isTracked = true,
                trackingState = 3,
                devicePosition = new Vector3(side * .25f, 1.2f, .3f),
                // Apuntando un poco hacia abajo: el rayo de teletransporte, si estuviera, pegaría en el piso.
                deviceRotation = Quaternion.Euler(30f, 0f, 0f),
            });
        }
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode view;
#endif

        static XRSimulatedController Add(string usage)
        {
            var device = InputSystem.AddDevice<XRSimulatedController>("control de prueba " + usage);
            InputSystem.SetDeviceUsage(device, usage);
            return device;
        }

        static IEnumerator Frames(int n)
        {
            for (int i = 0; i < n; i++) yield return null;
        }

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            background = InputSystem.settings.backgroundBehavior;
            // Por consola no hay ventana con foco: sin esto la entrada se ignora.
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            view = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            Time.captureFramerate = 72;
            yield return SceneManager.LoadSceneAsync("Nochebuena", LoadSceneMode.Single);
            left = Add(UnityEngine.InputSystem.CommonUsages.LeftHand);
            right = Add(UnityEngine.InputSystem.CommonUsages.RightHand);
            Stick(left, -1f, Vector2.zero);
            Stick(right, 1f, Vector2.zero);
            yield return Frames(30);
            origin = Object.FindAnyObjectByType<XROrigin>();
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
            var loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("vacia " + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(loaded);
            IgnitionWorld.Reset();
        }

        float Yaw => origin.Camera.transform.eulerAngles.y;

        Vector3 Spot
        {
            get
            {
                var p = origin.transform.position;
                p.y = 0f;
                return p;
            }
        }

        [UnityTest]
        public IEnumerator ElStickDerechoGiraDeAPoco()
        {
            float start = Yaw, last = start, biggest = 0f;
            int turning = 0;
            Stick(right, 1f, Vector2.right);
            for (int i = 0; i < 36; i++)
            {
                yield return null;
                float step = Mathf.Abs(Mathf.DeltaAngle(last, Yaw));
                last = Yaw;
                biggest = Mathf.Max(biggest, step);
                if (step > .1f) turning++;
            }
            Stick(right, 1f, Vector2.zero);
            yield return Frames(5);
            Assert.Greater(turning, 20, "no gira de a poco");
            Assert.Less(biggest, 5f, "gira de a saltos");
            // Medio segundo a 90 grados por segundo.
            Assert.AreEqual(45f, Mathf.DeltaAngle(start, Yaw), 6f);
        }

        [UnityTest]
        public IEnumerator ElStickDerechoAdelanteYAtrasNoMueveAlJugador()
        {
            foreach (var push in new[] { Vector2.up, Vector2.down })
            {
                var spot = Spot;
                float yaw = Yaw;
                Stick(right, 1f, push);
                yield return Frames(20);
                foreach (var ray in Object.FindObjectsByType<XRRayInteractor>(FindObjectsSortMode.None))
                    StringAssert.DoesNotContain("Teleport", ray.name, "aparece el rayo de teletransporte");
                Stick(right, 1f, Vector2.zero);
                yield return Frames(10);
                Assert.Less(Vector3.Distance(spot, Spot), .05f, "se movió con el stick " + push);
                Assert.Less(Mathf.Abs(Mathf.DeltaAngle(yaw, Yaw)), 1f, "giró con el stick " + push);
            }
        }

        [UnityTest]
        public IEnumerator ElStickIzquierdoCaminaSinSaltos()
        {
            var start = Spot;
            var last = start;
            float biggest = 0f;
            Stick(left, -1f, Vector2.down);
            for (int i = 0; i < 36; i++)
            {
                yield return null;
                biggest = Mathf.Max(biggest, Vector3.Distance(last, Spot));
                last = Spot;
            }
            Stick(left, -1f, Vector2.zero);
            yield return Frames(5);
            Assert.Greater(Vector3.Distance(start, Spot), .5f, "no camina");
            Assert.Less(biggest, .1f, "camina a saltos");
        }
    }
}
