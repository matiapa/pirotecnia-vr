using Pirotecnia.Core;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;

namespace Pirotecnia
{
    /// <summary>
    /// Lo que siente el jugador con una explosión a ras del suelo: cerca y fuerte, velo blanco, vibración, zumbido y
    /// oído tapado; cerca y floja, o más lejos, sólo vibración que se apaga con la distancia.
    /// </summary>
    public sealed class PlayerSenses : MonoBehaviour
    {
        const float Near = 1.5f, Far = 12f, VeilSeconds = .15f, VeilPeak = .85f, MuffleSeconds = 4f;
        /// <summary>Desde esta potencia una explosión cercana aturde (velo, zumbido y oído tapado).</summary>
        const float StunPower = .5f, MinRumble = .15f;
        /// <summary>Entre destellos, aunque explote una batería al lado (fotosensibilidad).</summary>
        const float FlashInterval = .5f;

        public static PlayerSenses Instance;

        /// <summary>La cabeza del jugador; si queda vacía es la cámara principal.</summary>
        public Transform head;

        public int Flashes { get; private set; }
        public float LastRumble { get; private set; }
        public float VeilAlpha => VeilPeak * Mathf.Clamp01(veilLeft / VeilSeconds);

        static readonly int ColorId = Shader.PropertyToID("_Color");

        float veilLeft, lastFlash = float.NegativeInfinity, rumbleUntil, rumbleLevel, searchAt;
        HapticImpulsePlayer[] players;
        MeshRenderer veil;
        Material veilMaterial;
        Mesh veilMesh;

        void OnEnable()
        {
            Instance = this;
            IgnitionWorld.Blasted -= Blasted;
            IgnitionWorld.Blasted += Blasted;
        }

        void OnDisable()
        {
            IgnitionWorld.Blasted -= Blasted;
            veilLeft = 0f;
            if (veil != null) veil.enabled = false;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (veil != null) Destroy(veil.gameObject);
            if (veilMaterial != null) Destroy(veilMaterial);
            if (veilMesh != null) Destroy(veilMesh);
        }

        bool FindHead()
        {
            if (head == null && Camera.main != null) head = Camera.main.transform;
            return head != null;
        }

        void Blasted(BlastInfo b)
        {
            if (!FindHead()) return;
            float factor = b.explosive ? Explosives.Factor : 1f;
            float reach = ExplosiveIntensity.Reach(factor);
            if (Vector3.Distance(head.position, b.pos) >= Near)
            {
                Rumble(b.pos, Mathf.Clamp(b.power, .3f, 1f) * factor, .15f, reach);
                return;
            }

            if (b.power < StunPower)
            {
                // Una brasa o el golpe del tubo se sienten en la mano, pero no aturden.
                Rumble(b.pos, Mathf.Max(MinRumble, b.power) * factor, .1f, reach);
                return;
            }
            Rumble(b.pos, factor, .4f * reach, reach);
            if (Time.time - lastFlash < FlashInterval) return;
            lastFlash = Time.time;
            Flashes++;
            veilLeft = VeilSeconds;
            ShowVeil();
            var field = SoundField.Instance;
            if (field == null) return;
            field.Play(SoundId.EarRing, head.position, 1f, 0f);
            field.Muffle(MuffleSeconds);
        }

        /// <summary>Vibra los dos controles; power de 0 a 1 a quemarropa, menos cuanto más lejos.</summary>
        public void Rumble(Vector3 pos, float power, float seconds, float reach = 1f)
        {
            if (!FindHead()) return;
            float d = Vector3.Distance(head.position, pos);
            float falloff = d < Near ? 1f : Mathf.Clamp01((Far * reach - d) / (Far * reach - Near));
            float amplitude = Mathf.Clamp01(power) * falloff;
            LastRumble = amplitude;
            // Un golpe flojo no corta a uno fuerte que todavía está vibrando.
            if (amplitude <= 0f || (Time.time < rumbleUntil && amplitude < rumbleLevel)) return;
            rumbleLevel = amplitude;
            rumbleUntil = Time.time + seconds;

            if ((players == null || players.Length == 0) && Time.time >= searchAt)
            {
                searchAt = Time.time + 2f;
                players = FindObjectsByType<HapticImpulsePlayer>(FindObjectsSortMode.None);
            }
            if (players == null) return;
            for (int i = 0; i < players.Length; i++)
                if (players[i] != null) players[i].SendHapticImpulse(amplitude, seconds);
        }

        void Update()
        {
            if (veilLeft <= 0f) return;
            veilLeft = Mathf.Max(0f, veilLeft - Time.deltaTime);
            ShowVeil();
        }

        void ShowVeil()
        {
            if (veil == null) BuildVeil();
            if (veil == null) return;
            veil.enabled = veilLeft > 0f;
            veilMaterial.SetColor(ColorId, new Color(1f, 1f, 1f, VeilAlpha));
        }

        void BuildVeil()
        {
            var shader = Resources.Load<Shader>("Velo");
            if (shader == null) return;
            veilMaterial = new Material(shader);
            veilMesh = new Mesh
            {
                name = "velo",
                vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f), new Vector3(.5f, -.5f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
                // El shader lo estira a toda la pantalla: que nunca quede fuera de cámara.
                bounds = new Bounds(Vector3.zero, Vector3.one * 100f)
            };
            var go = new GameObject("velo");
            go.transform.SetParent(head, false);
            go.AddComponent<MeshFilter>().sharedMesh = veilMesh;
            veil = go.AddComponent<MeshRenderer>();
            veil.sharedMaterial = veilMaterial;
            veil.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            veil.receiveShadows = false;
            veil.enabled = false;
        }
    }
}
