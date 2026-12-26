#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bramblelume.Enemies;
using Bramblelume.Level;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Slices the 3061x1312 5-row sprite sheet Assets/Game/Prefabs/Enemies/Boss_slime.png
    /// (10x5 uniform 306x262 grid: Idle 6f, Walk 8f, Attack 10f, Hurt 4f, Death 8f),
    /// builds a 5-state AnimatorController with strike-frame AnimationEvents, and integrates
    /// it into Assets/Game/Scenes/Test_KingSlimeBoss.unity for safe testing without touching Stage 5.
    /// Also provides a 1-click menu item to promote Boss_slime.png to Stage_05.unity once approved.
    /// </summary>
    public static class BramblelumeBossSlimeTestSetup
    {
        public const string SheetPath = "Assets/Game/Prefabs/Enemies/Boss_slime.png";
        public const string AnimOutDir = "Assets/Game/Art/Animations/Enemies/BossSlimeTest";
        public const string ControllerPath = "Assets/Game/Art/Animations/Enemies/BossSlimeTest/BossSlimeTest_Controller.controller";
        private const string TestScenePath = "Assets/Game/Scenes/Test_KingSlimeBoss.unity";
        private const string Stage5ScenePath = "Assets/Game/Scenes/Stage_05.unity";

        private const int CellWidth = 306;
        private const int CellHeight = 262;
        private const int SheetHeight = 1312;
        private const float SpritePPU = 442f; // Keeps 262px frame at exact ~3.2u world height at 5.4x boss scale
        private static readonly Vector2 FramePivot = new Vector2(0.48f, 0.06f);

        private const string AutoRunPrefKey = "Bramblelume_BossSlimeTestIntegrated_V1";
        private const string Stage5PromotePrefKey = "Bramblelume_BossSlimeStage5Promoted_V1";

        private static readonly (string prefix, int rowFromTop, int frameCount)[] RowSpecs =
        {
            ("BossSlime_Idle",   0, 6),
            ("BossSlime_Walk",   1, 8),
            ("BossSlime_Attack", 2, 10),
            ("BossSlime_Hurt",   3, 4),
            ("BossSlime_Death",  4, 8)
        };

        [InitializeOnLoadMethod]
        private static void RegisterAutoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
                if (!File.Exists(SheetPath)) return;

                bool needTest = File.Exists(TestScenePath) && !EditorPrefs.GetBool(AutoRunPrefKey, false);
                bool needStage5 = File.Exists(Stage5ScenePath) && !EditorPrefs.GetBool(Stage5PromotePrefKey, false);
                if (!needTest && !needStage5) return;

                Scene active = EditorSceneManager.GetActiveScene();
                if (active.isDirty)
                {
                    Debug.LogWarning("[BossSlimeTestSetup] Skipped automatic Boss_slime.png integration because the active scene has unsaved changes. Save your scene or run Tools > Bramblelume > Promote Boss_slime.png to Stage 5.");
                    return;
                }

                if (needTest && ApplyToSceneInternal(TestScenePath, openSceneAfter: false, showDialog: false))
                {
                    EditorPrefs.SetBool(AutoRunPrefKey, true);
                }

                if (needStage5 && ApplyToSceneInternal(Stage5ScenePath, openSceneAfter: false, showDialog: false))
                {
                    EditorPrefs.SetBool(Stage5PromotePrefKey, true);
                }
            };
        }

        /// <summary>
        /// Applies the sliced Boss_slime.png sprite, 5-state AnimatorController, EnemyAnimationEvents,
        /// and 2-Phase EnemyKingSlimeBoss AI directly to a Boss_King_Slime GameObject in the current scene.
        /// Used by both Stage 5 promotion and BramblelumeStage5Builder.
        /// </summary>
        public static bool ApplyBossSlimeVisualsToObject(GameObject bossObj)
        {
            if (bossObj == null || !File.Exists(SheetPath)) return false;

            AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Sprite firstIdleSprite = LoadFirstIdleSprite();
            if (controller == null || firstIdleSprite == null)
            {
                SliceBossSlimeSheet();
                controller = BuildAnimationsAndController(out firstIdleSprite);
            }

            if (controller == null || firstIdleSprite == null) return false;

            Transform visualTr = bossObj.transform.Find("Visual") ?? bossObj.transform;
            SpriteRenderer sr = visualTr.GetComponent<SpriteRenderer>() ?? bossObj.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                Undo.RecordObject(sr, "Assign Boss_slime Sprite");
                sr.sprite = firstIdleSprite;
                sr.color = Color.white;
                sr.sortingLayerName = "Enemies";
                sr.sortingOrder = 3;
                Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");
                if (unlitMat != null) sr.sharedMaterial = unlitMat;
                PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
                EditorUtility.SetDirty(sr);
            }

            Animator anim = visualTr.GetComponent<Animator>() ?? bossObj.GetComponentInChildren<Animator>();
            if (anim == null) anim = Undo.AddComponent<Animator>(visualTr.gameObject);
            else Undo.RecordObject(anim, "Assign BossSlimeTest AnimatorController");
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
            EditorUtility.SetDirty(anim);

            if (anim.GetComponent<EnemyAnimationEvents>() == null)
            {
                Undo.AddComponent<EnemyAnimationEvents>(anim.gameObject);
            }

            if (bossObj.GetComponent<EnemyKingSlimeBoss>() == null)
            {
                Undo.AddComponent<EnemyKingSlimeBoss>(bossObj);
            }

            EnemyBase eb = bossObj.GetComponent<EnemyBase>();
            if (eb != null)
            {
                Undo.RecordObject(eb, "Wire Boss_King_Slime Animator & SpriteRenderer");
                SerializedObject soEb = new SerializedObject(eb);
                SerializedProperty pSr = soEb.FindProperty("spriteRenderer");
                if (pSr != null && sr != null) pSr.objectReferenceValue = sr;
                SerializedProperty pAnim = soEb.FindProperty("animator");
                if (pAnim != null && anim != null) pAnim.objectReferenceValue = anim;
                soEb.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(eb);
                EditorUtility.SetDirty(eb);
            }

            return true;
        }

        private static Sprite LoadFirstIdleSprite()
        {
            Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            for (int i = 0; i < allSprites.Length; i++)
            {
                if (allSprites[i] != null && allSprites[i].name == "BossSlime_Idle_0")
                {
                    return allSprites[i];
                }
            }
            return null;
        }

        [MenuItem("Tools/Bramblelume/Test Boss_slime.png in Test_KingSlimeBoss.unity", false, 36)]
        public static void ApplyBossSlimeToTestSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BossSlimeTestSetup] Exit Play Mode before applying Boss_slime.png.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ApplyToSceneInternal(TestScenePath, openSceneAfter: true, showDialog: true);
        }

        [MenuItem("Tools/Bramblelume/Promote Boss_slime.png to Stage 5", false, 37)]
        public static void PromoteBossSlimeToStage5Menu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BossSlimeTestSetup] Exit Play Mode before promoting Boss_slime.png to Stage 5.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            ApplyToSceneInternal(Stage5ScenePath, openSceneAfter: false, showDialog: true);
        }

        private static bool ApplyToSceneInternal(string scenePath, bool openSceneAfter, bool showDialog)
        {
            if (!File.Exists(SheetPath))
            {
                Debug.LogError($"[BossSlimeTestSetup] Sprite sheet not found at {SheetPath}.");
                return false;
            }

            if (!File.Exists(scenePath))
            {
                Debug.LogError($"[BossSlimeTestSetup] Target scene not found at {scenePath}.");
                return false;
            }

            // 1. Slice Boss_slime.png cleanly at native 3061x1312 (maxTextureSize = 4096)
            SliceBossSlimeSheet();

            // 2. Build all 5 AnimationClips + 5-state AnimatorController
            AnimatorController controller = BuildAnimationsAndController(out Sprite firstIdleSprite);
            if (controller == null || firstIdleSprite == null)
            {
                Debug.LogError("[BossSlimeTestSetup] Failed to build AnimatorController or load BossSlime_Idle_0.");
                return false;
            }

            // 3. Apply cleanly to Boss_King_Slime in the target scene (terrain/layout untouched)
            Scene prevScene = EditorSceneManager.GetActiveScene();
            string prevScenePath = prevScene.path;

            Scene targetScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            GameObject bossObj = FindObjectByName(targetScene, "Boss_King_Slime");
            if (bossObj == null)
            {
                Debug.LogError($"[BossSlimeTestSetup] Boss_King_Slime not found in {scenePath}.");
                if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
                {
                    EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
                }
                return false;
            }

            Undo.SetCurrentGroupName($"Apply Boss_slime.png ({targetScene.name})");
            int undoGroup = Undo.GetCurrentGroup();

            Transform visualTr = bossObj.transform.Find("Visual") ?? bossObj.transform;
            SpriteRenderer sr = visualTr.GetComponent<SpriteRenderer>() ?? bossObj.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                Undo.RecordObject(sr, "Assign Boss_slime Sprite");
                sr.sprite = firstIdleSprite;
                sr.color = Color.white;
                sr.sortingLayerName = "Enemies";
                sr.sortingOrder = 3;
                Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");
                if (unlitMat != null) sr.sharedMaterial = unlitMat;
                PrefabUtility.RecordPrefabInstancePropertyModifications(sr);
                EditorUtility.SetDirty(sr);
            }

            Animator anim = visualTr.GetComponent<Animator>() ?? bossObj.GetComponentInChildren<Animator>();
            if (anim == null) anim = Undo.AddComponent<Animator>(visualTr.gameObject);
            else Undo.RecordObject(anim, "Assign BossSlimeTest AnimatorController");
            anim.runtimeAnimatorController = controller;
            anim.applyRootMotion = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(anim);
            EditorUtility.SetDirty(anim);

            // Ensure EnemyAnimationEvents relay exists on the Animator's GameObject
            if (anim.GetComponent<EnemyAnimationEvents>() == null)
            {
                Undo.AddComponent<EnemyAnimationEvents>(anim.gameObject);
            }

            // Ensure 2-Phase Smart Boss AI is attached
            if (bossObj.GetComponent<EnemyKingSlimeBoss>() == null)
            {
                Undo.AddComponent<EnemyKingSlimeBoss>(bossObj);
            }

            // Keep EnemyBase's serialized references synced
            EnemyBase eb = bossObj.GetComponent<EnemyBase>();
            if (eb != null)
            {
                Undo.RecordObject(eb, "Wire Boss_King_Slime Animator & SpriteRenderer");
                SerializedObject soEb = new SerializedObject(eb);
                SerializedProperty pSr = soEb.FindProperty("spriteRenderer");
                if (pSr != null && sr != null) pSr.objectReferenceValue = sr;
                SerializedProperty pAnim = soEb.FindProperty("animator");
                if (pAnim != null && anim != null) pAnim.objectReferenceValue = anim;
                soEb.ApplyModifiedProperties();
                PrefabUtility.RecordPrefabInstancePropertyModifications(eb);
                EditorUtility.SetDirty(eb);
            }

            // Also ensure Test_KingSlimeBoss barriers have visible stone-brick visuals & ceiling cap
            if (scenePath == TestScenePath)
            {
                int groundLayer = LayerMask.NameToLayer("Ground");
                if (groundLayer < 0) groundLayer = 8;
                ArenaBarrier[] chambers = Object.FindObjectsByType<ArenaBarrier>(FindObjectsInactive.Include);
                foreach (ArenaBarrier ab in chambers)
                {
                    BramblelumeChamberBarrierSetup.UpgradeSingleChamber(ab, isBossTheme: true, groundLayer: groundLayer);
                }
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(targetScene);
            EditorSceneManager.SaveScene(targetScene);
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=#55FFAA>[BossSlimeTestSetup] Sliced Boss_slime.png (36 frames: Idle 6, Walk 8, Attack 10, Hurt 4, Death 8) and applied to Boss_King_Slime in {targetScene.name}!</color>");

            if (!openSceneAfter && !string.IsNullOrEmpty(prevScenePath) && prevScenePath != scenePath && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }
            else if (openSceneAfter)
            {
                Selection.activeGameObject = bossObj;
            }

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Boss_slime.png Integrated",
                    $"Successfully sliced Boss_slime.png (36 frames across 5 animations) and applied it to Boss_King_Slime in {targetScene.name}!\n\nPress Play to test Idle, Walk, Attack, Hurt, and Death animations with the 2-Phase Smart Boss AI.",
                    "OK");
            }

            return true;
        }

        private static void SliceBossSlimeSheet()
        {
            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = SpritePPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096; // Critical: preserves full 3061x1312 resolution without downscaling
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return;

            dataProvider.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>(36);
            foreach (var row in RowSpecs)
            {
                // Unity sprite Rect Y starts from the bottom of the texture (row 0 = top)
                float rectY = Mathf.Max(0f, SheetHeight - ((row.rowFromTop + 1) * CellHeight));
                for (int col = 0; col < row.frameCount; col++)
                {
                    rects.Add(new SpriteRect
                    {
                        name = $"{row.prefix}_{col}",
                        rect = new Rect(col * CellWidth, rectY, CellWidth, CellHeight),
                        alignment = SpriteAlignment.Custom,
                        pivot = FramePivot,
                        spriteID = GUID.Generate()
                    });
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildAnimationsAndController(out Sprite firstIdleSprite)
        {
            firstIdleSprite = null;
            if (!Directory.Exists(AnimOutDir)) Directory.CreateDirectory(AnimOutDir);

            Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            if (allSprites == null || allSprites.Length == 0) return null;

            Sprite[] idleSprites = FilterSorted(allSprites, "BossSlime_Idle_");
            Sprite[] walkSprites = FilterSorted(allSprites, "BossSlime_Walk_");
            Sprite[] attackSprites = FilterSorted(allSprites, "BossSlime_Attack_");
            Sprite[] hurtSprites = FilterSorted(allSprites, "BossSlime_Hurt_");
            Sprite[] deathSprites = FilterSorted(allSprites, "BossSlime_Death_");

            if (idleSprites.Length > 0) firstIdleSprite = idleSprites[0];

            AnimationClip idleClip = CreateSpriteClip($"{AnimOutDir}/BossSlime_Idle.anim", idleSprites, fps: 8f, loop: true);
            AnimationClip walkClip = CreateSpriteClip($"{AnimOutDir}/BossSlime_Walk.anim", walkSprites, fps: 11f, loop: true);
            AnimationClip attackClip = CreateAttackClip($"{AnimOutDir}/BossSlime_Attack.anim", attackSprites, fps: 14f, hitStartFrame: 4, hitEndFrame: 7);
            AnimationClip hurtClip = CreateSpriteClip($"{AnimOutDir}/BossSlime_Hurt.anim", hurtSprites, fps: 12f, loop: false);
            AnimationClip deathClip = CreateSpriteClip($"{AnimOutDir}/BossSlime_Death.anim", deathSprites, fps: 10f, loop: false);

            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }
            else
            {
                while (ctrl.parameters.Length > 0) ctrl.RemoveParameter(0);
                while (ctrl.layers.Length > 0) ctrl.RemoveLayer(0);
                ctrl.AddLayer("Base Layer");
            }

            ctrl.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("death", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState moveState = sm.AddState("Move");
            moveState.motion = walkClip;

            AnimatorState attackState = sm.AddState("Attack");
            attackState.motion = attackClip;

            AnimatorState hurtState = sm.AddState("Hurt");
            hurtState.motion = hurtClip;

            AnimatorState deathState = sm.AddState("Death");
            deathState.motion = deathClip;

            // Idle <-> Move
            AnimatorStateTransition toMove = idleState.AddTransition(moveState);
            toMove.AddCondition(AnimatorConditionMode.If, 0, "isMoving");
            toMove.hasExitTime = false;
            toMove.duration = 0.05f;

            AnimatorStateTransition toIdle = moveState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "isMoving");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.05f;

            // Any -> Attack -> Idle
            AnimatorStateTransition anyAttack = sm.AddAnyStateTransition(attackState);
            anyAttack.AddCondition(AnimatorConditionMode.If, 0, "attack");
            anyAttack.hasExitTime = false;
            anyAttack.duration = 0f;
            anyAttack.canTransitionToSelf = false;

            AnimatorStateTransition attackBack = attackState.AddTransition(idleState);
            attackBack.hasExitTime = true;
            attackBack.exitTime = 1f;
            attackBack.duration = 0.05f;

            // Any -> Hurt -> Idle
            AnimatorStateTransition anyHurt = sm.AddAnyStateTransition(hurtState);
            anyHurt.AddCondition(AnimatorConditionMode.If, 0, "hurt");
            anyHurt.hasExitTime = false;
            anyHurt.duration = 0f;
            anyHurt.canTransitionToSelf = false;

            AnimatorStateTransition hurtBack = hurtState.AddTransition(idleState);
            hurtBack.hasExitTime = true;
            hurtBack.exitTime = 1f;
            hurtBack.duration = 0.05f;

            // Any -> Death (terminal)
            AnimatorStateTransition anyDeath = sm.AddAnyStateTransition(deathState);
            anyDeath.AddCondition(AnimatorConditionMode.If, 0, "death");
            anyDeath.hasExitTime = false;
            anyDeath.duration = 0f;
            anyDeath.canTransitionToSelf = false;

            EditorUtility.SetDirty(ctrl);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static Sprite[] FilterSorted(Sprite[] all, string prefix)
        {
            return all
                .Where(s => s != null && s.name.StartsWith(prefix))
                .OrderBy(s =>
                {
                    Match m = Regex.Match(s.name, @"\d+$");
                    return m.Success && int.TryParse(m.Value, out int n) ? n : 0;
                })
                .ToArray();
        }

        private static AnimationClip CreateSpriteClip(string savePath, Sprite[] sprites, float fps, bool loop)
        {
            if (sprites == null || sprites.Length == 0) return null;

            AnimationClip clip = new AnimationClip { frameRate = fps };
            EditorCurveBinding binding = new EditorCurveBinding
            {
                path = "",
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keys = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
            }
            AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(savePath) != null)
            {
                AssetDatabase.DeleteAsset(savePath);
            }
            AssetDatabase.CreateAsset(clip, savePath);
            return clip;
        }

        private static AnimationClip CreateAttackClip(string savePath, Sprite[] sprites, float fps, int hitStartFrame, int hitEndFrame)
        {
            AnimationClip clip = CreateSpriteClip(savePath, sprites, fps, loop: false);
            if (clip == null) return null;

            float startTime = Mathf.Clamp(hitStartFrame / fps, 0f, (sprites.Length - 1) / fps);
            float endTime = Mathf.Clamp(hitEndFrame / fps, startTime + 0.05f, (sprites.Length - 1) / fps);

            AnimationUtility.SetAnimationEvents(clip, new[]
            {
                new AnimationEvent { time = startTime, functionName = "AnimEvent_EnableHitbox" },
                new AnimationEvent { time = endTime,   functionName = "AnimEvent_DisableHitbox" }
            });

            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static GameObject FindObjectByName(Scene scene, string targetName)
        {
            if (!scene.IsValid()) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root.name == targetName) return root;
                foreach (Transform child in root.GetComponentsInChildren<Transform>(true))
                {
                    if (child.name == targetName) return child.gameObject;
                }
            }
            return null;
        }
    }
}
#endif
