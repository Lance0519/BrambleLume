using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Automated Android build pipeline and PlayerSettings configuration for Bramblelume (AGENTS.md & Concept 8.1).
    /// Enforces IL2CPP ARM64, landscape lock, Android 8.0+ Min SDK, Google Play target SDK,
    /// scene build hierarchy, and one-click APK / AAB compilation with verified touch HUD prefabs.
    /// </summary>
    public static class BramblelumeBuildTools
    {
        public const string PackageName = "com.JustineJaron.Bramblelume";
        public const string GameName = "Bramblelume";
        public const string CompanyName = "Justine Martin & Jaron Condes";
        public const string OutputDir = "Builds/Android";
        public const string ApkFileName = "Bramblelume.apk";
        public const string AabFileName = "Bramblelume.aab";

        public static readonly string[] RequiredScenes = new string[]
        {
            "Assets/Game/Scenes/Menu.unity",
            "Assets/Game/Scenes/Stage_01.unity",
            "Assets/Game/Scenes/Stage_02.unity",
            "Assets/Game/Scenes/Stage_03.unity",
            "Assets/Game/Scenes/Stage_04.unity",
            "Assets/Game/Scenes/Stage_05.unity",
            "Assets/Game/Scenes/Settings.unity",
            "Assets/Game/Scenes/HowToPlay.unity",
            "Assets/Game/Scenes/HeroPlayground.unity"
        };

        [MenuItem("Tools/Bramblelume/Rebuild All Stages & Content", false, 10)]
        public static void RebuildAllStagesAndContent()
        {
            BramblelumeEnemyBuilder.BuildAllEnemies();
            BramblelumeHUDBuilder.BuildHUDPrefab();
            BramblelumeStage1Builder.BuildStage1();
            BramblelumeStage2Builder.BuildStage2();
            BramblelumeStage3Builder.BuildStage3();
            BramblelumeStage4Builder.BuildStage4();
            BramblelumeStage5Builder.BuildStage5();
            ConfigureBuildScenes();
            Debug.Log("<color=#00FF00>[BramblelumeBuildTools] All Stages & Content Rebuilt Successfully!</color>");
        }

        [MenuItem("Tools/Bramblelume/Build Android/Configure Android Settings & Scenes", false, 200)]
        public static void ConfigureAndroidSettings()
        {
            Debug.Log("[BramblelumeBuildTools] Configuring Android PlayerSettings and Build Scenes...");

            // 1. Identity & Naming
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = GameName;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, PackageName);

            // 2. Orientation (Landscape Only per Concept 2.1 & AGENTS.md Section 4)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // 3. Android Platform & Architecture Settings (IL2CPP + ARM64 mandatory for Google Play 64-bit compliance)
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26; // Android 8.0 Oreo
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)35; // Android 15 (Target SDK 35 for 2024+ Play requirements)
            PlayerSettings.Android.renderOutsideSafeArea = true;

            // 4. Configure App Icons and Splash Screen
            BramblelumeIconSetup.ApplyIcons();

            // 5. Configure Build Scenes Order (Menu must be index 0)
            ConfigureBuildScenes();

            AssetDatabase.SaveAssets();
            Debug.Log("<color=#00FF00>[BramblelumeBuildTools] Android PlayerSettings successfully configured!</color>");
        }

        [MenuItem("Tools/Bramblelume/Build Android/Build Android APK", false, 201)]
        public static void BuildAndroidApk()
        {
            ConfigureAndroidSettings();

            // Ensure HUD Prefab has dynamic controller properly linked
            BramblelumeHUDBuilder.BuildHUDPrefab();

            EditorUserBuildSettings.buildAppBundle = false;

            string outPath = Path.Combine(OutputDir, ApkFileName);
            PerformBuild(outPath, BuildTarget.Android, BuildOptions.None);
        }

        [MenuItem("Tools/Bramblelume/Build Android/Build Android App Bundle (AAB)", false, 202)]
        public static void BuildAndroidAab()
        {
            ConfigureAndroidSettings();

            // Ensure HUD Prefab has dynamic controller properly linked
            BramblelumeHUDBuilder.BuildHUDPrefab();

            EditorUserBuildSettings.buildAppBundle = true;

            string outPath = Path.Combine(OutputDir, AabFileName);
            PerformBuild(outPath, BuildTarget.Android, BuildOptions.None);
        }

        public static void ConfigureBuildScenes()
        {
            var editorScenes = new EditorBuildSettingsScene[RequiredScenes.Length];
            for (int i = 0; i < RequiredScenes.Length; i++)
            {
                string path = RequiredScenes[i];
                bool exists = File.Exists(path);
                editorScenes[i] = new EditorBuildSettingsScene(path, exists);
                if (!exists)
                {
                    Debug.LogWarning($"[BramblelumeBuildTools] Scene '{path}' does not exist on disk yet; marked disabled.");
                }
            }
            EditorBuildSettings.scenes = editorScenes;
            Debug.Log($"[BramblelumeBuildTools] Configured {editorScenes.Length} scenes in EditorBuildSettings (Main Menu at index 0).");
        }

        private static void PerformBuild(string outputPath, BuildTarget target, BuildOptions options)
        {
            string absDir = Path.GetFullPath(OutputDir);
            if (!Directory.Exists(absDir))
            {
                Directory.CreateDirectory(absDir);
            }

            string[] scenes = GetEnabledScenePaths();
            if (scenes == null || scenes.Length == 0)
            {
                Debug.LogError("[BramblelumeBuildTools] No enabled scenes found to build!");
                return;
            }

            BuildPlayerOptions buildPlayerOptions = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                options = options
            };

            Debug.Log($"[BramblelumeBuildTools] Starting build to: {outputPath} ({scenes.Length} scenes)...");
            BuildReport report = BuildPipeline.BuildPlayer(buildPlayerOptions);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"<color=#00FF00>[BramblelumeBuildTools] Build Succeeded! Size: {summary.totalSize / (1024 * 1024):F2} MB. Path: {outputPath}</color>");
            }
            else if (summary.result == BuildResult.Failed)
            {
                Debug.LogError($"[BramblelumeBuildTools] Build Failed with {summary.totalErrors} error(s)!");
            }
            else if (summary.result == BuildResult.Cancelled)
            {
                Debug.LogWarning("[BramblelumeBuildTools] Build was cancelled by user.");
            }
        }

        private static string[] GetEnabledScenePaths()
        {
            var scenes = EditorBuildSettings.scenes;
            var list = new System.Collections.Generic.List<string>();
            foreach (var s in scenes)
            {
                if (s.enabled && File.Exists(s.path))
                {
                    list.Add(s.path);
                }
            }
            return list.ToArray();
        }
    }
}
