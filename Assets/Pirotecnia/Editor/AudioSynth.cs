using System;
using System.IO;
using System.Linq;
using Pirotecnia;
using UnityEditor;
using UnityEngine;

namespace Pirotecnia.EditorTools
{
    /// <summary>
    /// Sintetiza todos los sonidos del juego y arma el SoundBank. Semillas fijas: la misma corrida da los mismos
    /// bytes, y reescribir conserva los GUID.
    /// </summary>
    public static class AudioSynth
    {
        public const string Folder = "Assets/Pirotecnia/Audio";
        public const string BankPath = Folder + "/Resources/SoundBank.asset";
        const int Rate = 44100;
        const float Tau = Mathf.PI * 2f;
        const float LongClip = 6f;   // de acá para arriba es ambiente: comprimido en memoria

        public static void BuildAll()
        {
            Directory.CreateDirectory(Folder + "/Resources");
            var ids = (SoundId[])Enum.GetValues(typeof(SoundId));
            var paths = new string[ids.Length][];
            for (int i = 0; i < ids.Length; i++)
            {
                paths[i] = new string[Variants(ids[i])];
                for (int v = 0; v < paths[i].Length; v++)
                {
                    paths[i][v] = $"{Folder}/{ids[i]}_{v}.wav";
                    Write(paths[i][v], Render(ids[i], v));
                }
            }
            AssetDatabase.Refresh();

            var bank = AssetDatabase.LoadAssetAtPath<SoundBank>(BankPath);
            if (bank == null)
            {
                bank = ScriptableObject.CreateInstance<SoundBank>();
                AssetDatabase.CreateAsset(bank, BankPath);
            }
            bank.entries = ids.Select((id, i) => new SoundBank.Entry { id = id, clips = paths[i].Select(Import).ToArray() }).ToArray();
            EditorUtility.SetDirty(bank);
            AssetDatabase.SaveAssets();
        }

