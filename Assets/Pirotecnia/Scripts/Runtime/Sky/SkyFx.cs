using Pirotecnia.Core;
using UnityEngine;

namespace Pirotecnia
{
    /// <summary>
    /// Dibuja los estallidos aéreos: un draw por estallido, con las estrellas calculadas en Star.shader.
    /// No reproduce sonido; quien dispara usa EffectDef.burstSound.
    /// </summary>
    public sealed class SkyFx : MonoBehaviour
    {
        public const int MaxBursts = 48;
        public const int MaxVertices = 150000;
        public const int MaxPuffs = 24;
        /// <summary>Nubes de bruma a ras de la calle, dentro de las <see cref="MaxPuffs"/>.</summary>
        public const int MaxHaze = 6;
        const int TownPuffs = 14;
        const float G = 9.81f;
        const int MinMeshBudget = StarMesh.MaxVertices / 4;

        public static SkyFx Instance;

        /// <summary>Multiplica las estrellas de cada estallido (Quest 3 y 3S). Los topes de vértices valen igual.</summary>
        public static float StarScale = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void OnLoad() => StarScale = 1f;

        /// <summary>Fracción de las nubes de humo permitidas; la baja el cuidado de rendimiento.</summary>
        public float SmokeScale { get; set; } = 1f;
        /// <summary>Estallidos del jugador que no entraron (no tiene que pasar nunca).</summary>
        public int RejectedPlayer { get; private set; }

        public Vector3 Wind = new Vector3(1.1f, 0f, .5f);
        /// <summary>Dónde fue el último estallido (no los proyectiles que suben) y cuándo: la gente mira para ahí.</summary>
        public Vector3 LastBurst { get; private set; }
        public float LastBurstTime { get; private set; } = float.NegativeInfinity;
        float playerBurstTime = float.NegativeInfinity;
        public Material starMaterial, smokeMaterial;

        struct Slot
        {
            public Mesh mesh;
            public Matrix4x4 matrix;
            public MaterialPropertyBlock block;
            public float duration, emitEnd;
            public int verts, generation;
        }

        struct Cloud
        {
            public bool active, haze;
            public FireOwner owner;
            public Vector3 pos;
            public float start, life, size, alpha, squash;
            public Color tint;
            public MaterialPropertyBlock block;
        }

        /// <summary>Azar reproducible sin asignar memoria (System.Random es un objeto).</summary>
        struct Rng
        {
            uint state;
            public Rng(int seed) => state = (uint)seed * 2654435761u | 1u;

            /// <summary>Entre 0 y 1.</summary>
            public float Next()
            {
                state ^= state << 13;
                state ^= state >> 17;
                state ^= state << 5;
                return (state & 0xffffff) / 16777216f;
            }

            /// <summary>Entre -a y a.</summary>
            public float Range(float a) => (Next() * 2f - 1f) * a;
        }

        /// <summary>Lo que distingue a cada patrón y no vale la pena guardar por efecto.</summary>
        struct Style
        {
            public float jitter, trailWidth, trailBright, sparkLife, sparkSpread, sparkInherit, sparkSize, sparkBright,
                spinRadius, spinRate, flashSize, headBright, branch;
        }

        readonly BurstSlot[] state = new BurstSlot[MaxBursts];
        readonly Slot[] slots = new Slot[MaxBursts];
        readonly Cloud[] puffs = new Cloud[MaxPuffs];
        MaterialPropertyBlock captureBlock;
        Mesh puffMesh;

