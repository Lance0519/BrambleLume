using System.IO;
using Bramblelume.Core;
using Bramblelume.Player;
using UnityEditor;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Editor utility for configuring Bramblelume project tags, layers, sorting layers, 
    /// folder hierarchy, asset organization, and building the Player prefab according to BRAMBLELUME_GAME_CONCEPT.md.
    /// </summary>
    public static class BramblelumeProjectSetup
    {
        private static readonly string[] RequiredTags = new string[]
        {
            "Player",
            "Enemy",
            "Checkpoint",
            "LanternPost"
        };

        private static readonly (int index, string name)[] RequiredLayers = new (int, string)[]
        {
            (8, "Ground"),
            (9, "Platform"),
            (10, "Player"),
            (11, "Enemy"),
            (12, "Hazard"),
            (13, "Pickup"),
            (14, "Trigger"),
            (15, "PlayerAttack"),
            (16, "EnemyAttack")
        };

        private static readonly string[] RequiredSortingLayers = new string[]
        {
            "Default",
            "BackgroundFar",
            "BackgroundMid",
            "BackgroundNear",
            "DirtBackground",
            "Ground",
            "Decor",
            "Pickups",
            "Enemies",
            "Player",
            "VFX",
            "Foreground",
            "UI"
        };

        private static readonly string[] ProjectFolders = new string[]
        {
            "Assets/ThirdParty",
            "Assets/Game/Art",
            "Assets/Game/Audio/Music",
            "Assets/Game/Audio/Sfx",
            "Assets/Game/Data/StageData",
            "Assets/Game/Data/EnemyData",
            "Assets/Game/Data/TipData",
            "Assets/Game/Data/Config",
            "Assets/Game/Prefabs/Player",
            "Assets/Game/Prefabs/Enemies",
            "Assets/Game/Prefabs/Hazards",
            "Assets/Game/Prefabs/Pickups",
            "Assets/Game/Prefabs/Level",
            "Assets/Game/Prefabs/UI",
            "Assets/Game/Prefabs/FX",
            "Assets/Game/Scenes",
            "Assets/Game/Scripts/Core",
            "Assets/Game/Scripts/Player",
            "Assets/Game/Scripts/Enemies",
            "Assets/Game/Scripts/Level",
            "Assets/Game/Scripts/UI",
            "Assets/Game/Scripts/Audio",
            "Assets/Game/Scripts/Save",
            "Assets/Game/Scripts/Editor",
            "Assets/Game/Fonts"
        };

        private static readonly (string source, string target)[] ThirdPartyPacks = new (string, string)[]
        {
            ("Assets/Hero Knight - Pixel Art", "Assets/ThirdParty/Hero Knight - Pixel Art"),
            ("Assets/Monsters Creatures Fantasy 2", "Assets/ThirdParty/Monsters Creatures Fantasy 2"),
            ("Assets/2D Pixel Art Platformer Biome - American Forest", "Assets/ThirdParty/2D Pixel Art Platformer Biome - American Forest"),
            ("Assets/BigManJD", "Assets/ThirdParty/BigManJD"),
            ("Assets/PixelUIIconsFree", "Assets/ThirdParty/PixelUIIconsFree"),
            ("Assets/OArielG", "Assets/ThirdParty/OArielG"),
            ("Assets/UI button pack 2", "Assets/ThirdParty/UI button pack 2")
        };

        private const string PlayerConfigPath = "Assets/Game/Data/Config/PlayerConfig.asset";
        private const string PlayerPrefabPath = "Assets/Game/Prefabs/Player/Player.prefab";

        [MenuItem("Tools/Bramblelume/Setup Project (Folders, Layers, Tags)", false, 10)]
        public static void SetupProject()
        {
            Undo.SetCurrentGroupName("Bramblelume Project Setup");
            int undoGroup = Undo.GetCurrentGroup();

            CreateFolders();
            SetupTagManager();
            ConfigurePhysics2DMatrix();
            EnsurePlayerConfig();

            Undo.CollapseUndoOperations(undoGroup);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[Bramblelume] Project setup completed successfully (Folders, Tags, Layers, Sorting Layers, Physics2D Matrix, PlayerConfig).");
        }

        [MenuItem("Tools/Bramblelume/Organize ThirdParty Packs", false, 11)]
        public static void OrganizeThirdPartyPacks()
        {
            if (!AssetDatabase.IsValidFolder("Assets/ThirdParty"))
            {
                AssetDatabase.CreateFolder("Assets", "ThirdParty");
            }

            int movedCount = 0;
            foreach (var pack in ThirdPartyPacks)
            {
                if (AssetDatabase.IsValidFolder(pack.source))
                {
                    if (AssetDatabase.IsValidFolder(pack.target))
                    {
                        Debug.LogWarning($"[Bramblelume] Destination folder already exists: {pack.target}. Skipping {pack.source}.");
                        continue;
                    }

                    string error = AssetDatabase.MoveAsset(pack.source, pack.target);
                    if (string.IsNullOrEmpty(error))
                    {
                        Debug.Log($"[Bramblelume] Moved: {pack.source} -> {pack.target}");
                        movedCount++;
                    }
                    else
                    {
                        Debug.LogError($"[Bramblelume] Error moving {pack.source}: {error}");
                    }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Bramblelume] ThirdParty organization complete. Moved {movedCount} folders.");
        }

        [MenuItem("Tools/Bramblelume/Build Hero Prefab", false, 20)]
        public static void BuildHeroPrefab()
        {
            Undo.SetCurrentGroupName("Build Hero Prefab");
            int undoGroup = Undo.GetCurrentGroup();

            PlayerConfig config = EnsurePlayerConfig();

            // Root GameObject
            GameObject root = new GameObject("Player");
            root.tag = "Player";
            root.transform.localScale = new Vector3(1.55f, 1.55f, 1f);
            int playerLayer = LayerMask.NameToLayer("Player");
            if (playerLayer != -1) root.layer = playerLayer;

            // Physics Rigidbody2D
            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;
            rb.gravityScale = 2f;

            // Main Body Collider (Capsule for smooth platform movement, offset calibrated to boot pixels so player does not float)
            CapsuleCollider2D bodyCollider = root.AddComponent<CapsuleCollider2D>();
            bodyCollider.size = new Vector2(0.5f, 1.35f);
            bodyCollider.offset = new Vector2(0f, 0.725f);

            // SpriteRenderer
            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sortingLayerName = "Player";
            Sprite heroSprite = FindFirstHeroSprite();
            if (heroSprite != null)
            {
                sr.sprite = heroSprite;
            }

            // Animator
            Animator animator = root.AddComponent<Animator>();
            RuntimeAnimatorController animController = FindHeroAnimatorController();
            if (animController != null)
            {
                animator.runtimeAnimatorController = animController;
            }

            // Sensors (GroundCheck & WallCheck)
            GameObject groundCheck = new GameObject("GroundCheck");
            groundCheck.transform.SetParent(root.transform);
            groundCheck.transform.localPosition = new Vector3(0f, 0.05f, 0f);

            GameObject wallCheck = new GameObject("WallCheck");
            wallCheck.transform.SetParent(root.transform);
            wallCheck.transform.localPosition = new Vector3(0f, 0.6f, 0f);

            // Hurtbox Child
            GameObject hurtboxObj = new GameObject("Hurtbox");
            hurtboxObj.transform.SetParent(root.transform);
            hurtboxObj.transform.localPosition = Vector3.zero;
            if (playerLayer != -1) hurtboxObj.layer = playerLayer;

            BoxCollider2D hurtCollider = hurtboxObj.AddComponent<BoxCollider2D>();
            hurtCollider.isTrigger = true;
            hurtCollider.size = new Vector2(0.45f, 1.25f);
            hurtCollider.offset = new Vector2(0f, 0.65f);
            Hurtbox hurtbox = hurtboxObj.AddComponent<Hurtbox>();

            // SwordHitbox Child
            GameObject swordHitboxObj = new GameObject("SwordHitbox");
            swordHitboxObj.transform.SetParent(root.transform);
            swordHitboxObj.transform.localPosition = Vector3.zero;
            int attackLayer = LayerMask.NameToLayer("PlayerAttack");
            if (attackLayer != -1) swordHitboxObj.layer = attackLayer;

            BoxCollider2D hitCollider = swordHitboxObj.AddComponent<BoxCollider2D>();
            hitCollider.isTrigger = true;
            hitCollider.size = new Vector2(0.7f, 0.9f);
            hitCollider.offset = new Vector2(0.5f, 0.6f);
            Hitbox swordHitbox = swordHitboxObj.AddComponent<Hitbox>();

            // Block Effect Child
            GameObject blockEffect = new GameObject("BlockEffect");
            blockEffect.transform.SetParent(root.transform);
            blockEffect.transform.localPosition = new Vector3(0.35f, 0.65f, 0f);
            blockEffect.SetActive(false);

            // Gameplay Components
            PlayerHealth health = root.AddComponent<PlayerHealth>();
            PlayerStamina stamina = root.AddComponent<PlayerStamina>();
            PlayerCombat combat = root.AddComponent<PlayerCombat>();
            PlayerController controller = root.AddComponent<PlayerController>();

            // Wire Serialized Properties
            SerializedObject soHealth = new SerializedObject(health);
            soHealth.FindProperty("config").objectReferenceValue = config;
            soHealth.FindProperty("hurtbox").objectReferenceValue = hurtbox;
            soHealth.FindProperty("spriteRenderer").objectReferenceValue = sr;
            soHealth.ApplyModifiedProperties();

            SerializedObject soStamina = new SerializedObject(stamina);
            soStamina.FindProperty("config").objectReferenceValue = config;
            soStamina.ApplyModifiedProperties();

            SerializedObject soCombat = new SerializedObject(combat);
            soCombat.FindProperty("config").objectReferenceValue = config;
            soCombat.FindProperty("swordHitbox").objectReferenceValue = swordHitbox;
            soCombat.FindProperty("hurtbox").objectReferenceValue = hurtbox;
            soCombat.FindProperty("animator").objectReferenceValue = animator;
            soCombat.FindProperty("blockEffectInstance").objectReferenceValue = blockEffect;
            soCombat.ApplyModifiedProperties();

            SerializedObject soController = new SerializedObject(controller);
            soController.FindProperty("config").objectReferenceValue = config;
            soController.FindProperty("groundLayer").intValue = LayerMask.GetMask("Ground", "Platform", "Default");
            soController.FindProperty("groundCheckPoint").objectReferenceValue = groundCheck.transform;
            soController.FindProperty("wallCheckPoint").objectReferenceValue = wallCheck.transform;
            soController.FindProperty("animator").objectReferenceValue = animator;
            soController.FindProperty("spriteRenderer").objectReferenceValue = sr;
            soController.ApplyModifiedProperties();

            // Save Prefab
            if (!AssetDatabase.IsValidFolder("Assets/Game/Prefabs/Player"))
            {
                EnsureParentFolder("Assets/Game/Prefabs/Player");
            }

            PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            GameObject.DestroyImmediate(root);

            Undo.CollapseUndoOperations(undoGroup);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"[Bramblelume] Hero prefab built and saved to {PlayerPrefabPath}!");
        }

        public static PlayerConfig EnsurePlayerConfig()
        {
            PlayerConfig config = AssetDatabase.LoadAssetAtPath<PlayerConfig>(PlayerConfigPath);
            if (config == null)
            {
                if (!AssetDatabase.IsValidFolder("Assets/Game/Data/Config"))
                {
                    EnsureParentFolder("Assets/Game/Data/Config");
                }

                config = ScriptableObject.CreateInstance<PlayerConfig>();
                AssetDatabase.CreateAsset(config, PlayerConfigPath);
                AssetDatabase.SaveAssets();
                Debug.Log($"[Bramblelume] Created default PlayerConfig asset at {PlayerConfigPath}");
            }
            return config;
        }

        private static Sprite FindFirstHeroSprite()
        {
            string[] guids = AssetDatabase.FindAssets("HeroKnight t:Sprite");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<Sprite>(path);
            }
            return null;
        }

        private static RuntimeAnimatorController FindHeroAnimatorController()
        {
            string[] guids = AssetDatabase.FindAssets("HeroKnight_AnimController t:RuntimeAnimatorController");
            if (guids.Length > 0)
            {
                string path = AssetDatabase.GUIDToAssetPath(guids[0]);
                return AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
            }
            return null;
        }

        private static void CreateFolders()
        {
            int created = 0;
            foreach (string folder in ProjectFolders)
            {
                if (!AssetDatabase.IsValidFolder(folder))
                {
                    string parent = Path.GetDirectoryName(folder).Replace('\\', '/');
                    string folderName = Path.GetFileName(folder);

                    if (!AssetDatabase.IsValidFolder(parent))
                    {
                        EnsureParentFolder(parent);
                    }

                    AssetDatabase.CreateFolder(parent, folderName);
                    created++;
                }
            }

            if (created > 0)
            {
                Debug.Log($"[Bramblelume] Created {created} project folder(s).");
            }
        }

        private static void EnsureParentFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || path == "Assets" || AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            string folderName = Path.GetFileName(path);

            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureParentFolder(parent);
            }

            AssetDatabase.CreateFolder(parent, folderName);
        }

        private static void SetupTagManager()
        {
            var assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
            {
                Debug.LogError("[Bramblelume] Failed to load TagManager.asset");
                return;
            }

            SerializedObject tagManager = new SerializedObject(assets[0]);

            // 1. Tags
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            int tagsAdded = 0;
            foreach (string tag in RequiredTags)
            {
                bool exists = false;
                for (int i = 0; i < tagsProp.arraySize; i++)
                {
                    if (tagsProp.GetArrayElementAtIndex(i).stringValue == tag)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    tagsProp.InsertArrayElementAtIndex(tagsProp.arraySize);
                    tagsProp.GetArrayElementAtIndex(tagsProp.arraySize - 1).stringValue = tag;
                    tagsAdded++;
                }
            }

            // 2. Physics Layers (Slots 8 to 16)
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            int layersUpdated = 0;
            foreach (var (index, name) in RequiredLayers)
            {
                if (index < layersProp.arraySize)
                {
                    SerializedProperty layer = layersProp.GetArrayElementAtIndex(index);
                    if (layer.stringValue != name)
                    {
                        layer.stringValue = name;
                        layersUpdated++;
                    }
                }
            }

            // 3. Sorting Layers
            SerializedProperty sortingLayersProp = tagManager.FindProperty("m_SortingLayers");
            int sortingLayersAdded = 0;

            int maxId = 0;
            for (int i = 0; i < sortingLayersProp.arraySize; i++)
            {
                SerializedProperty elem = sortingLayersProp.GetArrayElementAtIndex(i);
                int id = elem.FindPropertyRelative("uniqueID").intValue;
                if (id > maxId) maxId = id;
            }

            foreach (string sLayer in RequiredSortingLayers)
            {
                bool exists = false;
                for (int i = 0; i < sortingLayersProp.arraySize; i++)
                {
                    SerializedProperty elem = sortingLayersProp.GetArrayElementAtIndex(i);
                    if (elem.FindPropertyRelative("name").stringValue == sLayer)
                    {
                        exists = true;
                        break;
                    }
                }

                if (!exists)
                {
                    sortingLayersProp.InsertArrayElementAtIndex(sortingLayersProp.arraySize);
                    SerializedProperty newLayer = sortingLayersProp.GetArrayElementAtIndex(sortingLayersProp.arraySize - 1);
                    newLayer.FindPropertyRelative("name").stringValue = sLayer;
                    maxId++;
                    newLayer.FindPropertyRelative("uniqueID").intValue = maxId;
                    newLayer.FindPropertyRelative("locked").boolValue = false;
                    sortingLayersAdded++;
                }
            }

            tagManager.ApplyModifiedProperties();
            Debug.Log($"[Bramblelume] TagManager updated: Added {tagsAdded} tags, {layersUpdated} layers, {sortingLayersAdded} sorting layers.");
        }

        private static void ConfigurePhysics2DMatrix()
        {
            BramblelumePhysicsSettings.ApplyPhysics2DCollisionMatrix();
            Debug.Log("[Bramblelume] Physics2D Collision Matrix configured cleanly for Bramblelume layers (No character pushing).");
        }
    }
}