        static AudioClip Import(string path)
        {
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            bool ambient = new FileInfo(path).Length - 44 >= (long)(LongClip * Rate * 2);
            var s = importer.defaultSampleSettings;
            var load = ambient ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            var format = ambient ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM;
            float quality = ambient ? .6f : 1f;
            if (!importer.forceToMono || s.loadType != load || s.compressionFormat != format || !Mathf.Approximately(s.quality, quality))
            {
                s.loadType = load;
                s.compressionFormat = format;
                s.quality = quality;
                importer.defaultSampleSettings = s;
                importer.forceToMono = true;
                // Sin esto "forzar mono" vuelve a normalizar y pisa los niveles que elegimos.
                var so = new SerializedObject(importer);
                so.FindProperty("m_Normalize").boolValue = false;
                so.ApplyModifiedPropertiesWithoutUndo();
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        static void Write(string path, float[] x)
        {
            var stream = new MemoryStream(44 + x.Length * 2);
            var w = new BinaryWriter(stream);
            w.Write("RIFF".ToCharArray()); w.Write(36 + x.Length * 2); w.Write("WAVE".ToCharArray());
            w.Write("fmt ".ToCharArray()); w.Write(16); w.Write((short)1); w.Write((short)1);
            w.Write(Rate); w.Write(Rate * 2); w.Write((short)2); w.Write((short)16);
            w.Write("data".ToCharArray()); w.Write(x.Length * 2);
            foreach (float v in x) w.Write((short)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 32767f));
            var bytes = stream.ToArray();
            if (!File.Exists(path) || !File.ReadAllBytes(path).SequenceEqual(bytes)) File.WriteAllBytes(path, bytes);
        }

        static int Variants(SoundId id)
        {
            switch (id)
            {
                case SoundId.ShellBoom:
                case SoundId.Firecracker: return 4;
                case SoundId.MortarThump:
                case SoundId.SmallBoom:
                case SoundId.Salute:
                case SoundId.Crackle:
                case SoundId.TubePop:
                case SoundId.LighterClick:
                case SoundId.DogBark: return 3;
                case SoundId.Whistle:
                case SoundId.FirecrackerString:
                case SoundId.CrowdCheer:
                case SoundId.CrowdScare: return 2;
                default: return 1;
            }
        }

        static float[] Render(SoundId id, int variant)
        {
            var r = new System.Random(1000 * (int)id + variant + 17);
            switch (id)
            {
                case SoundId.MortarThump: return MortarThump(r);
                case SoundId.ShellBoom: return Boom(r, 3.8f, 72f, 36f, .5f, 1f, 2600f);
                case SoundId.SmallBoom: return Boom(r, 1.9f, 95f, 55f, .2f, .45f, 4200f);
                case SoundId.Salute: return Salute(r);
                case SoundId.Crackle: return Crackle(r);
                case SoundId.Whistle: return Whistle(r);
                case SoundId.TubePop: return TubePop(r);
                case SoundId.FuseHiss: return FuseHiss(r);
                case SoundId.SparklerFizz: return SparklerFizz(r);
                case SoundId.FlareBurn: return FlareBurn(r);
                case SoundId.FountainRoar: return FountainRoar(r);
                case SoundId.Firecracker: return Finish(Cracker(r), .95f);
                case SoundId.FirecrackerString: return FirecrackerString(r);
                case SoundId.LighterClick: return LighterClick(r);
                case SoundId.Crickets: return Crickets(r);
                case SoundId.DogBark: return DogBark(r, variant);
                case SoundId.CarAlarm: return CarAlarm();
                case SoundId.CrowdMurmur: return CrowdMurmur(r);
                case SoundId.CrowdCheer: return CrowdCheer(r);
                case SoundId.CrowdScare: return CrowdScare(r);
                case SoundId.TownRumble: return TownRumble(r);
                case SoundId.EarRing: return EarRing();
                case SoundId.MusicMuffled: return MusicMuffled(r);
                default: throw new ArgumentOutOfRangeException(nameof(id));
            }
        }

        // ---------------------------------------------------------------- herramientas

        static float[] Buffer(float seconds) => new float[(int)(seconds * Rate)];

        static float Range(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        static float White(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        static float[] Noise(System.Random r, float seconds)
        {
            var x = Buffer(seconds);
            for (int i = 0; i < x.Length; i++) x[i] = White(r);
            return x;
        }

        /// <summary>Suma src en dst desde el segundo "at". Con wrap, lo que sobra entra por el principio (loops).</summary>
        static void Mix(float[] dst, float[] src, float at, float gain, bool wrap = false)
        {
            int o = (int)(at * Rate);
            for (int i = 0; i < src.Length; i++)
            {
                int j = o + i;
                if (wrap) j %= dst.Length;
                else if (j >= dst.Length) break;
                dst[j] += src[i] * gain;
            }
        }

        enum Kind { Low, High, Band }

        struct Biquad
        {
            float b0, b1, b2, a1, a2, x1, x2, y1, y2;

            public void Set(Kind kind, float hz, float q)
            {
                float w = Tau * Mathf.Clamp(hz, 10f, Rate * .45f) / Rate, c = Mathf.Cos(w), alpha = Mathf.Sin(w) / (2f * q);
                float a0 = 1f + alpha;
                if (kind == Kind.Low) { b0 = (1f - c) * .5f; b1 = 1f - c; b2 = b0; }
                else if (kind == Kind.High) { b0 = (1f + c) * .5f; b1 = -(1f + c); b2 = b0; }
                else { b0 = alpha; b1 = 0f; b2 = -alpha; }
                b0 /= a0; b1 /= a0; b2 /= a0;
                a1 = -2f * c / a0;
                a2 = (1f - alpha) / a0;
            }

            public float Next(float x)
            {
                float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x; y2 = y1; y1 = y;
                return y;
            }
        }

        /// <summary>Filtra en el lugar. Con loop, precalienta con el final para que no quede costura.</summary>
        static float[] Filter(float[] x, Kind kind, float hz, float q = .707f, bool loop = false)
        {
            var f = new Biquad();
            f.Set(kind, hz, q);
            if (loop)
                for (int i = Math.Max(0, x.Length - Rate / 2); i < x.Length; i++) f.Next(x[i]);
            for (int i = 0; i < x.Length; i++) x[i] = f.Next(x[i]);
            return x;
        }

        /// <summary>Pasabajos cuyo corte cae con el tiempo: el estampido arranca brillante y queda grave.</summary>
        static float[] Sweep(float[] x, float from, float to, float tau)
        {
            var f = new Biquad();
            for (int i = 0; i < x.Length; i++)
            {
                if ((i & 63) == 0) f.Set(Kind.Low, to + (from - to) * Mathf.Exp(-i / (tau * Rate)), .707f);
                x[i] = f.Next(x[i]);
            }
            return x;
        }

        /// <summary>Ataque lineal y caída exponencial.</summary>
        static float[] Env(float[] x, float attack, float tau)
        {
            for (int i = 0; i < x.Length; i++)
            {
                float t = (float)i / Rate;
                x[i] *= t < attack ? t / attack : Mathf.Exp(-(t - attack) / tau);
            }
            return x;
        }

        /// <summary>Seno cuya frecuencia baja (o sube) de "from" a "to".</summary>
        static float[] Glide(float seconds, float from, float to, float tau)
        {
            var x = Buffer(seconds);
            float phase = 0f;
            for (int i = 0; i < x.Length; i++)
            {
                phase += Tau * (to + (from - to) * Mathf.Exp(-i / (tau * Rate))) / Rate;
                x[i] = Mathf.Sin(phase);
            }
            return x;
        }

        static float Peak(float[] x)
        {
            float peak = 0f;
            foreach (float v in x) peak = Mathf.Max(peak, Mathf.Abs(v));
            return peak;
        }

        static float[] Normalize(float[] x, float peak)
        {
            float k = peak / Mathf.Max(1e-6f, Peak(x));
            for (int i = 0; i < x.Length; i++) x[i] *= k;
            return x;
        }

        /// <summary>Saturación suave: sube el volumen percibido y da la pegada de un estampido que rompe el aire.</summary>
        static float[] Drive(float[] x, float amount)
        {
            Normalize(x, 1f);
            for (int i = 0; i < x.Length; i++) x[i] = (float)Math.Tanh(x[i] * amount);
            return x;
        }

        /// <summary>Cierre de un sonido suelto: saca el continuo, funde el final y normaliza.</summary>
        static float[] Finish(float[] x, float peak)
        {
            Filter(x, Kind.High, 22f);
            int fade = Math.Min(x.Length, Math.Max(Rate / 50, x.Length / 8));
            for (int i = 0; i < fade; i++) x[x.Length - 1 - i] *= (float)i / fade;
            return Normalize(x, peak);
        }

        /// <summary>
        /// Cierre de un loop: el material ya es circular, así que se puede rotar sin cambiar lo que suena.
        /// Se elige como principio el punto más cercano a cero, para que la costura no haga clic.
        /// </summary>
        static float[] Seam(float[] x, float peak)
        {
            Normalize(x, peak);
            int n = x.Length, best = 0;
            float bestScore = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float score = Mathf.Abs(x[i]) + Mathf.Abs(x[(i + n - 1) % n]);
                if (score >= bestScore) continue;
                bestScore = score;
                best = i;
            }
            var y = new float[n];
            for (int i = 0; i < n; i++) y[i] = x[(i + best) % n];
            return y;
        }

        /// <summary>Modulación irregular y circular: un valor al azar cada 1/hz segundos, interpolado.</summary>
        static void Flutter(float[] x, System.Random r, float hz, float min, float max)
        {
            var points = new float[Math.Max(2, Mathf.RoundToInt((float)x.Length / Rate * hz))];
            for (int i = 0; i < points.Length; i++) points[i] = Range(r, min, max);
            for (int i = 0; i < x.Length; i++)
            {
                float p = (float)i / x.Length * points.Length;
                int k = (int)p;
                x[i] *= Mathf.Lerp(points[k % points.Length], points[(k + 1) % points.Length], p - k);
            }
        }

        /// <summary>Un chasquido: ráfaga de ruido de milisegundos en una banda.</summary>
        static float[] Snap(System.Random r, float tau, float hz, float q)
        {
            var x = Filter(Noise(r, tau * 8f), Kind.Band, hz, q);
            return Normalize(Env(x, .0002f, tau), 1f);
        }

        /// <summary>Muchos chasquidos al azar repartidos parejo; circular, para chisporroteos.</summary>
        static void Sprinkle(float[] dst, System.Random r, int count, float lowHz, float highHz, float minTau, float maxTau)
        {
            float seconds = (float)dst.Length / Rate;
            var grains = new float[24][];
            for (int i = 0; i < grains.Length; i++)
                grains[i] = Snap(r, Range(r, minTau, maxTau), Range(r, lowHz, highHz), Range(r, .8f, 3f));
            for (int i = 0; i < count; i++)
            {
                float a = (float)r.NextDouble();
                Mix(dst, grains[r.Next(grains.Length)], Range(r, 0f, seconds), .15f + .85f * a * a * a, true);
            }
        }

        // ---------------------------------------------------------------- explosiones

        /// <summary>Transitorio + ruido que se apaga y pierde brillo + grave de 35-70 Hz + cola rodando + rebotes.</summary>
        static float[] Boom(System.Random r, float seconds, float subFrom, float subTo, float subTau, float tailTau, float bright)
        {
            float big = Mathf.Clamp01(tailTau);
            var crack = Env(Filter(Noise(r, .06f), Kind.High, 250f), .0004f, .007f);
            var body = Env(Sweep(Noise(r, seconds * .6f), bright * Range(r, .85f, 1.2f), 140f, .12f), .002f, .09f + .13f * big);
            var sub = Env(Glide(seconds, subFrom * Range(r, .92f, 1.08f), subTo, .18f), .004f, subTau * Range(r, .85f, 1.15f));
            var tail = Filter(Filter(Noise(r, seconds), Kind.Low, 230f), Kind.Low, 420f);
            Normalize(tail, 1f);
            Flutter(tail, r, 9f, .25f, 1f);
            Env(tail, .09f, tailTau * 1.25f);

            var x = Buffer(seconds);
            Mix(x, Normalize(crack, 1f), 0f, .8f);
            Mix(x, Normalize(body, 1f), .002f, 1f);
            Mix(x, sub, .003f, 1.1f);
            Mix(x, tail, .03f, .8f);
            var hit = Filter((float[])body.Clone(), Kind.Low, 1100f);
            float at = 0f;
            for (int i = 0; i < 4; i++)
            {
                at += Range(r, .07f, .17f);
                Mix(x, hit, at, .34f * Mathf.Pow(.68f, i));
            }
            return Finish(Drive(x, 1.9f), .96f);
        }

        /// <summary>Bomba de estruendo: latigazo seco con mucho agudo y un golpe que se siente en el pecho.</summary>
        static float[] Salute(System.Random r)
        {
            var x = Buffer(2.2f);
            Mix(x, Env(Noise(r, .03f), .0001f, .0025f), 0f, 1.6f);
            Mix(x, Normalize(Env(Filter(Noise(r, .2f), Kind.High, 1800f), .0002f, .016f), 1f), 0f, 1.2f);
            Mix(x, Normalize(Env(Filter(Noise(r, .5f), Kind.Band, 700f, .6f), .001f, .06f), 1f), .001f, .9f);
            Mix(x, Env(Glide(.8f, 130f * Range(r, .9f, 1.1f), 48f, .05f), .002f, .12f), .002f, 1.1f);
            var tail = Normalize(Filter(Noise(r, 2.1f), Kind.Low, 850f), 1f);
            Flutter(tail, r, 11f, .3f, 1f);
            Mix(x, Env(tail, .03f, .45f), .02f, .2f);
            var slap = Normalize(Env(Filter(Noise(r, .15f), Kind.Band, 1400f, .5f), .0005f, .02f), 1f);
            float at = 0f;
            for (int i = 0; i < 4; i++)
            {
                at += Range(r, .08f, .2f);
                Mix(x, slap, at, .28f * Mathf.Pow(.65f, i));
            }
            return Finish(Drive(x, 3f), .97f);
        }

        /// <summary>El tubo de mortero: golpe grave y hueco, resonancias en los armónicos impares de un tubo cerrado.</summary>
        static float[] MortarThump(System.Random r)
        {
            var x = Buffer(1f);
            float f = Range(r, 88f, 104f);
            var burst = Env(Noise(r, .9f), .001f, .012f);
            float[] gains = { 1f, .55f, .28f }, taus = { .2f, .11f, .06f };
            for (int i = 0; i < 3; i++)
            {
                float hz = f * (2 * i + 1);
                var ring = Filter((float[])burst.Clone(), Kind.Band, hz, Mathf.PI * hz * taus[i]);
                Mix(x, Normalize(ring, 1f), 0f, gains[i]);
            }
            Mix(x, Env(Glide(.7f, f * 1.25f, f * .6f, .06f), .003f, .1f), 0f, .9f);
            Mix(x, Normalize(Env(Filter(Noise(r, .08f), Kind.Low, 1800f), .0005f, .008f), 1f), 0f, .6f);
            Mix(x, Normalize(Env(Filter(Noise(r, .6f), Kind.Low, 500f), .02f, .13f), 1f), .01f, .25f);
            return Finish(Drive(x, 1.7f), .95f);
        }

        /// <summary>El "tup" de una candela o torta: corto, de caño, con un soplido atrás.</summary>
        static float[] TubePop(System.Random r)
        {
            var x = Buffer(.55f);
            float hz = Range(r, 330f, 430f);
            Mix(x, Normalize(Env(Filter(Noise(r, .2f), Kind.Band, hz, 3f), .0008f, .035f), 1f), 0f, 1f);
            Mix(x, Env(Glide(.3f, hz * .55f, hz * .3f, .04f), .002f, .045f), 0f, .8f);
            Mix(x, Normalize(Env(Noise(r, .03f), .0002f, .003f), 1f), 0f, .5f);
            Mix(x, Normalize(Env(Filter(Filter(Noise(r, .45f), Kind.High, 900f), Kind.Low, 4500f), .015f, .11f), 1f), .012f, .22f);
            return Finish(Drive(x, 1.5f), .9f);
        }

        /// <summary>Un petardo: seco y corto. Devuelve sin normalizar el final para poder armar la ristra.</summary>
        static float[] Cracker(System.Random r)
        {
            var x = Buffer(.38f);
            Mix(x, Normalize(Env(Filter(Noise(r, .04f), Kind.High, 700f), .0001f, .0035f), 1f), 0f, 1.2f);
            Mix(x, Normalize(Env(Filter(Noise(r, .2f), Kind.Band, Range(r, 1300f, 2600f), .8f), .0003f, .018f), 1f), 0f, .9f);
            Mix(x, Env(Glide(.15f, Range(r, 190f, 260f), 110f, .02f), .001f, .016f), 0f, .35f);
            var slap = Normalize(Env(Filter(Noise(r, .12f), Kind.Band, 1200f, .7f), .001f, .02f), 1f);
            Mix(x, slap, Range(r, .03f, .06f), .16f);
            Mix(x, slap, Range(r, .09f, .15f), .08f);
            return Drive(x, 2.4f);
        }

        /// <summary>La ristra: petardos en racimos irregulares, y los últimos más juntos y fuertes.</summary>
        static float[] FirecrackerString(System.Random r)
        {
            var x = Buffer(4.2f);
            var pops = new float[7][];
            for (int i = 0; i < pops.Length; i++) pops[i] = Cracker(r);
            for (float t = 0f; t < 3.3f;)
            {
                Mix(x, pops[r.Next(pops.Length)], t, Range(r, .4f, 1f));
                t += r.NextDouble() < .12 ? Range(r, .12f, .24f) : Range(r, .025f, .09f);
            }
            for (int i = 0; i < 9; i++) Mix(x, pops[r.Next(pops.Length)], 3.3f + i * .022f + Range(r, 0f, .012f), 1f);
            return Finish(Drive(x, 1.3f), .95f);
        }

        /// <summary>Decenas de chasquidos: pocos al principio, una nube en el medio, sueltos al final.</summary>
        static float[] Crackle(System.Random r)
        {
            var x = Buffer(2.6f);
            int count = r.Next(130, 180);
            for (int i = 0; i < count; i++)
            {
                // Suma de dos uniformes y algo de exponencial: arranca rápido y se desgrana.
                float t = .02f + -Mathf.Log(1f - (float)r.NextDouble() * .97f) * .3f + Range(r, 0f, .45f);
                if (t > 2.3f) continue;
                var snap = Snap(r, Range(r, .0006f, .003f), Range(r, 1800f, 7500f), Range(r, .7f, 2f));
                float a = (float)r.NextDouble();
                Mix(x, snap, t, (.2f + .8f * a * a) * Mathf.Exp(-t / 1.6f));
                if (a > .7f) Mix(x, Snap(r, .003f, Range(r, 500f, 1100f), 1f), t, .35f * a);
            }
            return Finish(Drive(x, 1.6f), .9f);
        }

        /// <summary>Cañita: silbido que sube, con vibrato cada vez más nervioso, y al final se quiebra.</summary>
        static float[] Whistle(System.Random r)
        {
            const float Length = 2f, Break = 1.55f;
            var x = Buffer(Length);
            var breath = new Biquad();
            float phase = 0f, vib = 0f, jump = 1f, stutter = 1f;
            float from = Range(r, 1300f, 1550f), to = Range(r, 3000f, 3500f);
            for (int i = 0; i < x.Length; i++)
            {
                float t = (float)i / Rate;
                float k = Mathf.Min(t / Break, 1f);
                vib += Tau * (7f + 20f * k) / Rate;
                float hz = Mathf.Lerp(from, to, Mathf.Pow(k, .7f)) * (1f + (.004f + .018f * k * k) * Mathf.Sin(vib));
                if (t > Break)
                {
                    if (i % (Rate / 40) == 0)
                    {
                        jump = Range(r, .72f, 1.12f);
                        stutter = r.NextDouble() < .3 ? .15f : Range(r, .6f, 1f);
                    }
                    hz *= jump * (1f - .35f * (t - Break) / (Length - Break));
                }
                phase += Tau * hz / Rate;
                if ((i & 63) == 0) breath.Set(Kind.Band, hz, 9f);
                float env = Mathf.Min(t / .07f, 1f) * (t > Break ? stutter * (1f - (t - Break) / (Length - Break)) : .75f + .25f * k);
                x[i] = env * (Mathf.Sin(phase) + .22f * Mathf.Sin(2f * phase) + .07f * Mathf.Sin(3f * phase) + breath.Next(White(r)) * 1.4f);
            }
            return Finish(x, .85f);
        }

        // ---------------------------------------------------------------- fuego continuo

        static float[] FuseHiss(System.Random r)
        {
            var x = Filter(Filter(Noise(r, 3f), Kind.High, 2800f, .707f, true), Kind.Low, 9500f, .707f, true);
            Normalize(x, .45f);
            Flutter(x, r, 23f, .35f, 1f);
            Sprinkle(x, r, 90, 2500f, 7000f, .0005f, .002f);
            return Seam(x, .6f);
        }

        /// <summary>Estrellita: un granizo de chasquidos diminutos y agudos sobre un siseo apenas.</summary>
        static float[] SparklerFizz(System.Random r)
        {
            var x = Filter(Noise(r, 4f), Kind.High, 4500f, .707f, true);
            Normalize(x, .1f);
            Flutter(x, r, 15f, .4f, 1f);
            Sprinkle(x, r, 1100, 4000f, 10000f, .00025f, .0012f);
            Sprinkle(x, r, 40, 2500f, 5000f, .001f, .003f);
            return Seam(x, .75f);
        }

        /// <summary>Bengala: soplete parejo que aletea, con escupidas sueltas.</summary>
        static float[] FlareBurn(System.Random r)
        {
            var x = Normalize(Filter(Noise(r, 4f), Kind.Band, 750f, .6f, true), .55f);
            Flutter(x, r, 14f, .55f, 1f);
            var hiss = Normalize(Filter(Noise(r, 4f), Kind.High, 3200f, .707f, true), .22f);
            Flutter(hiss, r, 27f, .4f, 1f);
            Mix(x, hiss, 0f, 1f);
            Sprinkle(x, r, 45, 1200f, 4000f, .001f, .005f);
            return Seam(x, .7f);
        }

        /// <summary>Volcán: chorro ancho y fuerte, con cuerpo grave, aleteo irregular y chisporroteo.</summary>
        static float[] FountainRoar(System.Random r)
        {
            var x = Filter(Filter(Noise(r, 4f), Kind.Low, 4800f, .707f, true), Kind.High, 180f, .707f, true);
            Normalize(x, .5f);
            Flutter(x, r, 12f, .5f, 1f);
            var low = Normalize(Filter(Noise(r, 4f), Kind.Band, 260f, .8f, true), .4f);
            Flutter(low, r, 7f, .4f, 1f);
            Mix(x, low, 0f, 1f);
            Sprinkle(x, r, 260, 1500f, 6500f, .0006f, .004f);
            return Seam(x, .85f);
        }

        // ---------------------------------------------------------------- la calle

        static float[] LighterClick(System.Random r)
        {
            var x = Buffer(.2f);
            Mix(x, Snap(r, .0015f, Range(r, 3000f, 4200f), 6f), .004f, 1f);
            // La piedra raspando la rueda: una ráfaga granulada, y después el gas.
            for (int i = 0; i < 14; i++) Mix(x, Snap(r, .0006f, Range(r, 3500f, 8000f), 2f), .014f + i * .0022f, Range(r, .25f, .7f));
            Mix(x, Normalize(Env(Filter(Noise(r, .14f), Kind.High, 3500f), .012f, .035f), 1f), .048f, .2f);
            return Finish(x, .6f);
        }

        static float[] Crickets(System.Random r)
        {
            const float Length = 10f;
            var x = Buffer(Length);
            float[] tones = { 4300f, 4720f, 3880f, 5100f };
            float[] levels = { 1f, .55f, .4f, .22f };
            for (int c = 0; c < tones.Length; c++)
            {
                var pulse = Buffer(.017f);
                for (int i = 0; i < pulse.Length; i++)
                    pulse[i] = Mathf.Sin(Tau * tones[c] * i / Rate) * Mathf.Sin(Mathf.PI * i / pulse.Length);
                float period = Length / (13 + c * 3);
                for (float t = Range(r, 0f, period); t < Length; t += period * Range(r, .9f, 1.1f))
                {
                    if (r.NextDouble() < .12) continue;   // a veces se calla
                    for (int p = 0; p < 3 + c % 2; p++) Mix(x, pulse, t + p * .031f, levels[c], true);
                }
            }
            var air = Normalize(Filter(Filter(Noise(r, Length), Kind.Low, 900f, .707f, true), Kind.High, 120f, .707f, true), .06f);
            Mix(x, air, 0f, 1f);
            return Seam(x, .5f);
        }

        /// <summary>Ladrido: pulsos de cuerdas vocales más aire, por los formantes de un hocico.</summary>
        static float[] DogBark(System.Random r, int size)
        {
            var x = Buffer(1.3f);
            float f0 = size == 0 ? 520f : size == 1 ? 340f : 210f;
            float scale = size == 0 ? 1.3f : size == 1 ? 1f : .75f;
            float t = .01f;
            for (int bark = 0; bark < 3 - size % 3 + r.Next(0, 2); bark++)
            {
                float length = Range(r, .11f, .17f) / Mathf.Sqrt(scale);
                var src = Buffer(length);
                float phase = 0f;
                for (int i = 0; i < src.Length; i++)
                {
                    float k = (float)i / src.Length;
                    phase += f0 * (1f + .35f * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 1.6f)) - .25f * k) / Rate;
                    phase -= Mathf.Floor(phase);
                    src[i] = (2f * phase - 1f) + White(r) * .7f;
                }
                var voice = Buffer(length);
                Mix(voice, Filter((float[])src.Clone(), Kind.Band, 650f * scale, 4f), 0f, 1f);
                Mix(voice, Filter((float[])src.Clone(), Kind.Band, 1250f * scale, 5f), 0f, .8f);
                Mix(voice, Filter(src, Kind.Band, 2600f * scale, 4f), 0f, .35f);
                Env(voice, .008f, length * .45f);
                for (int i = 0, fade = Rate / 200; i < fade; i++) voice[voice.Length - 1 - i] *= (float)i / fade;
                Mix(x, Drive(voice, 2.2f), t, Range(r, .7f, 1f));
                t += length + Range(r, .08f, .2f);
                if (t > 1f) break;
            }
            return Finish(x, .9f);
        }

