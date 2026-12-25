using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Publica los faroles para los shaders (Flash.hlsl). Ocho como mucho; no cambian.</summary>
    [ExecuteAlways]
    public sealed class Lamps : MonoBehaviour
    {
        public const int Max = 8;

        public Vector3[] positions = new Vector3[0];
        /// <summary>Color ya lineal y con la intensidad.</summary>
        public Color[] colors = new Color[0];
        public float[] ranges = new float[0];

        static readonly int LampPos = Shader.PropertyToID("_LampPos"), LampColor = Shader.PropertyToID("_LampColor");

        void OnEnable() => Publish();

        void OnDisable()
        {
            Shader.SetGlobalVectorArray(LampPos, new Vector4[Max]);
            Shader.SetGlobalVectorArray(LampColor, new Vector4[Max]);
        }

        public void Publish()
        {
            var pos = new Vector4[Max];
            var color = new Vector4[Max];
            for (int i = 0; i < Mathf.Min(Max, positions.Length); i++)
            {
                var p = positions[i];
                pos[i] = new Vector4(p.x, p.y, p.z, 1f / (ranges[i] * ranges[i]));
                color[i] = new Vector4(colors[i].r, colors[i].g, colors[i].b, 0f);
            }
            Shader.SetGlobalVectorArray(LampPos, pos);
            Shader.SetGlobalVectorArray(LampColor, color);
        }
    }
}
