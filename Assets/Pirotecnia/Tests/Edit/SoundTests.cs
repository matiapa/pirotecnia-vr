using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Pirotecnia.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Pirotecnia.Tests
{
    public class SoundTests
    {
        static SoundBank bank;

        [OneTimeSetUp]
        public void Build()
        {
            AudioSynth.BuildAll();
            bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AudioSynth.BankPath);
        }

        static SoundId[] Ids => (SoundId[])Enum.GetValues(typeof(SoundId));

        /// <summary>Lee el WAV del disco: los ambientes quedan comprimidos en memoria y no dejan hacer GetData.</summary>
        static float[] Read(AudioClip clip)
        {
            var bytes = File.ReadAllBytes(AssetDatabase.GetAssetPath(clip));
            Assert.AreEqual(1, BitConverter.ToInt16(bytes, 22), clip.name + " no es mono");
            Assert.AreEqual(44100, BitConverter.ToInt32(bytes, 24), clip.name);
            Assert.AreEqual(16, BitConverter.ToInt16(bytes, 34), clip.name);
            var s = new float[(bytes.Length - 44) / 2];
            for (int i = 0; i < s.Length; i++) s[i] = BitConverter.ToInt16(bytes, 44 + i * 2) / 32768f;
            return s;
        }

        [Test]
        public void CadaSonidoTieneClip()
        {
            Assert.NotNull(bank);
            foreach (var id in Ids)
            {
                var clips = bank.Clips(id);
                Assert.IsTrue(clips != null && clips.Length > 0 && clips.All(c => c != null), id.ToString());
            }
        }

        [Test]
        public void CadaSonidoApuntaASuWav()
        {
            Assert.AreEqual(Ids.Length, bank.entries.Length);
            foreach (var id in Ids)
            {
                var clips = bank.Clips(id);
                for (int v = 0; v < clips.Length; v++) Assert.AreEqual($"{id}_{v}", clips[v].name);
            }
        }

        [Test]
        public void NoHayVocesNiLadridos()
        {
            var names = Enum.GetNames(typeof(SoundId));
            foreach (var gone in new[] { "CrowdMurmur", "CrowdCheer", "CrowdScare", "DogBark" })
            {
                CollectionAssert.DoesNotContain(names, gone);
                Assert.IsEmpty(Directory.GetFiles(AudioSynth.Folder, gone + "*"), gone);
            }
            foreach (var guid in AssetDatabase.FindAssets("t:EffectDef"))
            {
                var def = AssetDatabase.LoadAssetAtPath<EffectDef>(AssetDatabase.GUIDToAssetPath(guid));
                CollectionAssert.Contains(new[] { SoundId.ShellBoom, SoundId.SmallBoom, SoundId.Salute, SoundId.Crackle,
                    SoundId.TubePop }, def.burstSound, def.name);
            }
        }

        static float Pitch(float[] s, float from, float seconds)
        {
            int crossings = 0;
            for (int i = (int)(from * 44100) + 1; i < (from + seconds) * 44100; i++)
                if (s[i - 1] < 0f && s[i] >= 0f) crossings++;
            return crossings / seconds;
        }

        [Test]
        public void ElSilbidoEntraEnseguidaBajaDeAlturaYTieneCuatroAlturas()
        {
            var clips = bank.Clips(SoundId.ShellWhistle);
            Assert.AreEqual(4, clips.Length);
            var starts = new System.Collections.Generic.List<float>();
            foreach (var clip in clips)
            {
                var s = Read(clip);
                Assert.Greater(clip.length, 4f, "más corto que la subida");
                Assert.Greater(s.Take(4410).Max(Math.Abs), .4f, clip.name + " tarda en entrar");
                float early = Pitch(s, .1f, .3f), late = Pitch(s, 2.5f, .3f);
                Assert.Greater(early, late * 1.25f, clip.name + " no baja");
                starts.Add(early);
            }
            starts.Sort();
            for (int i = 1; i < starts.Count; i++) Assert.Greater(starts[i], starts[i - 1] * 1.12f, "alturas parecidas");
        }

        [Test]
        public void LosEstallidosTienenVariantes()
        {
            foreach (var id in new[] { SoundId.MortarThump, SoundId.ShellBoom, SoundId.SmallBoom, SoundId.Salute, SoundId.Firecracker })
                Assert.That(bank.Clips(id).Length, Is.InRange(2, 4), id.ToString());
        }

        [Test]
        public void NingunoSaturaNiEsMudo()
        {
            foreach (var id in Ids)
                foreach (var clip in bank.Clips(id))
                {
                    var s = Read(clip);
                    Assert.LessOrEqual(s.Max(x => Math.Abs(x)), .98f, clip.name + " satura");
                    Assert.Greater(Math.Sqrt(s.Sum(x => (double)x * x) / s.Length), .005, clip.name + " mudo");
                }
        }

        [Test]
        public void LosLoopsEmpalman()
        {
            foreach (var id in Ids.Where(SoundBank.IsLoop))
                foreach (var clip in bank.Clips(id))
                {
                    var s = Read(clip);
                    Assert.Less(Math.Abs(s[s.Length - 1] - s[0]), .05f, clip.name);
                }
        }

        [Test]
        public void PesoEImportacionParaQuest()
        {
            long total = 0;
            foreach (var id in Ids)
                foreach (var clip in bank.Clips(id))
                {
                    var path = AssetDatabase.GetAssetPath(clip);
                    total += new FileInfo(path).Length;
                    var imp = (AudioImporter)AssetImporter.GetAtPath(path);
                    var st = imp.defaultSampleSettings;
                    Assert.IsTrue(imp.forceToMono, path);
                    bool ambiente = clip.length >= 6f;
                    Assert.AreEqual(ambiente ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad, st.loadType, path);
                    Assert.AreEqual(ambiente ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM, st.compressionFormat, path);
                }
            Assert.Less(total, 25L * 1024 * 1024);
        }

        [Test]
        public void RegenerarConservaLosGuid()
        {
            string[] Guids() => Ids.SelectMany(id => bank.Clips(id))
                .Select(c => AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(c)))
                .Append(AssetDatabase.AssetPathToGUID(AudioSynth.BankPath)).ToArray();
            var antes = Guids();
            AudioSynth.BuildAll();
            bank = AssetDatabase.LoadAssetAtPath<SoundBank>(AudioSynth.BankPath);
            CollectionAssert.AreEqual(antes, Guids());
        }
    }
}