        /// <summary>La alarma de auto de siempre: cuatro tonos que se van turnando.</summary>
        static float[] CarAlarm()
        {
            var x = Buffer(8f);
            float phase = 0f;
            for (int i = 0; i < x.Length; i++)
            {
                float t = (float)i / Rate;
                int part = (int)(t / 2f);
                float u = t - part * 2f, hz, gate = 1f;
                switch (part)
                {
                    case 0: hz = 650f + 800f * Mathf.Repeat(u * 2f, 1f); break;                 // uiu uiu
                    case 1: hz = Mathf.Repeat(u * 2.5f, 1f) < .5f ? 1150f : 820f; break;        // ni no ni no
                    case 2: hz = 900f + 700f * Mathf.Abs(Mathf.Repeat(u * 9f, 1f) * 2f - 1f); break;  // gorjeo
                    default:
                        hz = 1250f;
                        gate = Mathf.Repeat(u * 4f, 1f) < .6f ? 1f : 0f;                          // pi pi pi
                        break;
                }
                phase += Tau * hz / Rate;
                float edge = Mathf.Min(1f, Mathf.Min(u, 2f - u) * 80f);
                x[i] = gate * edge * (Mathf.Sin(phase) + .45f * Mathf.Sin(3f * phase) + .2f * Mathf.Sin(5f * phase));
            }
            Filter(x, Kind.Low, 4200f, .707f, true);
            return Seam(x, .7f);
        }

