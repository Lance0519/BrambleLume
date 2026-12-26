using System.IO;
using System.Linq;
using Bramblelume.Core;
using Bramblelume.Enemies;
using Bramblelume.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Builds all Enemy Data ScriptableObjects and Enemy Prefabs according to Concept 2.5
    /// and Choice 2 Adaptation (Slime, Rat, Mimic, Bat, and Skeleton Warden).
    /// Also provides a 1-click tool to spawn all 5 animated monsters directly into the active scene.
    /// </summary>
    public static class BramblelumeEnemyBuilder
    {
        private const string EnemyDataDir = "Assets/Game/Data/EnemyData";
        private const string EnemyPrefabDir = "Assets/Game/Prefabs/Enemies";
        private const string PickupsPrefabDir = "Assets/Game/Prefabs/Pickups";

        private const string SlimeControllerPath = "Assets/Game/Art/Animations/Enemies/Slime_Controller.controller";
        private const string RatControllerPath = "Assets/Game/Art/Animations/Enemies/Rat_Controller.controller";
        private const string MimicControllerPath = "Assets/Game/Art/Animations/Enemies/Mimic_Controller.controller";
        private const string BatControllerPath = "Assets/Game/Art/Animations/Enemies/Bat_Controller.controller";

        // Default balanced display scales (normalized to 16 PPU tiles & 1.94-tile Hero Knight for clear mobile readability)
        public static readonly Vector3 SlimeScale = new Vector3(3.6f, 3.6f, 1f);
        public static readonly Vector3 RatScale = new Vector3(3.5f, 3.5f, 1f);
        public static readonly Vector3 MimicScale = new Vector3(2.8f, 2.8f, 1f);
        public static readonly Vector3 BatScale = new Vector3(1.9f, 1.9f, 1f);
        public static readonly Vector3 WardenScale = new Vector3(3.5f, 3.5f, 1f);

        [InitializeOnLoadMethod]
        private static void AutoUpdateEnemyPrefabs()
        {
            EditorApplication.delayCall += () =>
            {
                string ratAnimDir = "Assets/Game/Art/Animations/Enemies/Rat";
                string ratCtrl = "Assets/Game/Art/Animations/Enemies/Rat_Controller.controller";
                if (!Directory.Exists(ratAnimDir) || !File.Exists(ratCtrl))
                {
                    Debug.Log("[BramblelumeEnemyBuilder] Building full 5-state creature animators & animation clips with attack damage synchronization...");
                    BuildAllEnemies();
                }
            };
        }

        [MenuItem("Tools/Bramblelume/Build Enemy Prefabs & Data", false, 30)]
        public static void BuildAllEnemies()
        {
            EnsureDirectories();

            // 0. Build all 4 creature animation suites & controllers
            BramblelumeEnemyAnimationBuilder.BuildAllEnemyAnimations();

            // 1. Build Drop Prefabs (Coin, Gem, Apple)
            GameObject coinPrefab = BuildPickupPrefab("Coin", "Assets/PixelUIIconsFree/Icons/currency/coin.png", Pickup.PickupType.Coin, 1, new Color(1f, 0.85f, 0.2f));
            GameObject gemPrefab = BuildPickupPrefab("Gem", "Assets/PixelUIIconsFree/Icons/currency/gem.png", Pickup.PickupType.Gem, 0, new Color(0.1f, 0.85f, 1f));
            GameObject applePrefab = BuildPickupPrefab("Apple", "Assets/PixelUIIconsFree/Icons/consumables/apple.png", Pickup.PickupType.Apple, 0, new Color(1f, 0.25f, 0.25f));

            // 2. Build EnemyData ScriptableObjects
            EnemyData slimeData = CreateOrUpdateEnemyData("EnemyData_Slime", "Slime", 2, 1, 3.5f, 0.45f, 1.5f, 1.8f, 3.0f, 4f, 4f, 1.1f, false, false, 0f, false, coinPrefab, null, 0f, 0.1f, new Vector2Int(1, 2));
            EnemyData ratData = CreateOrUpdateEnemyData("EnemyData_Rat", "Rat", 3, 1, 4.0f, 0.22f, 0.8f, 2.2f, 3.5f, 5f, 5f, 1.0f, false, false, 0f, false, coinPrefab, applePrefab, 0.25f, 0.25f, new Vector2Int(1, 2));
            EnemyData mimicData = CreateOrUpdateEnemyData("EnemyData_Mimic", "Mimic", 4, 1, 3.5f, 0.4f, 1.6f, 1.2f, 2.0f, 3f, 4.5f, 1.2f, false, true, 2.5f, false, coinPrefab, null, 0f, 0.15f, new Vector2Int(2, 4));
            EnemyData batData = CreateOrUpdateEnemyData("EnemyData_Bat", "Bat", 2, 1, 3.0f, 0.55f, 3.0f, 1.8f, 5.5f, 4f, 6.0f, 1.2f, true, false, 0f, false, coinPrefab, null, 0f, 0.05f, new Vector2Int(1, 2));
            EnemyData wardenData = CreateOrUpdateEnemyData("EnemyData_Warden", "Corrupted Warden", 12, 2, 6.0f, 0.5f, 1.2f, 1.0f, 2.2f, 5f, 6.0f, 1.5f, false, true, 3.0f, true, gemPrefab, null, 0f, 0.5f, new Vector2Int(5, 10));

            AssetDatabase.SaveAssets();

            // 3. Build Enemy Prefabs
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;

            int attackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (attackLayer == -1) attackLayer = 16;

            // Sprites & Animators (prefer replacement mimic.png 7-state suite when present)
            Sprite slimeSprite = LoadFirstSprite("Assets/Monsters Creatures Fantasy 2/Sprites/Slime/idle.png");
            Sprite ratSprite = LoadFirstSprite("Assets/Monsters Creatures Fantasy 2/Sprites/Rat/idle.png");
            Sprite mimicClosedSprite = LoadFirstSprite("Assets/Monsters Creatures Fantasy 2/Sprites/Mimic/Idle_closed.png");
            Sprite mimicOpenSprite = LoadFirstSprite("Assets/Monsters Creatures Fantasy 2/Sprites/Mimic/idle_open.png");
            Sprite batSprite = LoadFirstSprite("Assets/Monsters Creatures Fantasy 2/Sprites/Bat/fly.png");

            RuntimeAnimatorController slimeCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(SlimeControllerPath);
            RuntimeAnimatorController ratCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(RatControllerPath);
            RuntimeAnimatorController mimicCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(MimicControllerPath);
            RuntimeAnimatorController batCtrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(BatControllerPath);

            bool usingNewMimic = false;
            if (BramblelumeMimicAndMonsterTestSetup.EnsureNewMimicAssets(out UnityEditor.Animations.AnimatorController newMimicCtrl, out Sprite newMimicIdle, out Sprite newMimicShield))
            {
                mimicCtrl = newMimicCtrl;
                mimicOpenSprite = newMimicIdle;
                mimicClosedSprite = newMimicShield ?? newMimicIdle;
                usingNewMimic = true;
            }

            bool usingNewBat = false;
            if (BramblelumeBatTestSetup.EnsureNewBatAssets(out UnityEditor.Animations.AnimatorController newBatCtrl, out Sprite newBatFlight))
            {
                batCtrl = newBatCtrl;
                batSprite = newBatFlight;
                usingNewBat = true;
            }

            // A) Slime Prefab (2.8x for crisp mobile visibility)
            BuildSlimePrefab(slimeData, slimeSprite, slimeCtrl, enemyLayer, attackLayer, SlimeScale);

            // B) Rat Prefab (2.8x)
            BuildRatPrefab(ratData, ratSprite, ratCtrl, enemyLayer, attackLayer, RatScale);

            // C) Mimic Prefab (2.8x, using 600-PPU mimic.png when present)
            BuildMimicPrefab(mimicData, mimicClosedSprite, mimicOpenSprite, mimicCtrl, enemyLayer, attackLayer, MimicScale, usingNewMimic);

            // D) Bat Prefab (1.9x, using 312-PPU BAT.png 5-state suite when present)
            BuildBatPrefab(batData, batSprite, batCtrl, enemyLayer, attackLayer, BatScale, usingNewBat);

            // E) Warden Prefab (Scaled ~2.4x Boss scale)
            BuildWardenPrefab(wardenData, mimicClosedSprite, mimicOpenSprite, mimicCtrl, enemyLayer, attackLayer, WardenScale);

            // Sync to Stage1_Kit/06_Enemies
            string stage1EnemiesDir = "Assets/Game/Prefabs/Stage1_Kit/06_Enemies";
            if (Directory.Exists(stage1EnemiesDir))
            {
                string[] names = new string[] { "Slime", "Rat", "Mimic", "Bat" };
                foreach (var n in names)
                {
                    string src = $"{EnemyPrefabDir}/{n}.prefab";
                    string dst = $"{stage1EnemiesDir}/{n}.prefab";
                    if (File.Exists(src))
                    {
                        if (File.Exists(dst)) AssetDatabase.DeleteAsset(dst);
                        AssetDatabase.CopyAsset(src, dst);
                    }
                }
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[BramblelumeEnemyBuilder] Successfully built all 5 Enemy Prefabs with enlarged scales and authentic animations!");
        }

        [MenuItem("Tools/Bramblelume/Spawn All 5 Enemies in Current Scene", false, 31)]
        public static void SpawnAllEnemiesInActiveScene()
        {
            // Ensure prefabs are built first
            BuildAllEnemies();

            Undo.SetCurrentGroupName("Spawn All Enemies in Active Scene");
            int undoGroup = Undo.GetCurrentGroup();

            // Find or create "Enemies" parent
            GameObject enemiesRoot = GameObject.Find("Enemies");
            if (enemiesRoot == null)
            {
                enemiesRoot = new GameObject("Enemies");
                Undo.RegisterCreatedObjectUndo(enemiesRoot, "Create Enemies Root");
            }

            // Find reference anchor (Player or origin)
            Vector3 anchor = Vector3.zero;
            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                anchor = player.transform.position;
            }

            // Spawn lineup safely spaced in front of player
            var lineup = new (string prefabName, float xOff, float yOff)[]
            {
                ("Slime", 4f, 0f),
                ("Rat", 8f, 0f),
                ("Mimic", 12f, 0f),
                ("Bat", 16f, 1.8f),
                ("Warden", 20f, 0f)
            };

            GameObject lastSpawned = null;
            foreach (var item in lineup)
            {
                string path = $"{EnemyPrefabDir}/{item.prefabName}.prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                // If instance already exists in scene, update its scale and position instead of creating duplicates
                Transform existingChild = enemiesRoot.transform.Find(item.prefabName);
                if (existingChild != null)
                {
                    Undo.RecordObject(existingChild.transform, $"Update Scale of {item.prefabName}");
                    existingChild.localScale = prefab.transform.localScale;
                    lastSpawned = existingChild.gameObject;
                    continue;
                }

                Vector3 spawnPos = anchor + new Vector3(item.xOff, item.yOff, 0f);
                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                inst.name = item.prefabName;
                inst.transform.SetParent(enemiesRoot.transform);
                inst.transform.position = spawnPos;

                Undo.RegisterCreatedObjectUndo(inst, $"Spawn {item.prefabName}");
                lastSpawned = inst;
            }

            Undo.CollapseUndoOperations(undoGroup);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

            if (lastSpawned != null)
            {
                Selection.activeGameObject = enemiesRoot;
            }

            Debug.Log($"[BramblelumeEnemyBuilder] Successfully updated/spawned all 5 animated monsters in active scene '{SceneManager.GetActiveScene().name}' under 'Enemies'!");
        }

        [MenuItem("Tools/Bramblelume/Enlarge All Enemies in Scene (+25%)", false, 32)]
        public static void EnlargeAllEnemiesInScene()
        {
            AdjustSceneEnemiesScale(1.25f);
        }

        [MenuItem("Tools/Bramblelume/Shrink All Enemies in Scene (-20%)", false, 33)]
        public static void ShrinkAllEnemiesInScene()
        {
            AdjustSceneEnemiesScale(0.8f);
        }

        private static void AdjustSceneEnemiesScale(float multiplier)
        {
            EnemyBase[] enemies = Object.FindObjectsByType<EnemyBase>(FindObjectsInactive.Include);
            if (enemies == null || enemies.Length == 0)
            {
                Debug.LogWarning("[BramblelumeEnemyBuilder] No enemies found in active scene to scale.");
                return;
            }

            Undo.SetCurrentGroupName($"Scale Enemies x{multiplier}");
            int undoGroup = Undo.GetCurrentGroup();

            foreach (EnemyBase enemy in enemies)
            {
                Undo.RecordObject(enemy.transform, "Adjust Enemy Scale");
                Vector3 current = enemy.transform.localScale;
                float signX = Mathf.Sign(current.x);
                float newX = Mathf.Abs(current.x) * multiplier;
                float newY = Mathf.Abs(current.y) * multiplier;
                enemy.transform.localScale = new Vector3(newX * signX, newY, current.z);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[BramblelumeEnemyBuilder] Adjusted scale of {enemies.Length} enemies in active scene by x{multiplier}!");
        }

        private static void EnsureDirectories()
        {
            if (!Directory.Exists(EnemyDataDir)) Directory.CreateDirectory(EnemyDataDir);
            if (!Directory.Exists(EnemyPrefabDir)) Directory.CreateDirectory(EnemyPrefabDir);
            if (!Directory.Exists(PickupsPrefabDir)) Directory.CreateDirectory(PickupsPrefabDir);
            AssetDatabase.Refresh();
        }

        private static GameObject BuildPickupPrefab(string name, string spritePath, Pickup.PickupType type, int value, Color tint)
        {
            string prefabPath = $"{PickupsPrefabDir}/{name}.prefab";
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);

            GameObject root = new GameObject(name);
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            if (pickupLayer != -1) root.layer = pickupLayer;
            root.transform.localScale = new Vector3(2.8f, 2.8f, 1f);

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.11f;

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = "Pickups";

            Pickup p = root.AddComponent<Pickup>();
            SerializedObject so = new SerializedObject(p);
            so.FindProperty("type").enumValueIndex = (int)type;
            so.FindProperty("value").intValue = value;
            so.ApplyModifiedProperties();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static EnemyData CreateOrUpdateEnemyData(
            string assetName, string displayName, int hp, int damage, float knockback,
            float windup, float cooldown, float patrolSpd, float chaseSpd, float patrolDist, float detectRange, float atkRange,
            bool isFlying, bool hasShield, float shieldRange, bool isBoss, GameObject drop, GameObject secDrop, float secChance,
            float appleChance, Vector2Int coinDrop)
        {
            string path = $"{EnemyDataDir}/{assetName}.asset";
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                AssetDatabase.CreateAsset(data, path);
            }

            SerializedObject so = new SerializedObject(data);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("movement").enumValueIndex = isFlying ? (int)EnemyData.MovementType.Flying : (int)EnemyData.MovementType.Ground;
            so.FindProperty("maxHealth").intValue = hp;
            so.FindProperty("knockbackResistance").floatValue = isBoss ? 0.6f : 0f;
            so.FindProperty("hitInvulnerability").floatValue = 0.15f;
            so.FindProperty("attackDamage").intValue = damage;
            so.FindProperty("attackKnockback").floatValue = knockback;
            so.FindProperty("knockbackUp").floatValue = 2.0f;
            so.FindProperty("attackWindup").floatValue = windup;
            so.FindProperty("attackCooldown").floatValue = cooldown;
            so.FindProperty("patrolSpeed").floatValue = patrolSpd;
            so.FindProperty("chaseSpeed").floatValue = chaseSpd;
            so.FindProperty("patrolDistance").floatValue = patrolDist;
            so.FindProperty("detectRange").floatValue = detectRange;
            so.FindProperty("attackRange").floatValue = atkRange;
            so.FindProperty("hasShield").boolValue = hasShield;
            so.FindProperty("shieldRange").floatValue = shieldRange;
            so.FindProperty("shieldBrokenSeconds").floatValue = 1.2f;
            so.FindProperty("staggerTime").floatValue = 0.33f;
            so.FindProperty("flashDuration").floatValue = 0.10f;
            so.FindProperty("hitStop").floatValue = 0.05f;
            so.FindProperty("hitStopFinisher").floatValue = 0.08f;
            so.FindProperty("hitStopKill").floatValue = 0.10f;
            so.FindProperty("shakeAmplitude").floatValue = 0.04f;
            so.FindProperty("shakeSeconds").floatValue = 0.08f;
            so.FindProperty("shakeKillAmplitude").floatValue = 0.10f;
            so.FindProperty("shakeKillSeconds").floatValue = 0.14f;
            so.FindProperty("coinDrop").vector2IntValue = coinDrop;
            so.FindProperty("appleChance").floatValue = appleChance;
            so.FindProperty("isBoss").boolValue = isBoss;
            so.FindProperty("dropPrefab").objectReferenceValue = drop;
            so.FindProperty("secondaryDropPrefab").objectReferenceValue = secDrop;
            so.FindProperty("secondaryDropChance").floatValue = secChance;
            so.ApplyModifiedProperties();

            return data;
        }

        private static void BuildSlimePrefab(EnemyData data, Sprite sprite, RuntimeAnimatorController ctrl, int enemyLayer, int attackLayer, Vector3 scale)
        {
            // Slime sprite: 44px wide, 18px high (at 100 PPU = 0.44 x 0.18 units).
            // Bottom of sprite pixels is at -0.090f from center pivot.
            // With visualYOffset = 0.080f, bottom of sprite is at exactly y = -0.010f (sinks ~1/3 pixel into grass for a grounded, weighted look).
            // Horizontal Capsule Collider: size (0.44, 0.18), offset (0, 0.09) -> bottom sits perfectly at 0.09 - 0.09 = 0.000f!
            GameObject root = CreateBaseEnemyObject("Slime", enemyLayer, sprite, ctrl,
                new Vector2(0.44f, 0.18f), new Vector2(0f, 0.09f),
                new Color(0.58f, 1f, 0.68f), scale, 0.080f);

            SetupHurtboxAndHitbox(root, enemyLayer, attackLayer,
                new Vector2(0.46f, 0.20f), new Vector2(0f, 0.10f),
                new Vector2(0.46f, 0.22f), new Vector2(0.28f, 0.09f));

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            health.Configure(data);
            root.AddComponent<EnemyHitReaction>();
            root.AddComponent<EnemyDrops>();

            EnemyBase enemy = root.AddComponent<EnemyBase>();
            WireEnemyBase(enemy, root, data);

            SerializedObject so = new SerializedObject(enemy);
            so.FindProperty("ledgeCheckForward").floatValue = 0.78f;
            so.FindProperty("ledgeProbeDistance").floatValue = 0.45f;
            so.FindProperty("wallCheckHeight").floatValue = 0.14f;
            so.FindProperty("wallProbeDistance").floatValue = 0.88f;
            so.ApplyModifiedProperties();

            SaveAndDestroy(root, $"{EnemyPrefabDir}/Slime.prefab");
        }

        private static void BuildRatPrefab(EnemyData data, Sprite sprite, RuntimeAnimatorController ctrl, int enemyLayer, int attackLayer, Vector3 scale)
        {
            // Rat: 40x20px body at 100 PPU (0.40x0.20u), feet at y=0, bottom of collider at y=0 (0.095 - 0.095 = 0)
            // Visual child at y = +0.090u so bottom pixels sit exactly on grass with 0 air gap
            GameObject root = CreateBaseEnemyObject("Rat", enemyLayer, sprite, ctrl,
                new Vector2(0.42f, 0.19f), new Vector2(0f, 0.095f),
                Color.white, scale, 0.090f);

            SetupHurtboxAndHitbox(root, enemyLayer, attackLayer,
                new Vector2(0.44f, 0.20f), new Vector2(0f, 0.10f),
                new Vector2(0.44f, 0.22f), new Vector2(0.28f, 0.10f));

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            health.Configure(data);
            root.AddComponent<EnemyHitReaction>();
            root.AddComponent<EnemyDrops>();

            EnemyRat enemy = root.AddComponent<EnemyRat>();
            WireEnemyBase(enemy, root, data);

            SerializedObject so = new SerializedObject(enemy);
            so.FindProperty("ledgeCheckForward").floatValue = 0.72f;
            so.FindProperty("ledgeProbeDistance").floatValue = 0.35f;
            so.FindProperty("wallCheckHeight").floatValue = 0.14f;
            so.FindProperty("wallProbeDistance").floatValue = 0.82f;
            so.ApplyModifiedProperties();

            SaveAndDestroy(root, $"{EnemyPrefabDir}/Rat.prefab");
        }

        private static void BuildMimicPrefab(EnemyData data, Sprite closedSprite, Sprite openSprite, RuntimeAnimatorController ctrl, int enemyLayer, int attackLayer, Vector3 scale, bool usingNewMimic = false)
        {
            // Calibrate body & trigger colliders to match the replacement 600-PPU mimic.png (feet baseline already at pivot y=0)
            Vector2 bodySize   = usingNewMimic ? new Vector2(0.36f, 0.26f) : new Vector2(0.70f, 0.58f);
            Vector2 bodyOffset = usingNewMimic ? new Vector2(0f, 0.13f)    : new Vector2(0f, 0.29f);
            float visualOffset = usingNewMimic ? 0f : 0.050f;

            GameObject root = CreateBaseEnemyObject("Mimic", enemyLayer, openSprite, ctrl,
                bodySize, bodyOffset,
                Color.white, scale, visualOffset);

            SetupHurtboxAndHitbox(root, enemyLayer, attackLayer,
                usingNewMimic ? new Vector2(0.40f, 0.28f) : new Vector2(0.75f, 0.62f),
                usingNewMimic ? new Vector2(0f, 0.14f)    : new Vector2(0f, 0.30f),
                usingNewMimic ? new Vector2(0.44f, 0.28f) : new Vector2(0.75f, 0.55f),
                usingNewMimic ? new Vector2(0.28f, 0.14f) : new Vector2(0.48f, 0.28f));

            EnemyShield shield = root.AddComponent<EnemyShield>();
            shield.SetRaised(false);
            shield.SetBrokenSeconds(data.shieldBrokenSeconds);

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            health.Configure(data);
            root.AddComponent<EnemyHitReaction>();
            root.AddComponent<EnemyDrops>();

            EnemyMimic enemy = root.AddComponent<EnemyMimic>();
            WireEnemyBase(enemy, root, data);

            SerializedObject so = new SerializedObject(enemy);
            so.FindProperty("closedShieldSprite").objectReferenceValue = closedSprite;
            so.FindProperty("openTeethSprite").objectReferenceValue = openSprite;
            so.FindProperty("shield").objectReferenceValue = shield;
            if (usingNewMimic)
            {
                so.FindProperty("ledgeCheckForward").floatValue = 0.46f;
                so.FindProperty("wallCheckHeight").floatValue = 0.14f;
                so.FindProperty("wallProbeDistance").floatValue = 0.56f;
            }
            so.ApplyModifiedProperties();

            SaveAndDestroy(root, $"{EnemyPrefabDir}/Mimic.prefab");
        }

        private static void BuildBatPrefab(EnemyData data, Sprite sprite, RuntimeAnimatorController ctrl, int enemyLayer, int attackLayer, Vector3 scale, bool usingNewBat = false)
        {
            // Bat: flying aerial enemy centered on root (Visual offset 0f because pivot is centered)
            Vector2 bodySize = usingNewBat ? new Vector2(0.50f, 0.36f) : new Vector2(0.50f, 0.35f);
            GameObject root = CreateBaseEnemyObject("Bat", enemyLayer, sprite, ctrl,
                bodySize, Vector2.zero,
                Color.white, scale, 0f);

            Rigidbody2D rb = root.GetComponent<Rigidbody2D>();
            rb.gravityScale = 0f;

            SpriteRenderer sr = root.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && usingNewBat) sr.sortingOrder = 2;

            // Calibrated Hurtbox and AttackHitbox (matches crimson crescent slash on new BAT.png frames 2..4)
            SetupHurtboxAndHitbox(root, enemyLayer, attackLayer,
                usingNewBat ? new Vector2(0.76f, 0.56f) : new Vector2(0.75f, 0.55f),
                Vector2.zero,
                usingNewBat ? new Vector2(0.52f, 0.52f) : new Vector2(0.55f, 0.38f),
                usingNewBat ? new Vector2(0.30f, -0.02f) : new Vector2(0.20f, -0.05f));

            if (usingNewBat)
            {
                Transform contactTr = root.transform.Find("ContactDamage");
                if (contactTr != null && contactTr.TryGetComponent<BoxCollider2D>(out BoxCollider2D contactCol))
                {
                    contactCol.size = new Vector2(0.48f, 0.34f);
                    contactCol.offset = Vector2.zero;
                }
            }

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            health.Configure(data);
            root.AddComponent<EnemyHitReaction>();
            root.AddComponent<EnemyDrops>();

            EnemyBat enemy = root.AddComponent<EnemyBat>();
            WireEnemyBase(enemy, root, data);

            SaveAndDestroy(root, $"{EnemyPrefabDir}/Bat.prefab");
        }

        private static void BuildWardenPrefab(EnemyData data, Sprite closedSprite, Sprite openSprite, RuntimeAnimatorController ctrl, int enemyLayer, int attackLayer, Vector3 scale)
        {
            // Warden: Elite mini-boss, feet at y=0, bottom of collider at y=0 (0.44 - 0.44 = 0)
            GameObject root = CreateBaseEnemyObject("Warden", enemyLayer, openSprite, ctrl,
                new Vector2(0.95f, 0.88f), new Vector2(0f, 0.44f),
                new Color(0.85f, 0.4f, 1f), scale, 0.050f);

            SetupHurtboxAndHitbox(root, enemyLayer, attackLayer,
                new Vector2(1.05f, 0.95f), new Vector2(0f, 0.46f),
                new Vector2(0.90f, 0.80f), new Vector2(0.65f, 0.45f));

            EnemyShield shield = root.AddComponent<EnemyShield>();
            shield.SetRaised(false);
            shield.SetBrokenSeconds(data.shieldBrokenSeconds);

            EnemyHealth health = root.AddComponent<EnemyHealth>();
            health.Configure(data);
            root.AddComponent<EnemyHitReaction>();
            root.AddComponent<EnemyDrops>();

            EnemyWarden enemy = root.AddComponent<EnemyWarden>();
            WireEnemyBase(enemy, root, data);

            SerializedObject so = new SerializedObject(enemy);
            so.FindProperty("closedShieldSprite").objectReferenceValue = closedSprite;
            so.FindProperty("openTeethSprite").objectReferenceValue = openSprite;
            so.FindProperty("shield").objectReferenceValue = shield;
            so.ApplyModifiedProperties();

            SaveAndDestroy(root, $"{EnemyPrefabDir}/Warden.prefab");
        }

        private static GameObject CreateBaseEnemyObject(string name, int layer, Sprite sprite, RuntimeAnimatorController ctrl,
            Vector2 colSize, Vector2 colOffset, Color tint, Vector3 scale, float visualYOffset)
        {
            GameObject root = new GameObject(name);
            root.tag = "Enemy";
            root.layer = layer;
            root.transform.localScale = scale;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;
            rb.linearDamping = 4f;

            CapsuleCollider2D col = root.AddComponent<CapsuleCollider2D>();
            col.size = colSize;
            col.offset = colOffset;
            col.direction = (colSize.x > colSize.y) ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;

            // Visual child holds SpriteRenderer & Animator, offset so visual feet rest exactly on y = 0
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform);
            visual.transform.localPosition = new Vector3(0f, visualYOffset, 0f);
            visual.transform.localScale = Vector3.one;

            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = tint;
            sr.sortingLayerName = "Enemies";

            if (ctrl != null)
            {
                Animator anim = visual.AddComponent<Animator>();
                anim.runtimeAnimatorController = ctrl;
                visual.AddComponent<EnemyAnimationEvents>();
            }

            return root;
        }

        private static void SetupHurtboxAndHitbox(GameObject root, int enemyLayer, int attackLayer, Vector2 hurtSize, Vector2 hurtOffset, Vector2 hitSize, Vector2 hitOffset)
        {
            // 1. Hurtbox Child (Receives Player sword attacks)
            GameObject hurtObj = new GameObject("Hurtbox");
            hurtObj.transform.SetParent(root.transform, false);
            hurtObj.transform.localPosition = Vector3.zero;
            hurtObj.transform.localScale = Vector3.one;
            hurtObj.layer = enemyLayer;

            BoxCollider2D hurtCol = hurtObj.AddComponent<BoxCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.size = hurtSize;
            hurtCol.offset = hurtOffset;
            hurtObj.AddComponent<Hurtbox>();

            // 2. Attack Hitbox Child (Telegraphed melee strikes & lunges)
            GameObject hitObj = new GameObject("AttackHitbox");
            hitObj.transform.SetParent(root.transform, false);
            hitObj.transform.localPosition = Vector3.zero;
            hitObj.transform.localScale = Vector3.one;
            hitObj.layer = attackLayer;

            BoxCollider2D hitCol = hitObj.AddComponent<BoxCollider2D>();
            hitCol.isTrigger = true;
            hitCol.size = hitSize;
            hitCol.offset = hitOffset;
            hitCol.enabled = false; // Attack Hitbox must start disabled!
            hitObj.AddComponent<Hitbox>();

            // 3. Body Contact Damage Child (Damages player on physical touch without physical pushing)
            GameObject contactObj = new GameObject("ContactDamage");
            contactObj.transform.SetParent(root.transform, false);
            contactObj.transform.localPosition = Vector3.zero;
            contactObj.transform.localScale = Vector3.one;
            contactObj.layer = attackLayer;

            BoxCollider2D contactCol = contactObj.AddComponent<BoxCollider2D>();
            contactCol.isTrigger = true;
            contactCol.size = new Vector2(hurtSize.x * 0.75f, hurtSize.y * 0.70f);
            contactCol.offset = hurtOffset;
            contactObj.AddComponent<EnemyContactDamage>();
        }

        private static void WireEnemyBase(EnemyBase enemy, GameObject root, EnemyData data)
        {
            SerializedObject so = new SerializedObject(enemy);
            so.FindProperty("data").objectReferenceValue = data;
            so.FindProperty("hurtbox").objectReferenceValue = root.GetComponentInChildren<Hurtbox>();
            so.FindProperty("attackHitbox").objectReferenceValue = root.GetComponentInChildren<Hitbox>();
            so.FindProperty("spriteRenderer").objectReferenceValue = root.GetComponentInChildren<SpriteRenderer>();
            so.FindProperty("animator").objectReferenceValue = root.GetComponentInChildren<Animator>();
            so.FindProperty("health").objectReferenceValue = root.GetComponent<EnemyHealth>();
            so.FindProperty("shield").objectReferenceValue = root.GetComponent<EnemyShield>();

            int groundMask = LayerMask.GetMask("Ground", "Platform");
            if (groundMask == 0) groundMask = (1 << 8) | (1 << 9);
            var groundProp = so.FindProperty("groundLayer");
            if (groundProp != null) groundProp.intValue = groundMask;

            so.ApplyModifiedProperties();
        }

        private static void SaveAndDestroy(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        private static Sprite LoadFirstSprite(string path)
        {
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            foreach (Object a in assets)
            {
                if (a is Sprite s) return s;
            }
            return null;
        }
    }
}
