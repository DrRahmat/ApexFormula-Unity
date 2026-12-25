#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace ApexFormula.Editor
{
    /// <summary>
    /// Automatically provisions URP 14 pipeline assets, Main scene, AlwaysIncludedShaders,
    /// and provides one-click / CI batch-mode Android APK & AAB build commands.
    /// </summary>
    [InitializeOnLoad]
    public static class ApexProjectSetup
    {
        private const string SettingsDir = "Assets/Settings";
        private const string ScenesDir = "Assets/Scenes";
        private const string MainScenePath = "Assets/Scenes/Main.unity";
        private const string PipelineAssetPath = "Assets/Settings/ApexURPAsset.asset";
        private const string RendererAssetPath = "Assets/Settings/ApexURPRenderer.asset";

        static ApexProjectSetup()
        {
            if (Application.isBatchMode) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(PipelineAssetPath) || !File.Exists(MainScenePath))
                {
                    SetupProject();
                }
            };
        }

        [MenuItem("Apex Formula/1. Setup URP & Main Scene")]
        public static void SetupProject()
        {
            EnsureDir(SettingsDir);
            EnsureDir(ScenesDir);

            // 1. Create URP Renderer + Pipeline Asset (URP 14.0.12 compatible)
            var rendererData = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
            if (rendererData == null)
            {
                rendererData = ScriptableObject.CreateInstance<UniversalRendererData>();
                AssetDatabase.CreateAsset(rendererData, RendererAssetPath);
            }

            var urpAsset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelineAssetPath);
            if (urpAsset == null)
            {
                urpAsset = UniversalRenderPipelineAsset.Create(rendererData);
                AssetDatabase.CreateAsset(urpAsset, PipelineAssetPath);
            }

            // Configure mobile AAA URP defaults via SerializedObject so private fields serialize safely
            var so = new SerializedObject(urpAsset);
            SetProp(so, "m_SupportsHDR", true);
            SetProp(so, "m_MSAA", 4);
            SetProp(so, "m_RenderScale", 1.0f);
            SetProp(so, "m_MainLightRenderingMode", 1); // PerPixel
            SetProp(so, "m_MainLightShadowsSupported", true);
            SetProp(so, "m_MainLightShadowmapResolution", 2048);
            SetProp(so, "m_AdditionalLightsRenderingMode", 1); // PerPixel
            SetProp(so, "m_AdditionalLightsPerObjectLimit", 4);
            SetProp(so, "m_ShadowDistance", 130f);
            SetProp(so, "m_ShadowCascadeCount", 2);
            SetProp(so, "m_Cascade2Split", 0.35f);
            SetProp(so, "m_SoftShadowsSupported", true);
            SetProp(so, "m_UseSRPBatcher", true);
            SetProp(so, "m_SupportsDynamicBatching", true);
            SetProp(so, "m_ColorGradingMode", 1); // HighDynamicRange
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urpAsset);

            GraphicsSettings.defaultRenderPipeline = urpAsset;
            QualitySettings.renderPipeline = urpAsset;
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = urpAsset;
            }

            // 2. Ensure custom shaders + URP standard shaders are never stripped in IL2CPP Android builds
            IncludeRequiredShaders();

            // 3. Create self-bootstrapping Main scene
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootGo = new GameObject("ApexBootstrap");
            bootGo.AddComponent<ApexFormula.ApexBootstrap>();
            EditorSceneManager.SaveScene(scene, MainScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            // 4. Configure Android PlayerSettings
            ConfigureAndroidSettings();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ApexFormula] URP pipeline, Main scene, shaders, and Android settings configured.");
        }

        [MenuItem("Apex Formula/2. Build Android APK (ARM64 IL2CPP)")]
        public static void BuildAndroidApkMenu()
        {
            BuildAndroidApk("Builds/ApexFormula_v2.0.0.apk");
        }

        /// <summary>
        /// Entry point for GameCI / CLI batch-mode builds:
        /// -executeMethod ApexFormula.Editor.ApexProjectSetup.BuildAndroidFromCI
        /// </summary>
        public static void BuildAndroidFromCI()
        {
            bool buildAab = string.Equals(GetArg("-buildAab"), "true", StringComparison.OrdinalIgnoreCase);
            string ext = buildAab ? ".aab" : ".apk";
            string outPath = GetArg("-customBuildPath");
            if (string.IsNullOrEmpty(outPath))
            {
                outPath = "build/Android/ApexFormula_v2.0.0" + ext;
            }
            else if (!outPath.EndsWith(".apk", StringComparison.OrdinalIgnoreCase) &&
                     !outPath.EndsWith(".aab", StringComparison.OrdinalIgnoreCase))
            {
                outPath = Path.Combine(outPath, "ApexFormula_v2.0.0" + ext);
            }

            EditorUserBuildSettings.buildAppBundle = buildAab;
            BuildAndroidApk(outPath);
        }

        public static void BuildAndroidApk(string outputPath)
        {
            SetupProject();

            string dir = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outputPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new Exception($"[ApexFormula] Android build failed: {report.summary.result} ({report.summary.totalErrors} errors)");
            }

            Debug.Log($"[ApexFormula] Android build succeeded: {outputPath} ({report.summary.totalSize / (1024f * 1024f):F1} MB)");
        }

        private static void ConfigureAndroidSettings()
        {
            PlayerSettings.companyName = "DocGuru";
            PlayerSettings.productName = "Apex Formula";
            PlayerSettings.bundleVersion = "2.0.0";
            PlayerSettings.Android.bundleVersionCode = 10;
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.docguru.apexformula");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[]
            {
                GraphicsDeviceType.Vulkan,
                GraphicsDeviceType.OpenGLES3
            });
        }

        private static void IncludeRequiredShaders()
        {
            string[] shaderNames =
            {
                "ApexFormula/CarPaintURP",
                "ApexFormula/WetAsphaltURP",
                "ApexFormula/SkyDomeURP",
                "ApexFormula/SpeedVFXURP",
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Simple Lit",
                "Universal Render Pipeline/Unlit",
                "Universal Render Pipeline/Particles/Unlit",
                "Sprites/Default",
                "UI/Default"
            };

            var graphicsSettingsObj = AssetDatabase.LoadAssetAtPath<GraphicsSettings>("ProjectSettings/GraphicsSettings.asset");
            if (graphicsSettingsObj == null) return;

            var so = new SerializedObject(graphicsSettingsObj);
            var arr = so.FindProperty("m_AlwaysIncludedShaders");
            if (arr == null) return;

            foreach (string name in shaderNames)
            {
                Shader sh = Shader.Find(name);
                if (sh == null) continue;

                bool exists = false;
                for (int i = 0; i < arr.arraySize; i++)
                {
                    if (arr.GetArrayElementAtIndex(i).objectReferenceValue == sh)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    int idx = arr.arraySize;
                    arr.InsertArrayElementAtIndex(idx);
                    arr.GetArrayElementAtIndex(idx).objectReferenceValue = sh;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(graphicsSettingsObj);
        }

        private static void SetProp(SerializedObject so, string name, bool val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.boolValue = val;
        }

        private static void SetProp(SerializedObject so, string name, int val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.intValue = val;
        }

        private static void SetProp(SerializedObject so, string name, float val)
        {
            var p = so.FindProperty(name);
            if (p != null) p.floatValue = val;
        }

        private static void EnsureDir(string path)
        {
            if (!Directory.Exists(path)) Directory.CreateDirectory(path);
        }

        private static string GetArg(string key)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == key) return args[i + 1];
            }
            return null;
        }
    }
}
#endif