        // ---------------------------------------------------------------- gente

        // Formantes F1/F2 de a, e, i, o, u.
        static readonly float[] F1 = { 750f, 480f, 310f, 500f, 340f };
        static readonly float[] F2 = { 1300f, 1950f, 2250f, 900f, 750f };

        /// <summary>
        /// Una sílaba sin palabra: cuerdas vocales (diente de sierra con temblor) y aire por tres formantes
        /// que se deslizan de una vocal a otra.
        /// </summary>
        static float[] Syllable(System.Random r, float seconds, float fromHz, float toHz, int fromVowel, int toVowel,
            float tract, float breath)
        {
            var x = Buffer(seconds);
            Biquad a = default, b = default, c = default;
            float phase = 0f, vib = Range(r, 0f, Tau), vibRate = Tau * Range(r, 4.5f, 6.5f) / Rate, jitter = 0f, last = 0f;
            for (int i = 0; i < x.Length; i++)
            {
                float k = (float)i / x.Length;
                if ((i & 63) == 0)
                {
                    a.Set(Kind.Band, Mathf.Lerp(F1[fromVowel], F1[toVowel], k) * tract, 6f);
                    b.Set(Kind.Band, Mathf.Lerp(F2[fromVowel], F2[toVowel], k) * tract, 9f);
                    c.Set(Kind.Band, 2800f * tract, 8f);
                    jitter = Range(r, -.015f, .015f);
                }
                vib += vibRate;
                phase += Mathf.Lerp(fromHz, toHz, k) * (1f + .012f * Mathf.Sin(vib) + jitter) / Rate;
                phase -= Mathf.Floor(phase);
                float saw = 2f * phase - 1f;
                float src = saw - .6f * last + White(r) * breath;   // un poco de agudos de vuelta
                last = saw;
                float env = Mathf.Min(1f, Mathf.Min(k * seconds / .035f, (1f - k) * seconds / .08f));
                x[i] = env * (a.Next(src) + .65f * b.Next(src) + .25f * c.Next(src));
            }
            return x;
        }

