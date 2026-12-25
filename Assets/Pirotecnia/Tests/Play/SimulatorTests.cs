#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Pirotecnia.Tests
{
    /// <summary>El modo "Probar sin visor": que el simulador del paquete arranque en la escena y las teclas lleguen.</summary>
    public class SimulatorTests
    {
        const string PrefabPath =
            "Assets/Samples/XR Interaction Toolkit/3.5.1/XR Interaction Simulator/XR Interaction Simulator.prefab";

        static ButtonControl Control(string path) => InputSystem.FindControl(path) as ButtonControl;

        static bool Pressed(string path)
        {
            var control = Control(path);
            return control != null && control.isPressed;
        }

        static IEnumerator Keys(Keyboard keyboard, params Key[] keys)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            for (int i = 0; i < 4; i++) yield return null;
        }

        [UnityTest]
        public IEnumerator LasTeclasMuevenLosControlesDelSimulador()
        {
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var view = settings.editorInputBehaviorInPlayMode;
            // Por consola no hay ventana con foco: sin esto el teclado se ignora.
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            yield return SceneManager.LoadSceneAsync("Nochebuena", LoadSceneMode.Single);
            var keyboard = InputSystem.AddDevice<Keyboard>("teclado de prueba");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, "falta importar el sample");
            var simulator = Object.Instantiate(prefab);
            try
            {
                for (int i = 0; i < 10; i++) yield return null;
                var notice = Object.FindAnyObjectByType<StartNotice>();
                Assert.IsNotNull(Control("<XRController>{RightHand}/triggerPressed"), "no aparecieron los controles");
                yield return new WaitForSecondsRealtime(.5f);
                yield return Keys(keyboard, Key.T);
                Assert.IsTrue(Pressed("<XRController>{RightHand}/triggerPressed"), "T no es el gatillo");
                Assert.IsTrue(notice == null || !notice.gameObject.activeInHierarchy, "el gatillo no cerró el aviso");
                yield return Keys(keyboard, Key.G);
                Assert.IsTrue(Pressed("<XRController>{RightHand}/gripPressed"), "G no es el agarre");
                yield return Keys(keyboard, Key.LeftShift, Key.M);
                Assert.IsTrue(Pressed("<XRController>{LeftHand}/menuButton") || Pressed("<XRController>{LeftHand}/menu"),
                    "Shift+M no es el menú izquierdo");
                yield return Keys(keyboard);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                Object.Destroy(simulator);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = view;
            }
            yield return null;
            var loaded = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("vacia " + Time.frameCount));
            yield return SceneManager.UnloadSceneAsync(loaded);
            IgnitionWorld.Reset();
        }
    }
}
#endif
