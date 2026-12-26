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

namespace Bramblelume.Editor
{
    /// <summary>
    /// Isolated Act II setup tool that copies FutureContent/04_Mobs/MISSING_01_Mob_MireCrawler/MireCrawler.png,
    /// alpha-island slices it into 5 rows (25 frames: R0=4 Burrow, R1=6 Move, R2=6 Lunge, R3=4 Hurt, R4=5 Death),
    /// builds clips + MireCrawler_Controller.controller, EnemyData_MireCrawler.asset, and MireCrawler.prefab
    /// under Assets/Game/Prefabs/Enemies/Stage6_BrambleBog/.
    /// Strictly isolated from v1.0 assets and scenes (AGENTS.md Section 6).
    /// </summary>
    public static class BramblelumeMireCrawlerSetup
    {
        public const string SourcePngPath = "FutureContent/04_Mobs/MISSING_01_Mob_MireCrawler/MireCrawler.png";
        public const string BaseDir = "Assets/Game/Art/Act2_Dev/Stage06_BrambleBog";
        public const string SheetPath = BaseDir + "/Enemies/Mob_MireCrawler.png";
        public const string AnimDir = BaseDir + "/Animations/MireCrawler";
        public const string ControllerPath = AnimDir + "/MireCrawler_Controller.controller";
        public const string DataPath = BaseDir + "/Data/EnemyData_MireCrawler.asset";
        public const string PrefabDir = "Assets/Game/Prefabs/Enemies/Stage6_BrambleBog";
        public const string PrefabPath = PrefabDir + "/MireCrawler.prefab";

        private const float SpritePPU = 250f;
        private static readonly Vector3 DisplayScale = new Vector3(1.45f, 1.45f, 1f);

        private readonly struct RowSpec
        {
            public readonly string stateName;
            public readonly string clipPrefix;
            public readonly int expectedFrames;
            public readonly float fps;
            public readonly bool loop;

            public RowSpec(string stateName, string clipPrefix, int expectedFrames, float fps, bool loop)
            {
                this.stateName = stateName;
                this.clipPrefix = clipPrefix;
                this.expectedFrames = expectedFrames;
                this.fps = fps;
                this.loop = loop;
            }
        }

        // Verified 5-row layout (2227x1856 RGBA, 25 frames total)
        private static readonly RowSpec[] RowSpecs =
        {
            new RowSpec("Burrow", "MireCrawler_Burrow", 4,  6f, true),
            new RowSpec("Move",   "MireCrawler_Move",   6, 10f, true),
            new RowSpec("Lunge",  "MireCrawler_Lunge",  6, 14f, false),
            new RowSpec("Hurt",   "MireCrawler_Hurt",   4, 12f, false),
            new RowSpec("Death",  "MireCrawler_Death",  5, 10f, false)
        };

        [MenuItem("Tools/Bramblelume/Act II Dev/Build Mire Crawler Prefab & Animations", false, 198)]
        public static void BuildMireCrawlerMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[MireCrawlerSetup] Stop Play Mode before building Mire Crawler assets.");
                return;
            }