        /// <summary>Charla de sobremesa en la vereda: nueve voces que hablan y hacen pausas, sin decir nada.</summary>
        static float[] CrowdMurmur(System.Random r)
        {
            const float Length = 10f;
            var x = Buffer(Length);
            for (int v = 0; v < 9; v++)
            {
                bool high = v % 2 == 0;
                float f0 = high ? Range(r, 190f, 260f) : Range(r, 100f, 145f);
                float tract = high ? 1.14f : .96f, level = Range(r, .35f, 1f);
                for (float t = Range(r, 0f, 2f); t < Length;)
                {
                    int phrase = r.Next(3, 10);
                    int vowel = r.Next(5);
                    for (int s = 0; s < phrase; s++)
                    {
                        float length = Range(r, .1f, .26f);
                        int next = r.Next(5);
                        float hz = f0 * Range(r, .88f, 1.18f) * (1f - .012f * s);
                        Mix(x, Syllable(r, length, hz, hz * Range(r, .9f, 1.1f), vowel, next, tract, .25f), t, level * Range(r, .6f, 1f), true);
                        vowel = next;
                        t += length * Range(r, .85f, 1.05f);
                    }
                    t += Range(r, .5f, 2.2f);
                }
            }
            Filter(x, Kind.Low, 2600f, .707f, true);
            return Seam(x, .6f);
        }

