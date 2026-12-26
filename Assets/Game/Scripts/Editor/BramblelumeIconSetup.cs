using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Configures the game logo as the official Android App Icon and Default Application Icon
    /// in Unity PlayerSettings (AGENTS.md & Concept 10). Custom splash screen logos are kept cleared.
    /// </summary>
    [InitializeOnLoad]
    public static class BramblelumeIconSetup
    {
        private const string LogoPath = "Assets/Game/Art/Logo/Logo.png";
        private const string AppIconPath = "Assets/Game/Art/Logo/AppIcon_512.png";

        [InitializeOnLoadMethod]
        private static void AutoApplyIcon()
        {
            EditorApplication.delayCall += () =>
            {
                ApplyIcons();
            };
        }

        [MenuItem("Tools/Bramblelume/Apply Game Logo and App Icon", false, 55)]
        public static void ApplyIcons()
        {
            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (iconTex == null)
            {
                iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>(LogoPath);
            }

            if (iconTex == null)
            {
                Debug.LogWarning("[BramblelumeIconSetup] Logo texture not found at " + AppIconPath);
                return;
            }

            // 1. Set Default App Icon for all platforms
            Texture2D[] defaultIcons = new Texture2D[] { iconTex };
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, defaultIcons, IconKind.Application);

            // 2. Set Android App Icons
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Android, defaultIcons, IconKind.Application);

            // 3. Keep custom splash screen logos cleared (App Icon only; no custom startup splash logo)
            PlayerSettings.SplashScreen.logos = System.Array.Empty<PlayerSettings.SplashScreenLogo>();

            // 4. Ensure Company & Product Name
            PlayerSettings.companyName = "Justine Martin & Jaron Condes";
            PlayerSettings.productName = "Bramblelume";

            AssetDatabase.SaveAssets();
            Debug.Log("[BramblelumeIconSetup] Successfully applied Logo as Default Icon and Android App Icon (custom splash logo cleared).");
        }
    }
}
