using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;

namespace Pirotecnia.EditorTools
{
    /// <summary>Deja los ajustes de Android como los quiere el juego y compila Builds/Pirotecnia.apk.</summary>
    public static class ApkBuilder
    {
        public const string ApkPath = "Builds/Pirotecnia.apk", Identifier = "com.pirotecnia.lamarque",
            PipelinePath = "Assets/Pirotecnia/Data/QuestURP.asset";
        const string RendererPath = "Assets/Pirotecnia/Data/QuestRenderer.asset";
        const long MinFreeBytes = 5L << 30;

        /// <summary>Perfil URP, datos de la app y funciones de OpenXR. Idempotente.</summary>
        public static void SetUp()
        {
            Pipeline();
            PlayerSettings.productName = "Pirotecnia";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, Identifier);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Android 12L: lo más viejo que corre hoy en un Quest 2 al día.
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });
            OpenXr();
            AssetDatabase.SaveAssets();
        }

        static void OpenXr()
        {
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            foreach (var feature in settings.GetFeatures())
            {
                // Es para otros visores: su manifiesto no tiene que ir en el APK del Quest.
                if (feature.GetType().Name == "AndroidXRSupportFeature") Set(feature, false);
                if (feature is FoveatedRenderingFeature) Set(feature, true);
            }
            // URP sólo maneja el foveado por su propia vía.
            settings.foveatedRenderingApi = OpenXRSettings.BackendFovationApi.SRPFoveation;
            EditorUtility.SetDirty(settings);
        }

        static void Set(OpenXRFeature feature, bool on)
        {
            if (feature.enabled == on) return;
            feature.enabled = on;
            EditorUtility.SetDirty(feature);
        }

        /// <summary>Perfil propio, asignado sólo al nivel de calidad que usa Android.</summary>
        static void Pipeline()
        {
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererPath);
            if (renderer == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(RendererPath));
                renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(renderer, RendererPath);
                ResourceReloader.TryReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
                renderer.postProcessData = null;
                EditorUtility.SetDirty(renderer);
            }
            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
            if (pipeline == null)
            {
                pipeline = UniversalRenderPipelineAsset.Create(renderer);
                AssetDatabase.CreateAsset(pipeline, PipelinePath);
            }
            pipeline.msaaSampleCount = 4;
            pipeline.supportsHDR = false;
            pipeline.supportsCameraDepthTexture = false;
            pipeline.supportsCameraOpaqueTexture = false;
            pipeline.renderScale = 1f;
            var so = new SerializedObject(pipeline);
            so.FindProperty("m_MainLightShadowsSupported").boolValue = false;
            so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false;
            so.FindProperty("m_AdditionalLightsRenderingMode").intValue = (int)LightRenderingMode.Disabled;
            so.FindProperty("m_SoftShadowsSupported").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(pipeline);

            var quality = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            int level = AndroidQualityLevel(quality);
            quality.FindProperty("m_QualitySettings").GetArrayElementAtIndex(level)
                .FindPropertyRelative("customRenderPipeline").objectReferenceValue = pipeline;
            quality.ApplyModifiedPropertiesWithoutUndo();
        }

        public static int AndroidQualityLevel(SerializedObject quality)
        {
            var defaults = quality.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++)
            {
                var pair = defaults.GetArrayElementAtIndex(i);
                if (pair.FindPropertyRelative("first").stringValue == "Android") return pair.FindPropertyRelative("second").intValue;
            }
            throw new InvalidOperationException("Android no tiene un nivel de calidad por defecto.");
        }

        public static void Build()
        {
            var root = Path.GetFullPath(".");
            long free = new DriveInfo(root).AvailableFreeSpace;
            if (free < MinFreeBytes) throw new BuildFailedException($"Hacen falta 5 GB libres y hay {free >> 20} MB.");
            SetUp();
            Directory.CreateDirectory(Path.GetDirectoryName(ApkPath));
            // Firma de depuración (la de Unity).
            PlayerSettings.Android.useCustomKeystore = false;
            EditorUserBuildSettings.buildAppBundle = false;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { SceneBuilder.ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.Development
            });
            var summary = report.summary;
            Debug.Log($"[apk] {summary.result}; errores {summary.totalErrors}; advertencias {summary.totalWarnings}; " +
                $"{(File.Exists(ApkPath) ? new FileInfo(ApkPath).Length >> 20 : 0)} MB");
            foreach (var message in report.steps.SelectMany(s => s.messages).Where(m => m.type != LogType.Log))
                Debug.Log($"[apk] {message.type}: {message.content}");
            if (summary.result != BuildResult.Succeeded) throw new BuildFailedException("Falló el build del APK.");
        }
    }
}
