using System;
using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Reproduce el sonido como llega de lejos: tarde (340 m/s), más bajo, sin agudos y con el eco de las casas.
    /// Hay 28 voces en total; los sonidos en espera, los ecos y los loops salen de ese mismo tope.
    /// Los tiempos van por Time.time y no por AudioSource.isPlaying, que sin dispositivo de audio no sirve.
    /// </summary>
    public sealed class SoundField : MonoBehaviour
    {
        public const int MaxVoices = 28;
        /// <summary>
        /// Ganancia final (la del nivel más alto): cada voz sale dividida por esto, así las explosiones pueden
        /// sonar más fuerte sin que ningún AudioSource pase de 1.
        /// </summary>
        public const float MasterGain = 4.5f;
        const float DuckSeconds = .7f, DuckLevel = .45f, DuckReach = 30f;
        const int MaxLoops = 48;
        const float OpenCutoff = 20000f, MuffledCutoff = 500f, MaxMuffleRecovery = 1.5f, LoopFadeIn = .08f;

        public static SoundField Instance;

        public SoundBank bank;

        /// <summary>Arrancó a sonar una voz (los ecos no avisan).</summary>
        public event Action<SoundId> Started;

        /// <summary>Volumen base, distancia sin atenuar (m), peso al disputar voces, eco y si es 2D.</summary>
        readonly struct Profile
        {
            public readonly float volume, refDistance, weight;
            public readonly bool echo, flat;

            public Profile(float volume, float refDistance, float weight, bool echo = false, bool flat = false)
            {
                this.volume = volume;
                this.refDistance = refDistance;
                this.weight = weight;
                this.echo = echo;
                this.flat = flat;
            }
        }

        // En el orden de SoundId.
        static readonly Profile[] Profiles =
        {
            new Profile(1f, 12f, 7f, true),      // MortarThump
            new Profile(1f, 70f, 10f, true),     // ShellBoom
            new Profile(.9f, 40f, 8f, true),     // SmallBoom
            new Profile(1f, 60f, 10f, true),     // Salute
            new Profile(.8f, 50f, 6f),           // Crackle
            new Profile(.55f, 20f, 5f),          // Whistle
            new Profile(.8f, 8f, 6f, true),      // TubePop
            new Profile(.45f, 2f, 4f),           // FuseHiss
            new Profile(.5f, 2f, 3f),            // SparklerFizz
            new Profile(.55f, 3f, 3f),           // FlareBurn
            new Profile(.85f, 5f, 5f),           // FountainRoar
            new Profile(.9f, 16f, 7f, true),     // Firecracker
            new Profile(.95f, 18f, 7f, true),    // FirecrackerString
            new Profile(.6f, 1.5f, 6f),          // LighterClick
            new Profile(.3f, 8f, .3f),           // Crickets
            new Profile(.4f, 500f, .4f, false, true),  // TownRumble: rodea, no viene de un punto
            new Profile(.6f, 1f, 40f, false, true),    // EarRing: está en la cabeza
            new Profile(.4f, 6f, .5f),           // MusicMuffled
            new Profile(.45f, 25f, .8f),         // ShellWhistle: entero a lo largo de la subida de una torta
        };

        struct Voiced
        {
            public AudioSource source;
            public AudioLowPassFilter filter;
            public SoundId id;
            public bool waiting, echo, explosive;
            public float startAt, endAt, volume, cutoff, priority;
            public int loop;   // índice en loops, o -1
        }

        struct Looping
        {
            public bool active, follows;
            /// <summary>Suena una sola vez, desde el principio; si pierde la voz no vuelve.</summary>
            public bool once, started;
            public float scale;
            public int generation, voice;
            public SoundId id;
            public Transform follow;
            public Vector3 pos;
            public float power, pitch, startAt, fadeStart, fade;
            public AudioClip clip;
        }

        readonly Voice[] budget = new Voice[MaxVoices];
        readonly Voiced[] voices = new Voiced[MaxVoices];
        readonly Looping[] loops = new Looping[MaxLoops];
        AudioListener listener;
        float muffleUntil, muffleRecovery = MaxMuffleRecovery, duckFrom, duckUntil, gainBack = 1f;

        static bool IsExplosive(SoundId id)
        {
            switch (id)
            {
                case SoundId.MortarThump:
                case SoundId.ShellBoom:
                case SoundId.SmallBoom:
                case SoundId.Salute:
                case SoundId.Crackle:
                case SoundId.Firecracker:
                case SoundId.FirecrackerString: return true;
                default: return false;
            }
        }

        /// <summary>Lo que se corre un instante cuando explota algo fuerte cerca.</summary>
        static bool Ducks(SoundId id) => id == SoundId.Crickets || id == SoundId.MusicMuffled || id == SoundId.Whistle
            || id == SoundId.ShellWhistle;

        /// <summary>El volumen de un sonido a esa distancia, antes de la intensidad y de la ganancia final.</summary>
        public static float Level(SoundId id, float distance, float power)
        {
            var p = Profiles[(int)id];
            float gain = Acoustics.Gain(p.flat ? 0f : distance, p.refDistance * Mathf.Clamp(power, .5f, 2f));
            return Mathf.Clamp01(p.volume * gain * Mathf.Sqrt(Mathf.Clamp(power, 0f, 2f)));
        }

        /// <summary>Voces ocupadas, incluidas las que todavía esperan que llegue el sonido.</summary>
        public int ActiveVoices
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaxVoices; i++) if (budget[i].active) n++;
                return n;
            }
        }

        /// <summary>0 = se oye normal; 1 = oído tapado del todo.</summary>
        public float Muffling => Mathf.Clamp01((muffleUntil - Time.time) / muffleRecovery);

        /// <summary>El loop existe y tiene voz.</summary>
        public bool IsSounding(int handle)
        {
            int i = Find(handle);
            return i >= 0 && loops[i].voice >= 0;
        }

        void Awake()
        {
            Instance = this;
            var flatRolloff = AnimationCurve.Constant(0f, 1f, 1f);
            for (int i = 0; i < MaxVoices; i++)
            {
                var child = new GameObject("voz " + i);
                child.transform.SetParent(transform, false);
                var source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.dopplerLevel = 0f;
                source.reverbZoneMix = 0f;
                // La atenuación la calculamos nosotros; Unity sólo ubica el sonido.
                source.rolloffMode = AudioRolloffMode.Custom;
                source.SetCustomCurve(AudioSourceCurveType.CustomRolloff, flatRolloff);
                source.maxDistance = 2000f;
                var filter = child.AddComponent<AudioLowPassFilter>();
                filter.enabled = false;
                voices[i] = new Voiced { source = source, filter = filter, loop = -1 };
            }
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(SoundId id, Vector3 pos, float power = 1f, float pitchJitter = .08f, bool player = true)
        {
            Listen();
            var clip = Pick(id);
            if (clip == null) return;
            var p = Profiles[(int)id];
            Hear(p, pos, power, out float distance, out float gain);

            float volume = Mathf.Clamp01(p.volume * gain * Mathf.Sqrt(Mathf.Clamp(power, 0f, 2f)) * UnityEngine.Random.Range(.88f, 1f));
            float cutoff = Acoustics.LowpassHz(distance);
            float pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            float priority = Priority(p, power, gain);
            float startAt = Time.time + Acoustics.Delay(distance);

            int i = Take(priority);
            if (i < 0) return;
            Assign(i, id, clip, pos, pitch, volume, cutoff, priority, startAt, false);
            // La intensidad es de los explosivos del jugador: los del pueblo quedan como están.
            bool explosive = player && IsExplosive(id);
            voices[i].explosive = explosive;
            if (explosive && distance < DuckReach && volume * Explosives.Factor >= .7f)
            {
                duckFrom = startAt;
                duckUntil = startAt + DuckSeconds;
            }

            if (p.echo && volume > .04f)
            {
                // Rebote en las casas de enfrente: llega después, más bajo, apagado y de otro lado.
                int e = Take(priority * .2f);
                if (e >= 0)
                {
                    var side = UnityEngine.Random.insideUnitCircle.normalized * 12f;
                    Assign(e, id, clip, pos + new Vector3(side.x, 0f, side.y), pitch * .97f,
                        volume * UnityEngine.Random.Range(.22f, .38f), Mathf.Min(cutoff * .35f, 2500f), priority * .2f,
                        startAt + UnityEngine.Random.Range(.25f, .6f), true);
                    voices[e].explosive = explosive;
                }
            }
            if (startAt <= Time.time) Tick();
        }

        /// <summary>
        /// Sonido continuo que sigue a un transform. Si se queda sin voz vuelve solo cuando hay lugar.
        /// Devuelve un handle para Stop, o -1 si no se pudo.
        /// </summary>
        public int Loop(SoundId id, Transform follow, float power)
        {
            var clip = Pick(id);
            if (clip == null) return -1;
            for (int i = 0; i < MaxLoops; i++)
            {
                if (loops[i].active) continue;
                int generation = (loops[i].generation + 1) & 0x7fffff;
                if (generation == 0) generation = 1;
                loops[i] = new Looping
                {
                    active = true, generation = generation, voice = -1, id = id, follow = follow, follows = follow != null,
                    pos = follow != null ? follow.position : Vector3.zero, power = power, clip = clip, scale = 1f,
                    pitch = 1f + UnityEngine.Random.Range(-.04f, .04f)
                };
                Tick();
                return i | (generation << 8);
            }
            return -1;
        }

        /// <summary>
        /// Un sonido que se mueve y suena una sola vez, desde el principio (el silbido de lo que sube). No le saca la
        /// voz a ningún estallido. reach estira la distancia a la que se oye entero. -1 si no se pudo.
        /// </summary>
        public int PlayMoving(SoundId id, Vector3 pos, int variant, float volume, float reach = 1f)
        {
            if (bank == null) bank = Resources.Load<SoundBank>("SoundBank");
            var clips = bank != null ? bank.Clips(id) : null;
            if (clips == null || clips.Length == 0) return -1;
            for (int i = 0; i < MaxLoops; i++)
            {
                if (loops[i].active) continue;
                int generation = (loops[i].generation + 1) & 0x7fffff;
                if (generation == 0) generation = 1;
                loops[i] = new Looping
                {
                    active = true, once = true, generation = generation, voice = -1, id = id, pos = pos, power = reach,
                    scale = volume, clip = clips[variant % clips.Length], pitch = 1f + UnityEngine.Random.Range(-.03f, .03f)
                };
                Tick();
                return loops[i].active ? i | (generation << 8) : -1;
            }
            return -1;
        }

        public void Move(int handle, Vector3 pos)
        {
            int i = Find(handle);
            if (i >= 0) loops[i].pos = pos;
        }

        /// <summary>Todavía suena.</summary>
        public bool Playing(int handle) => Find(handle) >= 0;

        public void Stop(int handle, float fade = .15f)
        {
            int i = Find(handle);
            if (i < 0) return;
            if (fade <= 0f || loops[i].voice < 0)
            {
                End(i);
                return;
            }
            loops[i].fadeStart = Time.time;
            loops[i].fade = fade;
        }

        /// <summary>Cambia la fuerza de un loop que ya está sonando.</summary>
        public void SetPower(int handle, float power)
        {
            int i = Find(handle);
            if (i >= 0) loops[i].power = power;
        }

        /// <summary>Oído tapado después de un estruendo cerca. No afecta al zumbido.</summary>
        public void Muffle(float seconds)
        {
            if (seconds <= 0f || Time.time + seconds <= muffleUntil) return;
            muffleUntil = Time.time + seconds;
            // Se destapa de a poco en la segunda mitad (como mucho el último segundo y medio).
            muffleRecovery = Mathf.Min(MaxMuffleRecovery, seconds * .5f);
        }

        void Update() => Tick();

        void Tick()
        {
            float now = Time.time, muffle = Muffling;

            // Primero las voces sueltas: liberan lugar para los loops que esperan.
            for (int i = 0; i < MaxVoices; i++)
            {
                if (!budget[i].active || voices[i].loop >= 0) continue;
                if (voices[i].waiting)
                {
                    if (now < voices[i].startAt) continue;
                    voices[i].waiting = false;
                    voices[i].endAt = now + voices[i].source.clip.length / voices[i].source.pitch;
                    Apply(i, muffle, 1f);
                    voices[i].source.Play();
                    if (!voices[i].echo) Started?.Invoke(voices[i].id);
                }
                else if (now >= voices[i].endAt) Free(i);
                else
                {
                    // Lo que ya se va apagando vale menos que lo que está por sonar.
                    float left = (voices[i].endAt - now) / Mathf.Max(.01f, voices[i].endAt - voices[i].startAt);
                    budget[i].priority = voices[i].priority * (.5f + .5f * Mathf.Clamp01(left));
                    Apply(i, muffle, 1f);
                }
            }

            for (int i = 0; i < MaxLoops; i++)
            {
                if (loops[i].active) TickLoop(i, now, muffle);
            }
        }

        void TickLoop(int i, float now, float muffle)
        {
            if (loops[i].follows)
            {
                if (loops[i].follow == null)
                {
                    End(i);
                    return;
                }
                loops[i].pos = loops[i].follow.position;
            }

            float fade = 1f;
            if (loops[i].fade > 0f)
            {
                fade = 1f - (now - loops[i].fadeStart) / loops[i].fade;
                if (fade <= 0f)
                {
                    End(i);
                    return;
                }
            }

            var p = Profiles[(int)loops[i].id];
            if (loops[i].once && loops[i].started
                && (loops[i].voice < 0 || now - loops[i].startAt >= loops[i].clip.length / loops[i].pitch))
            {
                End(i);
                return;
            }
            Hear(p, loops[i].pos, loops[i].power, out float distance, out float gain);
            float volume = Mathf.Clamp01(p.volume * gain * loops[i].scale * Mathf.Sqrt(Mathf.Clamp(loops[i].power, 0f, 2f)));
            if (loops[i].once) volume = Mathf.Clamp01(p.volume * gain * loops[i].scale);
            float priority = Priority(p, loops[i].power, gain);

            int v = loops[i].voice;
            bool fresh = v < 0;
            if (fresh)
            {
                if (loops[i].fade > 0f) return;
                v = loops[i].once ? TakeSpare(priority) : Take(priority);
                if (v < 0)
                {
                    if (loops[i].once) End(i);
                    return;
                }
                loops[i].started = true;
                loops[i].voice = v;
                loops[i].startAt = now;
                Assign(v, loops[i].id, loops[i].clip, loops[i].pos, loops[i].pitch, volume, 0f, priority, now, false);
                voices[v].loop = i;
                voices[v].waiting = false;
                voices[v].source.loop = !loops[i].once;
                // Fase al azar: dos mechas juntas no suenan calcadas.
                if (!loops[i].once) voices[v].source.timeSamples = UnityEngine.Random.Range(0, loops[i].clip.samples);
            }

            voices[v].source.transform.position = loops[i].pos;
            voices[v].volume = volume;
            voices[v].cutoff = Acoustics.LowpassHz(distance);
            budget[v].priority = priority;
            Apply(v, muffle, fade * Mathf.Clamp01((now - loops[i].startAt) / LoopFadeIn + .1f));
            if (fresh)
            {
                voices[v].source.Play();
                Started?.Invoke(loops[i].id);
            }
        }

        void Apply(int i, float muffle, float fade)
        {
            float volume = voices[i].volume * fade, cutoff = voices[i].cutoff;
            if (muffle > 0f && voices[i].id != SoundId.EarRing)
            {
                volume *= 1f - .65f * muffle;
                // Interpolación en octavas: así se destapa parejo y no de golpe al final.
                cutoff *= Mathf.Pow(Mathf.Min(1f, MuffledCutoff / cutoff), muffle);
            }
            if (voices[i].explosive) volume *= Explosives.Factor;
            if (Time.time >= duckFrom && Time.time < duckUntil && Ducks(voices[i].id)) volume *= DuckLevel;
            voices[i].source.volume = volume * gainBack;
            bool filtered = cutoff < OpenCutoff;
            voices[i].filter.enabled = filtered;
            if (filtered) voices[i].filter.cutoffFrequency = cutoff;
        }

        void Assign(int i, SoundId id, AudioClip clip, Vector3 pos, float pitch, float volume, float cutoff, float priority,
            float startAt, bool echo)
        {
            var source = voices[i].source;
            source.clip = clip;
            source.volume = 0f;   // hasta que suene, nada
            source.loop = false;
            source.pitch = pitch;
            source.timeSamples = 0;
            source.spatialBlend = Profiles[(int)id].flat ? 0f : 1f;
            source.priority = Mathf.Clamp(200 - (int)(priority * 10f), 0, 255);
            source.transform.position = pos;
            voices[i].id = id;
            voices[i].volume = volume;
            voices[i].cutoff = cutoff;
            voices[i].priority = priority;
            voices[i].startAt = startAt;
            voices[i].waiting = true;
            voices[i].echo = echo;
            voices[i].explosive = false;
            voices[i].loop = -1;
            budget[i] = new Voice { active = true, priority = priority };
        }

        int Take(float priority)
        {
            int i = VoiceBudget.Choose(budget, priority);
            if (i >= 0 && budget[i].active) Free(i);
            return i;
        }

        /// <summary>Una voz libre, o la más floja que no sea de un estallido.</summary>
        int TakeSpare(float priority)
        {
            int weakest = -1;
            for (int i = 0; i < MaxVoices; i++)
            {
                if (!budget[i].active) return i;
                if (IsExplosive(voices[i].id) || budget[i].priority >= priority) continue;
                if (weakest < 0 || budget[i].priority < budget[weakest].priority) weakest = i;
            }
            if (weakest >= 0) Free(weakest);
            return weakest;
        }

        void Free(int i)
        {
            if (voices[i].source != null)
            {
                voices[i].source.Stop();
                voices[i].source.volume = 0f;
            }
            if (voices[i].loop >= 0) loops[voices[i].loop].voice = -1;
            voices[i].loop = -1;
            budget[i].active = false;
        }

        void End(int loop)
        {
            if (loops[loop].voice >= 0) Free(loops[loop].voice);
            loops[loop].active = false;
            loops[loop].follow = null;
        }

        int Find(int handle)
        {
            int i = handle & 0xff;
            return handle > 0 && i < MaxLoops && loops[i].active && loops[i].generation == handle >> 8 ? i : -1;
        }

        AudioClip Pick(SoundId id)
        {
            if (bank == null) bank = Resources.Load<SoundBank>("SoundBank");
            var clips = bank != null ? bank.Clips(id) : null;
            return clips == null || clips.Length == 0 ? null : clips[UnityEngine.Random.Range(0, clips.Length)];
        }

        void Hear(in Profile p, Vector3 pos, float power, out float distance, out float gain)
        {
            Listen();
            distance = p.flat || listener == null ? 0f : Vector3.Distance(listener.transform.position, pos);
            gain = Acoustics.Gain(distance, p.refDistance * Mathf.Clamp(power, .5f, 2f));
        }

        /// <summary>Busca el oído y le pone la ganancia final; lo que no sale de acá la saltea y suena igual.</summary>
        void Listen()
        {
            if (listener != null) return;
            listener = FindAnyObjectByType<AudioListener>();
            if (listener == null)
            {
                gainBack = 1f;
                return;
            }
            if (!listener.TryGetComponent(out MasterLimiter _)) listener.gameObject.AddComponent<MasterLimiter>();
            gainBack = 1f / MasterGain;
            foreach (var other in FindObjectsByType<AudioSource>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (other.transform.parent != transform) other.bypassListenerEffects = true;
        }

        static float Priority(in Profile p, float power, float gain) => p.weight * Mathf.Clamp(power, .2f, 3f) * (.3f + .7f * gain);
    }
}
