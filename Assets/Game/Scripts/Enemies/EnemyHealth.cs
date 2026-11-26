using System;
using UnityEngine;
using Bramblelume.Core;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Health, invulnerability, and damage entry point for enemies.
    /// Receives damage from Hitbox / Hurtbox triggers and coordinates with EnemyShield.
    /// </summary>
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [Header("Configuration")]
        [SerializeField] private EnemyData data;
        [Tooltip("Optional: Skeleton / Mimic shield")]
        [SerializeField] private EnemyShield shield;
        [Tooltip("Multiplies max health (difficulty). 1 = normal")]
        [SerializeField] private float healthScale = 1f;

        private int current;
        private int max;
        private float nextHitAllowed;
        private bool initialized;

        public event Action<DamageInfo, DamageResult> OnDamaged;
        public event Action<DamageInfo> OnDied;
        public event Action<int, int> OnHealthChanged;

        public int Current => current;
        public int Max => max;
        public bool IsAlive => current > 0;
        public EnemyData Data => data;
        public EnemyShield Shield => shield;

        private void Awake()
        {
            if (shield == null) shield = GetComponentInChildren<EnemyShield>();
            Init();
        }

        public void Init()
        {
            if (initialized) return;

            int baseHp = data != null ? data.MaxHealth : 2;
            max = Mathf.Max(1, Mathf.RoundToInt(baseHp * healthScale));
            current = max;
            initialized = true;
        }

        /// <summary>
        /// Configure EnemyData dynamically (e.g. from spawner or editor builder).
        /// </summary>
        public void Configure(EnemyData newData)
        {
            data = newData;
            initialized = false;
            Init();
        }

        /// <summary>Call from difficulty or stage settings code before the stage starts.</summary>
        public void SetHealthScale(float scale)
        {
            healthScale = Mathf.Max(0.1f, scale);
            initialized = false;
            Init();
        }

        public void ResetHealth()
        {
            initialized = false;
            Init();
            nextHitAllowed = 0f;
            if (shield != null) shield.ResetShield();
            OnHealthChanged?.Invoke(current, max);
        }

        public DamageResult TakeDamage(in DamageInfo info)
        {
            if (!IsAlive) return DamageResult.Ignored;
            if (Time.unscaledTime < nextHitAllowed) return DamageResult.Ignored;

            float invuln = data != null ? data.hitInvulnerability : 0.15f;

            // 1. Shield Check
            if (shield != null && shield.TryBlock(info, out bool broken))
            {
                nextHitAllowed = Time.unscaledTime + invuln;
                DamageResult blockResult = broken ? DamageResult.ShieldBroken : DamageResult.Blocked;
                OnDamaged?.Invoke(info, blockResult);
                return blockResult;
            }

            // 2. Apply Health Damage
            current = Mathf.Max(0, current - Mathf.Max(0, info.amount));
            nextHitAllowed = Time.unscaledTime + invuln;
            OnHealthChanged?.Invoke(current, max);

            if (current <= 0)
            {
                OnDamaged?.Invoke(info, DamageResult.Killed);
                OnDied?.Invoke(info);
                return DamageResult.Killed;
            }

            OnDamaged?.Invoke(info, DamageResult.Hit);
            return DamageResult.Hit;
        }
    }
}
