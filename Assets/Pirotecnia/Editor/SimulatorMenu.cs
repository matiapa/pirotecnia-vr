using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager.UI;
using UnityEngine;

namespace Pirotecnia.EditorTools
{
    /// <summary>
    /// "Pirotecnia/Probar sin visor": al dar Play pone en la escena el simulador de XR Interaction Toolkit.
    /// Apagado por defecto, y nunca en los tests por consola. Nada de esto entra al APK: el prefab no está en la
    /// escena y el código del sample sólo compila en el editor.
    /// </summary>
    public static class SimulatorMenu
    {
        const string Menu = "Pirotecnia/Probar sin visor", Package = "com.unity.xr.interaction.toolkit",
            SampleName = "XR Interaction Simulator", PrefabName = "XR Interaction Simulator";

        // Por proyecto: dos copias del repo no se pisan.
        static string Key => "Pirotecnia.SinVisor." + Application.dataPath;

        public static bool Enabled
        {
            get => EditorPrefs.GetBool(Key, false);
            set => EditorPrefs.SetBool(Key, value);
        }

        [MenuItem(Menu)]
        static void Toggle()
        {
            if (!Enabled && Prefab() == null) ImportSample();
            Enabled = !Enabled;
        }

        [MenuItem(Menu, true)]
        static bool Check()
        {
            UnityEditor.Menu.SetChecked(Menu, Enabled);
            return true;
        }

        [InitializeOnLoadMethod]
        static void Hook() => EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !Enabled || Application.isBatchMode) return;
            var prefab = Prefab();
            if (prefab == null) Debug.LogWarning("Falta el sample " + SampleName + ": volvé a tildar " + Menu + ".");
            else Object.DontDestroyOnLoad(Object.Instantiate(prefab));
        };

        public static GameObject Prefab() => AssetDatabase.FindAssets($"\"{PrefabName}\" t:Prefab", new[] { "Assets/Samples" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.EndsWith("/" + PrefabName + ".prefab"))
            .Select(AssetDatabase.LoadAssetAtPath<GameObject>)
            .FirstOrDefault();

        /// <summary>Copia el sample desde el paquete ya instalado y lo limita al editor.</summary>
        public static void ImportSample()
        {
            var sample = Sample.FindByPackage(Package, string.Empty).First(s => s.displayName == SampleName);
            if (!sample.isImported) sample.Import(Sample.ImportOptions.HideImportWindow);
            AssetDatabase.Refresh();
            var asmdef = AssetDatabase.FindAssets("InteractionSimulator t:AssemblyDefinitionAsset", new[] { "Assets/Samples" })
                .Select(AssetDatabase.GUIDToAssetPath)
                .First(path => path.EndsWith("/InteractionSimulator.asmdef"));
            var text = System.IO.File.ReadAllText(asmdef);
            const string Open = "\"defineConstraints\": []";
            if (text.Contains(Open))
            {
                System.IO.File.WriteAllText(asmdef, text.Replace(Open, "\"defineConstraints\": [\"UNITY_EDITOR\"]"));
                AssetDatabase.ImportAsset(asmdef);
            }
            Debug.Log("Sample importado en " + sample.importPath);
        }
    }
}
