#if UNITY_EDITOR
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
    /// Isolated Act II setup tool that slices Mob_SporeToad.png (2496x1664, 5 rows, 27 frames),
    /// builds animations + SporeToad_Controller.controller, EnemyData_SporeToad.asset,
    /// SporeProjectile.prefab, and SporeToad.prefab strictly under Assets/Game/Art/Act2_Dev/Stage06_BrambleBog/.
    /// Does NOT touch any v1.0 enemy prefab or Stages 1-5 (AGENTS.md Section 6).
    /// </summary>
    public static class BramblelumeSporeToadSetup
    {
        public const string BaseDir = "Assets/Game/Art/Act2_Dev/Stage06_BrambleBog";
        public const string SheetPath = BaseDir + "/Enemies/Mob_SporeToad.png";
        public const string AnimDir = BaseDir + "/Animations/SporeToad";
        public const string ControllerPath = AnimDir + "/SporeToad_Controller.controller";
        public const string DataPath = BaseDir + "/Data/EnemyData_SporeToad.asset";
        public const string ProjectileSpritePath = BaseDir + "/Enemies/SporeOrb_Generated.png";
        public const string Stage6EnemiesPrefabDir = "Assets/Game/Prefabs/Enemies/Stage6_BrambleBog";
        public const string BaseEnemiesDir = "Assets/Game/Prefabs/Enemies";
        public const string ProjectilePrefabPath = Stage6EnemiesPrefabDir + "/SporeProjectile.prefab";
        public const string PrefabPath = Stage6EnemiesPrefabDir + "/SporeToad.prefab";

        private const int SheetWidth = 2496;
        private const int SheetHeight = 1664;
        private const int ColWidth = 312; // 2496 / 8 exact
        private const float SpritePPU = 260f;
        private static readonly Vector3 ToadDisplayScale = new Vector3(1.55f, 1.55f, 1f);

        private static readonly string[] GameplayPointLightLayers =
        {
            "DirtBackground", "Ground", "Decor", "Pickups",
            "Enemies", "Player", "VFX", "Foreground"
        };

        private readonly struct RowSpec
        {
            public readonly string prefix;
            public readonly int frameCount;
            public readonly int topY;
            public readonly int bottomY;
            public readonly int feetY;

            public RowSpec(string prefix, int frameCount, int topY, int bottomY, int feetY)
            {
                this.prefix = prefix;
                this.frameCount = frameCount;
                this.topY = topY;
                this.bottomY = bottomY;
                this.feetY = feetY;
            }
        }

        // Exact measured pixel bands for Mob_SporeToad.png (2496x1664)
        private static readonly RowSpec[] RowSpecs =
        {
            new RowSpec("SporeToad_Idle",  4,    0,  332,  308),
            new RowSpec("SporeToad_Hop",   6,  332,  665,  640),
            new RowSpec("SporeToad_Spit",  8,  665,  998,  974),
            new RowSpec("SporeToad_Hurt",  4,  998, 1331, 1306),
            new RowSpec("SporeToad_Death", 5, 1331, 1664, 1644)
        };

        [MenuItem("Tools/Bramblelume/Act II Dev/Build All Stage 6 Mob Prefabs (SporeToad + Bog Variants)", false, 196)]
        public static void BuildStage6MobRosterMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SporeToadSetup] Stop Play Mode before building Stage 6 mob prefabs.");
                return;
            }

            int count = EnsureStage6MobRoster();
            EditorUtility.DisplayDialog(
                "Stage 6 Mob Roster Ready",
                $"Built {count} Stage 6 mob prefabs under:\n{Stage6EnemiesPrefabDir}/\n\n• SporeToad + SporeProjectile (27 frames cleanly sliced)\n• BogSlime, BogRat, BogBat, BogMimic (linked Prefab Variants)\n\nNote: Mob_MireCrawler.png is not yet in FutureContent/04_Mobs/.",
                "OK");
        }

        /// <summary>
        /// Ensures the complete Stage 6 mob roster exists under Assets/Game/Prefabs/Enemies/Stage6_BrambleBog/:
        /// - Re-slices Mob_SporeToad.png cleanly into 27 animation frames (fixes any auto-sliced fragments)
        ///   and builds SporeToad.prefab + SporeProjectile.prefab.
        /// - Creates 4 linked Prefab Variants (BogSlime, BogRat, BogBat, BogMimic) from v1.0 base prefabs
        ///   without touching any v1.0 asset.
        /// </summary>
        public static int EnsureStage6MobRoster()
        {
            EnsureDirectory(Stage6EnemiesPrefabDir);
            int built = 0;

            if (EnsureSporeToadPrefab() != null)
            {
                built += 2; // SporeToad + SporeProjectile
            }

            var variants = new (string variantName, string basePrefabName, Color tint)[]
            {
                ("BogSlime", "Slime", new Color(0.76f, 1.00f, 0.84f, 1f)),
                ("BogRat",   "Rat",   new Color(0.84f, 0.96f, 0.82f, 1f)),
                ("BogBat",   "Bat",   new Color(0.82f, 0.94f, 1.00f, 1f)),
                ("BogMimic", "Mimic", new Color(0.82f, 0.96f, 0.84f, 1f))
            };

            foreach (var v in variants)
            {
                string srcPath = $"{BaseEnemiesDir}/{v.basePrefabName}.prefab";
                string dstPath = $"{Stage6EnemiesPrefabDir}/{v.variantName}.prefab";
                GameObject basePrefab = AssetDatabase.LoadAssetAtPath<GameObject>(srcPath);
                if (basePrefab == null)
                {
                    Debug.LogWarning($"[SporeToadSetup] Base prefab missing for variant '{v.variantName}': {srcPath}");
                    continue;
                }

                GameObject inst = (GameObject)PrefabUtility.InstantiatePrefab(basePrefab);
                inst.name = v.variantName;
                SpriteRenderer sr = inst.GetComponentInChildren<SpriteRenderer>();
                if (sr != null)
                {
                    sr.color = v.tint;
                    EditorUtility.SetDirty(sr);
                }

                PrefabUtility.SaveAsPrefabAsset(inst, dstPath);
                Object.DestroyImmediate(inst);
                built++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[SporeToadSetup] Built {built} Stage 6 mob prefabs in '{Stage6EnemiesPrefabDir}'.</color>");
            return built;
        }

        [MenuItem("Tools/Bramblelume/Act II Dev/Build Spore Toad Prefab & Animations", false, 197)]
        public static void BuildSporeToadMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[SporeToadSetup] Stop Play Mode before building Spore Toad assets.");
                return;
            }

            GameObject prefab = EnsureSporeToadPrefab();
            if (prefab != null)
            {
                EditorUtility.DisplayDialog(
                    "Spore Toad Ready",
                    $"Built isolated Stage 6 Spore Toad assets:\n- {PrefabPath}\n- {ProjectilePrefabPath}\n- {DataPath}\n- {ControllerPath}",
                    "OK");
            }
        }

        /// <summary>
        /// Ensures Mob_SporeToad.png is sliced, animations/controller exist, EnemyData is populated,
        /// and both SporeProjectile.prefab and SporeToad.prefab are built. Returns the SporeToad prefab.
        /// </summary>
        public static GameObject EnsureSporeToadPrefab()
        {
            if (!File.Exists(SheetPath))
            {
                Debug.LogWarning($"[SporeToadSetup] Sprite sheet missing at '{SheetPath}'.");
                return null;
            }

            EnsureDirectory(AnimDir);
            EnsureDirectory(Path.GetDirectoryName(DataPath));
            EnsureDirectory(Path.GetDirectoryName(PrefabPath));

            SliceSpriteSheet();
            AnimatorController controller = BuildAnimationsAndController(out Sprite idleSprite);
            if (controller == null || idleSprite == null)
            {
                Debug.LogError("[SporeToadSetup] Failed to build SporeToad controller or idle sprite.");
                return null;
            }

            EnemyData data = EnsureEnemyData();
            GameObject projPrefab = EnsureSporeProjectilePrefab();
            GameObject toadPrefab = BuildSporeToadPrefab(data, controller, idleSprite, projPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[SporeToadSetup] Spore Toad prefab ready at '{PrefabPath}'.</color>");
            return toadPrefab;
        }

        private static void SliceSpriteSheet()
        {
            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = SpritePPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return;

            dataProvider.InitSpriteEditorDataProvider();

            var existingIds = new Dictionary<string, GUID>();
            SpriteRect[] existing = dataProvider.GetSpriteRects();
            if (existing != null)
            {
                foreach (SpriteRect sr in existing)
                {
                    if (!string.IsNullOrEmpty(sr.name)) existingIds[sr.name] = sr.spriteID;
                }
            }

            var rects = new List<SpriteRect>(27);
            for (int r = 0; r < RowSpecs.Length; r++)
            {
                RowSpec row = RowSpecs[r];
                int rowHeight = row.bottomY - row.topY;
                float unityRectY = SheetHeight - row.bottomY;
                float pivotY = Mathf.Clamp01((float)(row.bottomY - row.feetY) / rowHeight);

                for (int c = 0; c < row.frameCount; c++)
                {
                    string name = $"{row.prefix}_{c}";
                    GUID id = existingIds.TryGetValue(name, out GUID prev) ? prev : GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = name,
                        rect = new Rect(c * ColWidth, unityRectY, ColWidth, rowHeight),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(0.5f, pivotY),
                        spriteID = id
                    });
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        }

        private static AnimatorController BuildAnimationsAndController(out Sprite firstIdleSprite)
        {
            firstIdleSprite = null;
            Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            var byName = new Dictionary<string, Sprite>();
            foreach (Sprite s in allSprites)
            {
                if (s != null) byName[s.name] = s;
            }

            AnimationClip BuildClip(string clipName, string prefix, int frameCount, float fps, bool loop)
            {
                var frames = new List<Sprite>(frameCount);
                for (int i = 0; i < frameCount; i++)
                {
                    if (byName.TryGetValue($"{prefix}_{i}", out Sprite spr)) frames.Add(spr);
                }
                if (frames.Count == 0) return null;

                string clipPath = $"{AnimDir}/{clipName}.anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, clipPath);
                }
                clip.frameRate = fps;

                var binding = new EditorCurveBinding
                {
                    type = typeof(SpriteRenderer),
                    path = "",
                    propertyName = "m_Sprite"
                };

                var keyframes = new ObjectReferenceKeyframe[frames.Count];
                for (int i = 0; i < frames.Count; i++)
                {
                    keyframes[i] = new ObjectReferenceKeyframe
                    {
                        time = i / fps,
                        value = frames[i]
                    };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

                AnimationClipSettings clipSettings = AnimationUtility.GetAnimationClipSettings(clip);
                clipSettings.loopTime = loop;
                AnimationUtility.SetAnimationClipSettings(clip, clipSettings);

                EditorUtility.SetDirty(clip);
                return clip;
            }

            AnimationClip idleClip = BuildClip("SporeToad_Idle", "SporeToad_Idle", 4, 7f, true);
            AnimationClip hopClip = BuildClip("SporeToad_Hop", "SporeToad_Hop", 6, 10f, true);
            AnimationClip spitClip = BuildClip("SporeToad_Spit", "SporeToad_Spit", 8, 12f, false);
            AnimationClip hurtClip = BuildClip("SporeToad_Hurt", "SporeToad_Hurt", 4, 12f, false);
            AnimationClip deathClip = BuildClip("SporeToad_Death", "SporeToad_Death", 5, 10f, false);

            byName.TryGetValue("SporeToad_Idle_0", out firstIdleSprite);

            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            ctrl.AddParameter("speedX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("death", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState stIdle = sm.AddState("Idle");
            stIdle.motion = idleClip;
            AnimatorState stHop = sm.AddState("Hop");
            stHop.motion = hopClip;
            AnimatorState stSpit = sm.AddState("Spit");
            stSpit.motion = spitClip;
            AnimatorState stHurt = sm.AddState("Hurt");
            stHurt.motion = hurtClip;
            AnimatorState stDeath = sm.AddState("Death");
            stDeath.motion = deathClip;
            sm.defaultState = stIdle;

            var tIdleToHop = stIdle.AddTransition(stHop);
            tIdleToHop.hasExitTime = false;
            tIdleToHop.duration = 0.05f;
            tIdleToHop.AddCondition(AnimatorConditionMode.Greater, 0.15f, "speedX");

            var tHopToIdle = stHop.AddTransition(stIdle);
            tHopToIdle.hasExitTime = false;
            tHopToIdle.duration = 0.05f;
            tHopToIdle.AddCondition(AnimatorConditionMode.Less, 0.1f, "speedX");

            var tAnySpit = sm.AddAnyStateTransition(stSpit);
            tAnySpit.hasExitTime = false;
            tAnySpit.duration = 0.04f;
            tAnySpit.AddCondition(AnimatorConditionMode.If, 0f, "attack");

            var tSpitDone = stSpit.AddTransition(stIdle);
            tSpitDone.hasExitTime = true;
            tSpitDone.exitTime = 0.95f;
            tSpitDone.duration = 0.06f;

            var tAnyHurt = sm.AddAnyStateTransition(stHurt);
            tAnyHurt.hasExitTime = false;
            tAnyHurt.duration = 0.03f;
            tAnyHurt.AddCondition(AnimatorConditionMode.If, 0f, "hurt");

            var tHurtDone = stHurt.AddTransition(stIdle);
            tHurtDone.hasExitTime = true;
            tHurtDone.exitTime = 0.95f;
            tHurtDone.duration = 0.05f;

            var tAnyDeath = sm.AddAnyStateTransition(stDeath);
            tAnyDeath.hasExitTime = false;
            tAnyDeath.duration = 0.03f;
            tAnyDeath.canTransitionToSelf = false;
            tAnyDeath.AddCondition(AnimatorConditionMode.If, 0f, "death");

            EditorUtility.SetDirty(ctrl);
            return ctrl;
        }

        private static EnemyData EnsureEnemyData()
        {
            EnemyData data = AssetDatabase.LoadAssetAtPath<EnemyData>(DataPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<EnemyData>();
                AssetDatabase.CreateAsset(data, DataPath);
            }

            data.displayName = "Spore Toad";
            data.movement = EnemyData.MovementType.Ground;
            data.maxHealth = 3;
            data.knockbackResistance = 0.15f;
            data.hitInvulnerability = 0.15f;
            data.patrolSpeed = 1.0f;
            data.chaseSpeed = 1.4f;
            data.patrolDistance = 3.5f;
            data.detectRange = 8.5f;
            data.loseRange = 12.0f;
            data.verticalDetect = 4.0f;
            data.attackDamage = 1;
            data.attackRange = 7.2f;
            data.attackCooldown = 2.4f;
            data.attackWindup = 0.60f;
            data.attackTimeout = 1.5f;
            data.attackKnockback = 3.0f;
            data.hasShield = false;
            data.requireSameGroundElevation = false; // Ranged spore lobs across slight terraces
            data.requireLineOfSight = true;
            data.scoreValue = 45;
            data.coinDrop = new Vector2Int(2, 3);
            data.appleChance = 0.12f;
            data.potionChance = 0.03f;
            data.isBoss = false;

            EditorUtility.SetDirty(data);
            return data;
        }

        private static GameObject EnsureSporeProjectilePrefab()
        {
            if (!File.Exists(ProjectileSpritePath))
            {
                CreateSporeOrbTexture(ProjectileSpritePath);
            }

            AssetDatabase.ImportAsset(ProjectileSpritePath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter imp = AssetImporter.GetAtPath(ProjectileSpritePath) as TextureImporter;
            if (imp != null)
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 24f;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.mipmapEnabled = false;
                imp.alphaIsTransparency = true;
                imp.SaveAndReimport();
            }

            Sprite orbSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ProjectileSpritePath);

            GameObject root = new GameObject("SporeProjectile");
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer != -1) root.layer = enemyAttackLayer;

            SpriteRenderer sr = root.AddComponent<SpriteRenderer>();
            sr.sprite = orbSprite;
            sr.sortingLayerName = "VFX";
            sr.sortingOrder = 6;
            sr.color = Color.white;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 1.15f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.freezeRotation = true;

            CircleCollider2D col = root.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.22f;

            Light2D lt = root.AddComponent<Light2D>();
            lt.lightType = Light2D.LightType.Point;
            lt.color = new Color(0.28f, 1.0f, 0.72f, 1f);
            lt.intensity = 0.65f;
            lt.pointLightInnerRadius = 0.25f;
            lt.pointLightOuterRadius = 1.9f;
            lt.falloffIntensity = 0.6f;
            SetLightSortingLayers(lt, GameplayPointLightLayers);

            SporeProjectile proj = root.AddComponent<SporeProjectile>();
            SerializedObject so = new SerializedObject(proj);
            so.FindProperty("damage").intValue = 1;
            so.FindProperty("spriteRenderer").objectReferenceValue = sr;
            so.FindProperty("groundLayerMask").intValue = LayerMask.GetMask("Ground", "Platform");
            so.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ProjectilePrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static GameObject BuildSporeToadPrefab(
            EnemyData data, AnimatorController ctrl, Sprite idleSprite, GameObject projPrefab)
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer == -1) enemyAttackLayer = 16;

            GameObject root = new GameObject("SporeToad");
            root.tag = "Enemy";
            root.layer = enemyLayer;
            root.transform.localScale = ToadDisplayScale;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.2f;
            rb.linearDamping = 1.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
            bodyCol.direction = CapsuleDirection2D.Horizontal;
            bodyCol.size = new Vector2(0.76f, 0.64f);
            bodyCol.offset = new Vector2(0f, 0.32f); // Bottom-aligned to localY = 0 (exact feet pivot)

            // Visual child (SpriteRenderer + Animator + EnemyAnimationEvents)
            GameObject visualObj = new GameObject("Visual");
            visualObj.transform.SetParent(root.transform, false);
            SpriteRenderer sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sprite = idleSprite;
            sr.sortingLayerName = "Enemies";
            sr.sortingOrder = 2;
            sr.color = Color.white;

            Animator anim = visualObj.AddComponent<Animator>();
            anim.runtimeAnimatorController = ctrl;
            anim.applyRootMotion = false;
            visualObj.AddComponent<EnemyAnimationEvents>();

            // Hurtbox child
            GameObject hurtObj = new GameObject("Hurtbox");
            hurtObj.transform.SetParent(root.transform, false);
            hurtObj.layer = enemyLayer;
            BoxCollider2D hurtCol = hurtObj.AddComponent<BoxCollider2D>();
            hurtCol.isTrigger = true;
            hurtCol.size = new Vector2(0.72f, 0.58f);
            hurtCol.offset = new Vector2(0f, 0.29f);
            Hurtbox hurtbox = hurtObj.AddComponent<Hurtbox>();
            SerializedObject soHurt = new SerializedObject(hurtbox);
            soHurt.FindProperty("owner").objectReferenceValue = root;
            soHurt.ApplyModifiedPropertiesWithoutUndo();

            // ContactDamage child
            GameObject contactObj = new GameObject("ContactDamage");
            contactObj.transform.SetParent(root.transform, false);
            contactObj.layer = enemyAttackLayer;
            BoxCollider2D contactCol = contactObj.AddComponent<BoxCollider2D>();
            contactCol.isTrigger = true;
            contactCol.size = new Vector2(0.56f, 0.46f);
            contactCol.offset = new Vector2(0f, 0.24f);
            EnemyContactDamage contactDmg = contactObj.AddComponent<EnemyContactDamage>();
            SerializedObject soContact = new SerializedObject(contactDmg);
            SerializedProperty cDmgProp = soContact.FindProperty("damage");
            if (cDmgProp != null) cDmgProp.intValue = 1;
            soContact.ApplyModifiedPropertiesWithoutUndo();

            // Core Enemy components
            EnemyHealth eh = root.AddComponent<EnemyHealth>();
            EnemyHitReaction hitReact = root.AddComponent<EnemyHitReaction>();
            EnemyDrops drops = root.AddComponent<EnemyDrops>();
            EnemySporeToad toad = root.AddComponent<EnemySporeToad>();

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

            SerializedObject soToad = new SerializedObject(toad);
            SetObjProp(soToad, "data", data);
            SetObjProp(soToad, "hurtbox", hurtbox);
            SetObjProp(soToad, "spriteRenderer", sr);
            SetObjProp(soToad, "animator", anim);
            SetObjProp(soToad, "health", eh);
            SetObjProp(soToad, "sporeProjectilePrefab", projPrefab);
            SetIntProp(soToad, "groundLayer", LayerMask.GetMask("Ground", "Platform"));
            soToad.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void CreateSporeOrbTexture(string outputPath)
        {
            const int size = 16;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color outer = new Color(0.10f, 0.42f, 0.34f, 1f);
            Color mid = new Color(0.24f, 0.90f, 0.58f, 1f);
            Color core = new Color(0.84f, 1.0f, 0.78f, 1f);

            Vector2 center = new Vector2(7.5f, 7.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center);
                    if (d <= 2.6f) tex.SetPixel(x, y, core);
                    else if (d <= 4.8f) tex.SetPixel(x, y, mid);
                    else if (d <= 6.2f) tex.SetPixel(x, y, outer);
                    else tex.SetPixel(x, y, clear);
                }
            }
            tex.Apply();
            EnsureDirectory(Path.GetDirectoryName(outputPath));
            File.WriteAllBytes(outputPath, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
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
                for (int i = 0; i < ids.Count; i++)
                {
                    prop.GetArrayElementAtIndex(i).intValue = ids[i];
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(light);
        }

        private static void SetObjProp(SerializedObject so, string propName, Object value)
        {
            SerializedProperty p = so?.FindProperty(propName);
            if (p != null) p.objectReferenceValue = value;
        }

        private static void SetIntProp(SerializedObject so, string propName, int value)
        {
            SerializedProperty p = so?.FindProperty(propName);
            if (p != null) p.intValue = value;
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
