using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Cómo se usa el mortero, dicho en el momento: un cartel arriba de la boca del más cercano, un aro en la boca
    /// cuando hay una bomba en la mano y un brillo en la punta de la mecha cuando está cargado. Después del primer
    /// tiro del jugador no vuelve a haber texto.
    /// </summary>
    public sealed class MortarSign : MonoBehaviour
    {
        public enum Step { None = -1, Fetch, Drop, Light }

        const float Near = 2.5f, Above = .45f;

        /// <summary>Un cartel por paso, en el orden de Step.</summary>
        public GameObject[] texts;
        public Transform ring, spark;

        int shotsBefore;

        public Step Current { get; private set; } = Step.None;
        bool Learned => Mortar.PlayerShots > shotsBefore;

        void Awake()
        {
            shotsBefore = Mortar.PlayerShots;
            Show(Step.None, null, default);
        }

        void LateUpdate()
        {
            var camera = Camera.main;
            if (camera == null) return;
            var head = camera.transform.position;

            Mortar mortar = null;
            float nearest = float.MaxValue;
            bool holding = false;
            var live = Firework.Live;
            for (int i = 0; i < live.Count; i++)
            {
                if (live[i] is Mortar m)
                {
                    var to = m.transform.position - head;
                    float d = to.x * to.x + to.z * to.z;
                    if (d < nearest)
                    {
                        nearest = d;
                        mortar = m;
                    }
                }
                else if (live[i] is MortarShell s && !s.Launched && s.Held) holding = true;
            }

            var step = Step.None;
            if (mortar != null)
            {
                var loaded = mortar.Loaded;
                if (loaded != null)
                {
                    if (loaded.fuse != null && !loaded.fuse.Lit && !loaded.Launched) step = Step.Light;
                }
                else if (holding) step = Step.Drop;
                else if (nearest < Near * Near) step = Step.Fetch;
            }
            Show(step, mortar, head);
        }

        void Show(Step step, Mortar mortar, Vector3 head)
        {
            Current = step;
            for (int i = 0; i < texts.Length; i++)
            {
                bool on = i == (int)step && !Learned;
                if (texts[i].activeSelf != on) texts[i].SetActive(on);
                if (!on) continue;
                var at = mortar.Mouth + Vector3.up * Above;
                var away = at - head;
                away.y = 0f;
                // Gira sólo sobre la vertical: se lee siempre derecho.
                texts[i].transform.SetPositionAndRotation(at,
                    away.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(away) : texts[i].transform.rotation);
            }

            if (ring.gameObject.activeSelf != (step == Step.Drop)) ring.gameObject.SetActive(step == Step.Drop);
            if (step == Step.Drop)
            {
                ring.SetPositionAndRotation(mortar.Mouth + mortar.transform.up * .004f, mortar.transform.rotation);
                ring.localScale = Vector3.one * (1f + .08f * Mathf.Sin(Time.time * 4f));
            }

            if (spark.gameObject.activeSelf != (step == Step.Light)) spark.gameObject.SetActive(step == Step.Light);
            if (step != Step.Light) return;
            var tip = mortar.Loaded.fuse.TipPosition;
            spark.SetPositionAndRotation(tip, Quaternion.LookRotation(tip - head));
            spark.localScale = Vector3.one * (1f + .25f * Mathf.Sin(Time.time * 6f));
        }
    }
}