        /// <summary>"¡Eeeh!": voces largas que suben, con aplausos.</summary>
        static float[] CrowdCheer(System.Random r)
        {
            var x = Buffer(3.4f);
            for (int v = 0; v < 11; v++)
            {
                bool high = v % 5 < 3;
                float f0 = high ? Range(r, 330f, 520f) : Range(r, 170f, 260f);
                int vowel = v % 3 == 0 ? 0 : v % 3 == 1 ? 1 : 3;
                float t = Range(r, 0f, .35f), length = Range(r, .7f, 1.5f);
                Mix(x, Syllable(r, length, f0 * .82f, f0 * Range(r, 1.05f, 1.25f), vowel, 0, high ? 1.15f : 1f, .5f), t, Range(r, .5f, 1f));
                if (r.NextDouble() < .7)
                    Mix(x, Syllable(r, Range(r, .4f, 1f), f0 * 1.15f, f0 * .8f, 0, r.Next(5), high ? 1.15f : 1f, .5f),
                        t + length + Range(r, .02f, .25f), Range(r, .4f, .8f));
            }
            Normalize(x, 1f);
            for (int p = 0; p < 6; p++)
            {
                var clap = Snap(r, Range(r, .004f, .008f), Range(r, 900f, 2200f), 1.2f);
                float period = Range(r, .18f, .28f);
                for (float t = Range(r, .1f, .6f); t < 3f; t += period * Range(r, .92f, 1.08f))
                    Mix(x, clap, t, .16f * Range(r, .6f, 1f));
            }
            return Finish(Drive(x, 1.4f), .9f);
        }

