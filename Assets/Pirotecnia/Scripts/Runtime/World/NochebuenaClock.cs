using System;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// El reloj de Nochebuena: arranca a las 23:57 cuando se cierra el cartel y avisa una sola vez a las doce.
    /// Lo muestra un cartel de números de siete segmentos (una sola malla).
    /// </summary>
    public sealed class NochebuenaClock : MonoBehaviour
    {
        public static NochebuenaClock Instance;

        public float secondsToMidnight = 180f;
        /// <summary>Arranca solo; si no, hay que llamar Begin (lo hace el cartel de inicio).</summary>
        public bool waitForStart = true;
        /// <summary>Dónde festeja la gente.</summary>
        public Transform crowd;
        /// <summary>Alto de un dígito, en metros.</summary>
        public float digitHeight = .34f;
        public Color lit = new Color(1f, .12f, .05f), dim = new Color(.05f, .008f, .006f);

        public event Action Midnight;

        public bool Running { get; private set; }
        public float Remaining => secondsToMidnight - elapsed;

        float elapsed;
        bool struck;
        int shown = int.MinValue;
        Mesh mesh;
        Color[] colors;

        // Segmentos a..g de cada número.
        static readonly int[] Digits = { 0x3f, 0x06, 0x5b, 0x4f, 0x66, 0x6d, 0x7d, 0x07, 0x7f, 0x6f };

        void Awake()
        {
            Instance = this;
            if (!waitForStart) Running = true;
        }

        void Start() => Show();

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        public void Begin() => Running = true;

        /// <summary>Adelanta el reloj (pruebas).</summary>
        public void Advance(float seconds) => elapsed += seconds;

        void Update()
        {
            if (Running)
            {
                elapsed += Time.deltaTime;
                if (!struck && Remaining <= 0f)
                {
                    struck = true;
                    if (SoundField.Instance != null)
                    {
                        var at = crowd != null ? crowd.position : transform.position;
                        SoundField.Instance.Play(SoundId.CrowdCheer, at, 1.6f, .03f);
                        SoundField.Instance.Play(SoundId.CrowdCheer, at + new Vector3(14f, 0f, 16f), 1.2f, .1f);
                    }
                    Midnight?.Invoke();
                }
            }
            Show();
        }

        /// <summary>Redibuja los números si cambió el segundo.</summary>
        public void Show()
        {
            // Faltando 180 s son las 23:57:00.
            int time = Mathf.FloorToInt(86400f - Remaining + .001f) % 86400;
            if (time == shown) return;
            shown = time;
            if (mesh == null && !Build()) return;
            int hours = time / 3600, minutes = time / 60 % 60, seconds = time % 60;
            Digit(0, hours / 10);
            Digit(1, hours % 10);
            Digit(2, minutes / 10);
            Digit(3, minutes % 10);
            Digit(4, seconds / 10);
            Digit(5, seconds % 10);
            mesh.colors = colors;
        }

        void Digit(int index, int value)
        {
            for (int s = 0; s < 7; s++)
            {
                var c = (Digits[value] & (1 << s)) != 0 ? lit : dim;
                for (int v = 0; v < 4; v++) colors[(index * 7 + s) * 4 + v] = c;
            }
        }

        bool Build()
        {
            if (!TryGetComponent(out MeshFilter filter)) return false;
            float h = digitHeight, w = h * .52f, thick = h * .11f, gap = h * .18f, colon = h * .3f;
            const int Extra = 4;
            var vertices = new Vector3[(42 + Extra) * 4];
            colors = new Color[vertices.Length];
            var triangles = new int[(42 + Extra) * 6];
            var normals = new Vector3[vertices.Length];
            var uv = new Vector2[vertices.Length];
            int quads = 0;

            void Quad(float x, float y, float width, float height)
            {
                int v = quads * 4;
                vertices[v] = new Vector3(x - width * .5f, y - height * .5f);
                vertices[v + 1] = new Vector3(x - width * .5f, y + height * .5f);
                vertices[v + 2] = new Vector3(x + width * .5f, y + height * .5f);
                vertices[v + 3] = new Vector3(x + width * .5f, y - height * .5f);
                int t = quads * 6;
                triangles[t] = v; triangles[t + 1] = v + 1; triangles[t + 2] = v + 2;
                triangles[t + 3] = v; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                quads++;
            }

            float total = 6f * w + 3f * gap + 2f * colon;
            float left = -total * .5f;
            var centres = new float[6];
            for (int i = 0; i < 6; i++) centres[i] = left + w * .5f + i * w + (i + 1) / 2 * gap + i / 2 * colon;
            // Se lee de frente mirando hacia +Z local.
            for (int i = 0; i < 6; i++)
            {
                float x = centres[i], half = h * .5f, side = w * .5f - thick * .5f;
                Quad(x, half - thick * .5f, w - thick * 1.4f, thick);       // a
                Quad(x + side, h * .25f, thick, h * .5f - thick * .9f);     // b
                Quad(x + side, -h * .25f, thick, h * .5f - thick * .9f);    // c
                Quad(x, -half + thick * .5f, w - thick * 1.4f, thick);      // d
                Quad(x - side, -h * .25f, thick, h * .5f - thick * .9f);    // e
                Quad(x - side, h * .25f, thick, h * .5f - thick * .9f);     // f
                Quad(x, 0f, w - thick * 1.4f, thick);                       // g
            }
            for (int i = 0; i < 2; i++)
            {
                float x = (centres[i * 2 + 1] + centres[i * 2 + 2]) * .5f;
                Quad(x, h * .18f, thick, thick);
                Quad(x, -h * .18f, thick, thick);
            }
            for (int i = 42 * 4; i < colors.Length; i++) colors[i] = lit;
            for (int i = 0; i < vertices.Length; i++)
            {
                normals[i] = Vector3.back;
                uv[i] = new Vector2(.06f, .06f);
            }
            mesh = new Mesh { name = "reloj", hideFlags = HideFlags.DontSave };
            mesh.MarkDynamic();
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = uv;
            mesh.colors = colors;
            mesh.triangles = triangles;
            filter.sharedMesh = mesh;
            return true;
        }
    }
}
