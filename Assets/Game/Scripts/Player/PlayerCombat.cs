using System;
using System.Collections;
using System.Collections.Generic;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Level;
using Bramblelume.Save;
using UnityEngine;

namespace Bramblelume.Player
{
    /// <summary>
    /// Handles player melee attacks (3-hit combo), blocking, perfect blocks,
    /// and hitbox timing according to Concept 2.3 and 2.4.
    /// Supports both Concept 7.5 animator parameters and Hero Knight pack animator parameters.
    /// Includes timer-based hitbox fallbacks so combat works with or without animation events.
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Configuration")]
        [Tooltip("Player configuration asset containing combat timings and damage values.")]
        [SerializeField] private PlayerConfig config;

        [Header("Components")]
        [Tooltip("Weapon hitbox trigger.")]
        [SerializeField] private Hitbox swordHitbox;

        [Tooltip("Hurtbox component that receives damage.")]
        [SerializeField] private Hurtbox hurtbox;

        [Tooltip("Character animator.")]
        [SerializeField] private Animator animator;

        [Tooltip("Optional particle / visual effect for block sparks.")]
        [SerializeField] private GameObject blockEffectInstance;

        private PlayerHealth playerHealth;
        private PlayerStamina playerStamina;

        private int comboStep = 0;
        private float comboTimer = 0f;
        private bool isAttacking = false;
        private float attackTimer = 0f;
        private const float DefaultAttackDuration = 0.35f;

        private bool isBlocking = false;
        private float blockStartTime = 0f;

        // Concept 7.5 Hashes
        private static readonly int AnimIsBlocking = Animator.StringToHash("isBlocking");
        private static readonly int AnimAttackTrigger = Animator.StringToHash("attack");
        private static readonly int AnimComboStep = Animator.StringToHash("comboStep");

        // Hero Knight Pack Hashes
        private static readonly int AnimAttack1 = Animator.StringToHash("Attack1");
        private static readonly int AnimAttack2 = Animator.StringToHash("Attack2");
        private static readonly int AnimAttack3 = Animator.StringToHash("Attack3");
        private static readonly int AnimBlockTrigger = Animator.StringToHash("Block");
        private static readonly int AnimIdleBlock = Animator.StringToHash("IdleBlock");

        private readonly HashSet<int> validParams = new HashSet<int>();

        public event Action<int> OnAttackPerformed; // comboStep (1, 2, 3)
        public event Action OnBlockStarted;
        public event Action OnBlockEnded;
        public event Action OnBlockSuccess;
        public event Action OnPerfectBlock;
        public event Action OnGuardBreak;

        public bool IsAttacking => isAttacking;
        public bool IsBlocking => isBlocking;
        public int ComboStep => comboStep;

        private void Awake()
        {
            playerHealth = GetComponent<PlayerHealth>();
            playerStamina = GetComponent<PlayerStamina>();

            if (animator == null) animator = GetComponentInChildren<Animator>();
            if (swordHitbox == null) swordHitbox = GetComponentInChildren<Hitbox>();
            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();

            CacheAnimatorParams();
        }

        private void CacheAnimatorParams()
        {
            validParams.Clear();
            if (animator != null && animator.runtimeAnimatorController != null)
            {
                foreach (var p in animator.parameters)
                {
                    validParams.Add(p.nameHash);
                }
            }
        }

        private void OnEnable()
        {
        }

        private void OnDisable()
        {
            ResetCombatState();
        }

        private void Update()
        {
            // Auto-recovery timer for attack state (ensures attack never locks even if clip has no animation event)
            if (isAttacking)
            {
                attackTimer -= Time.deltaTime;
                if (attackTimer <= 0f)
                {
                    isAttacking = false;
                    if (swordHitbox != null)
                    {
                        swordHitbox.DisableHitbox();
                    }
                }
            }

            // Combo reset window management
            if (comboStep > 0 && !isAttacking)
            {
                comboTimer += Time.deltaTime;
                float resetWindow = config != null ? config.ComboResetWindow : 0.45f;
                if (comboTimer > resetWindow)
                {
                    ResetCombo();
                }
            }
        }

        /// <summary>
        /// Attempts to execute the next melee attack in the 3-hit combo.
        /// </summary>
        public bool TryAttack()
        {
            if (isBlocking || (playerHealth != null && !playerHealth.IsAlive))
            {
                return false;
            }

            // Allow combo chaining if near the end of current swing
            if (isAttacking && attackTimer > 0.15f)
            {
                return false;
            }

            isAttacking = true;
            attackTimer = DefaultAttackDuration;

            // Progress combo (1 -> 2 -> 3 -> 1)
            comboStep = (comboStep % 3) + 1;
            comboTimer = 0f;

            // Configure hitbox for the active combo step
            if (swordHitbox != null)
            {
                int dmg = comboStep == 3
                    ? (config != null ? config.Attack3Damage : 2)
                    : (comboStep == 2 ? (config != null ? config.Attack2Damage : 1) : (config != null ? config.Attack1Damage : 1));
                Vector2 knockback = comboStep == 3
                    ? (config != null ? config.Attack3Knockback : new Vector2(6.8f, 2.8f))
                    : (comboStep == 2
                        ? (config != null ? config.Attack2Knockback : new Vector2(4.5f, 2.0f))
                        : (config != null ? config.Attack1Knockback : new Vector2(4.0f, 1.8f)));
                bool breaksShield = (comboStep == 3);

                swordHitbox.Configure(dmg, knockback, breaksShield);
                swordHitbox.EnableHitbox();
            }

            // Fire triggers in animator
            SetIntegerIfExists(AnimComboStep, comboStep);
            SetTriggerIfExists(AnimAttackTrigger);

            if (comboStep == 1) SetTriggerIfExists(AnimAttack1);
            else if (comboStep == 2) SetTriggerIfExists(AnimAttack2);
            else if (comboStep == 3) SetTriggerIfExists(AnimAttack3);

            AudioManager.Instance?.PlaySwordSwing(comboStep);
            OnAttackPerformed?.Invoke(comboStep);
            return true;
        }