        public int ActiveCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaxBursts; i++) if (state[i].active) n++;
                return n;
            }
        }

        public int ActiveVertices
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaxBursts; i++) if (state[i].active) n += slots[i].verts;
                return n;
            }
        }

        public int SmokeCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaxPuffs; i++) if (puffs[i].active) n++;
                return n;
            }
        }

        public int HazeCount
        {
            get
            {
                int n = 0;
                for (int i = 0; i < MaxPuffs; i++) if (puffs[i].active && puffs[i].haze) n++;
                return n;
            }
        }

        static class Id
        {
            public static readonly int T = Shader.PropertyToID("_T"), Speed = Shader.PropertyToID("_Speed"),
                Drag = Shader.PropertyToID("_Drag"), Accel = Shader.PropertyToID("_Accel"), Wind = Shader.PropertyToID("_Wind"),
                Inherited = Shader.PropertyToID("_Inherited"), Life = Shader.PropertyToID("_Life"), Trail = Shader.PropertyToID("_Trail"),
                Size = Shader.PropertyToID("_Size"), Split = Shader.PropertyToID("_Split"), StrobeHz = Shader.PropertyToID("_StrobeHz"),
                Crackle = Shader.PropertyToID("_Crackle"), ColorA = Shader.PropertyToID("_ColorA"), ColorB = Shader.PropertyToID("_ColorB"),
                FlashTint = Shader.PropertyToID("_FlashTint"), ColorChange = Shader.PropertyToID("_ColorChange"),
                EmitDur = Shader.PropertyToID("_EmitDur"), EmitEnd = Shader.PropertyToID("_EmitEnd"), Carrier = Shader.PropertyToID("_Carrier"),
                Jitter = Shader.PropertyToID("_Jitter"), TrailWidth = Shader.PropertyToID("_TrailWidth"),
                TrailBright = Shader.PropertyToID("_TrailBright"), SparkLife = Shader.PropertyToID("_SparkLife"),
                SparkSpread = Shader.PropertyToID("_SparkSpread"), SparkInherit = Shader.PropertyToID("_SparkInherit"),
                SparkSize = Shader.PropertyToID("_SparkSize"), SparkBright = Shader.PropertyToID("_SparkBright"),
                SplitSpeed = Shader.PropertyToID("_SplitSpeed"), SpinRadius = Shader.PropertyToID("_SpinRadius"),
                SpinRate = Shader.PropertyToID("_SpinRate"), FlashSize = Shader.PropertyToID("_FlashSize"),
                HeadBright = Shader.PropertyToID("_HeadBright"), Branch = Shader.PropertyToID("_Branch"),
                SplitRate = Shader.PropertyToID("_SplitRate"),
                CrossArms = Shader.PropertyToID("_CrossArms"), Seed = Shader.PropertyToID("_Seed"),
                Alpha = Shader.PropertyToID("_Alpha"), Squash = Shader.PropertyToID("_Squash"), Tint = Shader.PropertyToID("_Tint");
        }

        void Awake() => Instance = this;

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Prepare()
        {
            if (starMaterial == null) starMaterial = LoadMaterial("Estrella", "Pirotecnia/Star");
            if (smokeMaterial == null) smokeMaterial = LoadMaterial("Humo", "Pirotecnia/Smoke");
        }

        static Material LoadMaterial(string resource, string shader)
        {
            var mat = Resources.Load<Material>(resource);
            return mat != null ? mat : new Material(Shader.Find(shader)) { hideFlags = HideFlags.HideAndDontSave };
        }

        /// <summary>Devuelve el identificador del estallido, o -1 si se descartó (sólo pasa con el pueblo).</summary>
        public int Burst(EffectDef def, Vector3 pos, Vector3 inherited, int seed, FireOwner owner)
        {
            def = Variant(def, seed);
            int index = Take(owner);
            if (index < 0) return -1;

            bool crackling = def.crackle01 > 0f;
            var mesh = MeshWithinBudget(def.pattern, def.stars, crackling, owner);
            float duration = def.life + Mathf.Max(def.trailSeconds, StyleFor(def).sparkLife) + 1f;
            Fill(index, mesh, Matrix(def, pos, seed), duration);
            var block = slots[index].block;
            Setup(block, def, inherited, seed);
            block.SetFloat(Id.T, 0f);

            if (FlashLights.Instance != null && def.flashPower > 0f)
            {
                float light = owner == FireOwner.Player ? Explosives.Light(def.flashPower) : def.flashPower;
                if (def.IsCarrier) FlashLights.Instance.Flash(pos, def.flashColor, light, .35f);
                else FlashLights.Instance.Flash(pos, def.flashColor, light, Mathf.Min(def.life * .7f, 2.5f));
            }
            if (!def.IsCarrier)
            {
                // Lo del jugador manda: un fuego del pueblo no le roba la mirada a la gente.
                if (owner == FireOwner.Player) playerBurstTime = Time.time;
                if (owner == FireOwner.Player || Time.time - playerBurstTime > 3f)
                {
                    LastBurst = pos;
                    LastBurstTime = Time.time;
                }
                Smoke(def, pos, seed, owner);
            }
            return Handle(index);
        }

        /// <summary>
        /// Cola de chispas de un proyectil que sube con arrastre <paramref name="drag"/> y gravedad normal.
        /// El color sale de def.colorA/colorB y las chispas duran def.trailSeconds.
        /// </summary>
        public int Tail(EffectDef def, Vector3 p0, Vector3 v0, float drag, float duration, int seed, FireOwner owner)
        {
            def = Variant(def, seed);
            int index = Take(owner);
            if (index < 0) return -1;

            var mesh = MeshWithinBudget(StarPattern.Comet, 1, false, owner);
            Fill(index, mesh, Matrix4x4.Translate(p0), duration + def.trailSeconds + .5f);
            var block = slots[index].block;
            Setup(block, def, v0, seed);
            var style = StyleFor(StarPattern.Comet);
            Apply(block, style);
            block.SetFloat(Id.Carrier, 1f);
            block.SetFloat(Id.Drag, drag);
            block.SetVector(Id.Accel, new Vector3(0f, -G, 0f));
            block.SetFloat(Id.Life, duration);
            block.SetFloat(Id.EmitDur, duration);
            block.SetFloat(Id.EmitEnd, duration);
            block.SetFloat(Id.SparkLife, def.trailSeconds);
            block.SetFloat(Id.Trail, Mathf.Min(.12f, def.trailSeconds));
            block.SetFloat(Id.T, 0f);
            slots[index].emitEnd = duration;
            return Handle(index);
        }

        public void Cut(int handle)
        {
            int index = handle & 0xff;
            if (handle < 0 || index >= MaxBursts || !state[index].active || slots[index].generation != handle >> 8) return;
            float age = Time.time - state[index].startTime;
            if (age >= slots[index].emitEnd) return;
            slots[index].emitEnd = age;
            slots[index].block.SetFloat(Id.EmitEnd, age);
            slots[index].duration = Mathf.Min(slots[index].duration, age + 3f);
        }

        /// <summary>
        /// Encola en <paramref name="cam"/> las estrellas del efecto a <paramref name="time"/> segundos, sin humo
        /// ni luces. Después hay que llamar cam.Render().
        /// </summary>
        public void RenderAt(EffectDef def, Vector3 pos, float time, int seed, Camera cam)
        {
            def = Variant(def, seed);
            Prepare();
            captureBlock ??= new MaterialPropertyBlock();
            Setup(captureBlock, def, Vector3.zero, seed);
            captureBlock.SetFloat(Id.T, time);
            var mesh = StarMesh.Get(def.pattern, def.stars, 0, def.crackle01 > 0f);
            Graphics.DrawMesh(mesh, Matrix(def, pos, seed), starMaterial, 0, cam, 0, captureBlock, false, false);
        }

        void LateUpdate()
        {
            float now = Time.time;
            for (int i = 0; i < MaxBursts; i++)
            {
                if (!state[i].active) continue;
                float age = now - state[i].startTime;
                if (age > slots[i].duration)
                {
                    state[i].active = false;
                    continue;
                }
                slots[i].block.SetFloat(Id.T, age);
                Graphics.DrawMesh(slots[i].mesh, slots[i].matrix, starMaterial, 0, null, 0, slots[i].block, false, false);
            }

            for (int i = 0; i < MaxPuffs; i++)
            {
                if (!puffs[i].active) continue;
                float age = now - puffs[i].start;
                if (age > puffs[i].life)
                {
                    puffs[i].active = false;
                    continue;
                }
                float k = age / puffs[i].life;
                float size = puffs[i].size * (.45f + .55f * (1f - Mathf.Exp(-age * .9f)) + k * .6f);
                float alpha = puffs[i].alpha * Mathf.Clamp01(age * 1.5f) * (1f - k) * (1f - k);
                var block = puffs[i].block;
                block.SetFloat(Id.Size, size);
                block.SetFloat(Id.Alpha, alpha);
                block.SetColor(Id.Tint, puffs[i].tint);
                block.SetFloat(Id.Squash, puffs[i].squash);
                Graphics.DrawMesh(puffMesh, Matrix4x4.Translate(puffs[i].pos + Wind * age), smokeMaterial, 0, null, 0, block, false, false);
            }
        }

        static EffectDef Variant(EffectDef def, int seed) =>
            def.palette != null && def.palette.Length > 0 ? def.palette[(seed & 0x7fffffff) % def.palette.Length] : def;

        int Take(FireOwner owner)
        {
            Prepare();
            int index = BurstBudget.Choose(state, owner);
            if (index < 0)
            {
                if (owner == FireOwner.Player) RejectedPlayer++;
                return -1;
            }
            state[index] = new BurstSlot { active = true, owner = owner, startTime = Time.time };
            slots[index].verts = 0;
            return index;
        }

        /// <summary>Reserva lugar para que los 48 entren siempre: a lo sumo baja el detalle del que llega.</summary>
        Mesh MeshWithinBudget(StarPattern pattern, int stars, bool crackling, FireOwner owner)
        {
            int free = MaxBursts - ActiveCount;
            int allowed = MaxVertices - ActiveVertices - free * MinMeshBudget;
            int lod = owner == FireOwner.Town ? 1 : 0;
            stars = Scaled(pattern, stars);
            var mesh = StarMesh.Get(pattern, stars, lod, crackling);
            while (mesh.vertexCount > allowed && lod < StarMesh.LodCount - 1)
                mesh = StarMesh.Get(pattern, stars, ++lod, crackling);
            return mesh;
        }

        static int Scaled(StarPattern pattern, int stars) =>
            EffectDef.IsCarrierPattern(pattern) ? stars : Mathf.RoundToInt(stars * StarScale);

        /// <summary>
        /// Arma de antemano materiales, bloques y las mallas de ese efecto, para que el primer estallido no trabe.
        /// </summary>
        public void Prewarm(EffectDef def)
        {
            if (def == null) return;
            Prepare();
            if (puffMesh == null) puffMesh = BuildQuad();
            for (int i = 0; i < MaxBursts; i++) slots[i].block ??= new MaterialPropertyBlock();
            for (int i = 0; i < MaxPuffs; i++) puffs[i].block ??= new MaterialPropertyBlock();
            int variants = def.palette != null ? def.palette.Length : 0;
            for (int v = 0; v < Mathf.Max(1, variants); v++)
            {
                var d = variants > 0 ? def.palette[v] : def;
                for (int lod = 0; lod < 2; lod++)
                    StarMesh.Get(d.pattern, Scaled(d.pattern, d.stars), lod, d.crackle01 > 0f);
                if (d.rising != null) StarMesh.Get(StarPattern.Comet, 1);
            }
        }

        void Fill(int index, Mesh mesh, Matrix4x4 matrix, float duration)
        {
            ref var s = ref slots[index];
            s.mesh = mesh;
            s.verts = mesh.vertexCount;
            s.matrix = matrix;
            s.duration = duration;
            s.emitEnd = float.MaxValue;
            s.generation = (s.generation + 1) & 0x7fffff;
            s.block ??= new MaterialPropertyBlock();
        }

        int Handle(int index) => index | (slots[index].generation << 8);

        static Matrix4x4 Matrix(EffectDef def, Vector3 pos, int seed)
        {
            var rng = new Rng(seed);
            Quaternion rot;
            switch (def.pattern)
            {
                case StarPattern.Ring:
                {
                    // El anillo mira más o menos hacia quien lo ve: de canto sería una raya.
                    var viewer = Camera.main != null ? Camera.main.transform.position : new Vector3(0f, 1.6f, 0f);
                    var to = viewer - pos;
                    to.y = 0f;
                    var face = to.sqrMagnitude > 1f ? Quaternion.LookRotation(to) : Quaternion.identity;
                    rot = face * Quaternion.Euler(-30f + rng.Range(15f), rng.Range(30f), rng.Range(25f));
                    break;
                }
                case StarPattern.Palm:
                case StarPattern.Horsetail:
                    rot = Quaternion.Euler(rng.Range(8f), rng.Range(180f), rng.Range(8f));
                    break;
                case StarPattern.Pearl:
                case StarPattern.Comet:
                case StarPattern.Spinner:
                    rot = Quaternion.identity;
                    break;
                default:
                    rot = Quaternion.Euler(rng.Range(30f), rng.Range(180f), rng.Range(30f));
                    break;
            }
            return Matrix4x4.TRS(pos, rot, Vector3.one);
        }

        static Style StyleFor(EffectDef def) => StyleFor(def.pattern, def.trailSeconds);

        static Style StyleFor(StarPattern pattern, float trailSeconds = 1f)
        {
            var s = new Style
            {
                jitter = .1f, trailWidth = .5f, trailBright = .6f, sparkLife = .5f, sparkSpread = 1.5f, sparkInherit = .1f,
                sparkSize = .3f, sparkBright = .8f, flashSize = 9f, headBright = 1f
            };
            switch (pattern)
            {
                case StarPattern.Peony: s.trailWidth = .42f; s.trailBright = .4f; break;
                case StarPattern.Chrysanthemum: s.trailWidth = .5f; s.trailBright = .65f; s.sparkLife = .9f; s.sparkBright = 1f; s.sparkSpread = 2f; s.sparkSize = .4f; break;
                case StarPattern.Willow:
                    s.jitter = .3f; s.trailWidth = .45f; s.trailBright = .6f; s.headBright = .7f;
                    s.sparkLife = 2.6f; s.sparkSpread = .6f; s.sparkInherit = .05f; s.sparkSize = .4f; s.sparkBright = .95f;
                    break;
                case StarPattern.Palm:
                    s.jitter = .02f; s.trailWidth = .8f; s.trailBright = .8f; s.sparkLife = 2.2f; s.sparkSpread = 1.1f;
                    s.sparkSize = .42f; s.sparkBright = .85f; s.sparkInherit = .02f; s.branch = 1f;
                    break;
                case StarPattern.Crossette: s.jitter = .04f; s.trailWidth = .5f; s.trailBright = .75f; break;
                case StarPattern.Crackle: s.trailWidth = .4f; s.trailBright = .45f; break;
                case StarPattern.Strobe: s.jitter = .35f; s.flashSize = 5f; break;
                case StarPattern.Ring: s.jitter = .02f; s.trailBright = .5f; break;
                case StarPattern.Pearl:
                    s.trailWidth = .55f; s.trailBright = .75f; s.sparkLife = .45f; s.sparkSpread = 1f; s.sparkSize = .2f;
                    s.sparkBright = .55f;
                    break;
                case StarPattern.Comet:
                    s.trailWidth = .75f; s.trailBright = .85f; s.sparkLife = trailSeconds; s.sparkSpread = 3.2f; s.sparkInherit = .06f;
                    s.sparkSize = .36f; s.sparkBright = 1f;
                    break;
                case StarPattern.Spinner:
                    s.trailWidth = .55f; s.trailBright = .8f; s.sparkLife = trailSeconds; s.sparkSpread = .8f; s.sparkInherit = .22f;
                    s.sparkSize = .32f; s.sparkBright = 1f; s.spinRadius = 3.6f; s.spinRate = 10f;
                    break;
                case StarPattern.Horsetail:
                    s.jitter = .25f; s.trailWidth = .5f; s.trailBright = .75f; s.sparkLife = 2f; s.sparkSpread = .8f;
                    s.sparkSize = .4f; s.flashSize = 5f; s.headBright = .8f;
                    break;
                case StarPattern.Salute:
                    s.trailWidth = .35f; s.trailBright = .8f; s.sparkLife = .5f; s.sparkSpread = 9f; s.sparkSize = .3f;
                    s.flashSize = 17f;
                    break;
            }
            return s;
        }

        static void Apply(MaterialPropertyBlock b, Style s)
        {
            b.SetFloat(Id.Jitter, s.jitter);
            b.SetFloat(Id.TrailWidth, s.trailWidth);
            b.SetFloat(Id.TrailBright, s.trailBright);
            b.SetFloat(Id.SparkLife, s.sparkLife);
            b.SetFloat(Id.SparkSpread, s.sparkSpread);
            b.SetFloat(Id.SparkInherit, s.sparkInherit);
            b.SetFloat(Id.SparkSize, s.sparkSize);
            b.SetFloat(Id.SparkBright, s.sparkBright);
            b.SetFloat(Id.SpinRadius, s.spinRadius);
            b.SetFloat(Id.SpinRate, s.spinRate);
            b.SetFloat(Id.FlashSize, s.flashSize);
            b.SetFloat(Id.HeadBright, s.headBright);
            b.SetFloat(Id.Branch, s.branch);
        }

        void Setup(MaterialPropertyBlock b, EffectDef def, Vector3 inherited, int seed)
        {
            bool carrier = def.IsCarrier;
            var gravity = new Vector3(0f, -G * def.gravityScale, 0f);
            // Las estrellas tienden a la velocidad del viento; los portadores son proyectiles y no.
            var accel = carrier ? gravity : gravity + Wind * def.drag;
            if (carrier && inherited.sqrMagnitude < 1e-4f) inherited = Vector3.up * def.speed;

            Apply(b, StyleFor(def));
            // La apertura en cruz va en proporción al tamaño del estallido.
            b.SetFloat(Id.SplitSpeed, def.splitSpeed > 0f ? def.splitSpeed : def.splitTime > 0f ? def.speed * .75f : 0f);
            b.SetFloat(Id.CrossArms, def.splitSpeed > 0f ? 1f : 0f);
            b.SetFloat(Id.SplitRate, def.splitRate > 0f ? def.splitRate : 2.4f);
            b.SetFloat(Id.Carrier, carrier ? 1f : 0f);
            b.SetFloat(Id.Speed, carrier ? 0f : def.speed);
            b.SetFloat(Id.Drag, def.drag);
            b.SetVector(Id.Accel, accel);
            b.SetVector(Id.Wind, Wind);
            b.SetVector(Id.Inherited, inherited);
            b.SetFloat(Id.Life, def.life);
            b.SetFloat(Id.Trail, carrier ? Mathf.Min(.3f, def.trailSeconds) : def.trailSeconds);
            b.SetFloat(Id.Size, def.starSize);
            b.SetFloat(Id.Split, def.splitTime);
            b.SetFloat(Id.StrobeHz, def.strobeHz);
            b.SetFloat(Id.Crackle, def.crackle01);
            b.SetColor(Id.ColorA, def.colorA);
            b.SetColor(Id.ColorB, def.colorB);
            b.SetColor(Id.FlashTint, def.flashColor);
            b.SetFloat(Id.ColorChange, def.colorChange01);
            b.SetFloat(Id.EmitDur, def.life);
            b.SetFloat(Id.EmitEnd, def.life);
            b.SetFloat(Id.Seed, (seed & 0xffff) * .6180339f % 1f);
        }

        void Smoke(EffectDef def, Vector3 pos, int seed, FireOwner owner)
        {
            var rng = new Rng(seed * 31 + 7);
            int count = def.stars > 80 && SmokeScale >= 1f ? 2 : 1;
            for (int n = 0; n < count; n++)
            {
                float spread = def.speed / Mathf.Max(def.drag, .5f) * .25f;
                var at = pos + new Vector3(rng.Next() - .5f, rng.Next() - .5f, rng.Next() - .5f) * (2f * spread);
                if (!AddPuff(at, 6f + spread * 1.6f + 3f * rng.Next(), def.pattern == StarPattern.Salute ? .75f : .65f, 1f,
                    12f + 8f * rng.Next(), Color.Lerp(new Color(.72f, .72f, .76f), def.colorA, .12f), rng.Next() * 10f, owner, false))
                    return;
            }
        }

        /// <summary>
        /// Una nube suelta (la de una torta) o, con <paramref name="haze"/>, un jirón de bruma a ras del piso.
        /// Cuenta para el mismo cupo que el humo de los estallidos.
        /// </summary>
        public void Puff(Vector3 pos, float size, float alpha, float life, FireOwner owner, bool haze = false) =>
            AddPuff(pos, size, alpha, haze ? .3f : .75f, life, new Color(.72f, .72f, .76f), Random.value * 10f, owner, haze);

        bool AddPuff(Vector3 pos, float size, float alpha, float squash, float life, Color tint, float seed, FireOwner owner,
            bool haze)
        {
            int index = TakePuff(owner, haze);
            if (index < 0) return false;
            Prepare();
            if (puffMesh == null) puffMesh = BuildQuad();
            puffs[index].active = true;
            puffs[index].haze = haze;
            puffs[index].owner = owner;
            puffs[index].pos = pos;
            puffs[index].start = Time.time;
            puffs[index].life = life;
            puffs[index].size = size;
            puffs[index].alpha = alpha;
            puffs[index].squash = squash;
            puffs[index].tint = tint;
            puffs[index].block ??= new MaterialPropertyBlock();
            puffs[index].block.SetFloat(Id.Seed, seed);
            return true;
        }

        int TakePuff(FireOwner owner, bool haze)
        {
            int free = -1, active = 0, hazes = 0, oldestTown = -1, oldest = -1;
            for (int i = 0; i < MaxPuffs; i++)
            {
                if (!puffs[i].active)
                {
                    if (free < 0) free = i;
                    continue;
                }
                active++;
                if (puffs[i].haze) hazes++;
                if (puffs[i].owner == FireOwner.Town && (oldestTown < 0 || puffs[i].start < puffs[oldestTown].start)) oldestTown = i;
                if (oldest < 0 || puffs[i].start < puffs[oldest].start) oldest = i;
            }
            // La bruma tiene su cupo aparte del de los estallidos del pueblo, o no entraría nunca a las doce.
            if (haze)
                return hazes < Mathf.CeilToInt(MaxHaze * SmokeScale) && active < Mathf.CeilToInt(MaxPuffs * SmokeScale) ? free : -1;
            // Con el humo recortado el cupo es menor: lo nuevo pisa lo viejo en vez de sumar.
            if (owner == FireOwner.Town) return active - hazes >= Mathf.CeilToInt(TownPuffs * SmokeScale) ? -1 : free;
            if (free >= 0 && active < Mathf.CeilToInt(MaxPuffs * SmokeScale)) return free;
            return oldestTown >= 0 ? oldestTown : oldest;
        }

        static Mesh BuildQuad()
        {
            var mesh = new Mesh { name = "Nube", hideFlags = HideFlags.HideAndDontSave };
            mesh.vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(.5f, .5f), new Vector3(-.5f, .5f) };
            mesh.uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) };
            mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60f);
            return mesh;
        }
    }
}