        /// <summary>Susto y risa: todos gritan "¡ah!" a la vez, la voz se les cae, y alguno se ríe.</summary>
        static float[] CrowdScare(System.Random r)
        {
            var x = Buffer(2.6f);
            for (int v = 0; v < 8; v++)
            {
                bool high = v % 2 == 0;
                float f0 = high ? Range(r, 450f, 700f) : Range(r, 220f, 330f);
                int vowel = v % 3 == 0 ? 2 : 0;
                Mix(x, Syllable(r, Range(r, .3f, .75f), f0 * 1.15f, f0 * .65f, vowel, v % 4 == 0 ? 4 : 0, high ? 1.18f : 1f, .7f),
                    Range(r, 0f, .12f), Range(r, .6f, 1f));
            }
            for (int v = 0; v < 4; v++)
            {
                bool high = v % 2 == 0;
                float f0 = high ? Range(r, 300f, 400f) : Range(r, 150f, 210f);
                float t = Range(r, .7f, 1.2f), beat = Range(r, .14f, .2f);
                for (int s = 0; s < r.Next(4, 8) && t < 2.4f; s++, t += beat)
                    Mix(x, Syllable(r, beat * .65f, f0 * (1.15f - .05f * s), f0 * (1f - .05f * s), 0, 0, high ? 1.15f : 1f, 1.4f),
                        t, .55f * (1f - s * .08f));
            }
            return Finish(Drive(x, 1.3f), .9f);
        }

        // ---------------------------------------------------------------- ambiente

