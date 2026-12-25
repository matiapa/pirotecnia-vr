using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Los fuegos del resto del pueblo, sobre los techos, a 80-300 m. Antes de las doce cae alguno suelto; a las
    /// doce tira todo el mundo cuatro minutos y después queda salpicado.
    /// </summary>
    public sealed class TownFireworks : MonoBehaviour
    {
        const float Peak = 240f, Calm = .25f, RiseSeconds = 1.6f;
        const int Pending = 24, Volley = 9;

        public float intensity = .1f;
        /// <summary>Ritmo, de 0 a 1: lo baja el cuidado de rendimiento sin tocar la intensidad de la noche.</summary>
        public float pace = 1f;
        public float maxPerSecond = 2.2f;
        public EffectDef[] effects;

        struct Shot
        {
            public bool active;
            public EffectDef def;
            public Vector3 pos;
            public float at;
            public int seed, whistle;
            /// <summary>Con qué velocidad salió, para acompañarlo con el silbido.</summary>
            public float speed;
        }

        readonly Shot[] shots = new Shot[Pending];
        NochebuenaClock clock;
        float since = -1f, next = 4f;
        int volley, seeds, risers;
        float haze;

        void Start()
        {
            clock = NochebuenaClock.Instance;
            if (clock != null) clock.Midnight += Midnight;
        }

        void OnDestroy()
        {
            if (clock != null) clock.Midnight -= Midnight;
        }

        void Midnight()
        {
            since = 0f;
            volley = Volley;
            next = 0f;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (since >= 0f)
            {
                // El reloj puede adelantarse (pruebas): se mide desde las doce de él.
                since = clock != null ? -clock.Remaining : since + dt;
                float target = since < Peak ? 1f : Calm;
                intensity = Mathf.MoveTowards(intensity, target, dt / (target > intensity ? 3f : 18f));
            }

            next -= dt;
            if (next <= 0f && effects != null && effects.Length > 0)
            {
                Fire();
                if (volley > 0)
                {
                    volley--;
                    next = Random.Range(.05f, .25f);
                }
                else
                {
                    float wait = -Mathf.Log(Mathf.Max(.02f, Random.value)) / Mathf.Max(.01f, maxPerSecond * intensity);
                    next = Mathf.Clamp(wait, .12f, 12f);
                }
                next /= Mathf.Max(.05f, pace);
            }

            Haze(dt);

            float now = Time.time;
            for (int i = 0; i < Pending; i++)
            {
                if (!shots[i].active) continue;
                if (now < shots[i].at)
                {
                    if (shots[i].whistle > 0 && SoundField.Instance != null)
                        SoundField.Instance.Move(shots[i].whistle, Rising(shots[i], RiseSeconds - (shots[i].at - now)));
                    continue;
                }
                shots[i].active = false;
                if (shots[i].whistle > 0 && SoundField.Instance != null) SoundField.Instance.Stop(shots[i].whistle, .05f);
                Burst(shots[i].def, shots[i].pos, shots[i].seed);
            }
        }

        /// <summary>Cuando todo el pueblo está tirando, el humo baja y se queda en la calle.</summary>
        void Haze(float dt)
        {
            if (intensity < .6f) return;
            haze -= dt;
            if (haze > 0f) return;
            haze = 2.5f;
            var sky = SkyFx.Instance;
            if (sky == null) return;
            // Nace contra el viento, así la cruza.
            var at = new Vector3(Random.Range(-16f, 10f), Random.Range(.9f, 1.8f), Random.Range(-1f, 7f));
            sky.Puff(at, Random.Range(10f, 14f), .26f, 24f, FireOwner.Town, true);
        }

        void Fire()
        {
            var def = effects[Random.Range(0, effects.Length)];
            // Dos de cada tres, delante o detrás de las casas de enfrente, donde se miran.
            float angle = Random.value < .65f ? Random.Range(-65f, 65f) : Random.Range(65f, 295f);
            float distance = Random.Range(80f, 300f) * Random.Range(.7f, 1f) + 20f;
            distance = Mathf.Clamp(distance, 80f, 300f);
            float up = Random.Range(28f, 55f) + distance * Random.Range(.08f, .2f);
            var pos = new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * distance, up, Mathf.Cos(angle * Mathf.Deg2Rad) * distance);
            int seed = ++seeds * 6151;
            var sky = SkyFx.Instance;

            int free = -1;
            for (int i = 0; i < Pending && free < 0; i++) if (!shots[i].active) free = i;
            if (def.rising == null || free < 0 || sky == null)
            {
                Burst(def, pos, seed);
                return;
            }
            float speed = (pos.y - From) / RiseSeconds + 9.81f * RiseSeconds * .5f;
            sky.Tail(def.rising, new Vector3(pos.x, From, pos.z), Vector3.up * speed, 0f, RiseSeconds, seed, FireOwner.Town);
            shots[free] = new Shot
                { active = true, def = def, pos = pos, at = Time.time + RiseSeconds, seed = seed, speed = speed };
            // Uno de cada cuatro se oye subir, lejano, y nunca más de dos a la vez.
            if (++risers % 4 != 0 || SoundField.Instance == null || Whistles() >= 2) return;
            shots[free].whistle = SoundField.Instance.PlayMoving(SoundId.ShellWhistle, Rising(shots[free], 0f), risers / 4, .6f, 3f);
        }

        const float From = 6f;

        static Vector3 Rising(in Shot s, float t) =>
            new Vector3(s.pos.x, From + s.speed * t - 9.81f * .5f * t * t, s.pos.z);

        /// <summary>Silbidos del pueblo sonando.</summary>
        public int Whistles()
        {
            int n = 0;
            if (SoundField.Instance == null) return n;
            for (int i = 0; i < Pending; i++)
                if (shots[i].active && SoundField.Instance.Playing(shots[i].whistle)) n++;
            return n;
        }

        static void Burst(EffectDef def, Vector3 pos, int seed)
        {
            if (SkyFx.Instance == null || SkyFx.Instance.Burst(def, pos, Vector3.zero, seed, FireOwner.Town) < 0) return;
            var field = SoundField.Instance;
            if (field == null) return;
            field.Play(def.burstSound, pos, def.soundPower, player: false);
            if (def.crackle01 > 0f) field.Play(SoundId.Crackle, pos, def.soundPower, player: false);
        }
    }
}
