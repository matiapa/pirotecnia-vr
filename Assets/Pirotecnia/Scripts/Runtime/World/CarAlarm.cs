using UnityEngine;

namespace Pirotecnia
{
    /// <summary>Un estallido cerca del auto dispara la alarma, con las balizas, 12 segundos.</summary>
    public sealed class CarAlarm : MonoBehaviour
    {
        const float Radius = 5f, Seconds = 12f;

        public Renderer hazards;
        /// <summary>La carrocería, en planta, respecto del centro del auto.</summary>
        public Vector2 halfSize = new Vector2(2f, .8f);

        public bool Sounding => until > Time.time;

        float until;
        int loop = -1;

        void OnEnable() => IgnitionWorld.Blasted += Blasted;

        void Start()
        {
            IgnitionWorld.Blasted -= Blasted;
            IgnitionWorld.Blasted += Blasted;
            if (hazards != null) hazards.enabled = false;
        }

        void OnDisable()
        {
            IgnitionWorld.Blasted -= Blasted;
            Silence();
        }

        void Blasted(BlastInfo b)
        {
            var p = transform.InverseTransformPoint(b.pos);
            var outside = new Vector3(Mathf.Max(0f, Mathf.Abs(p.x) - halfSize.x), Mathf.Max(0f, p.y - 1.5f),
                Mathf.Max(0f, Mathf.Abs(p.z) - halfSize.y));
            if (outside.magnitude >= Radius) return;
            // La alarma dura 12 s desde que saltó; otro golpe no la estira para siempre.
            if (Sounding) return;
            until = Time.time + Seconds;
            if (SoundField.Instance != null)
                loop = SoundField.Instance.Loop(SoundId.CarAlarm, transform, 1f);
        }

        void Update()
        {
            if (loop < 0 && (hazards == null || !hazards.enabled) && !Sounding) return;
            if (!Sounding) Silence();
            else if (hazards != null) hazards.enabled = Mathf.Repeat(Time.time * 2.2f, 1f) < .5f;
        }

        void Silence()
        {
            if (hazards != null) hazards.enabled = false;
            if (loop >= 0 && SoundField.Instance != null) SoundField.Instance.Stop(loop);
            loop = -1;
        }
    }
}
