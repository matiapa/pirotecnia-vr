using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Las luces de estallidos y llamas. Cada frame elige las 4 que más pesan y las publica para los
    /// shaders (Flash.hlsl). La potencia fija intensidad (hasta 3) y alcance: 3 + 5·p² metros.
    /// </summary>
    public sealed class FlashLights : MonoBehaviour
    {
        public const int Slots = 4;
        const int Capacity = 16;

        public static FlashLights Instance;

        struct Light
        {
            public bool active, held;
            public Vector3 pos;
            public Color color;
            public float power, start, seconds;
            public int generation;
        }

        static readonly int FlashPos = Shader.PropertyToID("_FlashPos"), FlashColor = Shader.PropertyToID("_FlashColor");

        readonly Light[] lights = new Light[Capacity];
        readonly Vector4[] pos = new Vector4[Slots], color = new Vector4[Slots];
        readonly float[] weight = new float[Slots];
        Transform viewer;

        void Awake() => Instance = this;

        void OnDisable()
        {
            System.Array.Clear(pos, 0, Slots);
            System.Array.Clear(color, 0, Slots);
            Publish();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Flash(Vector3 position, Color c, float power, float seconds)
        {
            int i = Take(power);
            if (i < 0) return;
            lights[i] = new Light
            {
                active = true, pos = position, color = c, power = power, start = Time.time, seconds = Mathf.Max(.02f, seconds),
                generation = lights[i].generation + 1
            };
        }

        /// <summary>Luz sostenida (bengala, volcán). Devuelve -1 si no hay lugar.</summary>
        public int Hold(Vector3 position, Color c, float power)
        {
            int i = Take(power);
            if (i < 0) return -1;
            lights[i] = new Light
            {
                active = true, held = true, pos = position, color = c, power = power, generation = lights[i].generation + 1
            };
            return i | (lights[i].generation << 8);
        }

        public void Move(int id, Vector3 position, float power)
        {
            int i = Find(id);
            if (i < 0) return;
            lights[i].pos = position;
            lights[i].power = power;
        }

        public void Release(int id)
        {
            int i = Find(id);
            if (i >= 0) lights[i].active = false;
        }

        int Find(int id)
        {
            int i = id & 0xff;
            return id >= 0 && i < Capacity && lights[i].held && lights[i].active && lights[i].generation == id >> 8 ? i : -1;
        }

        int Take(float power)
        {
            int weakest = -1;
            for (int i = 0; i < Capacity; i++)
            {
                if (!lights[i].active) return i;
                if (!lights[i].held && (weakest < 0 || lights[i].power < lights[weakest].power)) weakest = i;
            }
            return weakest >= 0 && lights[weakest].power <= power ? weakest : -1;
        }

        void LateUpdate()
        {
            if (viewer == null && Camera.main != null) viewer = Camera.main.transform;
            Vector3 eye = viewer != null ? viewer.position : Vector3.zero;
            float now = Time.time;
            for (int s = 0; s < Slots; s++)
            {
                weight[s] = 0f;
                pos[s] = default;
                color[s] = default;
            }

            for (int i = 0; i < Capacity; i++)
            {
                if (!lights[i].active) continue;
                float power = lights[i].power;
                float intensity = Mathf.Min(power, 3f) * .6f;
                if (!lights[i].held)
                {
                    float k = (now - lights[i].start) / lights[i].seconds;
                    if (k >= 1f)
                    {
                        lights[i].active = false;
                        continue;
                    }
                    intensity *= (1f - k) * (1f - k);
                }

                float range = 3f + 5f * power * power;
                float w = intensity / (1f + (lights[i].pos - eye).sqrMagnitude / (range * range));
                int slot = 0;
                for (int s = 1; s < Slots; s++) if (weight[s] < weight[slot]) slot = s;
                if (w <= weight[slot]) continue;
                weight[slot] = w;
                var linear = lights[i].color.linear * intensity;
                pos[slot] = new Vector4(lights[i].pos.x, lights[i].pos.y, lights[i].pos.z, 1f / (range * range));
                color[slot] = new Vector4(linear.r, linear.g, linear.b, 0f);
            }
            Publish();
        }

        void Publish()
        {
            Shader.SetGlobalVectorArray(FlashPos, pos);
            Shader.SetGlobalVectorArray(FlashColor, color);
        }
    }
}
