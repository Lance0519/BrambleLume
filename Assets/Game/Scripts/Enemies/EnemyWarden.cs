using System;
using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Stage 5 Elite Boss according to Concept 2.5 & 5 (Skeleton Warden replacement).
    /// 12 HP, heavy ground strike (2 hearts damage, large knockback), impenetrable frontal shield.
    /// Counter: Perfect Block the heavy strike, or use Attack 3 combo finisher to break shield.
    /// Defeat drops a Gem and opens the Lantern Post sanctuary.
    /// </summary>
    public class EnemyWarden : EnemyMimic
    {
        public static event Action OnWardenDefeated;

        [Header("Warden Elite Parameters")]
        [Tooltip("Heavy attack ground slam damage (Concept: 2 hearts).")]
        [SerializeField] private int heavyDamage = 2;

        [Tooltip("Large knockback velocity on player (Concept 2.5).")]
        [SerializeField] private Vector2 heavyKnockback = new Vector2(5f, 3f);

        protected override IEnumerator AttackRoutine()
        {
            currentState = AIState.Windup;
            attackCooldownTimer = data != null ? data.AttackCooldown : 2.5f;
            rb.linearVelocity = Vector2.zero;

            // 1. Heavy windup telegraph (deep crimson pulse)
            if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.2f, 0.2f);
            float windup = data != null ? data.AttackWindup : 0.5f;
            yield return new WaitForSeconds(windup);

            if (currentState == AIState.Stunned || currentState == AIState.Dead) yield break;

            // 2. Heavy Ground Slam!
            currentState = AIState.Attacking;
            if (spriteRenderer != null) spriteRenderer.color = new Color(0.8f, 0f, 0f);
            AudioManager.Instance?.PlayEnemyAttack(true);

            // Forward step impact
            float dir = FacingDirection;
            rb.linearVelocity = new Vector2(dir * 2.5f, 0f);

            if (attackHitbox != null)
            {
                attackHitbox.Configure(heavyDamage, heavyKnockback, false);
                attackHitbox.EnableHitbox();
            }

            yield return new WaitForSeconds(0.22f);

            if (attackHitbox != null) attackHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = originalColor;

            // 3. Boss Recovery
            attackCooldownTimer = data != null ? data.AttackCooldown : 2.5f;
            currentState = AIState.Patrol;
        }

        protected override void Die()
        {
            Debug.Log("[EnemyWarden] Skeleton Warden DEFEATED! Relighting the Heartlantern!");
            OnWardenDefeated?.Invoke();
            base.Die();
        }
    }
}
