using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Bramblelume.Editor
{
    /// <summary>
    /// Generates distinct, authentic 5-state AnimationClips (Idle, Move, Attack, Hurt, Death)
    /// and AnimatorControllers for all Stage 1 creature enemies (Rat, Slime, Bat, Mimic).
    /// Embeds AnimationEvents on active strike frames to synchronize attack hitboxes with damage.
    /// </summary>
    public static class BramblelumeEnemyAnimationBuilder
    {
        public const string EnemiesAnimDir = "Assets/Game/Art/Animations/Enemies";

        [MenuItem("Tools/Bramblelume/Build All Enemy Animation Clips & Controllers", false, 32)]
        public static void BuildAllEnemyAnimations()
        {
            BuildAllEnemyAnimations(false);
        }

        public static void BuildAllEnemyAnimations(bool forceRebuild)
        {
            EnsureDirectory(EnemiesAnimDir);

            string[] controllers = new string[]
            {
                $"{EnemiesAnimDir}/Rat_Controller.controller",
                $"{EnemiesAnimDir}/Slime_Controller.controller",
                $"{EnemiesAnimDir}/Bat_Controller.controller",
                $"{EnemiesAnimDir}/Mimic_Controller.controller"
            };

            if (!forceRebuild && controllers.All(File.Exists))
            {
                // All 4 animation controllers already exist on disk
                return;
            }
            BuildCreatureSuite("Rat",
                idlePath: "Assets/Monsters Creatures Fantasy 2/Sprites/Rat/idle.png", idleFps: 10f, idleLoop: true,
                movePath: "Assets/Monsters Creatures Fantasy 2/Sprites/Rat/run.png", moveFps: 12f, moveLoop: true,
                attackPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Rat/attack_bite.png", attackFps: 14f,
                attackHitStartFrame: 5, attackHitEndFrame: 10,
                hurtPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Rat/hurt.png", hurtFps: 12f,
                deathPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Rat/rat-death.png", deathFps: 10f
            );

            // 2. Slime
            BuildCreatureSuite("Slime",
                idlePath: "Assets/Monsters Creatures Fantasy 2/Sprites/Slime/idle.png", idleFps: 10f, idleLoop: true,
                movePath: "Assets/Monsters Creatures Fantasy 2/Sprites/Slime/walk.png", moveFps: 10f, moveLoop: true,
                attackPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Slime/attack.png", attackFps: 14f,
                attackHitStartFrame: 7, attackHitEndFrame: 14,
                hurtPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Slime/hurt.png", hurtFps: 12f,
                deathPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Slime/death.png", deathFps: 10f
            );

            // 3. Bat
            BuildCreatureSuite("Bat",
                idlePath: "Assets/Monsters Creatures Fantasy 2/Sprites/Bat/fly.png", idleFps: 12f, idleLoop: true,
                movePath: "Assets/Monsters Creatures Fantasy 2/Sprites/Bat/fly.png", moveFps: 14f, moveLoop: true,
                attackPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Bat/attack.png", attackFps: 14f,
                attackHitStartFrame: 4, attackHitEndFrame: 9,
                hurtPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Bat/hurt.png", hurtFps: 12f,
                deathPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Bat/death.png", deathFps: 10f
            );

            // 4. Mimic
            BuildCreatureSuite("Mimic",
                idlePath: "Assets/Monsters Creatures Fantasy 2/Sprites/Mimic/idle_open.png", idleFps: 8f, idleLoop: true,
                movePath: "Assets/Monsters Creatures Fantasy 2/Sprites/Mimic/walk.png", moveFps: 10f, moveLoop: true,
                attackPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Mimic/attack_1.png", attackFps: 14f,
                attackHitStartFrame: 5, attackHitEndFrame: 11,
                hurtPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Mimic/hurt.png", hurtFps: 12f,
                deathPath: "Assets/Monsters Creatures Fantasy 2/Sprites/Mimic/death.png", deathFps: 10f
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("<color=#00FF00>[BramblelumeEnemyAnimationBuilder] Successfully built all 4 Creature Animators & Animation Clips with strike-frame damage events!</color>");
        }

        private static void BuildCreatureSuite(string name,
            string idlePath, float idleFps, bool idleLoop,
            string movePath, float moveFps, bool moveLoop,
            string attackPath, float attackFps, int attackHitStartFrame, int attackHitEndFrame,
            string hurtPath, float hurtFps,
            string deathPath, float deathFps)
        {
            string creatureDir = $"{EnemiesAnimDir}/{name}";
            EnsureDirectory(creatureDir);

            // 1. Clips
            AnimationClip idleClip = CreateClip($"{creatureDir}/{name}_Idle.anim", idlePath, idleFps, idleLoop);
            AnimationClip moveClip = CreateClip($"{creatureDir}/{name}_Move.anim", movePath, moveFps, moveLoop);
            AnimationClip attackClip = CreateAttackClip($"{creatureDir}/{name}_Attack.anim", attackPath, attackFps, attackHitStartFrame, attackHitEndFrame);
            AnimationClip hurtClip = CreateClip($"{creatureDir}/{name}_Hurt.anim", hurtPath, hurtFps, false);
            AnimationClip deathClip = CreateClip($"{creatureDir}/{name}_Death.anim", deathPath, deathFps, false);

            // 2. Controller
            string ctrlPath = $"{EnemiesAnimDir}/{name}_Controller.controller";
            AnimatorController ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(ctrlPath);
            if (ctrl == null)
            {
                ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
            }
            else
            {
                while (ctrl.parameters.Length > 0)
                {
                    ctrl.RemoveParameter(0);
                }
                while (ctrl.layers.Length > 0)
                {
                    ctrl.RemoveLayer(0);
                }
                ctrl.AddLayer("Base Layer");
            }

            // Parameters
            ctrl.AddParameter("isMoving", AnimatorControllerParameterType.Bool);
            ctrl.AddParameter("attack", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("hurt", AnimatorControllerParameterType.Trigger);
            ctrl.AddParameter("death", AnimatorControllerParameterType.Trigger);

            AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

            // States
            AnimatorState idleState = sm.AddState("Idle");
            idleState.motion = idleClip;
            sm.defaultState = idleState;

            AnimatorState moveState = sm.AddState("Move");
            moveState.motion = moveClip;

            AnimatorState attackState = sm.AddState("Attack");
            attackState.motion = attackClip;

            AnimatorState hurtState = sm.AddState("Hurt");
            hurtState.motion = hurtClip;

            AnimatorState deathState = sm.AddState("Death");
            deathState.motion = deathClip;

            // Transitions: Idle <-> Move
            AnimatorStateTransition toMove = idleState.AddTransition(moveState);
            toMove.AddCondition(AnimatorConditionMode.If, 0, "isMoving");
            toMove.hasExitTime = false;
            toMove.duration = 0.05f;

            AnimatorStateTransition toIdle = moveState.AddTransition(idleState);
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0, "isMoving");
            toIdle.hasExitTime = false;
            toIdle.duration = 0.05f;

            // AnyState -> Attack
            AnimatorStateTransition anyAttack = sm.AddAnyStateTransition(attackState);
            anyAttack.AddCondition(AnimatorConditionMode.If, 0, "attack");
            anyAttack.hasExitTime = false;
            anyAttack.duration = 0f;
            anyAttack.canTransitionToSelf = false;

            AnimatorStateTransition attackBack = attackState.AddTransition(idleState);
            attackBack.hasExitTime = true;
            attackBack.exitTime = 1f;
            attackBack.duration = 0.05f;

            // AnyState -> Hurt
            AnimatorStateTransition anyHurt = sm.AddAnyStateTransition(hurtState);
            anyHurt.AddCondition(AnimatorConditionMode.If, 0, "hurt");
            anyHurt.hasExitTime = false;
            anyHurt.duration = 0f;
            anyHurt.canTransitionToSelf = false;

            AnimatorStateTransition hurtBack = hurtState.AddTransition(idleState);
            hurtBack.hasExitTime = true;
            hurtBack.exitTime = 1f;
            hurtBack.duration = 0.05f;

            // AnyState -> Death (locks, no exit transition)
            AnimatorStateTransition anyDeath = sm.AddAnyStateTransition(deathState);
            anyDeath.AddCondition(AnimatorConditionMode.If, 0, "death");
            anyDeath.hasExitTime = false;
            anyDeath.duration = 0f;
            anyDeath.canTransitionToSelf = false;

            EditorUtility.SetDirty(ctrl);
            EditorUtility.SetDirty(sm);
        }

        private static AnimationClip CreateClip(string savePath, string texturePath, float fps, bool loop)
        {
            Sprite[] sprites = LoadSortedSprites(texturePath);
            if (sprites == null || sprites.Length == 0) return null;

            AnimationClip clip = new AnimationClip { frameRate = fps };

            EditorCurveBinding binding = new EditorCurveBinding
            {
                path = "",
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = sprites[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            AssetDatabase.CreateAsset(clip, savePath);
            return clip;
        }

        private static AnimationClip CreateAttackClip(string savePath, string texturePath, float fps, int hitStartFrame, int hitEndFrame)
        {
            Sprite[] sprites = LoadSortedSprites(texturePath);
            if (sprites == null || sprites.Length == 0) return null;

            AnimationClip clip = new AnimationClip { frameRate = fps };

            EditorCurveBinding binding = new EditorCurveBinding
            {
                path = "",
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };

            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Length];
            for (int i = 0; i < sprites.Length; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = sprites[i]
                };
            }

            AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);

            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = false;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            // Add Animation Events for strike-frame damage synchronization
            float startTime = Mathf.Clamp(hitStartFrame / fps, 0f, (sprites.Length - 1) / fps);
            float endTime = Mathf.Clamp(hitEndFrame / fps, startTime + 0.05f, (sprites.Length - 1) / fps);

            AnimationEvent enableEvt = new AnimationEvent
            {
                time = startTime,
                functionName = "AnimEvent_EnableHitbox"
            };

            AnimationEvent disableEvt = new AnimationEvent
            {
                time = endTime,
                functionName = "AnimEvent_DisableHitbox"
            };

            AnimationUtility.SetAnimationEvents(clip, new AnimationEvent[] { enableEvt, disableEvt });

            AssetDatabase.CreateAsset(clip, savePath);
            return clip;
        }

        private static Sprite[] LoadSortedSprites(string texturePath)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(texturePath).OfType<Sprite>().ToArray();
            if (sprites == null || sprites.Length == 0) return null;

            return sprites.OrderBy(GetTrailingIndex).ToArray();
        }

        private static int GetTrailingIndex(Sprite s)
        {
            if (s == null) return 0;
            Match m = Regex.Match(s.name, @"\d+$");
            if (m.Success && int.TryParse(m.Value, out int idx))
            {
                return idx;
            }
            return 0;
        }

        private static void EnsureDirectory(string path)
        {
            if (!Directory.Exists(path))
            {
                Directory.CreateDirectory(path);
            }
        }
    }
}
