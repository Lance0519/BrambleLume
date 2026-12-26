#if UNITY_EDITOR
using System.IO;
using Bramblelume.Level;
using Bramblelume.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Restores full bright Act I (Stages 1-5 &amp; HowToPlay) daylight lighting and cleans Act I prefabs
    /// after deferring the Dim Light &amp; Last Ember mechanic to future Act II-III (Stages 6-10).
    /// Non-destructive: skips dirty scenes and never deletes user-created scene objects (AGENTS.md §6).
    /// </summary>
    public static class BramblelumeLightingSetup
    {
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";
        private const string KitPlayerPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/07_Player_Camera_HUD/Player.prefab";
        private const string LanternPrefabPath = "Assets/Game/Prefabs/Level/LanternPost_Goal.prefab";
        private const string KitLanternPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals/LanternPost_Goal.prefab";
        private const string CheckpointPrefabPath = "Assets/Game/Prefabs/Level/Checkpoint_Sign.prefab";
        private const string KitCheckpointPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals/Checkpoint_Sign.prefab";
        private const string TorchPrefabPath = "Assets/Game/Prefabs/Pickups/Torch.prefab";
        private const string ResourcesTorchPrefabPath = "Assets/Resources/Pickups/Torch.prefab";

        [InitializeOnLoadMethod]
        private static void RegisterAutoRestore()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
                    return;

                const string restoreKey = "Bramblelume_Lighting_V2_RestoreActIBrightLighting";
                if (EditorPrefs.GetBool(restoreKey, false)) return;

                Scene activeScene = EditorSceneManager.GetActiveScene();
                if (activeScene.isDirty)
                {
                    Debug.LogWarning("[BramblelumeLightingSetup] Active scene has unsaved changes; run Tools > Bramblelume > Restore Bright Lighting (Act I Stages 1-5) after saving.");
                    return;
                }

                EditorPrefs.SetBool(restoreKey, true);
                RestoreBrightLightingActI();
            };
        }

        [MenuItem("Tools/Bramblelume/Restore Bright Lighting (Act I Stages 1-5)", false, 165)]
        public static void RestoreBrightLightingActI()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BramblelumeLightingSetup] Cannot modify lighting during Play Mode.");
                return;
            }

            Scene originalScene = EditorSceneManager.GetActiveScene();
            if (originalScene.isDirty)
            {
                Debug.LogWarning("[BramblelumeLightingSetup] Save your open scene first before running Restore Bright Lighting.");
                return;
            }

            string prevPath = originalScene.path;

            int restoredData = RestoreActIStageDataAssets();
            RemoveEmberLightFromPlayerPrefab(PlayerPrefabPath);
            RemoveEmberLightFromPlayerPrefab(KitPlayerPrefabPath);
            RemoveChildLightFromPrefab(LanternPrefabPath, "Unlit_GuideLight", typeof(LanternPost), "unlitGuideLight");
            RemoveChildLightFromPrefab(KitLanternPrefabPath, "Unlit_GuideLight", typeof(LanternPost), "unlitGuideLight");
            RemoveChildLightFromPrefab(CheckpointPrefabPath, "Checkpoint_Light", typeof(Checkpoint), "checkpointLight");
            RemoveChildLightFromPrefab(KitCheckpointPrefabPath, "Checkpoint_Light", typeof(Checkpoint), "checkpointLight");
            RemoveChildLightFromPrefab(TorchPrefabPath, "Torch_BeaconLight", null, null);
            RemoveChildLightFromPrefab(ResourcesTorchPrefabPath, "Torch_BeaconLight", null, null);

            int restoredScenes = RestoreActIStageScenes(prevPath);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"<color=#00FF00>[BramblelumeLightingSetup] Act I bright lighting restored: {restoredData} StageData assets, prefabs cleaned, and {restoredScenes} scenes set to bright Global Light2D (1.0).</color>");
        }

        private static int RestoreActIStageDataAssets()
        {
            int count = 0;
            for (int stageNum = 1; stageNum <= 5; stageNum++)
            {
                string path = $"Assets/Game/Data/StageData/StageData_0{stageNum}.asset";
                StageData data = AssetDatabase.LoadAssetAtPath<StageData>(path);
                if (data == null) continue;

                SerializedObject so = new SerializedObject(data);
                SerializedProperty useDim = so.FindProperty("useDimAtmosphere");
                if (useDim != null) useDim.boolValue = false;
                SetColor(so, "dimAmbientColor", Color.white);
                SetFloat(so, "dimAmbientIntensity", 1.0f);
                SetColor(so, "litAmbientColor", Color.white);
                SetFloat(so, "litAmbientIntensity", 1.0f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(data);
                count++;
            }
            return count;
        }

        private static void RemoveEmberLightFromPlayerPrefab(string prefabPath)
        {
            if (!File.Exists(prefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            bool modified = false;
            try
            {
                PlayerEmberLight emberComp = root.GetComponent<PlayerEmberLight>();
                if (emberComp != null)
                {
                    Object.DestroyImmediate(emberComp, true);
                    modified = true;
                }

                Transform lightTr = root.transform.Find("Hero_EmberLight");
                if (lightTr != null)
                {
                    Object.DestroyImmediate(lightTr.gameObject);
                    modified = true;
                }

                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void RemoveChildLightFromPrefab(string prefabPath, string childName, System.Type ownerCompType, string serializedPropName)
        {
            if (!File.Exists(prefabPath)) return;

            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            bool modified = false;
            try
            {
                if (ownerCompType != null && !string.IsNullOrEmpty(serializedPropName))
                {
                    Component comp = root.GetComponent(ownerCompType);
                    if (comp != null)
                    {
                        SerializedObject so = new SerializedObject(comp);
                        SerializedProperty prop = so.FindProperty(serializedPropName);
                        if (prop != null && prop.objectReferenceValue != null)
                        {
                            prop.objectReferenceValue = null;
                            so.ApplyModifiedPropertiesWithoutUndo();
                            modified = true;
                        }
                    }
                }

                Transform childTr = root.transform.Find(childName);
                if (childTr != null)
                {
                    Object.DestroyImmediate(childTr.gameObject);
                    modified = true;
                }

                if (modified)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static int RestoreActIStageScenes(string prevPath)
        {
            string[] scenePaths = new string[]
            {
                "Assets/Game/Scenes/Stage_01.unity",
                "Assets/Game/Scenes/Stage_02.unity",
                "Assets/Game/Scenes/Stage_03.unity",
                "Assets/Game/Scenes/Stage_04.unity",
                "Assets/Game/Scenes/Stage_05.unity",
                "Assets/Game/Scenes/HowToPlay.unity"
            };

            int restored = 0;
            foreach (string path in scenePaths)
            {
                if (!File.Exists(path)) continue;

                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                bool sceneDirty = false;

                StageAtmosphereController[] controllers = Object.FindObjectsByType<StageAtmosphereController>(FindObjectsInactive.Include);
                for (int i = 0; i < controllers.Length; i++)
                {
                    if (controllers[i] != null)
                    {
                        Object.DestroyImmediate(controllers[i]);
                        sceneDirty = true;
                    }
                }

                Light2D globalLight = null;
                foreach (Light2D light in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include))
                {
                    if (light != null && light.lightType == Light2D.LightType.Global)
                    {
                        globalLight = light;
                        break;
                    }
                }

                if (globalLight == null)
                {
                    GameObject lightGO = new GameObject("Global_Light2D");
                    globalLight = lightGO.AddComponent<Light2D>();
                    globalLight.lightType = Light2D.LightType.Global;
                    sceneDirty = true;
                }

                if (globalLight.color != Color.white || !Mathf.Approximately(globalLight.intensity, 1.0f))
                {
                    globalLight.color = Color.white;
                    globalLight.intensity = 1.0f;
                    EditorUtility.SetDirty(globalLight);
                    sceneDirty = true;
                }

                if (sceneDirty)
                {
                    EditorSceneManager.MarkSceneDirty(scene);
                    EditorSceneManager.SaveScene(scene);
                    restored++;
                }
            }

            if (!string.IsNullOrEmpty(prevPath) && File.Exists(prevPath))
            {
                EditorSceneManager.OpenScene(prevPath, OpenSceneMode.Single);
            }

            return restored;
        }

        private static void SetColor(SerializedObject so, string propName, Color value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.colorValue = value;
        }

        private static void SetFloat(SerializedObject so, string propName, float value)
        {
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null) prop.floatValue = value;
        }
    }
}
#endif
