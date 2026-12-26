#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using Bramblelume.Core;
using Bramblelume.Enemies;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Isolated Act II setup tool for Stage 7 (Galewatch Spire) custom mobs:
    /// - Builds SparkBoltProjectile.prefab with a crisp 16x16 pixel spark orb sprite.
    /// - Upgrades Mob_CinderWisp.prefab to EnemyCinderWisp + SparkBoltProjectile (detects if
    ///   FutureContent/04_Mobs/Mob_CinderWisp/Mob_CinderWisp.png is accidentally a duplicate of
    ///   MireCrawler.png and uses a crisp 4-frame placeholder flame spirit sprite instead with a clear warning).
    /// - Upgrades Mob_GargoyleSentinel.prefab to EnemyGargoyleSentinel with BottomCenter pivot on perched/idle
    ///   sprites and grounded CapsuleCollider2D bottom at localY = 0 so perched Gargoyles sit flush on ledges.
    /// - Ensures AnimatorControllers for MireCrawler, SporeToad, CinderWisp, and GargoyleSentinel carry
    ///   all exact parameters used by EnemyBase and their specialist scripts (zero Animator warnings).
    /// </summary>
    public static class BramblelumeStage7MobSetup
    {
        public const string Stage7EnemiesArtDir = "Assets/Game/Art/Act2_Dev/Stage07_GalewatchSpire/Enemies";
        public const string SparkBoltSpritePath = Stage7EnemiesArtDir + "/SparkBolt_Generated.png";
        public const string CinderWispPlaceholderPath = "Assets/Game/Art/Placeholders/Mob_CinderWisp_Placeholder.png";
        public const string CinderWispPlaceholderAnimDir = "Assets/Game/Art/Placeholders/CinderWisp_Anim";
        public const string CinderWispPlaceholderControllerPath = CinderWispPlaceholderAnimDir + "/CinderWisp_Placeholder_Controller.controller";

        public const string Stage7PrefabDir = "Assets/Game/Prefabs/Enemies/Stage7_GalewatchSpire";
        public const string SparkBoltPrefabPath = Stage7PrefabDir + "/SparkBoltProjectile.prefab";
        public const string CinderWispPrefabPath = Stage7PrefabDir + "/Mob_CinderWisp.prefab";
        public const string GargoylePrefabPath = Stage7PrefabDir + "/Mob_GargoyleSentinel.prefab";

        private const string FutureSourcesDir = "Assets/Game/Art/Act2_Dev/FutureContent/Sources/04_Mobs";
        private const string FutureAnimDir = "Assets/Game/Art/Act2_Dev/FutureContent/Animations";
        private const string FutureDataDir = "Assets/Game/Art/Act2_Dev/FutureContent/Data";

        private const string CinderWispSourcePng = FutureSourcesDir + "/Mob_CinderWisp/Mob_CinderWisp.png";
        private const string CinderWispCtrlPath = FutureAnimDir + "/Mob_CinderWisp/Mob_CinderWisp_Controller.controller";
        private const string CinderWispDataPath = FutureDataDir + "/EnemyData_Mob_CinderWisp.asset";

        private const string GargoyleSourcePng = FutureSourcesDir + "/Mob_GargoyleSentinel/Mob_GargoyleSentinel.png";
        private const string GargoyleCtrlPath = FutureAnimDir + "/Mob_GargoyleSentinel/Mob_GargoyleSentinel_Controller.controller";
        private const string GargoyleDataPath = FutureDataDir + "/EnemyData_Mob_GargoyleSentinel.asset";

        // Known MD5 of FutureContent/04_Mobs/MISSING_01_Mob_MireCrawler/MireCrawler.png
        private const string MireCrawlerMd5 = "A761BFF0FF10E507E8D3E799D7305834";

        private static readonly string[] GameplayPointLightLayers =
        {
            "DirtBackground", "Ground", "Decor", "Pickups",
            "Enemies", "Player", "VFX", "Foreground"
        };

        [MenuItem("Tools/Bramblelume/Act II Dev/Build Stage 7 Mob Prefabs (CinderWisp & GargoyleSentinel)", false, 203)]
        public static void BuildStage7MobsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage7MobSetup] Stop Play Mode before building Stage 7 mob prefabs.");
                return;
            }

            EnsureStage7MobPrefabs(out GameObject wisp, out GameObject gargoyle);
            EditorUtility.DisplayDialog(
                "Stage 7 Mob Prefabs Ready",
                $"Built/updated Stage 7 prefabs under:\n{Stage7PrefabDir}/\n\n" +
                $"• SparkBoltProjectile.prefab\n" +
                $"• Mob_CinderWisp.prefab ({(wisp != null ? "OK" : "MISSING")})\n" +
                $"• Mob_GargoyleSentinel.prefab ({(gargoyle != null ? "OK" : "MISSING")})\n\n" +
                "Animator parameters verified for MireCrawler, SporeToad, CinderWisp, and GargoyleSentinel.",
                "OK");
        }

        /// <summary>
        /// Ensures SparkBoltProjectile.prefab, Mob_CinderWisp.prefab, and Mob_GargoyleSentinel.prefab
        /// exist with their specialist AI components, clean pivots/grounding, and zero-warning Animator params.
        /// </summary>
        public static void EnsureStage7MobPrefabs(out GameObject cinderWispPrefab, out GameObject gargoylePrefab)
        {
            EnsureDirectory(Stage7EnemiesArtDir);
            EnsureDirectory(Stage7PrefabDir);

            // 1. Build SparkBoltProjectile.prefab
            GameObject sparkBoltPrefab = EnsureSparkBoltProjectilePrefab();

            // 2. Ensure base FutureContent assets exist if missing
            if (!File.Exists(GargoylePrefabPath) || !File.Exists(GargoyleSourcePng))
            {
                BramblelumeFutureContentPrefabBuilder.RebuildStage6SourceMobPrefabs();
            }

            // 3. Upgrade Mob_CinderWisp.prefab (placeholder art guard if sheet is still MireCrawler duplicate)
            cinderWispPrefab = EnsureCinderWispPrefab(sparkBoltPrefab);

            // 4. Upgrade Mob_GargoyleSentinel.prefab (BottomCenter perched pivot + grounded localY=0 collider)
            gargoylePrefab = EnsureGargoyleSentinelPrefab();

            // 5. Ensure all 4 Act II AnimatorControllers carry exact params required by EnemyBase + specialist scripts
            EnsureAnimatorParamsForAllAct2Mobs();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[Stage7MobSetup] Stage 7 mob prefabs & Animator parameters ready in '{Stage7PrefabDir}'.</color>");
        }

        private static GameObject EnsureSparkBoltProjectilePrefab()
        {
            if (!File.Exists(SparkBoltSpritePath))
            {
                CreateSparkBoltTexture(SparkBoltSpritePath);
            }

            AssetDatabase.ImportAsset(SparkBoltSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(SparkBoltSpritePath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 24f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;
                imp.SaveAndReimport();
            }

            Sprite boltSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SparkBoltSpritePath);

            GameObject root = new GameObject("SparkBoltProjectile");
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer != -1) root.layer = enemyAttackLayer;

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = boltSprite;
            sr.sortingLayerName = "VFX";
            sr.sortingOrder = 6;
            sr.color = Color.white;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.freezeRotation = true;

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.20f;

            Light2D lt = root.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = new Color(1.0f, 0.62f, 0.20f, 1f);
            lt.intensity = 0.78f;
            lt.pointLightInnerRadius = 0.20f;
            lt.pointLightOuterRadius = 2.0f;
            lt.falloffIntensity = 0.6f;
            SetLightSortingLayers(lt, GameplayPointLightLayers);

            SparkBoltProjectile proj = root.AddComponent<SparkBoltProjectile>();
            SerializedObject so = new SerializedObject(proj);
            SetIntProp(so, "damage", 1);
            SetFloatProp(so, "speed", 5.6f);
            SetFloatProp(so, "knockbackForce", 3.0f);
            SetFloatProp(so, "lifetime", 3.2f);
            SetObjProp(so, "spriteRenderer", sr);
            SetIntProp(so, "groundLayerMask", LayerMask.GetMask("Ground", "Platform"));
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, SparkBoltPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject EnsureCinderWispPrefab(GameObject sparkBoltPrefab)
        {
            bool sourceIsDuplicateMireCrawler = IsMireCrawlerDuplicate(CinderWispSourcePng);
            if (sourceIsDuplicateMireCrawler)
            {
                Debug.LogWarning(
                    "[Stage7MobSetup] PLACEHOLDER IN USE: FutureContent/04_Mobs/Mob_CinderWisp/Mob_CinderWisp.png " +
                    $"matches MireCrawler.png (MD5 {MireCrawlerMd5}). Wiring Mob_CinderWisp.prefab with crisp placeholder " +
                    $"spirit-flame art at '{CinderWispPlaceholderPath}' until the real Cinder Wisp sheet is added.");
            }

            EnemyData data = EnsureEnemyData(
                CinderWispDataPath,
                displayName: "Cinder Wisp",
                movement: EnemyData.MovementType.Flying,
                maxHealth: 2,
                damage: 1,
                kbRes: 0.1f,
                patrolSpeed: 1.6f,
                chaseSpeed: 2.6f,
                detectRange: 7.5f,
                loseRange: 10.5f,
                attackRange: 7.0f,
                windup: 0.55f,
                cooldown: 3.0f,
                coinDrop: new Vector2Int(2, 3));

            AnimatorController ctrl;
            Sprite idleSprite;
            float displayScale;

            if (sourceIsDuplicateMireCrawler)
            {
                ctrl = EnsureCinderWispPlaceholderAssets(out idleSprite);
                displayScale = 1.25f;
            }
            else
            {
                ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CinderWispCtrlPath);
                EnsureControllerParams(ctrl,
                    ("isMoving", AnimatorControllerParameterType.Bool),
                    ("speedX", AnimatorControllerParameterType.Float),
                    ("charge", AnimatorControllerParameterType.Trigger),
                    ("attack", AnimatorControllerParameterType.Trigger),
                    ("hurt", AnimatorControllerParameterType.Trigger),
                    ("death", AnimatorControllerParameterType.Trigger));
                idleSprite = AssetDatabase.LoadAllAssetsAtPath(CinderWispSourcePng).OfType<Sprite>().FirstOrDefault();
                displayScale = 1.35f;
            }

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer == -1) enemyAttackLayer = 16;

            GameObject root = new GameObject("Mob_CinderWisp");
            root.tag = "Enemy";
            root.layer = enemyLayer;
            root.transform.localScale = new Vector3(displayScale, displayScale, 1f);

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearDamping = 2.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            CircleCollider2D bodyCol = root.AddComponent<CircleCollider2D>();
            bodyCol.radius = 0.36f;
            bodyCol.offset = Vector2.zero;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = idleSprite;
            sr.sortingLayerName = "Enemies";
            sr.sortingOrder = 2;
            sr.color = Color.white;

            Animator anim = visual.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            visual.AddComponent<EnemyAnimationEvents>();

            AttachPointLight(root.transform, "Aura_Light2D", Vector3.zero, new Color(1.0f, 0.56f, 0.18f, 1f), 0.78f, 3.6f);

            GameObject hurtObj = new GameObject("Hurtbox");
            hurtObj.transform.SetParent(root.transform, false);
            hurtObj.layer = enemyLayer;
            CircleCollider2D hurtCol = hurtObj.AddComponent<CircleCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.radius = 0.35f;
            Hurtbox hurtbox = hurtObj.AddComponent<Hurtbox>();
            SerializedObject soHurt = new SerializedObject(hurtbox);
            SetObjProp(soHurt, "owner", root);
            soHurt.ApplyModifiedPropertiesWithoutUndo();

            GameObject contactObj = new GameObject("ContactDamage");
            contactObj.transform.SetParent(root.transform, false);
            contactObj.layer = enemyAttackLayer;
            CircleCollider2D contactCol = contactObj.AddComponent<CircleCollider2D>();
            contactCol.isTrigger = true;
            contactCol.radius = 0.24f;
            EnemyContactDamage contactDmg = contactObj.AddComponent<EnemyContactDamage>();
            SerializedObject soContact = new SerializedObject(contactDmg);
            SetIntProp(soContact, "contactDamage", 1);
            soContact.ApplyModifiedPropertiesWithoutUndo();

            EnemyHealth eh = root.AddComponent<EnemyHealth>();
            EnemyHitReaction hitReact = root.AddComponent<EnemyHitReaction>();
            EnemyDrops drops = root.AddComponent<EnemyDrops>();
            EnemyCinderWisp wisp = root.AddComponent<EnemyCinderWisp>();

            SerializedObject soEh = new SerializedObject(eh);
            SetObjProp(soEh, "data", data);
            soEh.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soHit = new SerializedObject(hitReact);
            SetObjProp(soHit, "data", data);
            SetObjProp(soHit, "spriteRenderer", sr);
            soHit.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soDrops = new SerializedObject(drops);
            SetObjProp(soDrops, "data", data);
            soDrops.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soWisp = new SerializedObject(wisp);
            SetObjProp(soWisp, "data", data);
            SetObjProp(soWisp, "hurtbox", hurtbox);
            SetObjProp(soWisp, "spriteRenderer", sr);
            SetObjProp(soWisp, "animator", anim);
            SetObjProp(soWisp, "health", eh);
            SetObjProp(soWisp, "sparkBoltPrefab", sparkBoltPrefab);
            SetFloatProp(soWisp, "projectileSpeed", 5.6f);
            SetFloatProp(soWisp, "wispDetectRange", 7.5f);
            SetFloatProp(soWisp, "aerialVerticalTolerance", 6.5f);
            SetFloatProp(soWisp, "chargeDuration", 0.55f);
            SetIntProp(soWisp, "groundLayer", LayerMask.GetMask("Ground", "Platform"));
            soWisp.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CinderWispPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject EnsureGargoyleSentinelPrefab()
        {
            // Ensure BottomCenter pivot on all sliced Gargoyle sprites (especially perched Idle frames)
            EnsureGargoyleBottomCenterPivots(out Sprite idleSprite);

            EnemyData data = EnsureEnemyData(
                GargoyleDataPath,
                displayName: "Gargoyle Sentinel",
                movement: EnemyData.MovementType.Flying,
                maxHealth: 4,
                damage: 1,
                kbRes: 0.35f,
                patrolSpeed: 2.0f,
                chaseSpeed: 3.2f,
                detectRange: 6.8f,
                loseRange: 10.0f,
                attackRange: 4.6f,
                windup: 0.45f,
                cooldown: 2.5f,
                coinDrop: new Vector2Int(3, 4));

            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(GargoyleCtrlPath);
            EnsureControllerParams(ctrl,
                ("isMoving", AnimatorControllerParameterType.Bool),
                ("speedX", AnimatorControllerParameterType.Float),
                ("isPerched", AnimatorControllerParameterType.Bool),
                ("attack", AnimatorControllerParameterType.Trigger),
                ("hurt", AnimatorControllerParameterType.Trigger),
                ("death", AnimatorControllerParameterType.Trigger));

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer == -1) enemyAttackLayer = 16;

            GameObject root = new GameObject("Mob_GargoyleSentinel");
            root.tag = "Enemy";
            root.layer = enemyLayer;
            root.transform.localScale = new Vector3(1.55f, 1.55f, 1f);

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.linearDamping = 2.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            float sprW = idleSprite != null ? Mathf.Max(0.6f, idleSprite.bounds.size.x) : 1.0f;
            float sprH = idleSprite != null ? Mathf.Max(0.8f, idleSprite.bounds.size.y) : 1.2f;
            float colW = sprW * 0.56f;
            float colH = sprH * 0.78f;
            float effH = Mathf.Max(colW, colH);

            CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
            bodyCol.direction = CapsuleDirection2D.Vertical;
            bodyCol.size = new Vector2(colW, colH);
            // Bottom flush at localY = 0 so perched Gargoyles sit squarely on ledges/balconies with zero floating
            bodyCol.offset = new Vector2(0f, effH * 0.5f);

            float yCenter = effH * 0.5f;

            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);
            SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
            sr.sprite = idleSprite;
            sr.sortingLayerName = "Enemies";
            sr.sortingOrder = 2;
            sr.color = Color.white;

            Animator anim = visual.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            visual.AddComponent<EnemyAnimationEvents>();

            GameObject hurtObj = new GameObject("Hurtbox");
            hurtObj.transform.SetParent(root.transform, false);
            hurtObj.layer = enemyLayer;
            BoxCollider2D hurtCol = hurtObj.AddComponent<BoxCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.size = new Vector2(sprW * 0.56f, sprH * 0.72f);
            hurtCol.offset = new Vector2(0f, yCenter);
            Hurtbox hurtbox = hurtObj.AddComponent<Hurtbox>();
            SerializedObject soHurt = new SerializedObject(hurtbox);
            SetObjProp(soHurt, "owner", root);
            soHurt.ApplyModifiedPropertiesWithoutUndo();

            GameObject atkObj = new GameObject("AttackHitbox");
            atkObj.transform.SetParent(root.transform, false);
            atkObj.layer = enemyAttackLayer;
            BoxCollider2D atkCol = atkObj.AddComponent<BoxCollider2D>();
            atkCol.isTrigger = true;
            atkCol.size = new Vector2(sprW * 0.50f, sprH * 0.48f);
            atkCol.offset = new Vector2(sprW * 0.18f, yCenter * 0.78f);
            Hitbox attackHitbox = atkObj.AddComponent<Hitbox>();
            SerializedObject soAtk = new SerializedObject(attackHitbox);
            SetIntProp(soAtk, "damage", 1);
            SetObjProp(soAtk, "attackSource", root);
            soAtk.ApplyModifiedPropertiesWithoutUndo();

            GameObject contactObj = new GameObject("ContactDamage");
            contactObj.transform.SetParent(root.transform, false);
            contactObj.layer = enemyAttackLayer;
            BoxCollider2D contactCol = contactObj.AddComponent<BoxCollider2D>();
            contactCol.isTrigger = true;
            contactCol.size = new Vector2(sprW * 0.42f, sprH * 0.56f);
            contactCol.offset = new Vector2(0f, yCenter);
            EnemyContactDamage contactDmg = contactObj.AddComponent<EnemyContactDamage>();
            SerializedObject soContact = new SerializedObject(contactDmg);
            SetIntProp(soContact, "contactDamage", 1);
            soContact.ApplyModifiedPropertiesWithoutUndo();

            EnemyHealth eh = root.AddComponent<EnemyHealth>();
            EnemyHitReaction hitReact = root.AddComponent<EnemyHitReaction>();
            EnemyDrops drops = root.AddComponent<EnemyDrops>();
            EnemyGargoyleSentinel gargoyle = root.AddComponent<EnemyGargoyleSentinel>();

            SerializedObject soEh = new SerializedObject(eh);
            SetObjProp(soEh, "data", data);
            soEh.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soHit = new SerializedObject(hitReact);
            SetObjProp(soHit, "data", data);
            SetObjProp(soHit, "spriteRenderer", sr);
            soHit.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soDrops = new SerializedObject(drops);
            SetObjProp(soDrops, "data", data);
            soDrops.ApplyModifiedPropertiesWithoutUndo();

            SerializedObject soGarg = new SerializedObject(gargoyle);
            SetObjProp(soGarg, "data", data);
            SetObjProp(soGarg, "hurtbox", hurtbox);
            SetObjProp(soGarg, "attackHitbox", attackHitbox);
            SetObjProp(soGarg, "spriteRenderer", sr);
            SetObjProp(soGarg, "animator", anim);
            SetObjProp(soGarg, "health", eh);
            SetFloatProp(soGarg, "wakeDetectRange", 6.8f);
            SetFloatProp(soGarg, "aerialVerticalTolerance", 6.5f);
            SetFloatProp(soGarg, "liftHeight", 1.8f);
            SetFloatProp(soGarg, "diveSpeed", 7.0f);
            SetFloatProp(soGarg, "recoveryPunishDuration", 0.95f);
            SetIntProp(soGarg, "groundLayer", LayerMask.GetMask("Ground", "Platform"));
            soGarg.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, GargoylePrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void EnsureGargoyleBottomCenterPivots(out Sprite firstIdleSprite)
        {
            firstIdleSprite = null;
            if (!File.Exists(GargoyleSourcePng)) return;

            TextureImporter imp = AssetImporter.GetAtPath(GargoyleSourcePng) as TextureImporter;
            if (imp == null) return;

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(imp);
            if (dp != null)
            {
                dp.InitSpriteEditorDataProvider();
                SpriteRect[] rects = dp.GetSpriteRects();
                bool changed = false;
                if (rects != null)
                {
                    for (int i = 0; i < rects.Length; i++)
                    {
                        if (rects[i].alignment != SpriteAlignment.BottomCenter ||
                            Vector2.Distance(rects[i].pivot, new Vector2(0.5f, 0f)) > 0.001f)
                        {
                            rects[i].alignment = SpriteAlignment.BottomCenter;
                            rects[i].pivot = new Vector2(0.5f, 0f);
                            changed = true;
                        }
                    }
                    if (changed)
                    {
                        dp.SetSpriteRects(rects);
                        dp.Apply();
                        imp.SaveAndReimport();
                        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                    }
                }
            }

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(GargoyleSourcePng).OfType<Sprite>().ToArray();
            firstIdleSprite = sprites.FirstOrDefault(s => s != null && s.name.Contains("_Idle_0"))
                              ?? sprites.FirstOrDefault(s => s != null);
        }

        private static void EnsureAnimatorParamsForAllAct2Mobs()
        {
            // MireCrawler
            AnimatorController mireCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BramblelumeMireCrawlerSetup.ControllerPath);
            EnsureControllerParams(mireCtrl,
                ("isMoving", AnimatorControllerParameterType.Bool),
                ("speedX", AnimatorControllerParameterType.Float),
                ("isBurrowed", AnimatorControllerParameterType.Bool),
                ("attack", AnimatorControllerParameterType.Trigger),
                ("hurt", AnimatorControllerParameterType.Trigger),
                ("death", AnimatorControllerParameterType.Trigger));

            // SporeToad
            AnimatorController toadCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BramblelumeSporeToadSetup.ControllerPath);
            EnsureControllerParams(toadCtrl,
                ("isMoving", AnimatorControllerParameterType.Bool),
                ("speedX", AnimatorControllerParameterType.Float),
                ("attack", AnimatorControllerParameterType.Trigger),
                ("hurt", AnimatorControllerParameterType.Trigger),
                ("death", AnimatorControllerParameterType.Trigger));

            // CinderWisp (real or placeholder controller)
            AnimatorController wispCtrl = IsMireCrawlerDuplicate(CinderWispSourcePng)
                ? AssetDatabase.LoadAssetAtPath<AnimatorController>(CinderWispPlaceholderControllerPath)
                : AssetDatabase.LoadAssetAtPath<AnimatorController>(CinderWispCtrlPath);
            EnsureControllerParams(wispCtrl,
                ("isMoving", AnimatorControllerParameterType.Bool),
                ("speedX", AnimatorControllerParameterType.Float),
                ("charge", AnimatorControllerParameterType.Trigger),
                ("attack", AnimatorControllerParameterType.Trigger),
                ("hurt", AnimatorControllerParameterType.Trigger),
                ("death", AnimatorControllerParameterType.Trigger));

            // GargoyleSentinel
            AnimatorController gargCtrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(GargoyleCtrlPath);
            EnsureControllerParams(gargCtrl,
                ("isMoving", AnimatorControllerParameterType.Bool),
                ("speedX", AnimatorControllerParameterType.Float),
                ("isPerched", AnimatorControllerParameterType.Bool),
                ("attack", AnimatorControllerParameterType.Trigger),
                ("hurt", AnimatorControllerParameterType.Trigger),
                ("death", AnimatorControllerParameterType.Trigger));
        }

        private static void EnsureControllerParams(
            AnimatorController ctrl,
            params (string name, AnimatorControllerParameterType type)[] required)
        {
            if (ctrl == null) return;
            bool modified = false;
            foreach (var req in required)
            {
                bool exists = ctrl.parameters.Any(p => p.name == req.name && p.type == req.type);
                if (!exists)
                {
                    ctrl.AddParameter(req.name, req.type);
                    modified = true;
                }
            }
            if (modified) EditorUtility.SetDirty(ctrl);
        }

        private static AnimatorController EnsureCinderWispPlaceholderAssets(out Sprite firstFrame)
        {
            firstFrame = null;
            EnsureDirectory(Path.GetDirectoryName(CinderWispPlaceholderPath));
            EnsureDirectory(CinderWispPlaceholderAnimDir);

            // Generate a crisp 4-frame 32x32 horizontal spirit-flame strip (128x32)
            if (!File.Exists(CinderWispPlaceholderPath))
            {
                CreateCinderWispPlaceholderStrip(CinderWispPlaceholderPath);
            }

            AssetDatabase.ImportAsset(CinderWispPlaceholderPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(CinderWispPlaceholderPath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Multiple;
                imp.spritePixelsPerUnit = 32f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.wrapMode = TextureWrapMode.Clamp;

                TextureImporterSettings ts = new TextureImporterSettings();
                imp.ReadTextureSettings(ts);
                ts.spriteMeshType = SpriteMeshType.FullRect;
                imp.SetTextureSettings(ts);
                imp.SaveAndReimport();

                var factory = new SpriteDataProviderFactories();
                factory.Init();
                ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(imp);
                if (dp != null)
                {
                    dp.InitSpriteEditorDataProvider();
                    var rects = new SpriteRect[4];
                    for (int i = 0; i < 4; i++)
                    {
                        rects[i] = new SpriteRect
                        {
                            name = $"CinderWisp_PH_{i}",
                            rect = new Rect(i * 32, 0, 32, 32),
                            alignment = SpriteAlignment.Center,
                            pivot = new Vector2(0.5f, 0.5f),
                            spriteID = GUID.Generate()
                        };
                    }
                    dp.SetSpriteRects(rects);
                    dp.Apply();
                    imp.SaveAndReimport();
                    AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                }
            }

            List<Sprite> frames = AssetDatabase.LoadAllAssetsAtPath(CinderWispPlaceholderPath)
                .OfType<Sprite>()
                .OrderBy(s => s.name)
                .ToList();

            if (frames.Count > 0) firstFrame = frames[0];

            string clipPath = $"{CinderWispPlaceholderAnimDir}/CinderWisp_PH_Idle.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            clip.frameRate = 7f;
            var binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };
            var keys = new ObjectReferenceKeyframe[frames.Count];
            for (int i = 0; i < frames.Count; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / 7f, value = frames[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);
            AnimationClipSettings cs = AnimationUtility.GetAnimationClipSettings(clip);
            cs.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, cs);
            EditorUtility.SetDirty(clip);

            if (File.Exists(CinderWispPlaceholderControllerPath)) AssetDatabase.DeleteAsset(CinderWispPlaceholderControllerPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(CinderWispPlaceholderControllerPath);
            EnsureControllerParams(ctrl,
                ("isMoving", AnimatorControllerParameterType.Bool),
                ("speedX", AnimatorControllerParameterType.Float),
                ("charge", AnimatorControllerParameterType.Trigger),
                ("attack", AnimatorControllerParameterType.Trigger),
                ("hurt", AnimatorControllerParameterType.Trigger),
                ("death", AnimatorControllerParameterType.Trigger));

            AnimatorState stIdle = ctrl.layers[0].stateMachine.AddState("Idle");
            stIdle.motion = clip;
            ctrl.layers[0].stateMachine.defaultState = stIdle;
            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static void CreateCinderWispPlaceholderStrip(string outputPath)
        {
            const int frameSize = 32;
            const int frameCount = 4;
            Texture2D tex = new Texture2D(frameSize * frameCount, frameSize, TextureFormat.RGBA32, false);

            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outline = new Color(0.18f, 0.06f, 0.04f, 1f);
            Color outerFlame = new Color(0.88f, 0.28f, 0.08f, 1f);
            Color midFlame = new Color(1.0f, 0.58f, 0.14f, 1f);
            Color core = new Color(1.0f, 0.94f, 0.58f, 1f);
            Color eye = new Color(0.16f, 0.04f, 0.02f, 1f);

            for (int f = 0; f < frameCount; f++)
            {
                int ox = f * frameSize;
                float bob = Mathf.Sin(f * Mathf.PI * 0.5f) * 1.4f;
                Vector2 center = new Vector2(15.5f, 14.5f + bob);
                float tipSway = Mathf.Cos(f * Mathf.PI * 0.5f) * 2.2f;

                for (int y = 0; y < frameSize; y++)
                {
                    for (int x = 0; x < frameSize; x++)
                    {
                        // Teardrop spirit-flame signed shape
                        float dx = x - center.x;
                        float dy = y - center.y;
                        float topTaper = dy > 0f ? Mathf.Clamp01(dy / 11f) : 0f;
                        float shiftedDx = dx - tipSway * topTaper * topTaper;
                        float rx = Mathf.Lerp(9.2f, 1.5f, topTaper);
                        float ry = dy > 0f ? 11.2f : 8.4f;
                        float dist = Mathf.Sqrt((shiftedDx * shiftedDx) / (rx * rx) + (dy * dy) / (ry * ry));

                        Color c = clear;
                        if (dist <= 0.36f) c = core;
                        else if (dist <= 0.68f) c = midFlame;
                        else if (dist <= 0.92f) c = outerFlame;
                        else if (dist <= 1.08f) c = outline;

                        // Little glowing wisps / floating ember eyes
                        int eyeY = Mathf.RoundToInt(center.y - 0.5f);
                        if (y >= eyeY && y <= eyeY + 1)
                        {
                            if ((x >= 12 && x <= 13) || (x >= 18 && x <= 19)) c = eye;
                        }

                        // Trailing spark dot underneath
                        float sparkX = center.x - tipSway * 0.7f;
                        float sparkY = center.y - 10.5f - (f % 2);
                        if (Vector2.Distance(new Vector2(x, y), new Vector2(sparkX, sparkY)) <= 1.25f)
                        {
                            c = midFlame;
                        }

                        tex.SetPixel(ox + x, y, c);
                    }
                }
            }

            tex.Apply();
            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static void CreateSparkBoltTexture(string outputPath)
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color rim = new Color(0.75f, 0.22f, 0.05f, 1f);
            Color mid = new Color(1.0f, 0.58f, 0.14f, 1f);
            Color core = new Color(1.0f, 0.96f, 0.72f, 1f);

            Vector2 center = new Vector2(7.5f, 7.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - center.x) * 0.85f;
                    float dy = (y - center.y) * 1.15f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d <= 2.4f) tex.SetPixel(x, y, core);
                    else if (d <= 4.4f) tex.SetPixel(x, y, mid);
                    else if (d <= 5.8f) tex.SetPixel(x, y, rim);
                    else tex.SetPixel(x, y, clear);
                }
            }
            tex.Apply();
            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private static EnemyData EnsureEnemyData(
            string path, string displayName, EnemyData.MovementType movement,
            int maxHealth, int damage, float kbRes, float patrolSpeed, float chaseSpeed,
            float detectRange, float loseRange, float attackRange, float windup, float cooldown,
            Vector2Int coinDrop)
        {
            EnsureDirectory(Path.GetDirectoryName(path));
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(path);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                AssetDatabase.CreateAsset(data, path);
            }

            data.displayName = displayName;
            data.movement = movement;
            data.maxHealth = maxHealth;
            data.knockbackResistance = kbRes;
            data.hitInvulnerability = 0.15f;
            data.patrolSpeed = patrolSpeed;
            data.chaseSpeed = chaseSpeed;
            data.detectRange = detectRange;
            data.loseRange = loseRange;
            data.verticalDetect = 6.5f;
            data.attackDamage = damage;
            data.attackRange = attackRange;
            data.attackWindup = windup;
            data.attackCooldown = cooldown;
            data.requireSameGroundElevation = false;
            data.requireLineOfSight = true;
            data.coinDrop = coinDrop;
            data.scoreValue = 45;
            data.isBoss = false;
            EditorUtility.SetDirty(data);
            return data;
        }

        private static bool IsMireCrawlerDuplicate(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath) || !File.Exists(assetPath)) return true;
            using (var md5 = MD5.Create())
            using (var stream = File.OpenRead(assetPath))
            {
                byte[] hash = md5.ComputeHash(stream);
                string hex = BitConverter.ToString(hash).Replace("-", "");
                return string.Equals(hex, MireCrawlerMd5, StringComparison.OrdinalIgnoreCase);
            }
        }

        private static Light2D AttachPointLight(Transform parent, string name, Vector3 localPos, Color color, float intensity, float outerRadius)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            Light2D lt = go.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = color;
            lt.intensity = intensity;
            lt.pointLightInnerRadius = Mathf.Min(0.55f, outerRadius * 0.2f);
            lt.pointLightOuterRadius = outerRadius;
            lt.falloffIntensity = 0.6f;
            SetLightSortingLayers(lt, GameplayPointLightLayers);
            return lt;
        }

        private static void SetLightSortingLayers(Light2D light, string[] layerNames)
        {
            if (light == null || layerNames == null) return;
            var ids = new List<int>(layerNames.Length);
            foreach (string name in layerNames)
            {
                int id = SortingLayer.NameToID(name);
                if (id != 0 || name == "Default") ids.Add(id);
            }
            SerializedObject so = new SerializedObject(light);
            SerializedProperty prop = so.FindProperty("m_ApplyToSortingLayers");
            if (prop != null && prop.isArray)
            {
                prop.arraySize = ids.Count;
                for (int i = 0; i < ids.Count; i++) prop.GetArrayElementAtIndex(i).intValue = ids[i];
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(light);
        }

        private static void SetObjProp(SerializedObject so, string propName, UnityEngine.Object value)
        {
            SerializedProperty p = so?.FindProperty(propName);
            if (p != null) p.objectReferenceValue = value;
        }

        private static void SetIntProp(SerializedObject so, string propName, int value)
        {
            SerializedProperty p = so?.FindProperty(propName);
            if (p != null) p.intValue = value;
        }

        private static void SetFloatProp(SerializedObject so, string propName, float value)
        {
            SerializedProperty p = so?.FindProperty(propName);
            if (p != null) p.floatValue = value;
        }

        private static void EnsureDirectory(string dir)
        {
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
    }
}
#endif
