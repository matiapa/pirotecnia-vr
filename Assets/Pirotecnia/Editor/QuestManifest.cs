using System.IO;
using System.Linq;
using System.Xml.Linq;
using UnityEditor.Android;

namespace Pirotecnia.EditorTools
{
    /// <summary>
    /// Los paquetes de OpenXR declaran como obligatorias cosas que el juego no usa y que un Quest 2 o 3 no tiene
    /// (seguimiento de ojos por el foveado, funciones de Android XR). Se sacan del manifiesto antes de compilar.
    /// </summary>
    public sealed class QuestManifest : IPostGenerateGradleAndroidProject
    {
        // Después de todos los que agregan cosas.
        public int callbackOrder => 10000;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            // path es unityLibrary. Los paquetes reparten lo suyo en varios manifiestos (el de XR va en una librería aparte).
            foreach (var manifest in Directory.GetFiles(Path.GetFullPath(Path.Combine(path, "..")), "AndroidManifest.xml",
                SearchOption.AllDirectories))
            {
                // Lo de build/ lo genera Gradle a partir de estos.
                if (manifest.Replace('\\', '/').Contains("/build/")) continue;
                var document = XDocument.Load(manifest);
                if (Clean(document)) document.Save(manifest);
            }
        }

        public static bool Unwanted(string name) => name != null && (name.StartsWith("android.software.xr.")
            || name.StartsWith("android.hardware.xr.") || name == "oculus.software.eye_tracking"
            || name == "com.oculus.permission.EYE_TRACKING" || name.StartsWith("android.permission.EYE_TRACKING")
            || name == "android.permission.HAND_TRACKING");

        public static bool Clean(XDocument document)
        {
            XNamespace android = "http://schemas.android.com/apk/res/android";
            var extra = document.Root.Elements()
                .Where(e => (e.Name == "uses-feature" || e.Name == "uses-permission") && Unwanted((string)e.Attribute(android + "name")))
                .ToList();
            foreach (var element in extra) element.Remove();
            return extra.Count > 0;
        }
    }
}
