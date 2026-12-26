using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Bramblelume.Core;
using Unity.Android.Types;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Automated Android & Google Play release pipeline for Bramblelume (AGENTS.md & Concept 7.1 / 8.3).
    /// Enforces IL2CPP ARM64, landscape lock, Android 8.0+ Min SDK, Android 16 (API 36) Target SDK,
    /// production scene list (no test scenes), release keystore validation, IL2CPP debug symbols,
    /// and one-click Google Play Release AAB compilation without overwriting hand-edited scenes or prefabs.
    /// </summary>
    public static class BramblelumeBuildTools
    {
        public const string PackageName = "com.justinejaronantoneth.bramblelume";
        public const string StoreListingTitle = "Bramblelume: Last Lantern";
        public const string GameName = "Bramblelume";
        public const string CompanyName = "Justine Martin & Jaron Condes";
        public const string OutputDir = "Builds/Android";
        public const string ApkFileName = "Bramblelume.apk";
        public const string AabFileName = "Bramblelume.aab";
        public const int RequiredMinSdk = 26;    // Android 8.0 Oreo
        public const int RequiredTargetSdk = 36; // Android 16 (Google Play 2026 requirement for new apps)
        public const double MaxBaseAabSizeMb = 200.0;

        private const string AppIconAssetPath = "Assets/Game/Art/Logo/AppIcon_512.png";

        [InitializeOnLoadMethod]
        private static void AutoSyncVersionOnEditorLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                {
                    return;
                }

                bool versionMismatch = PlayerSettings.bundleVersion != BramblelumeVersionInfo.SemanticVersion;
                bool codeBehind = PlayerSettings.Android.bundleVersionCode < BramblelumeVersionInfo.BuildNumber;
                if (versionMismatch || codeBehind)
                {
                    SyncVersionFromVersionInfo(saveAssets: true);
                }
                else if (PlayerSettings.Android.bundleVersionCode > BramblelumeVersionInfo.BuildNumber)
                {
                    Debug.LogWarning(
                        $"[BramblelumeBuildTools] PlayerSettings.Android.bundleVersionCode ({PlayerSettings.Android.bundleVersionCode}) is ahead of BramblelumeVersionInfo.BuildNumber ({BramblelumeVersionInfo.BuildNumber}). Update BramblelumeVersionInfo.cs so all screens and builds match.");
                }
            };
        }

        /// <summary>
        /// Production scenes shipped to Google Play (Menu at index 0; excludes test/playground scenes).
        /// </summary>
        public static readonly string[] RequiredScenes = new string[]
        {
            "Assets/Game/Scenes/Menu.unity",
            "Assets/Game/Scenes/Stage_01.unity",
            "Assets/Game/Scenes/Stage_02.unity",
            "Assets/Game/Scenes/Stage_03.unity",
            "Assets/Game/Scenes/Stage_04.unity",
            "Assets/Game/Scenes/Stage_05.unity",
            "Assets/Game/Scenes/Settings.unity",
            "Assets/Game/Scenes/HowToPlay.unity"
        };

        private static readonly string[] DisallowedReleaseSceneTokens = new string[]
        {
            "HeroPlayground",
            "Test_"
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

        [MenuItem("Tools/Bramblelume/Build Android/Configure Android Settings & Scenes", false, 3)]
        public static void ConfigureAndroidSettings()
        {
            Debug.Log("[BramblelumeBuildTools] Configuring Android PlayerSettings and Production Build Scenes...");

            // 1. Identity, Naming & Version Control (single source of truth: BramblelumeVersionInfo)
            PlayerSettings.companyName = CompanyName;
            PlayerSettings.productName = GameName;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, PackageName);
            SyncVersionFromVersionInfo(saveAssets: false);

            // 2. Orientation (Landscape Only per Concept 1 & AGENTS.md Section 4)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            // 3. Android Platform & Architecture Settings (IL2CPP + ARM64 + API 36 + v1.0.3 Slim Size Optimization)
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android, Il2CppCodeGeneration.OptimizeSize);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.Android.targetArchitectures = UnityEditor.AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)RequiredMinSdk;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)RequiredTargetSdk;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.Android.forceInternetPermission = false;

            // 4. Native Debug Symbols for Google Play Console crash symbolication (Unity 6 API)
            UserBuildSettings.DebugSymbols.level = DebugSymbolLevel.SymbolTable;
            UserBuildSettings.DebugSymbols.format = DebugSymbolFormat.Zip;

            // 5. Configure App Icons (never modifies scenes or in-game UI)
            BramblelumeIconSetup.ApplyIcons();

            // 6. Configure Production Build Scenes Order (Menu must be index 0; excludes test scenes)
            ConfigureBuildScenes();

            AssetDatabase.SaveAssets();
            Debug.Log($"<color=#00FF00>[BramblelumeBuildTools] Android PlayerSettings configured for Google Play ({PackageName}, API {RequiredTargetSdk}, IL2CPP ARM64, Debug Symbols = SymbolTable).</color>");
        }

        [MenuItem("Tools/Bramblelume/Build Android/Validate Google Play Readiness", false, 1)]
        public static void ValidateGooglePlayReadinessMenu()
        {
            ValidateGooglePlayReadiness(showDialog: true);
        }

        [MenuItem("Tools/Bramblelume/Build Android/Bump Version Code (+1)", false, 4)]
        public static void BumpVersionCode()
        {
            int previous = PlayerSettings.Android.bundleVersionCode;
            int next = Math.Max(BramblelumeVersionInfo.BuildNumber + 1, previous + 1);
            PlayerSettings.Android.bundleVersionCode = next;
            AssetDatabase.SaveAssets();
            Debug.LogWarning(
                $"[BramblelumeBuildTools] Android Bundle Version Code bumped: {previous} -> {next} (Version {PlayerSettings.bundleVersion}). Also update BramblelumeVersionInfo.BuildNumber = {next} so in-game UI and release validation stay in sync.");
        }

        [MenuItem("Tools/Bramblelume/Build Android/Sync Version From BramblelumeVersionInfo", false, 2)]
        public static void SyncVersionFromVersionInfoMenu()
        {
            SyncVersionFromVersionInfo(saveAssets: true);
        }

        public static void SyncVersionFromVersionInfo(bool saveAssets = true)
        {
            PlayerSettings.bundleVersion = BramblelumeVersionInfo.SemanticVersion;
            if (PlayerSettings.Android.bundleVersionCode < BramblelumeVersionInfo.BuildNumber)
            {
                PlayerSettings.Android.bundleVersionCode = BramblelumeVersionInfo.BuildNumber;
            }
            if (saveAssets)
            {
                AssetDatabase.SaveAssets();
            }
            Debug.Log($"<color=#00FF00>[BramblelumeBuildTools] Synced PlayerSettings version to {BramblelumeVersionInfo.VersionWithBuild} (bundleVersion={PlayerSettings.bundleVersion}, versionCode={PlayerSettings.Android.bundleVersionCode}).</color>");
        }

        [MenuItem("Tools/Bramblelume/Build Android/Build Google Play Release AAB", false, 0)]
        public static void BuildGooglePlayReleaseAab()
        {
            SyncVersionFromVersionInfo(saveAssets: true);

            if (!ValidateGooglePlayReadiness(showDialog: true))
            {
                Debug.LogError("[BramblelumeBuildTools] Google Play Release AAB aborted due to readiness blocker(s). Fix them and re-run.");
                return;
            }

            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;
            UserBuildSettings.DebugSymbols.level = DebugSymbolLevel.SymbolTable;
            UserBuildSettings.DebugSymbols.format = DebugSymbolFormat.Zip;

            string releaseFileName = BramblelumeVersionInfo.FormatArtifactFileName("aab", PlayerSettings.Android.bundleVersionCode);
            string outPath = Path.Combine(OutputDir, releaseFileName);

            bool succeeded = PerformBuild(outPath, BuildTarget.Android, BuildOptions.None, checkPlaySizeLimit: true);
            if (succeeded)
            {
                EditorUtility.RevealInFinder(Path.GetFullPath(outPath));
            }
        }

        /// <summary>
        /// Headless CI/batchmode entry point for building a signed Google Play Release AAB.
        /// Reads signing credentials from environment variables (never stored in repo files):
        /// BRAMBLELUME_KEYSTORE_PATH, BRAMBLELUME_KEYALIAS_NAME, BRAMBLELUME_KEYSTORE_PASS, BRAMBLELUME_KEYALIAS_PASS.
        /// </summary>
        public static void BuildGooglePlayReleaseAabBatch()
        {
            ConfigureAndroidSettings();

            string keystorePath = Environment.GetEnvironmentVariable("BRAMBLELUME_KEYSTORE_PATH");
            string keyaliasName = Environment.GetEnvironmentVariable("BRAMBLELUME_KEYALIAS_NAME");
            string keystorePass = Environment.GetEnvironmentVariable("BRAMBLELUME_KEYSTORE_PASS");
            string keyaliasPass = Environment.GetEnvironmentVariable("BRAMBLELUME_KEYALIAS_PASS");

            if (!string.IsNullOrWhiteSpace(keystorePath))
            {
                PlayerSettings.Android.useCustomKeystore = true;
                PlayerSettings.Android.keystoreName = keystorePath;
            }
            if (!string.IsNullOrWhiteSpace(keyaliasName))
            {
                PlayerSettings.Android.keyaliasName = keyaliasName;
            }
            if (!string.IsNullOrEmpty(keystorePass))
            {
                PlayerSettings.Android.keystorePass = keystorePass;
            }
            if (!string.IsNullOrEmpty(keyaliasPass))
            {
                PlayerSettings.Android.keyaliasPass = keyaliasPass;
            }

            EditorUserBuildSettings.buildAppBundle = true;
            EditorUserBuildSettings.development = false;
            UserBuildSettings.DebugSymbols.level = DebugSymbolLevel.SymbolTable;
            UserBuildSettings.DebugSymbols.format = DebugSymbolFormat.Zip;
            AssetDatabase.SaveAssets();

            if (!ValidateGooglePlayReadiness(showDialog: false))
            {
                Debug.LogError("[BramblelumeBuildTools] Batch Google Play Release AAB aborted due to readiness blocker(s).");
                EditorApplication.Exit(1);
                return;
            }

            string releaseFileName = BramblelumeVersionInfo.FormatArtifactFileName("aab", PlayerSettings.Android.bundleVersionCode);
            string outPath = Path.Combine(OutputDir, releaseFileName);

            bool succeeded = PerformBuild(outPath, BuildTarget.Android, BuildOptions.None, checkPlaySizeLimit: true);
            EditorApplication.Exit(succeeded ? 0 : 1);
        }

        [MenuItem("Tools/Bramblelume/Build Android/Build Dev Test APK (Local Phone)", false, 5)]
        public static void BuildAndroidApk()
        {
            ConfigureAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = false;

            string outPath = Path.Combine(OutputDir, BramblelumeVersionInfo.FormatArtifactFileName("apk", PlayerSettings.Android.bundleVersionCode));
            PerformBuild(outPath, BuildTarget.Android, BuildOptions.None, checkPlaySizeLimit: false);
        }

        [MenuItem("Tools/Bramblelume/Build Android/Build Quick AAB (No Keystore Gate)", false, 6)]
        public static void BuildAndroidAab()
        {
            ConfigureAndroidSettings();
            EditorUserBuildSettings.buildAppBundle = true;

            string outPath = Path.Combine(OutputDir, BramblelumeVersionInfo.FormatArtifactFileName("aab", PlayerSettings.Android.bundleVersionCode));
            PerformBuild(outPath, BuildTarget.Android, BuildOptions.None, checkPlaySizeLimit: true);
        }

        /// <summary>
        /// Non-destructive Google Play readiness audit. Never modifies scenes, prefabs, or settings.
        /// Returns true when zero blockers are found.
        /// </summary>
        public static bool ValidateGooglePlayReadiness(bool showDialog)
        {
            var blockers = new List<string>();
            var warnings = new List<string>();
            var passes = new List<string>();

            // 1. Active Build Target
            if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
            {
                passes.Add("Active Build Target is Android.");
            }
            else
            {
                blockers.Add($"Active Build Target is '{EditorUserBuildSettings.activeBuildTarget}'. Switch to Android in File > Build Profiles.");
            }

            // 2. Scripting Backend & 64-bit Architecture
            ScriptingImplementation backend = PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android);
            if (backend == ScriptingImplementation.IL2CPP)
            {
                passes.Add("Scripting Backend is IL2CPP.");
            }
            else
            {
                blockers.Add($"Scripting Backend is '{backend}'. Google Play requires IL2CPP for 64-bit ARM64 builds.");
            }

            if ((PlayerSettings.Android.targetArchitectures & UnityEditor.AndroidArchitecture.ARM64) != 0)
            {
                passes.Add($"Target Architectures include ARM64 ({PlayerSettings.Android.targetArchitectures}).");
            }
            else
            {
                blockers.Add("ARM64 architecture is not enabled in Player Settings > Android > Other Settings.");
            }

            // 3. SDK Levels (Min >= 26, Target >= 36 for 2026 Play Store compliance)
            int minSdk = (int)PlayerSettings.Android.minSdkVersion;
            int targetSdk = (int)PlayerSettings.Android.targetSdkVersion;

            if (minSdk >= RequiredMinSdk)
            {
                passes.Add($"Min SDK is API {minSdk}.");
            }
            else
            {
                warnings.Add($"Min SDK is API {minSdk} (project target is API {RequiredMinSdk} / Android 8.0).");
            }

            if (targetSdk == 0 || targetSdk >= RequiredTargetSdk)
            {
                string label = targetSdk == 0 ? "Automatic (Highest Installed)" : $"API {targetSdk}";
                passes.Add($"Target SDK is {label} (meets Google Play API {RequiredTargetSdk}+ requirement).");
            }
            else
            {
                blockers.Add($"Target SDK is API {targetSdk}. Google Play requires API {RequiredTargetSdk} (Android 16) or higher for new apps. Run 'Configure Android Settings & Scenes'.");
            }

            // 4. Package Name & Versioning
            string appId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
            if (string.IsNullOrWhiteSpace(appId) || appId.Contains("DefaultCompany") || appId.Contains("com.Company"))
            {
                blockers.Add($"Invalid Package Name '{appId}'. Set it to '{PackageName}'.");
            }
            else if (appId != appId.ToLowerInvariant())
            {
                warnings.Add($"Package Name '{appId}' contains uppercase letters. Standard Android convention is lowercase ('{PackageName}').");
            }
            else
            {
                passes.Add($"Package Name is '{appId}'.");
            }

            if (!BramblelumeVersionInfo.ValidateVersionConsistency(out string versionConsistencyError))
            {
                blockers.Add($"BramblelumeVersionInfo consistency error: {versionConsistencyError}");
            }
            else if (string.IsNullOrWhiteSpace(PlayerSettings.bundleVersion))
            {
                blockers.Add("Bundle Version (e.g. 1.0.2) is empty.");
            }
            else if (PlayerSettings.Android.bundleVersionCode < 1)
            {
                blockers.Add($"Android Bundle Version Code must be >= 1 (currently {PlayerSettings.Android.bundleVersionCode}).");
            }
            else if (PlayerSettings.Android.bundleVersionCode != BramblelumeVersionInfo.BuildNumber)
            {
                blockers.Add($"Android Bundle Version Code ({PlayerSettings.Android.bundleVersionCode}) does not match BramblelumeVersionInfo.BuildNumber ({BramblelumeVersionInfo.BuildNumber}). Update BramblelumeVersionInfo or run 'Sync Version From BramblelumeVersionInfo'.");
            }
            else if (PlayerSettings.bundleVersion != BramblelumeVersionInfo.SemanticVersion)
            {
                blockers.Add($"PlayerSettings.bundleVersion ('{PlayerSettings.bundleVersion}') does not match BramblelumeVersionInfo.SemanticVersion ('{BramblelumeVersionInfo.SemanticVersion}'). Run 'Sync Version From BramblelumeVersionInfo'.");
            }
            else
            {
                passes.Add($"Version {BramblelumeVersionInfo.VersionWithBuild} (bundleVersion={PlayerSettings.bundleVersion}, versionCode={PlayerSettings.Android.bundleVersionCode}) is standardized & synced.");
            }

            // 5. Orientation Lock
            if (!PlayerSettings.allowedAutorotateToPortrait && !PlayerSettings.allowedAutorotateToPortraitUpsideDown &&
                (PlayerSettings.allowedAutorotateToLandscapeLeft || PlayerSettings.allowedAutorotateToLandscapeRight))
            {
                passes.Add("Orientation locked to Landscape.");
            }
            else
            {
                warnings.Add("Portrait orientation is still allowed. Bramblelume should be Landscape-only (Concept 1).");
            }

            // 6. Release Keystore & Signing Safety
            if (!PlayerSettings.Android.useCustomKeystore || string.IsNullOrWhiteSpace(PlayerSettings.Android.keystoreName))
            {
                blockers.Add("No Custom Release Keystore configured! Google Play rejects debug-signed AABs. Open Player Settings > Publishing Settings > Keystore Manager to create one outside the Git repo (see Docs/GooglePlay/KEYSTORE_AND_UPLOAD_GUIDE.md).");
            }
            else
            {
                string keystoreFullPath = Path.GetFullPath(PlayerSettings.Android.keystoreName);
                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

                if (!File.Exists(keystoreFullPath))
                {
                    blockers.Add($"Configured keystore file not found on disk: {keystoreFullPath}");
                }
                else if (string.IsNullOrWhiteSpace(PlayerSettings.Android.keyaliasName))
                {
                    blockers.Add("Keystore is set, but Key Alias Name is empty in Publishing Settings.");
                }
                else if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass) || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
                {
                    blockers.Add("Keystore or Key Alias password is not unlocked in this Editor session. Enter passwords in Player Settings > Publishing Settings before building.");
                }
                else
                {
                    passes.Add($"Release Keystore configured and unlocked (alias '{PlayerSettings.Android.keyaliasName}').");
                }

                if (keystoreFullPath.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))
                {
                    warnings.Add($"Keystore is located inside the Unity project folder ({keystoreFullPath}). Move it outside the Git repo (e.g. %USERPROFILE%\\BramblelumeKeys\\) so keys are never accidentally shared.");
                }
            }

            // 7. Development Build & Debug Symbols
            if (EditorUserBuildSettings.development)
            {
                blockers.Add("Development Build is checked! Disable Development Build before shipping to Google Play.");
            }
            else
            {
                passes.Add("Development Build is disabled (Release mode).");
            }

            if (UserBuildSettings.DebugSymbols.level != DebugSymbolLevel.None)
            {
                passes.Add($"Native Debug Symbols enabled ({UserBuildSettings.DebugSymbols.level}, {UserBuildSettings.DebugSymbols.format}).");
            }
            else
            {
                warnings.Add("Native Debug Symbols are set to None. Enable SymbolTable (Public) so Play Console can symbolicate native crashes.");
            }

            // 8. Offline / Permissions Hygiene
            if (PlayerSettings.Android.forceInternetPermission)
            {
                warnings.Add("Force Internet Permission is enabled, but Bramblelume is an offline game (Concept 1).");
            }
            else
            {
                passes.Add("Force Internet Permission is disabled (offline game).");
            }

            // 9. App Icon
            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconAssetPath);
            if (iconTex == null)
            {
                warnings.Add($"App Icon texture not found at '{AppIconAssetPath}'.");
            }
            else if (iconTex.width != 512 || iconTex.height != 512)
            {
                warnings.Add($"App Icon at '{AppIconAssetPath}' is {iconTex.width}x{iconTex.height} (Play Store listing requires 512x512).");
            }
            else
            {
                passes.Add("512x512 App Icon asset verified.");
            }

            // 10. Production Scene List Audit
            string[] enabledScenes = GetEnabledScenePaths();
            if (enabledScenes.Length == 0)
            {
                blockers.Add("No enabled scenes in Build Settings!");
            }
            else
            {
                if (!string.Equals(enabledScenes[0], RequiredScenes[0], StringComparison.OrdinalIgnoreCase))
                {
                    blockers.Add($"Scene index 0 is '{enabledScenes[0]}', expected '{RequiredScenes[0]}'.");
                }
                else
                {
                    passes.Add($"Start scene (index 0) is '{enabledScenes[0]}'.");
                }

                var enabledSet = new HashSet<string>(enabledScenes, StringComparer.OrdinalIgnoreCase);
                foreach (string req in RequiredScenes)
                {
                    if (!enabledSet.Contains(req))
                    {
                        blockers.Add($"Required production scene is missing or disabled in Build Settings: '{req}'.");
                    }
                }

                foreach (string scene in enabledScenes)
                {
                    foreach (string token in DisallowedReleaseSceneTokens)
                    {
                        if (scene.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            blockers.Add($"Test/Playground scene is enabled in Build Settings: '{scene}'. Disable it or run 'Configure Android Settings & Scenes'.");
                        }
                    }
                }

                if (blockers.Count == 0 || enabledSet.Count == RequiredScenes.Length)
                {
                    passes.Add($"Build scene list checked ({enabledScenes.Length} enabled scenes).");
                }
            }

            // Log Report
            var report = new StringBuilder();
            report.AppendLine("=== BRAMBLELUME GOOGLE PLAY READINESS REPORT ===");
            report.AppendLine($"Passed: {passes.Count} | Warnings: {warnings.Count} | Blockers: {blockers.Count}");

            foreach (string b in blockers)
            {
                report.AppendLine($"  [BLOCKER] {b}");
            }
            foreach (string w in warnings)
            {
                report.AppendLine($"  [WARN]    {w}");
            }
            foreach (string p in passes)
            {
                report.AppendLine($"  [PASS]    {p}");
            }

            if (blockers.Count > 0)
            {
                Debug.LogError(report.ToString());
            }
            else if (warnings.Count > 0)
            {
                Debug.LogWarning(report.ToString());
            }
            else
            {
                Debug.Log($"<color=#00FF00>{report}</color>");
            }

            if (showDialog)
            {
                string title = blockers.Count == 0
                    ? "Google Play Readiness: READY"
                    : $"Google Play Readiness: {blockers.Count} BLOCKER(S)";

                var summary = new StringBuilder();
                summary.AppendLine($"Passed: {passes.Count}   Warnings: {warnings.Count}   Blockers: {blockers.Count}");
                summary.AppendLine();

                if (blockers.Count > 0)
                {
                    summary.AppendLine("BLOCKERS (must fix before uploading):");
                    foreach (string b in blockers)
                    {
                        summary.AppendLine("• " + b);
                    }
                    summary.AppendLine();
                }

                if (warnings.Count > 0)
                {
                    summary.AppendLine("WARNINGS:");
                    foreach (string w in warnings)
                    {
                        summary.AppendLine("• " + w);
                    }
                }

                if (blockers.Count == 0 && warnings.Count == 0)
                {
                    summary.AppendLine("All Unity checks passed! You are ready to build the Google Play Release AAB.");
                }

                EditorUtility.DisplayDialog(title, summary.ToString(), "OK");
            }

            return blockers.Count == 0;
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
            Debug.Log($"[BramblelumeBuildTools] Configured {editorScenes.Length} production scenes in EditorBuildSettings (Main Menu at index 0; test scenes excluded).");
        }

        private static bool PerformBuild(string outputPath, BuildTarget target, BuildOptions options, bool checkPlaySizeLimit)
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
                return false;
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
                double sizeMb = summary.totalSize / (1024.0 * 1024.0);
                Debug.Log($"<color=#00FF00>[BramblelumeBuildTools] Build Succeeded! Size: {sizeMb:F2} MB. Time: {summary.totalTime.TotalSeconds:F1}s. Path: {outputPath}</color>");

                if (checkPlaySizeLimit && sizeMb > MaxBaseAabSizeMb)
                {
                    Debug.LogWarning($"[BramblelumeBuildTools] AAB size ({sizeMb:F2} MB) exceeds Google Play's {MaxBaseAabSizeMb:F0} MB base module download limit. Consider texture/audio compression or Play Asset Delivery.");
                }

                return true;
            }

            if (summary.result == BuildResult.Failed)
            {
                Debug.LogError($"[BramblelumeBuildTools] Build Failed with {summary.totalErrors} error(s)!");
            }
            else if (summary.result == BuildResult.Cancelled)
            {
                Debug.LogWarning("[BramblelumeBuildTools] Build was cancelled by user.");
            }

            return false;
        }

        private static string[] GetEnabledScenePaths()
        {
            var scenes = EditorBuildSettings.scenes;
            var list = new List<string>();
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
