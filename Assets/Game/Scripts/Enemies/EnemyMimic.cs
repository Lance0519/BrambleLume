using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Shield-bearing enemy according to Concept 2.5 (Skeleton replacement).
    /// Enters a closed-chest defensive posture when player is near from the front.
    /// Blocks frontal standard attacks (Attack 1 & 2).
    /// Counter: Roll behind to strike the exposed back, or use Attack 3 combo finisher to break the shield!
    /// </summary>
    public class EnemyMimic : EnemyBase
    {
        [Header("Mimic / Shield Visuals")]
        [Tooltip("Sprite for closed-chest defensive posture (shield).")]
        [SerializeField] protected Sprite closedShieldSprite;

        [Tooltip("Sprite for active/open teeth movement.")]
        [SerializeField] protected Sprite openTeethSprite;

        protected bool isShieldActive = false;

        public bool IsShieldActive => isShieldActive;

        protected override void EvaluateState()
        {
            if (playerTransform == null)
            {
                currentState = AIState.Patrol;
                SetShield(false);
                return;
            }

            float distToPlayer = Vector2.Distance(transform.position, playerTransform.position);
            float atkRange = data != null ? data.AttackRange : 1.2f;
            float shieldRange = data != null ? data.ShieldRange : 2.5f;
            float detectRange = data != null ? data.DetectionRange : 4.5f;

            // Check if player is in front of Mimic
            float facing = FacingDirection;
            bool isPlayerInFront = ((playerTransform.position.x - transform.position.x) * facing) > 0f;

            if (distToPlayer <= atkRange && attackCooldownTimer <= 0f)
            {
                SetShield(false);
                StartCoroutine(AttackRoutine());
            }
            else if (distToPlayer <= shieldRange && isPlayerInFront)
            {
                // Raise shield (closed chest posture)
                currentState = AIState.Shielding;
                SetShield(true);
            }
            else if (distToPlayer <= detectRange)
            {
                currentState = AIState.Chase;
                SetShield(false);
            }
            else
            {
                currentState = AIState.Patrol;
                SetShield(false);
            }
        }

        protected virtual void SetShield(bool active)
        {
            isShieldActive = active;
            if (shield != null) shield.SetRaised(active);

            if (animator != null)
            {
                animator.enabled = !active;
            }

            if (spriteRenderer != null)
            {
                if (active && closedShieldSprite != null)
                {
                    spriteRenderer.sprite = closedShieldSprite;
                }
                else if (!active && openTeethSprite != null)
                {
                    spriteRenderer.sprite = openTeethSprite;
                }
            }
        }

        public override void TakeDamage(DamageInfo info)
        {
            if (currentState == AIState.Dead) return;

            // Check if hit arrived from the front while shielding
            float facing = FacingDirection;
            bool hitFromFront = false;
            if (info.source != null)
            {
                hitFromFront = ((info.source.transform.position.x - transform.position.x) * facing) > 0f;
            }

            if (isShieldActive && hitFromFront)
            {
                if (info.breaksShield)
                {
                    // Guard Break! (Concept: Attack 3 breaks shield)
                    Debug.Log($"[EnemyMimic] {gameObject.name}'s shield was BROKEN by heavy attack!");
                    AudioManager.Instance?.PlayEnemyShieldBreak();
                    SetShield(false);
                    Stun(1.2f);
                    base.TakeDamage(info);
                }
                else
                {
                    // Frontal Block! (0 damage)
                    Debug.Log($"[EnemyMimic] {gameObject.name} BLOCKED frontal attack with shield!");
                    AudioManager.Instance?.PlayEnemyShieldBlock();
                    StartCoroutine(BlockSparksRoutine());
                    // Small pushback on blocked hit
                    rb.linearVelocity = new Vector2(-facing * 1.5f, 0f);
                }
            }
            else
            {
                // Unshielded or flanked from behind! Takes full damage
                base.TakeDamage(info);
            }
        }

        protected IEnumerator BlockSparksRoutine()
        {
            if (spriteRenderer != null)
            {
                // Metallic clink yellow-white flash
                spriteRenderer.color = new Color(1f, 1f, 0.5f);
                yield return new WaitForSeconds(0.08f);
                if (spriteRenderer != null && currentState != AIState.Dead)
                {
                    spriteRenderer.color = originalColor;
                }
            }
        }

        public override void Stun(float duration)
        {
            SetShield(false);
            base.Stun(duration);
        }

        protected override void ResetEnemy()
        {
            SetShield(false);
            base.ResetEnemy();
        }
    }
}
