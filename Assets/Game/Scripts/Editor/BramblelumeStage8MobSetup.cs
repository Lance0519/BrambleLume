#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
    /// Isolated Act II setup tool for Stage 8 (Gilded Catacombs) custom mobs:
    /// - Ensures Mob_BoneLancer.prefab uses EnemyBoneLancer (HP 4, dmg 1, calibrated ~2.05-tile AttackHitbox,
    ///   BottomCenter pivot, grounded CapsuleCollider2D bottom at localY = 0).
    /// - Ensures Mob_CoinImp.prefab uses EnemyCoinImp (HP 2, dmg 0, EnemyContactDamage disabled & zeroed,
    ///   warm golden Aura_Light2D, BottomCenter pivot, grounded CapsuleCollider2D bottom at localY = 0).
    /// - Ensures both AnimatorControllers carry isMoving, speedX, attack, hurt, death (zero warnings).
    /// </summary>
    public static class BramblelumeStage8MobSetup
    {
        public const string Stage8PrefabDir = "Assets/Game/Prefabs/Enemies/Stage8_GildedCatacombs";
        public const string BoneLancerPrefabPath = Stage8PrefabDir + "/Mob_BoneLancer.prefab";
        public const string CoinImpPrefabPath = Stage8PrefabDir + "/Mob_CoinImp.prefab";

        private const string FutureSourcesDir = "Assets/Game/Art/Act2_Dev/FutureContent/Sources/04_Mobs";
        private const string FutureAnimDir = "Assets/Game/Art/Act2_Dev/FutureContent/Animations";
        private const string FutureDataDir = "Assets/Game/Art/Act2_Dev/FutureContent/Data";

        private const string BoneLancerExternalPng = "FutureContent/04_Mobs/Mob_BoneLancer/Mob_BoneLancer.png";
        private const string CoinImpExternalPng = "FutureContent/04_Mobs/Mob_CoinImp/Mob_CoinImp.png";

        private const string BoneLancerSourcePng = FutureSourcesDir + "/Mob_BoneLancer/Mob_BoneLancer.png";
        private const string BoneLancerCtrlPath = FutureAnimDir + "/Mob_BoneLancer/Mob_BoneLancer_Controller.controller";
        private const string BoneLancerDataPath = FutureDataDir + "/EnemyData_Mob_BoneLancer.asset";

        private const string CoinImpSourcePng = FutureSourcesDir + "/Mob_CoinImp/Mob_CoinImp.png";
        private const string CoinImpCtrlPath = FutureAnimDir + "/Mob_CoinImp/Mob_CoinImp_Controller.controller";
        private const string CoinImpDataPath = FutureDataDir + "/EnemyData_Mob_CoinImp.asset";

        private static readonly string[] GameplayPointLightLayers =
        {
            "DirtBackground", "Ground", "Decor", "Pickups",
            "Enemies", "Player", "VFX", "Foreground"
        };

        [MenuItem("Tools/Bramblelume/Act II Dev/Build Stage 8 Mob Prefabs (BoneLancer & CoinImp)", false, 204)]
        public static void BuildStage8MobsMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Stage8MobSetup] Stop Play Mode before building Stage 8 mob prefabs.");
                return;
            }

            EnsureStage8MobPrefabs(out GameObject boneLancer, out GameObject coinImp);
            EditorUtility.DisplayDialog(
                "Stage 8 Mob Prefabs Ready",
                $"Built/updated Stage 8 prefabs under:\n{Stage8PrefabDir}/\n\n" +
                $"• Mob_BoneLancer.prefab ({(boneLancer != null ? "OK" : "MISSING")})\n" +
                $"• Mob_CoinImp.prefab ({(coinImp != null ? "OK" : "MISSING")})\n\n" +
                "BottomCenter pivots, grounded colliders, and Animator parameters verified.",
                "OK");
        }

        /// <summary>
        /// Ensures Mob_BoneLancer.prefab and Mob_CoinImp.prefab exist with their specialist AI components,
        /// BottomCenter pivots, grounded colliders at localY = 0, and zero-warning Animator parameters.
        /// </summary>
        public static void EnsureStage8MobPrefabs(out GameObject boneLancerPrefab, out GameObject coinImpPrefab)
        {
            EnsureDirectory(Stage8PrefabDir);

            // Copy source sheets from FutureContent/ if missing in Assets/
            CopySourceIfMissing(BoneLancerExternalPng, BoneLancerSourcePng);
            CopySourceIfMissing(CoinImpExternalPng, CoinImpSourcePng);

            // Build base animations/controllers if missing
            if (!File.Exists(BoneLancerCtrlPath) || !File.Exists(CoinImpCtrlPath))
            {
                BramblelumeFutureContentPrefabBuilder.RebuildStage6SourceMobPrefabs();
            }

            boneLancerPrefab = EnsureBoneLancerPrefab();
            coinImpPrefab = EnsureCoinImpPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[Stage8MobSetup] Stage 8 mob prefabs & Animator parameters ready in '{Stage8PrefabDir}'.</color>");
        }

        private static GameObject EnsureBoneLancerPrefab()
        {
            EnsureBottomCenterPivots(BoneLancerSourcePng, out Sprite idleSprite, "_Idle_0");

            EnemyData data = EnsureEnemyData(
                BoneLancerDataPath,
                displayName: "Bone Lancer",
                movement: EnemyData.MovementType.Ground,
                maxHealth: 4,
                damage: 1,
                kbRes: 0.30f,
                patrolSpeed: 1.4f,
                chaseSpeed: 2.6f,
                detectRange: 6.5f,
                loseRange: 10.5f,
                verticalDetect: 2.5f,
                attackRange: 2.05f,
                windup: 0.55f,
                cooldown: 1.75f,
                attackKnockback: 4.5f,
                requireSameGround: true,
                coinDrop: new Vector2Int(2, 4),
                scoreValue: 50);

            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(BoneLancerCtrlPath);
            EnsureControllerParams(ctrl,
                ("isMoving", AnimatorControllerParameterType.Bool),
                ("speedX", AnimatorControllerParameterType.Float),
                ("attack", AnimatorControllerParameterType.Trigger),
                ("hurt", AnimatorControllerParameterType.Trigger),
                ("death", AnimatorControllerParameterType.Trigger));

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer == -1) enemyAttackLayer = 16;
            int groundMask = LayerMask.GetMask("Ground", "Platform");

            GameObject root = new GameObject("Mob_BoneLancer");
            root.tag = "Enemy";
            root.layer = enemyLayer;
            root.transform.localScale = new Vector3(1.55f, 1.55f, 1f);

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.2f;
            rb.linearDamping = 1.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            float sprW = idleSprite != null ? Mathf.Max(0.5f, idleSprite.bounds.size.x) : 0.9f;
            float sprH = idleSprite != null ? Mathf.Max(0.8f, idleSprite.bounds.size.y) : 1.35f;
            float colW = sprW * 0.62f;
            float colH = sprH * 0.78f;
            bool isHoriz = colW > colH;
            float effH = isHoriz ? Mathf.Min(colW, colH) : Mathf.Max(colW, colH);
            float yCenter = effH * 0.5f;

            CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
            bodyCol.direction = isHoriz ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            bodyCol.size = new Vector2(colW, colH);
            // Bottom flush at localY = 0 so Bone Lancer feet sit solidly on catacomb floors
            bodyCol.offset = new Vector2(0f, yCenter);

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
            hurtCol.size = new Vector2(sprW * 0.60f, sprH * 0.74f);
            hurtCol.offset = new Vector2(0f, yCenter);
            Hurtbox hurtbox = hurtObj.AddComponent<Hurtbox>();
            SerializedObject soHurt = new SerializedObject(hurtbox);
            SetObjProp(soHurt, "owner", root);
            soHurt.ApplyModifiedPropertiesWithoutUndo();

            // Calibrated ~2.05-tile piercing horizontal spear reach hitbox (at 1.55x scale: (0.70 + 1.24/2) * 1.55 ≈ 2.05)
            GameObject atkObj = new GameObject("AttackHitbox");
            atkObj.transform.SetParent(root.transform, false);
            atkObj.layer = enemyAttackLayer;
            BoxCollider2D atkCol = atkObj.AddComponent<BoxCollider2D>();
            atkCol.isTrigger = true;
            atkCol.size = new Vector2(1.24f, 0.58f);
            atkCol.offset = new Vector2(0.70f, yCenter);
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
            contactCol.size = new Vector2(sprW * 0.46f, sprH * 0.60f);
            contactCol.offset = new Vector2(0f, yCenter);
            EnemyContactDamage contactDmg = contactObj.AddComponent<EnemyContactDamage>();
            SerializedObject soContact = new SerializedObject(contactDmg);
            SetIntProp(soContact, "contactDamage", 1);
            SetFloatProp(soContact, "contactKnockback", 4.5f);
            soContact.ApplyModifiedPropertiesWithoutUndo();

            EnemyHealth eh = root.AddComponent<EnemyHealth>();
            EnemyHitReaction hitReact = root.AddComponent<EnemyHitReaction>();
            EnemyDrops drops = root.AddComponent<EnemyDrops>();
            EnemyBoneLancer lancer = root.AddComponent<EnemyBoneLancer>();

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

            SerializedObject soLancer = new SerializedObject(lancer);
            SetObjProp(soLancer, "data", data);
            SetObjProp(soLancer, "hurtbox", hurtbox);
            SetObjProp(soLancer, "attackHitbox", attackHitbox);
            SetObjProp(soLancer, "spriteRenderer", sr);
            SetObjProp(soLancer, "animator", anim);
            SetObjProp(soLancer, "health", eh);
            SetIntProp(soLancer, "groundLayer", groundMask);
            SetFloatProp(soLancer, "telegraphDuration", 0.55f);
            SetFloatProp(soLancer, "lungeSpeed", 3.6f);
            SetFloatProp(soLancer, "lungeDuration", 0.22f);
            SetFloatProp(soLancer, "thrustKnockback", 4.5f);
            SetFloatProp(soLancer, "recoveryDuration", 0.55f);
            SetFloatProp(soLancer, "fallbackCooldown", 1.75f);
            SetFloatProp(soLancer, "fallbackAttackRange", 2.05f);
            soLancer.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BoneLancerPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject EnsureCoinImpPrefab()
        {
            EnsureBottomCenterPivots(CoinImpSourcePng, out Sprite idleSprite, "_Idle_0");

            EnemyData data = EnsureEnemyData(
                CoinImpDataPath,
                displayName: "Cursed Coin-Imp",
                movement: EnemyData.MovementType.Ground,
                maxHealth: 2,
                damage: 0,
                kbRes: 0.10f,
                patrolSpeed: 2.0f,
                chaseSpeed: 4.6f,
                detectRange: 7.0f,
                loseRange: 10.5f,
                verticalDetect: 2.5f,
                attackRange: 0.0f,
                windup: 0.0f,
                cooldown: 1.4f,
                attackKnockback: 0.0f,
                requireSameGround: true,
                coinDrop: new Vector2Int(8, 12),
                scoreValue: 80);

            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(CoinImpCtrlPath);
            EnsureControllerParams(ctrl,
                ("isMoving", AnimatorControllerParameterType.Bool),
                ("speedX", AnimatorControllerParameterType.Float),
                ("attack", AnimatorControllerParameterType.Trigger),
                ("hurt", AnimatorControllerParameterType.Trigger),
                ("death", AnimatorControllerParameterType.Trigger));

            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer == -1) enemyAttackLayer = 16;
            int groundMask = LayerMask.GetMask("Ground", "Platform");

            GameObject root = new GameObject("Mob_CoinImp");
            root.tag = "Enemy";
            root.layer = enemyLayer;
            root.transform.localScale = new Vector3(1.35f, 1.35f, 1f);

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.2f;
            rb.linearDamping = 1.0f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            float sprW = idleSprite != null ? Mathf.Max(0.5f, idleSprite.bounds.size.x) : 0.85f;
            float sprH = idleSprite != null ? Mathf.Max(0.6f, idleSprite.bounds.size.y) : 1.05f;
            float colW = sprW * 0.62f;
            float colH = sprH * 0.78f;
            bool isHoriz = colW > colH;
            float effH = isHoriz ? Mathf.Min(colW, colH) : Mathf.Max(colW, colH);
            float yCenter = effH * 0.5f;

            CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
            bodyCol.direction = isHoriz ? CapsuleDirection2D.Horizontal : CapsuleDirection2D.Vertical;
            bodyCol.size = new Vector2(colW, colH);
            // Bottom flush at localY = 0 so Coin-Imp feet sit flush on catacomb tiles
            bodyCol.offset = new Vector2(0f, yCenter);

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

            // Warm golden treasure aura
            AttachPointLight(root.transform, "Aura_Light2D", new Vector3(0f, yCenter, 0f), new Color(1.0f, 0.85f, 0.25f, 1f), 0.72f, 2.8f);

            GameObject hurtObj = new GameObject("Hurtbox");
            hurtObj.transform.SetParent(root.transform, false);
            hurtObj.layer = enemyLayer;
            BoxCollider2D hurtCol = hurtObj.AddComponent<BoxCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.size = new Vector2(sprW * 0.60f, sprH * 0.74f);
            hurtCol.offset = new Vector2(0f, yCenter);
            Hurtbox hurtbox = hurtObj.AddComponent<Hurtbox>();
            SerializedObject soHurt = new SerializedObject(hurtbox);
            SetObjProp(soHurt, "owner", root);
            soHurt.ApplyModifiedPropertiesWithoutUndo();

            // Zeroed and disabled ContactDamage so the skittish Coin-Imp never harms the player
            GameObject contactObj = new GameObject("ContactDamage");
            contactObj.transform.SetParent(root.transform, false);
            contactObj.layer = enemyAttackLayer;
            BoxCollider2D contactCol = contactObj.AddComponent<BoxCollider2D>();
            contactCol.isTrigger = true;
            contactCol.enabled = false;
            contactCol.size = new Vector2(sprW * 0.56f, sprH * 0.70f);
            contactCol.offset = new Vector2(0f, yCenter);
            EnemyContactDamage contactDmg = contactObj.AddComponent<EnemyContactDamage>();
            SerializedObject soContact = new SerializedObject(contactDmg);
            SetIntProp(soContact, "contactDamage", 0);
            SetFloatProp(soContact, "contactKnockback", 0f);
            soContact.ApplyModifiedPropertiesWithoutUndo();
            contactDmg.enabled = false;

            EnemyHealth eh = root.AddComponent<EnemyHealth>();
            EnemyHitReaction hitReact = root.AddComponent<EnemyHitReaction>();
            EnemyDrops drops = root.AddComponent<EnemyDrops>();
            EnemyCoinImp imp = root.AddComponent<EnemyCoinImp>();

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

            SerializedObject soImp = new SerializedObject(imp);
            SetObjProp(soImp, "data", data);
            SetObjProp(soImp, "hurtbox", hurtbox);
            SetObjProp(soImp, "spriteRenderer", sr);
            SetObjProp(soImp, "animator", anim);
            SetObjProp(soImp, "health", eh);
            SetIntProp(soImp, "groundLayer", groundMask);
            SetFloatProp(soImp, "fleeSpeed", 4.6f);
            SetFloatProp(soImp, "fallbackDetectRange", 7.0f);
            SetFloatProp(soImp, "cornerStumbleRange", 3.2f);
            SetFloatProp(soImp, "stumbleDuration", 1.1f);
            SetFloatProp(soImp, "escapeDashSpeed", 5.2f);
            SetFloatProp(soImp, "escapeDashDuration", 0.45f);
            soImp.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CoinImpPrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
        }

        private static void EnsureBottomCenterPivots(string assetPath, out Sprite firstIdleSprite, string idleToken)
        {
            firstIdleSprite = null;
            if (!File.Exists(assetPath)) return;

            TextureImporter imp = AssetImporter.GetAtPath(assetPath) as TextureImporter;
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

            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(assetPath).OfType<Sprite>().ToArray();
            firstIdleSprite = sprites.FirstOrDefault(s => s != null && s.name.Contains(idleToken))
                              ?? sprites.FirstOrDefault(s => s != null);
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

        private static void CopySourceIfMissing(string externalPath, string assetPath)
        {
            if (File.Exists(assetPath) || !File.Exists(externalPath)) return;
            EnsureDirectory(Path.GetDirectoryName(assetPath));
            File.Copy(externalPath, assetPath, overwrite: false);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static EnemyData EnsureEnemyData(
            string path, string displayName, EnemyData.MovementType movement,
            int maxHealth, int damage, float kbRes, float patrolSpeed, float chaseSpeed,
            float detectRange, float loseRange, float verticalDetect, float attackRange,
            float windup, float cooldown, float attackKnockback, bool requireSameGround,
            Vector2Int coinDrop, int scoreValue)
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
            data.verticalDetect = verticalDetect;
            data.attackDamage = damage;
            data.attackRange = attackRange;
            data.attackWindup = windup;
            data.attackCooldown = cooldown;
            data.attackKnockback = attackKnockback;
            data.requireSameGroundElevation = requireSameGround;
            data.requireLineOfSight = true;
            data.coinDrop = coinDrop;
            data.scoreValue = scoreValue;
            data.isBoss = false;
            EditorUtility.SetDirty(data);
            return data;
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