        /// <summary>
        /// Begins blocking (hold block).
        /// </summary>
        public void StartBlock()
        {
            if (isAttacking || isBlocking || (playerHealth != null && !playerHealth.IsAlive))
            {
                return;
            }

            isBlocking = true;
            blockStartTime = Time.time;

            SetBoolIfExists(AnimIsBlocking, true);
            SetBoolIfExists(AnimIdleBlock, true);
            SetTriggerIfExists(AnimBlockTrigger);

            AudioManager.Instance?.PlayBlockStart();
            OnBlockStarted?.Invoke();
        }

        /// <summary>
        /// Stops blocking.
        /// </summary>
        public void StopBlock()
        {
            if (!isBlocking) return;

            isBlocking = false;

            SetBoolIfExists(AnimIsBlocking, false);
            SetBoolIfExists(AnimIdleBlock, false);

            OnBlockEnded?.Invoke();
        }

        /// <summary>
        /// Evaluates whether an incoming hit is blocked, perfect-blocked, or unblocked.
        /// Returns true if the damage was fully absorbed/mitigated.
        /// </summary>
        public bool CheckBlock(DamageInfo info)
        {
            if (!isBlocking) return false;
            if (!info.isPerfectBlockable) return false;

            float timeSinceBlockStart = Time.time - blockStartTime;
            float perfectWindow = config != null ? config.PerfectBlockWindow : 0.15f;
            if (SettingsManager.Instance != null && SettingsManager.Instance.AdaptiveAssist)
            {
                perfectWindow += 0.08f; // Expands parry window to ~0.23s for mobile accessibility
            }

            // 1. Perfect Block Window (Concept 2.4: 0.15s, expanded if assist enabled)
            if (timeSinceBlockStart <= perfectWindow)
            {
                TriggerBlockFeedback(true);
                AudioManager.Instance?.PlayBlockSuccess(true);
                OnPerfectBlock?.Invoke();
                SettingsManager.TriggerHaptic(HapticType.Parry);

                if (info.source != null)
                {
                    var enemyStunnable = info.source.GetComponent<IStunnable>();
                    float stunDur = config != null ? config.PerfectBlockStunDuration : 0.8f;
                    enemyStunnable?.Stun(stunDur);
                }

                return true; // Fully mitigated!
            }

            // 2. Standard Block (Costs 1 orb)
            int blockCost = config != null ? config.BlockStaminaCost : 1;
            if (playerStamina != null && playerStamina.TrySpendOrb(blockCost))
            {
                TriggerBlockFeedback(false);
                AudioManager.Instance?.PlayBlockSuccess(false);
                OnBlockSuccess?.Invoke();
                SettingsManager.TriggerHaptic(HapticType.LightImpact);
                return true; // Fully mitigated!
            }
            else
            {
                // Guard Break
                StopBlock();
                AudioManager.Instance?.PlayGuardBreak();
                OnGuardBreak?.Invoke();
                return false; // Not mitigated, take damage!
            }
        }

        private void TriggerBlockFeedback(bool isPerfect)
        {
            if (blockEffectInstance != null)
            {
                blockEffectInstance.SetActive(true);
                StartCoroutine(DisableBlockEffectAfter(0.2f));
            }

            float hitStop = config != null ? config.HitStopDuration : 0.05f;
            if (hitStop > 0f)
            {
                if (CameraFollow.Instance != null)
                {
                    CameraFollow.Instance.HitStop(hitStop);
                }
                else
                {
                    StartCoroutine(HitStopRoutine(hitStop));
                }
            }
        }

        private IEnumerator DisableBlockEffectAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            if (blockEffectInstance != null)
            {
                blockEffectInstance.SetActive(false);
            }
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            float originalScale = Time.timeScale;
            Time.timeScale = 0f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = originalScale;
        }

        public void ResetCombo()
        {
            comboStep = 0;
            comboTimer = 0f;
            SetIntegerIfExists(AnimComboStep, 0);
        }

        public void ResetCombatState()
        {
            ResetCombo();
            isAttacking = false;
            attackTimer = 0f;
            StopBlock();
            if (swordHitbox != null)
            {
                swordHitbox.DisableHitbox();
            }
        }

        private void SetBoolIfExists(int paramHash, bool value)
        {
            if (validParams.Contains(paramHash)) animator.SetBool(paramHash, value);
        }

        private void SetIntegerIfExists(int paramHash, int value)
        {
            if (validParams.Contains(paramHash)) animator.SetInteger(paramHash, value);
        }

        private void SetTriggerIfExists(int paramHash)
        {
            if (validParams.Contains(paramHash)) animator.SetTrigger(paramHash);
        }

        // --- Animation Event Callbacks ---

        public void AnimEvent_EnableHitbox()
        {
            if (swordHitbox != null) swordHitbox.EnableHitbox();
        }

        public void AnimEvent_DisableHitbox()
        {
            if (swordHitbox != null) swordHitbox.DisableHitbox();
        }

        public void AnimEvent_AttackComplete()
        {
            isAttacking = false;
            if (swordHitbox != null) swordHitbox.DisableHitbox();
        }
    }
}
