#if UNITY_EDITOR
using System.IO;
using Bramblelume.Enemies;
using Bramblelume.Level;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Sets up the Torch Quest gameplay mechanics at edit time (AGENTS.md Section 6):
    /// 1. Builds Assets/Game/Prefabs/Pickups/Torch.prefab & Assets/Resources/Pickups/Torch.prefab
    /// 2. Wires drop prefabs (Torch, Coin, Apple, Gem) into all Enemy prefabs
    /// 3. Adds editable world-space InteractPrompt to LanternPost_Goal prefabs
    /// 4. Rebuilds Canvas_GameplayHUD (2-slot Inventory Pouch + LIGHT button)
    /// 5. Non-destructively relocates LanternPosts onto elevated peaks in Stages 1-4 & wires StageManager
    /// 6. Rebuilds Stage 5 & HowToPlay cleanly in deterministic order.
    /// </summary>
    public static class BramblelumeTorchQuestSetup
    {
        private const string TorchPrefabPath = "Assets/Game/Prefabs/Pickups/Torch.prefab";
        private const string TorchResourcePrefabPath = "Assets/Resources/Pickups/Torch.prefab";
        private const string TorchTexturePath = "Assets/Cainos/Pixel Art Platformer - Village Props/Texture/TX Village Props.png";
        private const string TorchSpriteName = "TX Village Props - Torch";
        private const string GlowHaloPngPath = "Assets/Game/Art/VFX/LanternGlow.png";
        private const string FontPath = "Assets/HearthPixelFont/Hearth/Hearth TMP.asset";

        [InitializeOnLoadMethod]
        private static void RegisterAutoSetup()
        {
            EditorApplication.update += RunOnceWhenNotInPlaymode;
        }

        private static void RunOnceWhenNotInPlaymode()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying || EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                return;
            }

            EditorApplication.update -= RunOnceWhenNotInPlaymode;

            const string setupKey = "Bramblelume_TorchQuest_AllScenes_V5_AudioAndModularTerrain";
            if (!EditorPrefs.GetBool(setupKey, false))
            {
                if (EditorSceneManager.GetActiveScene().isDirty)
                {
                    Debug.LogWarning("[TorchQuestSetup] Active scene has unsaved changes; run Tools > Bramblelume > Setup Torch Quest, Enemy Drops & Sky Shrines manually after saving.");
                    return;
                }

                EditorPrefs.SetBool(setupKey, true);
                EditorPrefs.SetBool("Bramblelume_CollectablesAndFire001_V1_Safe", true);
                SetupTorchQuestAll();
                return;
            }

            // Safe, non-destructive one-shot upgrade for Collectables Audio + URP 2D Fire 001 prefabs (never overwrites stages)
            const string safeAssetsKey = "Bramblelume_CollectablesAndFire001_V2_GemSfx";
            if (!EditorPrefs.GetBool(safeAssetsKey, false))
            {
                EditorPrefs.SetBool(safeAssetsKey, true);
                ApplyCollectablesAndFire001Safe();
            }
        }

        [MenuItem("Tools/Bramblelume/Apply Collectables Audio & Fire 001 VFX (Safe, Non-Destructive)", false, 53)]
        public static void ApplyCollectablesAndFire001Safe()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[TorchQuestSetup] Stop Play Mode before applying Collectables Audio & Fire 001 VFX.");
                return;
            }

            BramblelumeAudioSetup.BuildAudioCatalogAndConfigureImports();
            Sprite glowSprite = EnsureGlowHaloSprite();
            GameObject torchPrefab = BuildTorchPrefabs(glowSprite);
            WireAllEnemyDropPrefabs(torchPrefab);
            UpgradeLanternPrefabs(glowSprite);
            BuildReusableFire001CampfirePrefab();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=#FFAA33>[TorchQuestSetup] Applied Collectables Sound Pack (Coins/Gems/Keys/UI) & URP 2D Fire 001 VFX (Torch, LanternPost_Goal, Fire001_Campfire_2D) without modifying any stage layouts!</color>");
        }

        [MenuItem("Tools/Bramblelume/Setup Torch Quest, Enemy Drops & Sky Shrines", false, 154)]
        public static void SetupTorchQuestAll()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[TorchQuestSetup] Cannot run setup during Play Mode.");
                return;
            }

            Scene activeScene = SceneManager.GetActiveScene();
            string prevScenePath = activeScene.path;

            // -1. Configure AudioImporter settings & rebuild Resources/Audio/BramblelumeAudioCatalog.asset
            BramblelumeAudioSetup.BuildAudioCatalogAndConfigureImports();

            // 0. Ensure crisp radial glow sprite asset exists + upgrade composite platform chunk prefabs with [SelectionBase]
            Sprite glowSprite = EnsureGlowHaloSprite();
            BramblelumeEnvironmentBuilder.RebuildPlatformChunkPrefabsOnly();

            // 1. Build Torch Pickup Prefab (+ Resources copy for Android runtime fallback)
            GameObject torchPrefab = BuildTorchPrefabs(glowSprite);

            // 2. Wire drop prefabs onto Enemy prefabs so mobile builds work without AssetDatabase
            WireAllEnemyDropPrefabs(torchPrefab);

            // 3. Upgrade LanternPost_Goal prefabs with URP materials, Fire 001 flame & Global Light safety
            UpgradeLanternPrefabs(glowSprite);
            BuildReusableFire001CampfirePrefab();

            // 4. Rebuild Canvas_GameplayHUD (Dynamic Key Slot + Torch Slot + LIGHT button + Settings Music Selector)
            EditorPrefs.SetBool("Bramblelume_HUD_InGameSettings_V20_MusicSelector", true);
            BramblelumeHUDBuilder.BuildHUDPrefab();

            // 5. Mark individual auto-build keys so each builder doesn't fire redundantly, then build all scenes cleanly
            EditorPrefs.SetBool("Bramblelume_SettingsScene_Built_V8_MusicSelector", true);
            EditorPrefs.SetBool("Bramblelume_Stage1_LayoutJSON_V5_Modular", true);
            EditorPrefs.SetBool("Bramblelume_Stage2_Modular_V5", true);
            EditorPrefs.SetBool("Bramblelume_Stage3_Modular_V9", true);
            EditorPrefs.SetBool("Bramblelume_Stage4Scene_Built_V11_Modular", true);
            EditorPrefs.SetBool("Bramblelume_Stage5Scene_Built_V13_Modular", true);
            EditorPrefs.SetBool("Bramblelume_HowToPlayScene_Built_V9_LitDojo", true);
            EditorPrefs.SetBool("Bramblelume_MenuScene_Built_V8_AudioAndCredits", true);

            BramblelumeSettingsBuilder.BuildSettingsScene();
            BramblelumeStage1Builder.BuildStage1();
            BramblelumeStage2Builder.BuildStage2();
            BramblelumeStage3Builder.BuildStage3();
            BramblelumeStage4Builder.BuildStage4();
            BramblelumeStage5Builder.BuildStage5();
            BramblelumeHowToPlayBuilder.BuildHowToPlayScene();
            BramblelumeStagePreviewBuilder.CaptureAllStagePreviews();
            BramblelumeMenuBuilder.BuildMenuScene();

            BramblelumeBuildTools.ConfigureBuildScenes();
            AssetDatabase.SaveAssets();

            // Restore the scene the user originally had open
            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            Debug.Log("<color=#FFD700>[BramblelumeTorchQuestSetup] V5 Complete: Audio Catalog (50 tracks + 4 SFX packs), Settings Music Selector, and Modular Editable Terrain across Stages 1-5!</color>");
        }

        private static GameObject BuildTorchPrefabs(Sprite glowSprite)
        {
            EnsureFolder("Assets/Game/Prefabs", "Pickups");
            EnsureFolder("Assets", "Resources");
            EnsureFolder("Assets/Resources", "Pickups");

            Sprite torchSprite = LoadSubSprite(TorchTexturePath, TorchSpriteName);
            if (torchSprite == null)
            {
                torchSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/PixelUIIconsFree/Icons/stats/energy.png");
            }

            GameObject temp = new GameObject("Torch");
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) temp.layer = pickupLayer;
            temp.transform.localScale = new Vector3(1.55f, 1.55f, 1f);

            CircleCollider2D col = temp.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.42f;

            Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");

            SpriteRenderer sr = temp.AddComponent<SpriteRenderer>();
            sr.sprite = torchSprite;
            if (unlitMat != null) sr.sharedMaterial = unlitMat;
            sr.sortingLayerName = "Pickups";
            sr.sortingOrder = 2;
            sr.color = Color.white;

            // Warm unlit radial sprite halo (never uses Point Light2D so Torch pickups never darken any scene!)
            if (glowSprite != null)
            {
                GameObject haloGO = new GameObject("Torch_Halo");
                haloGO.transform.SetParent(temp.transform, false);
                haloGO.transform.localPosition = new Vector3(0f, 0.22f, 0f);
                haloGO.transform.localScale = new Vector3(1.15f, 1.15f, 1f);
                SpriteRenderer haloSr = haloGO.AddComponent<SpriteRenderer>();
                haloSr.sprite = glowSprite;
                if (unlitMat != null) haloSr.sharedMaterial = unlitMat;
                haloSr.color = new Color(1f, 0.78f, 0.25f, 0.50f);
                haloSr.sortingLayerName = "Pickups";
                haloSr.sortingOrder = 1;
            }

            // Calibrated URP 2D Fire 001 flame atop Torch tip (compact, Smoke disabled for crisp pixel readability)
            AttachCalibratedFire001(
                temp.transform,
                "Fire001_TorchFlame",
                new Vector3(0f, 0.24f, -0.02f),
                0.16f,
                "Pickups",
                3,
                includeSmoke: false,
                smokeScaleMultiplier: 0f,
                playOnAwake: true);

            Pickup pickup = temp.AddComponent<Pickup>();
            SerializedObject so = new SerializedObject(pickup);
            SerializedProperty typeProp = so.FindProperty("type");
            if (typeProp != null) typeProp.enumValueIndex = (int)Pickup.PickupType.Torch;
            SerializedProperty valProp = so.FindProperty("value");
            if (valProp != null) valProp.intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(temp, TorchPrefabPath);
            PrefabUtility.SaveAsPrefabAsset(temp, TorchResourcePrefabPath);
            Object.DestroyImmediate(temp);
            return savedPrefab;
        }

        private static void WireAllEnemyDropPrefabs(GameObject torchPrefab)
        {
            GameObject coinPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Coin.prefab");
            GameObject applePrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Apple.prefab");
            GameObject gemPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Gem.prefab");

            string[] enemyPrefabs = new string[]
            {
                "Assets/Game/Prefabs/Enemies/Bat.prefab",
                "Assets/Game/Prefabs/Enemies/Mimic.prefab",
                "Assets/Game/Prefabs/Enemies/Rat.prefab",
                "Assets/Game/Prefabs/Enemies/Slime.prefab",
                "Assets/Game/Prefabs/Enemies/Warden.prefab"
            };

            foreach (string path in enemyPrefabs)
            {
                if (!File.Exists(path)) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                if (root == null) continue;

                EnemyDrops drops = root.GetComponent<EnemyDrops>();
                if (drops != null)
                {
                    SerializedObject so = new SerializedObject(drops);
                    AssignIfUnset(so, "coinPrefab", coinPrefab);
                    AssignIfUnset(so, "applePrefab", applePrefab);
                    AssignIfUnset(so, "gemPrefab", gemPrefab);
                    SerializedProperty tp = so.FindProperty("torchPrefab");
                    if (tp != null) tp.objectReferenceValue = torchPrefab;
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void UpgradeLanternPrefabs(Sprite glowSprite)
        {
            const string roadLampPath = "Assets/Cainos/Pixel Art Platformer - Village Props/Prefab/PF Village Props - Road Lamp.prefab";
            string[] lanternPaths = new string[]
            {
                "Assets/Game/Prefabs/Stage1_Kit/04_Checkpoints_Goals/LanternPost_Goal.prefab",
                "Assets/Game/Prefabs/Environment/Shared/LanternPost_Goal.prefab"
            };

            GameObject roadLampPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(roadLampPath);
            TMP_FontAsset font = BramblelumeUITheme.LoadHearthFont();

            string spriteLitPath = AssetDatabase.GUIDToAssetPath("a97c105638bdf8b4a8650670310a4cd3");
            Material spriteLitMat = !string.IsNullOrEmpty(spriteLitPath) ? AssetDatabase.LoadAssetAtPath<Material>(spriteLitPath) : null;
            Material unlitSpriteMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");
            string particlesUnlitPath = AssetDatabase.GUIDToAssetPath("e823cd5b5d27c0f4b8256e7c12ee3e6d");
            Material particlesUnlitMat = !string.IsNullOrEmpty(particlesUnlitPath) ? AssetDatabase.LoadAssetAtPath<Material>(particlesUnlitPath) : unlitSpriteMat;

            if (roadLampPrefab == null)
            {
                Debug.LogWarning($"[TorchQuestSetup] Base Road Lamp prefab not found at {roadLampPath}.");
                return;
            }

            foreach (string path in lanternPaths)
            {
                string dir = Path.GetDirectoryName(path)?.Replace('\\', '/');
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                // Rebuild cleanly from the source Road Lamp prefab so zero corrupt/duplicate YAML components remain
                GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(roadLampPrefab);
                if (root == null) continue;
                PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);

                root.name = "LanternPost_Goal";
                root.tag = "LanternPost";

                foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    sr.sortingLayerName = "Decor";
                    bool isFlame = sr.gameObject.name == "Lamp Lit";
                    sr.sortingOrder = isFlame ? 4 : 2;
                    if (isFlame && unlitSpriteMat != null)
                    {
                        sr.sharedMaterial = unlitSpriteMat; // Keep flame blazing unlit bright gold
                    }
                    else if (spriteLitMat != null)
                    {
                        sr.sharedMaterial = spriteLitMat;
                    }
                }

                Transform litTr = root.transform.Find("Lit");
                GameObject litGO = litTr != null ? litTr.gameObject : null;
                Light2D pointLight = null;
                GameObject glowParticles = null;
                SpriteRenderer haloRenderer = null;

                if (litGO != null)
                {
                    litGO.SetActive(false);

                    // Warm additive radial point light (LanternPost.cs ensures a Global Light 2D is active before enabling)
                    pointLight = litGO.GetComponent<Light2D>();
                    if (pointLight == null) pointLight = litGO.AddComponent<Light2D>();
                    pointLight.lightType = Light2D.LightType.Point;
                    pointLight.color = new Color(1f, 0.85f, 0.42f, 1f);
                    pointLight.intensity = 0.85f;
                    pointLight.pointLightInnerRadius = 1.2f;
                    pointLight.pointLightOuterRadius = 5.5f;
                    pointLight.falloffIntensity = 0.4f;
                    pointLight.enabled = false;

                    // Radial Golden Ignition Halo SpriteRenderer
                    if (glowSprite != null)
                    {
                        GameObject haloGO = new GameObject("IgnitionHalo");
                        haloGO.transform.SetParent(litTr, false);
                        haloGO.transform.localPosition = new Vector3(0f, -0.05f, 0f);
                        haloGO.transform.localScale = new Vector3(1.35f, 1.35f, 1f);
                        haloGO.SetActive(false);

                        haloRenderer = haloGO.AddComponent<SpriteRenderer>();
                        haloRenderer.sprite = glowSprite;
                        if (unlitSpriteMat != null) haloRenderer.sharedMaterial = unlitSpriteMat;
                        haloRenderer.color = new Color(1f, 0.85f, 0.35f, 0.7f);
                        haloRenderer.sortingLayerName = "Decor";
                        haloRenderer.sortingOrder = 3;
                    }

                    // Calibrated URP 2D Fire 001 blazing flame + sparks inside the hanging lamp upon ignition
                    AttachCalibratedFire001(
                        litTr,
                        "Fire001_LanternFlame",
                        new Vector3(0f, -0.08f, -0.02f),
                        0.34f,
                        "Decor",
                        5,
                        includeSmoke: true,
                        smokeScaleMultiplier: 0.45f,
                        playOnAwake: true);

                    // Upgrade Cainos particle glow + rising sparkles for URP 2D
                    Transform glowTr = litTr.Find("Glow");
                    if (glowTr != null)
                    {
                        glowParticles = glowTr.gameObject;
                        ParticleSystem ps = glowTr.GetComponent<ParticleSystem>();
                        ParticleSystemRenderer psr = glowTr.GetComponent<ParticleSystemRenderer>();
                        if (psr != null)
                        {
                            psr.sortingLayerName = "Decor";
                            psr.sortingOrder = 5;
                            if (particlesUnlitMat != null) psr.sharedMaterial = particlesUnlitMat;
                        }
                        if (ps != null)
                        {
                            var main = ps.main;
                            main.startColor = new Color(1f, 0.86f, 0.36f, 0.9f);
                            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.38f);
                            main.startLifetime = new ParticleSystem.MinMaxCurve(0.8f, 1.35f);
                            main.startSpeed = new ParticleSystem.MinMaxCurve(0.45f, 1.15f);
                            main.gravityModifier = -0.25f;

                            var emission = ps.emission;
                            emission.rateOverTime = 24f;
                            emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 16) });
                        }
                    }
                }

                BoxCollider2D box = root.GetComponent<BoxCollider2D>();
                if (box == null) box = root.AddComponent<BoxCollider2D>();
                box.isTrigger = true;
                box.offset = new Vector2(0.45f, 1.4f);
                box.size = new Vector2(2.4f, 3.0f);

                GameObject promptGO = new GameObject("InteractPrompt");
                promptGO.transform.SetParent(root.transform, false);
                promptGO.transform.localPosition = new Vector3(0.45f, 3.2f, -0.05f);
                promptGO.SetActive(false);

                TextMeshPro tmp = promptGO.AddComponent<TextMeshPro>();
                if (font != null) tmp.font = font;
                tmp.fontSize = 3.8f;
                tmp.fontStyle = FontStyles.Bold;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.color = new Color(1f, 0.95f, 0.48f, 1f);
                tmp.outlineWidth = 0.24f;
                tmp.outlineColor = new Color32(10, 12, 18, 255);
                tmp.text = "TAP LIGHT TO IGNITE";
                tmp.rectTransform.sizeDelta = new Vector2(7.5f, 1.8f);

                MeshRenderer mr = promptGO.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sortingLayerName = "UI";
                    mr.sortingOrder = 28;
                }

                LanternPost lp = root.GetComponent<LanternPost>();
                if (lp == null) lp = root.AddComponent<LanternPost>();
                SerializedObject so = new SerializedObject(lp);
                SerializedProperty lvg = so.FindProperty("litVisualGroup");
                if (lvg != null) lvg.objectReferenceValue = litGO;
                SerializedProperty lpl = so.FindProperty("litPointLight");
                if (lpl != null) lpl.objectReferenceValue = pointLight;
                SerializedProperty lhr = so.FindProperty("litHaloRenderer");
                if (lhr != null) lhr.objectReferenceValue = haloRenderer;
                SerializedProperty lpt = so.FindProperty("litParticles");
                if (lpt != null) lpt.objectReferenceValue = glowParticles;
                SerializedProperty rti = so.FindProperty("requireTorchItem");
                if (rti != null) rti.boolValue = true;
                SerializedProperty pr = so.FindProperty("promptRoot");
                if (pr != null) pr.objectReferenceValue = promptGO;
                SerializedProperty pt = so.FindProperty("promptText");
                if (pt != null) pt.objectReferenceValue = tmp;
                SerializedProperty cdel = so.FindProperty("completionDelay");
                if (cdel != null) cdel.floatValue = 1.65f;
                so.ApplyModifiedPropertiesWithoutUndo();

                PrefabUtility.SaveAsPrefabAsset(root, path);
                Object.DestroyImmediate(root);
            }
        }

        private static Sprite EnsureGlowHaloSprite()
        {
            EnsureFolder("Assets/Game", "Art");
            EnsureFolder("Assets/Game/Art", "VFX");

            if (!File.Exists(GlowHaloPngPath))
            {
                const int size = 64;
                Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float half = (size - 1) * 0.5f;
                Color32[] pixels = new Color32[size * size];

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dx = (x - half) / half;
                        float dy = (y - half) / half;
                        float dist = Mathf.Sqrt(dx * dx + dy * dy);
                        float falloff = Mathf.Clamp01(1f - dist);
                        float alpha = falloff * falloff * falloff;
                        pixels[y * size + x] = new Color(1f, 0.9f, 0.5f, alpha);
                    }
                }

                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(GlowHaloPngPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);

                AssetDatabase.ImportAsset(GlowHaloPngPath, ImportAssetOptions.ForceUpdate);
                TextureImporter importer = AssetImporter.GetAtPath(GlowHaloPngPath) as TextureImporter;
                if (importer != null)
                {
                    importer.textureType = TextureImporterType.Sprite;
                    importer.spriteImportMode = SpriteImportMode.Single;
                    importer.filterMode = FilterMode.Bilinear;
                    importer.mipmapEnabled = false;
                    importer.textureCompression = TextureImporterCompression.Uncompressed;
                    importer.spritePixelsPerUnit = 16f;
                    importer.alphaIsTransparency = true;
                    importer.SaveAndReimport();
                }
            }

            return AssetDatabase.LoadAssetAtPath<Sprite>(GlowHaloPngPath);
        }

        private static void AssignIfUnset(SerializedObject so, string propName, GameObject val)
        {
            if (val == null) return;
            SerializedProperty prop = so.FindProperty(propName);
            if (prop != null && prop.objectReferenceValue == null)
            {
                prop.objectReferenceValue = val;
            }
        }

        private static Sprite LoadSubSprite(string assetPath, string spriteName)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(assetPath);
            if (assets == null) return null;
            foreach (Object asset in assets)
            {
                if (asset is Sprite sprite && sprite.name == spriteName)
                {
                    return sprite;
                }
            }
            return null;
        }

        private static void EnsureFolder(string parent, string childName)
        {
            string combined = $"{parent}/{childName}";
            if (!AssetDatabase.IsValidFolder(combined))
            {
                AssetDatabase.CreateFolder(parent, childName);
            }
        }

        // =========================================================================
        // URP 2D CALIBRATION FOR N2STUDIO FIRE 001 (KEEPING Assets/N2Studio UNTOUCHED)
        // =========================================================================

        private const string Fire001SourcePrefabPath = "Assets/N2Studio/Prefabs/Fire001.prefab";
        private const string Fire001MatDir = "Assets/Game/Art/VFX/Fire001";
        private const string Fire001Campfire2DPath = "Assets/Game/Prefabs/Environment/Shared/Fire001_Campfire_2D.prefab";

        private static (Material fireMat, Material sparksMat, Material smokeMat) EnsureFire001Urp2DMaterials()
        {
            EnsureFolder("Assets/Game", "Art");
            EnsureFolder("Assets/Game/Art", "VFX");
            EnsureFolder("Assets/Game/Art/VFX", "Fire001");

            Texture2D fireTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/N2Studio/Textures/FireSeq1.png");
            Texture2D glowTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/N2Studio/Textures/PointGlow.png");
            Texture2D smokeTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/N2Studio/Textures/Smoke1.png");

            Shader urpParticlesUnlit = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (urpParticlesUnlit == null) urpParticlesUnlit = Shader.Find("Sprites/Default");

            Material fireMat = CreateOrUpdateUrp2DParticleMaterial(
                $"{Fire001MatDir}/Mat_Fire001_Fire_2D.mat", urpParticlesUnlit, fireTex,
                new Color(1.35f, 0.92f, 0.45f, 1f), additive: true);

            Material sparksMat = CreateOrUpdateUrp2DParticleMaterial(
                $"{Fire001MatDir}/Mat_Fire001_Sparks_2D.mat", urpParticlesUnlit, glowTex,
                new Color(1.4f, 0.95f, 0.45f, 1f), additive: true);

            Material smokeMat = CreateOrUpdateUrp2DParticleMaterial(
                $"{Fire001MatDir}/Mat_Fire001_Smoke_2D.mat", urpParticlesUnlit, smokeTex,
                new Color(0.55f, 0.48f, 0.45f, 0.34f), additive: false);

            return (fireMat, sparksMat, smokeMat);
        }

        private static Material CreateOrUpdateUrp2DParticleMaterial(string assetPath, Shader shader, Texture2D mainTex, Color baseColor, bool additive)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, assetPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
            }

            if (mainTex != null)
            {
                if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", mainTex);
                if (mat.HasProperty("_MainTex")) mat.SetTexture("_MainTex", mainTex);
            }

            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", baseColor);
            if (mat.HasProperty("_Color")) mat.SetColor("_Color", baseColor);

            // Configure URP Particles/Unlit transparent + additive/alpha blend so URP 2D Renderer draws it cleanly
            if (mat.HasProperty("_Surface")) mat.SetFloat("_Surface", 1f); // Transparent
            if (mat.HasProperty("_Blend")) mat.SetFloat("_Blend", additive ? 2f : 0f); // 2=Additive, 0=Alpha
            if (mat.HasProperty("_SrcBlend")) mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            if (mat.HasProperty("_DstBlend")) mat.SetFloat("_DstBlend", (float)(additive ? UnityEngine.Rendering.BlendMode.One : UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha));
            if (mat.HasProperty("_ZWrite")) mat.SetFloat("_ZWrite", 0f);
            if (mat.HasProperty("_ColorMode")) mat.SetFloat("_ColorMode", 0f); // Multiply with particle vertex color

            mat.SetOverrideTag("RenderType", "Transparent");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            if (additive)
            {
                mat.EnableKeyword("_BLENDMODE_ADD");
                mat.DisableKeyword("_BLENDMODE_ALPHA");
            }
            else
            {
                mat.EnableKeyword("_BLENDMODE_ALPHA");
                mat.DisableKeyword("_BLENDMODE_ADD");
            }

            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static GameObject AttachCalibratedFire001(
            Transform parent,
            string objectName,
            Vector3 localPosition,
            float uniformScale,
            string sortingLayerName,
            int baseSortingOrder,
            bool includeSmoke,
            float smokeScaleMultiplier,
            bool playOnAwake)
        {
            GameObject sourcePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(Fire001SourcePrefabPath);
            if (sourcePrefab == null)
            {
                Debug.LogWarning($"[TorchQuestSetup] Fire001 prefab not found at {Fire001SourcePrefabPath}.");
                return null;
            }

            var (fireMat, sparksMat, smokeMat) = EnsureFire001Urp2DMaterials();

            GameObject fireInst = (GameObject)PrefabUtility.InstantiatePrefab(sourcePrefab);
            if (fireInst == null) return null;

            PrefabUtility.UnpackPrefabInstance(fireInst, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            fireInst.name = objectName;
            fireInst.transform.SetParent(parent, false);
            fireInst.transform.localPosition = localPosition;
            fireInst.transform.localRotation = Quaternion.identity;
            fireInst.transform.localScale = Vector3.one * uniformScale;

            ParticleSystem[] systems = fireInst.GetComponentsInChildren<ParticleSystem>(true);
            for (int i = 0; i < systems.Length; i++)
            {
                ParticleSystem ps = systems[i];
                if (ps == null) continue;

                string lower = ps.gameObject.name.ToLowerInvariant();
                bool isSmoke = lower.Contains("smoke");
                bool isSparks = lower.Contains("spark");

                if (isSmoke && !includeSmoke)
                {
                    ps.gameObject.SetActive(false);
                    continue;
                }

                if (isSmoke && smokeScaleMultiplier > 0f && smokeScaleMultiplier < 0.99f)
                {
                    ps.transform.localScale *= smokeScaleMultiplier;
                }

                var main = ps.main;
                main.scalingMode = ParticleSystemScalingMode.Hierarchy;
                main.playOnAwake = playOnAwake;
                main.maxParticles = Mathf.Min(main.maxParticles, isSparks ? 30 : (isSmoke ? 16 : 24));

                ParticleSystemRenderer psr = ps.GetComponent<ParticleSystemRenderer>();
                if (psr != null)
                {
                    psr.sortingLayerName = sortingLayerName;
                    psr.sortingOrder = isSmoke ? baseSortingOrder - 1 : (isSparks ? baseSortingOrder + 1 : baseSortingOrder);
                    psr.sharedMaterial = isSmoke ? smokeMat : (isSparks ? sparksMat : fireMat);
                }
            }

            return fireInst;
        }

        private static void BuildReusableFire001CampfirePrefab()
        {
            if (!File.Exists(Fire001SourcePrefabPath)) return;

            EnsureFolder("Assets/Game/Prefabs", "Environment");
            EnsureFolder("Assets/Game/Prefabs/Environment", "Shared");

            GameObject root = new GameObject("Fire001_Campfire_2D");
            root.AddComponent<EditablePlatformChunk>();
            AttachCalibratedFire001(
                root.transform,
                "Fire001_VFX",
                Vector3.zero,
                0.45f,
                "Decor",
                4,
                includeSmoke: true,
                smokeScaleMultiplier: 0.65f,
                playOnAwake: true);

            PrefabUtility.SaveAsPrefabAsset(root, Fire001Campfire2DPath);
            Object.DestroyImmediate(root);
        }
    }
}
#endif