            GameObject prefab = EnsureMireCrawlerPrefab();
            if (prefab != null)
            {
                EditorUtility.DisplayDialog(
                    "Mire Crawler Ready",
                    $"Built isolated Stage 6 Mire Crawler assets:\n- {PrefabPath}\n- {DataPath}\n- {ControllerPath}\n- {SheetPath}",
                    "OK");
            }
        }

        /// <summary>
        /// Ensures MireCrawler.png is copied, alpha-island sliced (25 frames, ppu=250, BottomCenter pivot),
        /// animations &amp; controller built, EnemyData populated, and MireCrawler.prefab saved with all refs wired.
        /// </summary>
        public static GameObject EnsureMireCrawlerPrefab()
        {
            EnsureDirectory(Path.GetDirectoryName(SheetPath));
            EnsureDirectory(AnimDir);
            EnsureDirectory(Path.GetDirectoryName(DataPath));
            EnsureDirectory(PrefabDir);

            if (!CopySourceSheetIfNeeded())
            {
                return null;
            }

            List<List<Sprite>> rows = SliceByAlphaIslands();
            if (rows.Count < 5)
            {
                Debug.LogError($"[MireCrawlerSetup] Expected 5 sprite rows in '{SheetPath}', found {rows.Count}.");
                return null;
            }

            AnimatorController controller = BuildAnimationsAndController(rows, out Sprite initialSprite);
            if (controller == null || initialSprite == null)
            {
                Debug.LogError("[MireCrawlerSetup] Failed to build MireCrawler AnimatorController or initial sprite.");
                return null;
            }

            EnemyData data = EnsureEnemyData();
            GameObject prefab = BuildMireCrawlerPrefab(data, controller, initialSprite);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"<color=#4CE8B5>[MireCrawlerSetup] Mire Crawler prefab ready at '{PrefabPath}' ({rows.Sum(r => r.Count)} frames).</color>");
            return prefab;
        }

        private static bool CopySourceSheetIfNeeded()
        {
            if (!File.Exists(SourcePngPath))
            {
                if (File.Exists(SheetPath))
                {
                    Debug.LogWarning($"[MireCrawlerSetup] Source missing at '{SourcePngPath}'; reusing existing '{SheetPath}'.");
                    return true;
                }
                Debug.LogError($"[MireCrawlerSetup] Missing source sprite sheet: '{SourcePngPath}'.");
                return false;
            }

            bool shouldCopy = !File.Exists(SheetPath) ||
                              File.GetLastWriteTimeUtc(SourcePngPath) > File.GetLastWriteTimeUtc(SheetPath) ||
                              new FileInfo(SourcePngPath).Length != new FileInfo(SheetPath).Length;

            if (shouldCopy)
            {
                File.Copy(SourcePngPath, SheetPath, overwrite: true);
                AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport);
            }
            return true;
        }

        private static List<List<Sprite>> SliceByAlphaIslands()
        {
            var result = new List<List<Sprite>>();

            byte[] bytes = File.ReadAllBytes(SheetPath);
            Texture2D probe = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!ImageConversion.LoadImage(probe, bytes))
            {
                UnityEngine.Object.DestroyImmediate(probe);
                return result;
            }

            int w = probe.width;
            int h = probe.height;
            Color32[] pixels = probe.GetPixels32();
            UnityEngine.Object.DestroyImmediate(probe);

            // 1. Detect top-to-bottom horizontal row bands
            bool[] rowHasAlpha = new bool[h];
            for (int ty = 0; ty < h; ty += 2)
            {
                int uy = h - 1 - ty;
                int rowOff = uy * w;
                for (int x = 0; x < w; x += 4)
                {
                    if (pixels[rowOff + x].a > 20)
                    {
                        rowHasAlpha[ty] = true;
                        break;
                    }
                }
            }

            var rowBands = new List<(int topY, int botY)>();
            bool inBand = false;
            int bStart = 0;
            for (int ty = 0; ty < h; ty += 2)
            {
                if (rowHasAlpha[ty] && !inBand) { inBand = true; bStart = ty; }
                else if (!rowHasAlpha[ty] && inBand)
                {
                    inBand = false;
                    if (ty - bStart > 22) rowBands.Add((Mathf.Max(0, bStart - 2), Mathf.Min(h, ty + 2)));
                }
            }
            if (inBand && h - bStart > 22) rowBands.Add((Mathf.Max(0, bStart - 2), h));

            // 2. Configure TextureImporter (Point, Uncompressed, Multiple, ppu=250)
            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            if (importer == null) return result;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = SpritePPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 4096;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            settings.spriteMeshType = SpriteMeshType.FullRect;
            importer.SetTextureSettings(settings);
            importer.SaveAndReimport();

            // 3. Slice with GUID-preserving ISpriteEditorDataProvider
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dp == null) return result;
            dp.InitSpriteEditorDataProvider();

            var existingIds = new Dictionary<string, GUID>();
            SpriteRect[] existing = dp.GetSpriteRects();
            if (existing != null)
            {
                foreach (SpriteRect sr in existing)
                {
                    if (!string.IsNullOrEmpty(sr.name)) existingIds[sr.name] = sr.spriteID;
                }
            }

            var rects = new List<SpriteRect>(25);
            var rowNames = new List<List<string>>(rowBands.Count);

            for (int r = 0; r < rowBands.Count; r++)
            {
                var band = rowBands[r];
                bool[] colHasAlpha = new bool[w];
                for (int x = 0; x < w; x += 2)
                {
                    for (int ty = band.topY; ty < band.botY; ty += 4)
                    {
                        int uy = h - 1 - ty;
                        if (pixels[uy * w + x].a > 20)
                        {
                            colHasAlpha[x] = true;
                            break;
                        }
                    }
                }

                string prefix = r < RowSpecs.Length ? RowSpecs[r].clipPrefix : $"MireCrawler_R{r}";
                var namesInRow = new List<string>();
                bool inCol = false;
                int cStart = 0;
                int colIdx = 0;

                void FlushCol(int endX)
                {
                    if (endX - cStart <= 20) return;
                    int x0 = Mathf.Max(0, cStart - 2);
                    int x1 = Mathf.Min(w, endX + 2);
                    int rectH = band.botY - band.topY;
                    int unityY = h - band.botY;
                    string sName = $"{prefix}_{colIdx}";
                    GUID id = existingIds.TryGetValue(sName, out GUID prev) ? prev : GUID.Generate();
                    rects.Add(new SpriteRect
                    {
                        name = sName,
                        rect = new Rect(x0, unityY, x1 - x0, rectH),
                        alignment = SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f),
                        spriteID = id
                    });
                    namesInRow.Add(sName);
                    colIdx++;
                }

                for (int x = 0; x < w; x += 2)
                {
                    if (colHasAlpha[x] && !inCol) { inCol = true; cStart = x; }
                    else if (!colHasAlpha[x] && inCol) { inCol = false; FlushCol(x); }
                }
                if (inCol) FlushCol(w);
                rowNames.Add(namesInRow);
            }

            dp.SetSpriteRects(rects.ToArray());
            dp.Apply();
            importer.SaveAndReimport();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var byName = AssetDatabase.LoadAllAssetsAtPath(SheetPath)
                .OfType<Sprite>()
                .Where(s => s != null)
                .ToDictionary(s => s.name, s => s);

            foreach (var rNames in rowNames)
            {
                var list = new List<Sprite>(rNames.Count);
                foreach (string n in rNames)
                {
                    if (byName.TryGetValue(n, out Sprite spr)) list.Add(spr);
                }
                result.Add(list);
            }

            return result;
        }

        private static AnimatorController BuildAnimationsAndController(List<List<Sprite>> rows, out Sprite initialSprite)
        {
            initialSprite = null;
            var clips = new AnimationClip[RowSpecs.Length];

            for (int i = 0; i < RowSpecs.Length && i < rows.Count; i++)
            {
                RowSpec spec = RowSpecs[i];
                List<Sprite> frames = rows[i];
                if (frames == null || frames.Count == 0) continue;

                if (frames.Count != spec.expectedFrames)
                {
                    Debug.LogWarning($"[MireCrawlerSetup] Row {i} ({spec.stateName}) sliced {frames.Count} frames (expected {spec.expectedFrames}).");
                }

                string clipPath = $"{AnimDir}/{spec.clipPrefix}.anim";
                AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
                if (clip == null)
                {
                    clip = new AnimationClip();
                    AssetDatabase.CreateAsset(clip, clipPath);
                }
                clip.frameRate = spec.fps;

                var binding = new EditorCurveBinding
                {
                    type = typeof(SpriteRenderer),
                    path = "",
                    propertyName = "m_Sprite"
                };

                var keyframes = new ObjectReferenceKeyframe[frames.Count];
                for (int f = 0; f < frames.Count; f++)
                {
                    keyframes[f] = new ObjectReferenceKeyframe
                    {
                        time = f / spec.fps,
                        value = frames[f]
                    };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

                AnimationClipSettings cs = AnimationUtility.GetAnimationClipSettings(clip);
                cs.loopTime = spec.loop;
                AnimationUtility.SetAnimationClipSettings(clip, cs);
                EditorUtility.SetDirty(clip);
                clips[i] = clip;
            }

            if (rows.Count > 0 && rows[0].Count > 0) initialSprite = rows[0][0];

            if (File.Exists(ControllerPath)) AssetDatabase.DeleteAsset(ControllerPath);
            AnimatorController ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            // Include isMoving for EnemyBase.Update() compatibility (zero Animator warnings)
            ctrl.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("speedX", AnimatorControllerParameterType.Float);
            ctrl.AddParameter("isBurrowed", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("death", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState stBurrow = sm.AddState("Burrow");
            stBurrow.motion = clips[0];
            AnimatorState stMove = sm.AddState("Move");
            stMove.motion = clips[1];
            AnimatorState stLunge = sm.AddState("Lunge");
            stLunge.motion = clips[2];
            AnimatorState stHurt = sm.AddState("Hurt");
            stHurt.motion = clips[3];
            AnimatorState stDeath = sm.AddState("Death");
            stDeath.motion = clips[4];
            sm.defaultState = stBurrow;

            var tBurrowToMove = stBurrow.AddTransition(stMove);
            tBurrowToMove.hasExitTime = false;
            tBurrowToMove.duration = 0.04f;
            tBurrowToMove.AddCondition(AnimatorConditionMode.IfNot, 0f, "isBurrowed");

            var tMoveToBurrow = stMove.AddTransition(stBurrow);
            tMoveToBurrow.hasExitTime = false;
            tMoveToBurrow.duration = 0.06f;
            tMoveToBurrow.AddCondition(AnimatorConditionMode.If, 0f, "isBurrowed");
            tMoveToBurrow.AddCondition(AnimatorConditionMode.Less, 0.1f, "speedX");

            var tAnyLunge = sm.AddAnyStateTransition(stLunge);
            tAnyLunge.hasExitTime = false;
            tAnyLunge.duration = 0.03f;
            tAnyLunge.AddCondition(AnimatorConditionMode.If, 0f, "attack");

            var tLungeDone = stLunge.AddTransition(stMove);
            tLungeDone.hasExitTime = true;
            tLungeDone.exitTime = 0.95f;
            tLungeDone.duration = 0.05f;

            var tAnyHurt = sm.AddAnyStateTransition(stHurt);
            tAnyHurt.hasExitTime = false;
            tAnyHurt.duration = 0.03f;
            tAnyHurt.AddCondition(AnimatorConditionMode.If, 0f, "hurt");

            var tHurtDone = stHurt.AddTransition(stMove);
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

            data.displayName = "Mire Crawler";
            data.movement = EnemyData.MovementType.Ground;
            data.maxHealth = 2;
            data.knockbackResistance = 0.15f;
            data.hitInvulnerability = 0.15f;
            data.patrolSpeed = 1.1f;
            data.chaseSpeed = 2.4f;
            data.patrolDistance = 3.2f;
            data.detectRange = 5.4f;
            data.loseRange = 9.5f;
            data.verticalDetect = 2.8f;
            data.attackDamage = 1;
            data.attackRange = 2.5f;
            data.attackCooldown = 2.1f;
            data.attackWindup = 0.45f;
            data.attackTimeout = 1.4f;
            data.attackKnockback = 3.5f;
            data.hasShield = false;
            data.requireSameGroundElevation = true;
            data.requireLineOfSight = true;
            data.scoreValue = 35;
            data.coinDrop = new Vector2Int(1, 2);
            data.appleChance = 0.10f;
            data.potionChance = 0.02f;
            data.isBoss = false;

            EditorUtility.SetDirty(data);
            return data;
        }

        private static GameObject BuildMireCrawlerPrefab(EnemyData data, AnimatorController ctrl, Sprite initialSprite)
        {
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            if (enemyLayer == -1) enemyLayer = 11;
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");
            if (enemyAttackLayer == -1) enemyAttackLayer = 16;

            GameObject root = new GameObject("MireCrawler");
            root.tag = "Enemy";
            root.layer = enemyLayer;
            root.transform.localScale = DisplayScale;

            Rigidbody2D rb = root.AddComponent<Rigidbody2D>();
            rb.gravityScale = 2.2f;
            rb.linearDamping = 1.2f;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            CapsuleCollider2D bodyCol = root.AddComponent<CapsuleCollider2D>();
            bodyCol.direction = CapsuleDirection2D.Horizontal;
            bodyCol.size = new Vector2(0.92f, 0.54f);
            bodyCol.offset = new Vector2(0f, 0.27f); // Exact bottom flush at localY = 0

            // Visual child
            GameObject visualObj = new GameObject("Visual");
            visualObj.transform.SetParent(root.transform, false);
            SpriteRenderer sr = visualObj.AddComponent<SpriteRenderer>();
            sr.sprite = initialSprite;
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
            hurtCol.size = new Vector2(0.84f, 0.54f);
            hurtCol.offset = new Vector2(0f, 0.27f);
            Hurtbox hurtbox = hurtObj.AddComponent<Hurtbox>();
            SerializedObject soHurt = new SerializedObject(hurtbox);
            SetObjProp(soHurt, "owner", root);
            soHurt.ApplyModifiedPropertiesWithoutUndo();

            // AttackHitbox child (forward jaw lunge hitbox)
            GameObject atkObj = new GameObject("AttackHitbox");
            atkObj.transform.SetParent(root.transform, false);
            atkObj.layer = enemyAttackLayer;
            BoxCollider2D atkCol = atkObj.AddComponent<BoxCollider2D>();
            atkCol.isTrigger = true;
            atkCol.size = new Vector2(0.52f, 0.40f);
            atkCol.offset = new Vector2(0.32f, 0.22f);
            Hitbox attackHitbox = atkObj.AddComponent<Hitbox>();
            SerializedObject soAtk = new SerializedObject(attackHitbox);
            SetIntProp(soAtk, "damage", 1);
            SetObjProp(soAtk, "attackSource", root);
            soAtk.ApplyModifiedPropertiesWithoutUndo();

            // ContactDamage child
            GameObject contactObj = new GameObject("ContactDamage");
            contactObj.transform.SetParent(root.transform, false);
            contactObj.layer = enemyAttackLayer;
            BoxCollider2D contactCol = contactObj.AddComponent<BoxCollider2D>();
            contactCol.isTrigger = true;
            contactCol.size = new Vector2(0.68f, 0.42f);
            contactCol.offset = new Vector2(0f, 0.22f);
            EnemyContactDamage contactDmg = contactObj.AddComponent<EnemyContactDamage>();
            SerializedObject soContact = new SerializedObject(contactDmg);
            SetIntProp(soContact, "contactDamage", 1);
            soContact.ApplyModifiedPropertiesWithoutUndo();

            // Core Enemy components
            EnemyHealth eh = root.AddComponent<EnemyHealth>();
            EnemyHitReaction hitReact = root.AddComponent<EnemyHitReaction>();
            EnemyDrops drops = root.AddComponent<EnemyDrops>();
            EnemyMireCrawler crawler = root.AddComponent<EnemyMireCrawler>();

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

            SerializedObject soCrawler = new SerializedObject(crawler);
            SetObjProp(soCrawler, "data", data);
            SetObjProp(soCrawler, "hurtbox", hurtbox);
            SetObjProp(soCrawler, "attackHitbox", attackHitbox);
            SetObjProp(soCrawler, "spriteRenderer", sr);
            SetObjProp(soCrawler, "animator", anim);
            SetObjProp(soCrawler, "health", eh);
            SetIntProp(soCrawler, "groundLayer", LayerMask.GetMask("Ground", "Platform"));
            soCrawler.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root);
            return prefab;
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
