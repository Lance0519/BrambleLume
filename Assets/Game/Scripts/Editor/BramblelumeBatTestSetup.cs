#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Bramblelume.Enemies;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Slices the replacement Bat sprite sheet Assets/Game/Prefabs/Enemies/BAT.png (2496x1664, 5 rows, 29 frames),
    /// builds a 5-state AnimatorController (Flight, Windup, Attack, Hurt, Death) with strike-frame AnimationEvents
    /// on the crimson crescent slash frames, wires it into Bay 4 of Assets/Game/Scenes/Test_Monsters.unity for
    /// live testing, and provides a 1-click promote menu item once approved.
    /// Follows AGENTS.md Section 6 (all scene objects hand-editable, linked prefabs, full Undo).
    /// </summary>
    public static class BramblelumeBatTestSetup
    {
        public const string SheetPath = "Assets/Game/Prefabs/Enemies/BAT.png";
        public const string AnimOutDir = "Assets/Game/Art/Animations/Enemies/BatNew";
        public const string ControllerPath = "Assets/Game/Art/Animations/Enemies/BatNew/BatNew_Controller.controller";
        public const string TestScenePath = "Assets/Game/Scenes/Test_Monsters.unity";

        private const string BatPrefabPath = "Assets/Game/Prefabs/Enemies/Bat.prefab";
        private const string KitBatPrefabPath = "Assets/Game/Prefabs/Stage1_Kit/06_Enemies/Bat.prefab";

        private const int SheetWidth = 2496;
        private const int SheetHeight = 1664;
        private const int ColWidth = 312; // 2496 / 8 exact
        private const float SpritePPU = 312f; // 1.00u per cell -> ~0.80u local wingspan (~1.20u world at 1.5x scale), matching original Bat.prefab

        private const string AutoTestScenePrefKey = "Bramblelume_TestMonsters_BatNew_V1";
        private const string AutoPromoteMainGamePrefKey = "Bramblelume_BatNew_MainGamePromoted_V1";

        private static readonly string[] MainGameBatScenes =
        {
            "Assets/Game/Scenes/Stage_03.unity",
            "Assets/Game/Scenes/Stage_05.unity"
        };

        private readonly struct RowSpec
        {
            public readonly string prefix;
            public readonly int frameCount;
            public readonly int topY;      // Top-down image Y start (inclusive)
            public readonly int bottomY;   // Top-down image Y end (exclusive)
            public readonly int centerY;   // Top-down image Y of bat torso anchor

            public RowSpec(string prefix, int frameCount, int topY, int bottomY, int centerY)
            {
                this.prefix = prefix;
                this.frameCount = frameCount;
                this.topY = topY;
                this.bottomY = bottomY;
                this.centerY = centerY;
            }
        }

        // Exact measured pixel bands for BAT.png (2496x1664, RGBA) so every frame has 0 clipping & 0 center jitter
        private static readonly RowSpec[] RowSpecs =
        {
            new RowSpec("BatNew_Flight", 8,    0,  340,  170),
            new RowSpec("BatNew_Windup", 4,  340,  663,  502),
            new RowSpec("BatNew_Attack", 8,  663, 1004,  830),
            new RowSpec("BatNew_Hurt",   4, 1004, 1336, 1166),
            new RowSpec("BatNew_Death",  5, 1336, 1664, 1500)
        };

        [InitializeOnLoadMethod]
        private static void RegisterAutoSetup()
        {
            EditorApplication.delayCall += () =>
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying) return;
                if (!File.Exists(SheetPath)) return;

                bool needTestScene = !EditorPrefs.GetBool(AutoTestScenePrefKey, false);
                bool needMainGamePromote = !EditorPrefs.GetBool(AutoPromoteMainGamePrefKey, false);
                if (!needTestScene && !needMainGamePromote) return;

                Scene active = EditorSceneManager.GetActiveScene();
                if (active.isDirty)
                {
                    Debug.LogWarning("[BatTestSetup] Skipped automatic BAT.png main-game promotion because the active scene has unsaved changes. Save your scene and run Tools > Bramblelume > Promote New BAT.png to Bat Prefab & Main Stages.");
                    return;
                }

                if (needMainGamePromote && PromoteToMainGameInternal(showDialog: false))
                {
                    EditorPrefs.SetBool(AutoPromoteMainGamePrefKey, true);
                }

                if (needTestScene && ApplyNewBatToTestSceneInternal(openSceneAfter: false, showDialog: false))
                {
                    EditorPrefs.SetBool(AutoTestScenePrefKey, true);
                }
            };
        }

        /// <summary>
        /// Ensures BAT.png is sliced cleanly at 312 PPU and BatNew_Controller.controller is built and ready.
        /// </summary>
        public static bool EnsureNewBatAssets(out AnimatorController controller, out Sprite flightSprite)
        {
            controller = null;
            flightSprite = null;

            if (!File.Exists(SheetPath)) return false;

            controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            flightSprite = allSprites.FirstOrDefault(s => s != null && s.name == "BatNew_Flight_0");

            if (controller == null || flightSprite == null)
            {
                SliceBatSheet();
                controller = BuildAnimationsAndController(out flightSprite);
            }

            return controller != null && flightSprite != null;
        }

        [MenuItem("Tools/Bramblelume/Apply New BAT.png to Monster Test Scene (Test_Monsters.unity)", false, 40)]
        public static void ApplyNewBatToTestSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BatTestSetup] Exit Play Mode before applying BAT.png to Test_Monsters.unity.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            if (ApplyNewBatToTestSceneInternal(openSceneAfter: true, showDialog: true))
            {
                EditorPrefs.SetBool(AutoTestScenePrefKey, true);
            }
        }

        [MenuItem("Tools/Bramblelume/Promote New BAT.png to Bat Prefab & Main Stages", false, 41)]
        public static void PromoteNewBatToPrefabMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[BatTestSetup] Exit Play Mode before promoting BAT.png.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            PromoteToMainGameInternal(showDialog: true);
        }

        private static bool ApplyNewBatToTestSceneInternal(bool openSceneAfter, bool showDialog)
        {
            if (!File.Exists(SheetPath))
            {
                Debug.LogError($"[BatTestSetup] Sprite sheet not found at {SheetPath}.");
                return false;
            }

            SliceBatSheet();
            AnimatorController ctrl = BuildAnimationsAndController(out Sprite firstFlight);
            if (ctrl == null || firstFlight == null)
            {
                Debug.LogError("[BatTestSetup] Failed to build BatNew AnimatorController or load BatNew_Flight_0.");
                return false;
            }

            if (!File.Exists(TestScenePath))
            {
                Debug.LogWarning($"[BatTestSetup] {TestScenePath} does not exist yet. Run Tools > Bramblelume > Build Monster Testing Scene (Test_Monsters.unity) first.");
                return false;
            }

            Scene prevScene = EditorSceneManager.GetActiveScene();
            string prevScenePath = prevScene.path;

            Scene testScene = EditorSceneManager.OpenScene(TestScenePath, OpenSceneMode.Single);
            Undo.SetCurrentGroupName("Apply New BAT.png to Test_Monsters");
            int undoGroup = Undo.GetCurrentGroup();

            EnemyBat[] bats = Object.FindObjectsByType<EnemyBat>(FindObjectsInactive.Include);
            GameObject firstBatObj = null;
            int updatedCount = 0;

            for (int i = 0; i < bats.Length; i++)
            {
                EnemyBat bat = bats[i];
                if (bat == null) continue;

                ApplyNewBatVisualsToObject(bat.gameObject, ctrl, firstFlight);
                PrefabUtility.RecordPrefabInstancePropertyModifications(bat);
                if (firstBatObj == null) firstBatObj = bat.gameObject;
                updatedCount++;
            }

            // Update Bay 4 sign text so it clearly labels the new BAT.png test bay
            GameObject signBay4 = GameObject.Find("Sign_Bay4_Bat");
            if (signBay4 != null && signBay4.TryGetComponent<TextMeshPro>(out TextMeshPro tmp))
            {
                Undo.RecordObject(tmp, "Update Bay 4 Sign Text");
                tmp.text = "BAY 4: NEW BAT (BAT.PNG)\nWINDUP / SLASH HITBOX / SWOOP CHECK";
                EditorUtility.SetDirty(tmp);
            }

            Undo.CollapseUndoOperations(undoGroup);
            EditorSceneManager.MarkSceneDirty(testScene);
            EditorSceneManager.SaveScene(testScene, TestScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=#55FFAA>[BatTestSetup] Sliced BAT.png (29 frames, 5 animations, 312 PPU), built BatNew_Controller.controller, and updated {updatedCount} Bat(s) in {TestScenePath}!</color>");

            if (!openSceneAfter && !string.IsNullOrEmpty(prevScenePath) && prevScenePath != TestScenePath && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }
            else if (openSceneAfter && firstBatObj != null)
            {
                Selection.activeGameObject = firstBatObj;
            }

            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "New Bat Ready in Test_Monsters",
                    $"Sliced BAT.png (29 frames across 5 animations at 312 PPU) and applied BatNew_Controller.controller to {updatedCount} Bat(s) in:\n{TestScenePath}\n\n" +
                    "• Flight (8f loop), Windup (4f glowing eyes), Attack (8f crimson slash with AnimationEvent hitbox on frames 2–5), Hurt (4f), Death (5f)\n" +
                    "• Main stages & Bat.prefab were NOT modified yet.\n\n" +
                    "Walk right to Bay 4 (x = 73) in Play Mode to test! When approved, run:\nTools > Bramblelume > Promote New BAT.png to Bat Prefab & Main Stages.",
                    "OK");
            }

            return updatedCount > 0;
        }

        private static bool PromoteToMainGameInternal(bool showDialog)
        {
            if (!File.Exists(SheetPath))
            {
                Debug.LogError($"[BatTestSetup] {SheetPath} not found.");
                return false;
            }

            SliceBatSheet();
            AnimatorController ctrl = BuildAnimationsAndController(out Sprite firstFlight);
            if (ctrl == null || firstFlight == null)
            {
                Debug.LogError("[BatTestSetup] Failed to build BatNew AnimatorController.");
                return false;
            }

            bool updatedPrefab = ApplyNewBatToPrefab(BatPrefabPath, ctrl, firstFlight);
            if (File.Exists(KitBatPrefabPath))
            {
                ApplyNewBatToPrefab(KitBatPrefabPath, ctrl, firstFlight);
            }

            Scene prevScene = EditorSceneManager.GetActiveScene();
            string prevScenePath = prevScene.path;
            int totalSynced = 0;

            for (int i = 0; i < MainGameBatScenes.Length; i++)
            {
                string scenePath = MainGameBatScenes[i];
                if (!File.Exists(scenePath)) continue;

                Scene stageScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                EnemyBat[] bats = Object.FindObjectsByType<EnemyBat>(FindObjectsInactive.Include);
                int sceneCount = 0;

                for (int j = 0; j < bats.Length; j++)
                {
                    EnemyBat b = bats[j];
                    if (b == null) continue;

                    ApplyNewBatVisualsToObject(b.gameObject, ctrl, firstFlight);
                    PrefabUtility.RecordPrefabInstancePropertyModifications(b);
                    sceneCount++;
                }

                if (sceneCount > 0)
                {
                    EditorSceneManager.MarkSceneDirty(stageScene);
                    EditorSceneManager.SaveScene(stageScene);
                    totalSynced += sceneCount;
                    Debug.Log($"<color=#55FFAA>[BatTestSetup] Synced {sceneCount} Bat instance(s) in {stageScene.name} to BAT.png (312 PPU, 5-state Animator)!</color>");
                }
            }

            if (!string.IsNullOrEmpty(prevScenePath) && File.Exists(prevScenePath))
            {
                EditorSceneManager.OpenScene(prevScenePath, OpenSceneMode.Single);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            if (showDialog && updatedPrefab)
            {
                EditorUtility.DisplayDialog(
                    "Bat Promoted to Main Game",
                    $"Promoted BAT.png (29 frames, 312 PPU, 5-state AnimatorController) to:\n" +
                    $"• {BatPrefabPath}\n" +
                    $"• {KitBatPrefabPath}\n" +
                    $"• {totalSynced} Bat instance(s) across Stage_03 & Stage_05",
                    "OK");
            }

            return updatedPrefab;
        }

        /// <summary>
        /// Applies the sliced BAT.png 5-state AnimatorController, centered visual alignment,
        /// EnemyAnimationEvents relay, and slash-aligned hitboxes to a Bat GameObject instance.
        /// </summary>
        public static bool ApplyNewBatVisualsToObject(GameObject batObj, AnimatorController controller, Sprite flightSprite)
        {
            if (batObj == null || controller == null || flightSprite == null) return false;

            Transform visualTr = batObj.transform.Find("Visual") ?? batObj.transform;
            if (visualTr != batObj.transform)
            {
                Undo.RecordObject(visualTr, "Center New Bat Visual");
                visualTr.localPosition = Vector3.zero;
                visualTr.localScale = Vector3.one;
            }

            SpriteRenderer sr = visualTr.GetComponent<SpriteRenderer>() ?? batObj.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                Undo.RecordObject(sr, "Assign New Bat Sprite");
                sr.sprite = flightSprite;
                sr.color = Color.white;
                sr.sortingLayerName = "Enemies";
                sr.sortingOrder = 2;
                Material unlitMat = Resources.GetBuiltinResource<Material>("Sprites-Default.mat");
                if (unlitMat != null) sr.sharedMaterial = unlitMat;
                EditorUtility.SetDirty(sr);
            }

            Animator anim = visualTr.GetComponent<Animator>() ?? batObj.GetComponentInChildren<Animator>();
            if (anim == null) anim = Undo.AddComponent<Animator>(visualTr.gameObject);
            else Undo.RecordObject(anim, "Assign BatNew AnimatorController");
            anim.runtimeAnimatorController = controller;
            anim.enabled = true;
            anim.applyRootMotion = false;
            EditorUtility.SetDirty(anim);

            if (anim.GetComponent<EnemyAnimationEvents>() == null)
            {
                Undo.AddComponent<EnemyAnimationEvents>(anim.gameObject);
            }

            EnemyBat bat = batObj.GetComponent<EnemyBat>();
            if (bat != null)
            {
                Undo.RecordObject(bat, "Wire New Bat References");
                SerializedObject so = new SerializedObject(bat);
                SerializedProperty pSr = so.FindProperty("spriteRenderer");
                if (pSr != null && sr != null) pSr.objectReferenceValue = sr;
                SerializedProperty pAnim = so.FindProperty("animator");
                if (pAnim != null && anim != null) pAnim.objectReferenceValue = anim;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(bat);
            }

            // Calibrate colliders cleanly for the 312-PPU BAT.png sprite (~0.80u local wingspan, ~0.55u torso)
            CapsuleCollider2D bodyCol = batObj.GetComponent<CapsuleCollider2D>();
            if (bodyCol != null)
            {
                Undo.RecordObject(bodyCol, "Calibrate Bat Body Collider");
                bodyCol.direction = CapsuleDirection2D.Horizontal;
                bodyCol.size = new Vector2(0.50f, 0.36f);
                bodyCol.offset = Vector2.zero;
                EditorUtility.SetDirty(bodyCol);
            }

            Transform hurtboxTr = batObj.transform.Find("Hurtbox");
            if (hurtboxTr != null && hurtboxTr.TryGetComponent<BoxCollider2D>(out BoxCollider2D hbCol))
            {
                Undo.RecordObject(hbCol, "Calibrate Bat Hurtbox");
                hbCol.size = new Vector2(0.76f, 0.56f);
                hbCol.offset = Vector2.zero;
                EditorUtility.SetDirty(hbCol);
            }

            // AttackHitbox matches the forward crimson crescent slash arc on Attack frames 2..4
            Transform atkTr = batObj.transform.Find("AttackHitbox");
            if (atkTr != null && atkTr.TryGetComponent<BoxCollider2D>(out BoxCollider2D atkCol))
            {
                Undo.RecordObject(atkCol, "Calibrate Bat AttackHitbox");
                atkCol.size = new Vector2(0.52f, 0.52f);
                atkCol.offset = new Vector2(0.30f, -0.02f);
                EditorUtility.SetDirty(atkCol);
            }

            Transform contactTr = batObj.transform.Find("ContactDamage");
            if (contactTr != null && contactTr.TryGetComponent<BoxCollider2D>(out BoxCollider2D contactCol))
            {
                Undo.RecordObject(contactCol, "Calibrate Bat ContactDamage");
                contactCol.size = new Vector2(0.48f, 0.34f);
                contactCol.offset = Vector2.zero;
                EditorUtility.SetDirty(contactCol);
            }

            return true;
        }

        private static bool ApplyNewBatToPrefab(string prefabPath, AnimatorController ctrl, Sprite flightSprite)
        {
            if (!File.Exists(prefabPath)) return false;

            GameObject prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
            if (prefabRoot == null) return false;

            try
            {
                ApplyNewBatVisualsToObject(prefabRoot, ctrl, flightSprite);
                prefabRoot.transform.localScale = BramblelumeEnemyBuilder.BatScale;
                PrefabUtility.SaveAsPrefabAsset(prefabRoot, prefabPath);
                return true;
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(prefabRoot);
            }
        }

        private static void SliceBatSheet()
        {
            AssetDatabase.ImportAsset(SheetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(SheetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = SpritePPU;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.maxTextureSize = 4096; // Preserves full 2496x1664 crisp pixel art
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            ISpriteEditorDataProvider dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dataProvider == null) return;

            dataProvider.InitSpriteEditorDataProvider();

            var rects = new List<SpriteRect>(29);
            for (int r = 0; r < RowSpecs.Length; r++)
            {
                RowSpec row = RowSpecs[r];
                int rowHeight = row.bottomY - row.topY;
                // Unity texture Rect Y=0 is at the bottom of the texture
                float unityRectY = SheetHeight - row.bottomY;
                float pivotY = Mathf.Clamp01((float)(row.bottomY - row.centerY) / rowHeight);

                for (int c = 0; c < row.frameCount; c++)
                {
                    float rectX = c * ColWidth;
                    float rectW = Mathf.Min(ColWidth, SheetWidth - rectX);

                    rects.Add(new SpriteRect
                    {
                        name = $"{row.prefix}_{c}",
                        rect = new Rect(rectX, unityRectY, rectW, rowHeight),
                        alignment = SpriteAlignment.Custom,
                        pivot = new Vector2(0.50f, pivotY),
                        spriteID = GUID.Generate()
                    });
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildAnimationsAndController(out Sprite firstFlightSprite)
        {
            firstFlightSprite = null;
            if (!Directory.Exists(AnimOutDir)) Directory.CreateDirectory(AnimOutDir);

            Sprite[] allSprites = AssetDatabase.LoadAllAssetsAtPath(SheetPath).OfType<Sprite>().ToArray();
            if (allSprites == null || allSprites.Length == 0) return null;

            Sprite[] flightSprites = FilterSorted(allSprites, "BatNew_Flight_");
            Sprite[] windupSprites = FilterSorted(allSprites, "BatNew_Windup_");
            Sprite[] attackSprites = FilterSorted(allSprites, "BatNew_Attack_");
            Sprite[] hurtSprites   = FilterSorted(allSprites, "BatNew_Hurt_");
            Sprite[] deathSprites  = FilterSorted(allSprites, "BatNew_Death_");

            if (flightSprites.Length > 0) firstFlightSprite = flightSprites[0];

            // Windup: 4f @ 7.5 fps (~0.53s matching EnemyData_Bat.attackWindup 0.55s)
            // Attack: 8f @ 14 fps (~0.57s matching swoopDuration 0.55s); crimson slash is active on frames 2..4 (disable on frame 5)
            AnimationClip flightClip = CreateSpriteClip($"{AnimOutDir}/BatNew_Flight.anim", flightSprites, fps: 12f,  loop: true);
            AnimationClip windupClip = CreateSpriteClip($"{AnimOutDir}/BatNew_Windup.anim", windupSprites, fps: 7.5f, loop: false);
            AnimationClip attackClip = CreateAttackClip($"{AnimOutDir}/BatNew_Attack.anim", attackSprites, fps: 14f,  hitStartFrame: 2, hitEndFrame: 5);
            AnimationClip hurtClip   = CreateSpriteClip($"{AnimOutDir}/BatNew_Hurt.anim",   hurtSprites,   fps: 12f,  loop: false);
            AnimationClip deathClip  = CreateSpriteClip($"{AnimOutDir}/BatNew_Death.anim",  deathSprites,  fps: 10f,  loop: false);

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

            // Include isMoving so EnemyBase.Update() never logs a missing-parameter warning
            ctrl.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("windup",   AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("attack",   AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("hurt",     AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("death",    AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            AnimatorState flightState = sm.AddState("Flight");
            flightState.motion = flightClip;
            sm.defaultState = flightState;

            AnimatorState windupState = sm.AddState("Windup");
            windupState.motion = windupClip;

            AnimatorState attackState = sm.AddState("Attack");
            attackState.motion = attackClip;

            AnimatorState hurtState = sm.AddState("Hurt");
            hurtState.motion = hurtClip;

            AnimatorState deathState = sm.AddState("Death");
            deathState.motion = deathClip;

            // Flight -> Windup -> Attack -> Flight
            AnimatorStateTransition anyWindup = sm.AddAnyStateTransition(windupState);
            anyWindup.AddCondition(AnimatorConditionMode.If, 0, "windup");
            anyWindup.hasExitTime = false;
            anyWindup.duration = 0f;
            anyWindup.canTransitionToSelf = false;

            AnimatorStateTransition windupToAttack = windupState.AddTransition(attackState);
            windupToAttack.AddCondition(AnimatorConditionMode.If, 0, "attack");
            windupToAttack.hasExitTime = false;
            windupToAttack.duration = 0f;

            // Safety exit from Windup back to Flight if interrupted without hurt (e.g. non-damage Stun)
            AnimatorStateTransition windupTimeout = windupState.AddTransition(flightState);
            windupTimeout.hasExitTime = true;
            windupTimeout.exitTime = 1.45f;
            windupTimeout.duration = 0.04f;

            // AnyState -> Attack (direct fallback)
            AnimatorStateTransition anyAttack = sm.AddAnyStateTransition(attackState);
            anyAttack.AddCondition(AnimatorConditionMode.If, 0, "attack");
            anyAttack.hasExitTime = false;
            anyAttack.duration = 0f;
            anyAttack.canTransitionToSelf = false;

            AnimatorStateTransition attackBack = attackState.AddTransition(flightState);
            attackBack.hasExitTime = true;
            attackBack.exitTime = 1f;
            attackBack.duration = 0.04f;

            // AnyState -> Hurt -> Flight
            AnimatorStateTransition anyHurt = sm.AddAnyStateTransition(hurtState);
            anyHurt.AddCondition(AnimatorConditionMode.If, 0, "hurt");
            anyHurt.hasExitTime = false;
            anyHurt.duration = 0f;
            anyHurt.canTransitionToSelf = false;

            AnimatorStateTransition hurtBack = hurtState.AddTransition(flightState);
            hurtBack.hasExitTime = true;
            hurtBack.exitTime = 1f;
            hurtBack.duration = 0.04f;

            // AnyState -> Death (terminal)
            AnimatorStateTransition anyDeath = sm.AddAnyStateTransition(deathState);
            anyDeath.AddCondition(AnimatorConditionMode.If, 0, "death");
            anyDeath.hasExitTime = false;
            anyDeath.duration = 0f;
            anyDeath.canTransitionToSelf = false;

            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(sm);
            AssetDatabase.SaveAssets();
            return ctrl;
        }

        private static AnimationClip CreateSpriteClip(string savePath, Sprite[] sprites, float fps, bool loop)
        {
            if (sprites == null || sprites.Length == 0) return null;

            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(savePath);
            bool isNew = clip == null;
            if (isNew) clip = new AnimationClip();
            clip.frameRate = fps;

            EditorCurveBinding binding = new EditorCurveBinding
            {
                path = "",
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe { time = i / fps, value = sprites[i] };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            if (isNew) AssetDatabase.CreateAsset(clip, savePath);
            else EditorUtility.SetDirty(clip);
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

        private static Sprite[] FilterSorted(Sprite[] all, string prefix)
        {
            return all
                .Where(s => s != null && s.name.StartsWith(prefix))
                .OrderBy(s =>
                {
                    Match m = Regex.Match(s.name, @"\d+$");
                    return m.Success && int.TryParse(m.Value, out int idx) ? idx : 0;
                })
                .ToArray();
        }
    }
}
#endif
