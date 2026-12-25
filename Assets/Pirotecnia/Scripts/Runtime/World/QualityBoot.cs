using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Meta;

namespace Pirotecnia
{
    /// <summary>
    /// Deja todo a punto al arrancar: paso de física máximo, mallas armadas de antemano y, en el visor, 72 Hz y
    /// foveado fijo alto. En Quest 3 y 3S los estallidos tienen 1,5 veces más estrellas.
    /// Lo que el dispositivo no tenga se saltea con un aviso común, sin errores.
    /// </summary>
    public sealed class QualityBoot : MonoBehaviour
    {
        public const float RefreshRate = 72f, MaxDeltaTime = .1f;
        const int WaitFrames = 300;

        public static float StarScaleFor(string deviceModel) =>
            deviceModel != null && deviceModel.Contains("Quest 3") ? 1.5f : 1f;

        void Awake() => Time.maximumDeltaTime = MaxDeltaTime;

        IEnumerator Start()
        {
            bool device = !Application.isEditor;
            if (device)
            {
                // Un Debug.Log con pila cuesta; el registro de rendimiento no la necesita.
                Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
                SkyFx.StarScale = StarScaleFor(SystemInfo.deviceModel);
            }
            // Un cuadro después, cuando ya está todo armado.
            yield return null;
            Prewarm();
            if (!device) yield break;

            var displays = new List<XRDisplaySubsystem>();
            for (int i = 0; i < WaitFrames && (displays.Count == 0 || !displays[0].running); i++)
            {
                SubsystemManager.GetSubsystems(displays);
                yield return null;
            }
            if (displays.Count == 0 || !displays[0].running)
            {
                Debug.Log("[Pirotecnia] Sin pantalla XR: quedan la frecuencia y el foveado por defecto.");
                yield break;
            }
            Setup(displays[0]);
        }

        static void Setup(XRDisplaySubsystem display)
        {
            string rate = "no disponible", foveation = "no disponible";
            try
            {
                // Sin la función habilitada la extensión registra un error: se pregunta antes.
                var settings = OpenXRSettings.Instance;
                var utilities = settings != null ? settings.GetFeature<DisplayUtilitiesFeature>() : null;
                if (utilities != null && utilities.enabled)
                    rate = display.TryRequestDisplayRefreshRate(RefreshRate) ? "pedida" : "rechazada";
                display.foveatedRenderingLevel = 1f;
                foveation = "nivel " + display.foveatedRenderingLevel.ToString("0.##");
            }
            catch (Exception e)
            {
                Debug.Log("[Pirotecnia] No se pudo configurar la pantalla: " + e.Message);
            }
            Debug.Log($"[Pirotecnia] Modelo {SystemInfo.deviceModel}; estrellas x{SkyFx.StarScale}; 72 Hz {rate}; foveado {foveation}.");
        }

        static void Prewarm()
        {
            Fx.Prewarm();
            var sky = SkyFx.Instance;
            if (sky == null) return;
            var table = FindAnyObjectByType<SupplyTable>();
            if (table != null)
                foreach (var prefab in table.prefabs)
                {
                    if (prefab == null) continue;
                    if (prefab.TryGetComponent(out TubeLauncher tubes) && tubes.def != null)
                    {
                        foreach (var effect in tubes.def.effects) sky.Prewarm(effect);
                        sky.Prewarm(tubes.tail);
                    }
                    if (prefab.TryGetComponent(out MortarShell shell)) sky.Prewarm(shell.effect);
                    if (prefab.TryGetComponent(out Rocket rocket)) sky.Prewarm(rocket.bang);
                }
            var town = FindAnyObjectByType<TownFireworks>();
            if (town != null)
                foreach (var effect in town.effects) sky.Prewarm(effect);
        }
    }
}
