using System.Linq;
using System.Xml.Linq;
using NUnit.Framework;
using Pirotecnia.EditorTools;
using UnityEditor;
using UnityEngine;

namespace Pirotecnia.Tests
{
    public class BuildTests
    {
        [Test]
        public void ElManifiestoNoPideLoQueUnQuestNoTiene()
        {
            var document = XDocument.Parse(@"<manifest xmlns:android='http://schemas.android.com/apk/res/android'>
                <uses-feature android:name='oculus.software.eye_tracking' android:required='true'/>
                <uses-feature android:name='android.software.xr.api.SPATIAL' android:required='true'/>
                <uses-feature android:name='android.hardware.xr.input.hand_tracking' android:required='true'/>
                <uses-feature android:name='android.hardware.vr.headtracking' android:required='true'/>
                <uses-permission android:name='android.permission.EYE_TRACKING_FINE'/>
                <uses-permission android:name='com.oculus.permission.HAND_TRACKING'/>
            </manifest>");
            Assert.IsTrue(QuestManifest.Clean(document));
            XNamespace android = "http://schemas.android.com/apk/res/android";
            CollectionAssert.AreEquivalent(new[] { "android.hardware.vr.headtracking", "com.oculus.permission.HAND_TRACKING" },
                document.Root.Elements().Select(e => (string)e.Attribute(android + "name")).ToArray());
        }

        [Test]
        public void UnaTortaNuevaEnLosDatosVaALaEscenaSinTocarCodigo()
        {
            const string Name = "Torta_DePrueba";
            string cake = $"{CatalogBuilder.CakesFolder}/{Name}.asset", prefab = $"{PrefabBuilder.PrefabsFolder}/{Name}.prefab",
                mesh = $"{PrefabBuilder.MeshesFolder}/{Name.ToLowerInvariant()}.asset";
            Assert.IsEmpty(CatalogBuilder.ExtraCakes(), "no tiene que haber tortas propias en el repo");
            try
            {
                AssetDatabase.CopyAsset($"{CatalogBuilder.CakesFolder}/Torta_Perlas.asset", cake);
                CollectionAssert.AreEqual(new[] { Name }, CatalogBuilder.ExtraCakes());
                PrefabBuilder.BuildExtraCakes();
                var launcher = PrefabBuilder.Load(Name).GetComponent<TubeLauncher>();
                Assert.AreEqual(Name, launcher.def.name);
                Assert.IsNotNull(launcher.fuse);
                var place = SceneBuilder.Layout().Single(p => p.name == Name);
                Assert.Less(place.at.x, -1.9f, "va en el piso, pasando el mortero");
            }
            finally
            {
                AssetDatabase.DeleteAsset(cake);
                AssetDatabase.DeleteAsset(prefab);
                AssetDatabase.DeleteAsset(mesh);
            }
        }
    }
}
