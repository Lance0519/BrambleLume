using System;
using UnityEngine;

namespace Bramblelume.Core
{
    /// <summary>
    /// Attach to an entity trigger GameObject to receive damage from opposing Hitboxes.
    /// Communicates with PlayerHealth / EnemyBase via C# events.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hurtbox : MonoBehaviour
    {
        [Header("Hurtbox Settings")]
        [Tooltip("Owner entity (Player or Enemy).")]
        [SerializeField] private GameObject owner;

        private Collider2D triggerCollider;
        private bool isVulnerable = true;

        public event Action<DamageInfo> OnHitReceived;

        public GameObject Owner => owner;
        public bool IsVulnerable => isVulnerable;

        private void Awake()
        {
            triggerCollider = GetComponent<Collider2D>();
            triggerCollider.isTrigger = true;

            if (owner == null)
            {
                owner = transform.root.gameObject;
            }
        }

        /// <summary>
        /// Sets vulnerability state (e.g. during roll or after hurt).
        /// </summary>
        public void SetVulnerable(bool vulnerable)
        {
            isVulnerable = vulnerable;
        }

        /// <summary>
        /// Called by Hitbox when an attack overlaps this hurtbox.
        /// </summary>
        public void ReceiveDamage(DamageInfo info)
        {
            if (!isVulnerable || !enabled) return;

            OnHitReceived?.Invoke(info);
        }
    }
}
