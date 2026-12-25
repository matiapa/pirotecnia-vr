using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Pirotecnia
{
    /// <summary>
    /// Mide cada cuadro en el visor. Si no llega, recorta de a un escalón: humo, ritmo del pueblo y resolución
    /// (hasta .8). Nunca toca lo que tira el jugador. Cada 5 s deja una línea en el registro.
    /// En el editor no mide ni recorta.
    /// </summary>
    public sealed class PerfGuard : MonoBehaviour
    {
        const float LogSeconds = 5f;

        readonly PerfGovernor governor = new PerfGovernor();
        TownFireworks town;
        float seconds, worst;
        int frames;

        public int Level { get; private set; }

        /// <summary>Aplica un nivel de recorte.</summary>
        public void Apply(int level)
        {
            Level = level;
            if (SkyFx.Instance != null) SkyFx.Instance.SmokeScale = PerfGovernor.Smoke(level);
            Fx.SmokeScale = PerfGovernor.Smoke(level);
            if (town == null) town = FindAnyObjectByType<TownFireworks>();
            if (town != null) town.pace = PerfGovernor.TownPace(level);
            // Por el perfil: URP pisa en cada cuadro la escala que se ponga en XRSettings.
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline)
                pipeline.renderScale = PerfGovernor.RenderScale(level);
        }

        void Update()
        {
            if (Application.isEditor) return;
            float dt = Time.unscaledDeltaTime;
            if (governor.Tick(dt)) Apply(governor.Level);

            seconds += dt;
            worst = Mathf.Max(worst, dt);
            frames++;
            if (seconds < LogSeconds) return;
            var sky = SkyFx.Instance;
            var sound = SoundField.Instance;
            Debug.Log($"[Pirotecnia] fps {frames / seconds:0.0}; peor cuadro {worst * 1000f:0.0} ms; " +
                $"estallidos {(sky != null ? sky.ActiveCount : 0)}; vértices {(sky != null ? sky.ActiveVertices : 0)}; " +
                $"voces {(sound != null ? sound.ActiveVoices : 0)}; recorte {Level}");
            seconds = worst = 0f;
            frames = 0;
        }
    }
}
