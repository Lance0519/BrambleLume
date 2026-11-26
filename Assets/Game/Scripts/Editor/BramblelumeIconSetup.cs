using System.IO;
using UnityEditor;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Configures the game logo as the official Android App Icon, Default Application Icon,
    /// and Splash Screen Logo in Unity PlayerSettings (AGENTS.md & Concept 10).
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

            // 3. Set Splash Screen Logo
            Sprite logoSprite = AssetDatabase.LoadAssetAtPath<Sprite>(LogoPath);
            if (logoSprite != null)
            {
                PlayerSettings.SplashScreenLogo splashLogo = PlayerSettings.SplashScreenLogo.Create(2.5f, logoSprite);
                PlayerSettings.SplashScreen.logos = new PlayerSettings.SplashScreenLogo[] { splashLogo };
            }

            // 4. Ensure Company & Product Name
            PlayerSettings.companyName = "Justine Martin & Jaron Condes";
            PlayerSettings.productName = "Bramblelume";

            AssetDatabase.SaveAssets();
            Debug.Log("[BramblelumeIconSetup] Successfully applied Logo as Default Icon, Android App Icon, and Splash Screen Logo!");
        }
    }
}