        /// <summary>El pueblo entero tirando a lo lejos: estampidos apagados, ristras y algún crepitar.</summary>
        static float[] TownRumble(System.Random r)
        {
            const float Length = 16f;
            var x = Buffer(Length);

            var booms = new float[6][];
            for (int i = 0; i < booms.Length; i++)
            {
                var b = Filter(Filter(Noise(r, 2.2f), Kind.Low, Range(r, 130f, 420f)), Kind.Low, 700f);
                Normalize(b, 1f);
                Flutter(b, r, 8f, .4f, 1f);
                Env(b, .02f, Range(r, .2f, .5f));
                Mix(b, Env(Glide(1f, 75f, 42f, .1f), .01f, .22f), 0f, .7f);
                booms[i] = Finish(b, 1f);
            }
            for (int i = 0; i < 46; i++)
            {
                float a = (float)r.NextDouble();
                Mix(x, booms[r.Next(booms.Length)], Range(r, 0f, Length), .1f + .9f * a * a, true);
            }

            var pop = Filter(Filter(Cracker(r), Kind.Low, 1600f), Kind.High, 250f);
            for (int s = 0; s < 6; s++)
            {
                float t = Range(r, 0f, Length), level = Range(r, .05f, .16f);
                for (int i = 0, n = r.Next(1, 26); i < n; i++, t += Range(r, .04f, .11f))
                    Mix(x, pop, t, level * Range(r, .5f, 1f), true);
            }

            var bed = Normalize(Filter(Filter(Noise(r, Length), Kind.Low, 260f, .707f, true), Kind.High, 40f, .707f, true), .07f);
            Flutter(bed, r, 1.3f, .3f, 1f);
            Mix(x, bed, 0f, 1f);
            return Seam(x, .8f);
        }

        /// <summary>Zumbido en los oídos: dos tonos agudos que baten y se van.</summary>
        static float[] EarRing()
        {
            var x = Buffer(4.5f);
            for (int i = 0; i < x.Length; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t / .05f) * Mathf.Exp(-t / 1.5f);
                x[i] = env * (Mathf.Sin(Tau * 6200f * t) + .6f * Mathf.Sin(Tau * 6237f * t) + .12f * Mathf.Sin(Tau * 3110f * t));
            }
            return Finish(x, .5f);
        }

        /// <summary>Una cumbia inventada que suena en la casa de al lado: ocho compases propios, con la pared encima.</summary>
        static float[] MusicMuffled(System.Random r)
        {
            const float Beat = .6f;           // 100 pulsos por minuto
            const int Bars = 8;
            var x = Buffer(Beat * 4 * Bars);
            int[] roots = { 45, 45, 50, 50, 43, 43, 52, 45 };   // notas MIDI
            int[] tune = { 12, -1, 15, 17, 19, -1, 17, 15, 12, 10, -1, 12, 7, -1, -1, 10 };

            var kick = Env(Glide(.3f, 140f, 52f, .03f), .002f, .09f);
            var scrape = Env(Filter(Noise(r, .12f), Kind.Band, 3800f, 1.5f), .01f, .03f);
            var conga = Env(Glide(.2f, 330f, 230f, .02f), .001f, .05f);
            for (int bar = 0; bar < Bars; bar++)
            {
                float start = bar * Beat * 4;
                for (int b = 0; b < 4; b++)
                {
                    float t = start + b * Beat;
                    Mix(x, kick, t, b % 2 == 0 ? 1f : .6f, true);
                    Mix(x, scrape, t, 1.4f, true);
                    Mix(x, scrape, t + Beat * .5f, .9f, true);
                    Mix(x, scrape, t + Beat * .75f, .9f, true);
                    Mix(x, conga, t + Beat * .75f, .45f, true);
                    Mix(x, Note(roots[bar] + (b % 2 == 0 ? 0 : 7), Beat * .8f, 3), t, .75f, true);
                    // Acordeón a contratiempo.
                    Mix(x, Note(roots[bar] + 24, Beat * .3f, 6), t + Beat * .5f, .2f, true);
                    Mix(x, Note(roots[bar] + 31, Beat * .3f, 6), t + Beat * .5f, .15f, true);
                }
                for (int s = 0; s < 8; s++)
                {
                    int step = tune[(bar % 4 * 4 + s / 2 + (bar >= 4 ? 8 : 0)) % tune.Length];
                    if (s % 2 == 0 && step >= 0) Mix(x, Note(roots[bar] + 12 + step, Beat * .9f, 5), start + s * Beat * .5f, .35f, true);
                }
            }
            Filter(x, Kind.Low, 520f, .707f, true);
            Filter(x, Kind.Low, 900f, .707f, true);
            Filter(x, Kind.High, 55f, .707f, true);
            return Seam(x, .6f);
        }

        static float[] Note(int midi, float seconds, int harmonics)
        {
            var x = Buffer(seconds);
            float hz = 440f * Mathf.Pow(2f, (midi - 69) / 12f);
            for (int i = 0; i < x.Length; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t / .012f) * Mathf.Min(1f, (seconds - t) / .05f) * Mathf.Exp(-t / .5f);
                float v = 0f;
                for (int h = 1; h <= harmonics; h++) v += Mathf.Sin(Tau * hz * h * t) / h;
                x[i] = v * env;
            }
            return x;
        }
    }
}
