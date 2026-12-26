using UnityEngine;

namespace Bramblelume.Core
{
    /// <summary>
    /// Automatically disables Unity's verbose runtime logger in non-development Release builds
    /// to eliminate Android logcat I/O and string formatting overhead during gameplay.
    /// Unity Editor and Development test builds retain full console logging.
    /// </summary>
    public static class ReleaseLogGuard
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureReleaseLogging()
        {
            if (!Application.isEditor && !Debug.isDebugBuild)
            {
                Debug.unityLogger.logEnabled = false;
            }
        }
    }
}
