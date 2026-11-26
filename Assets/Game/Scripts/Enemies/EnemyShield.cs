using UnityEngine;
using UnityEngine.Events;
using Bramblelume.Core;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Skeleton / Mimic / Warden shield component (Concept 2.5).
    /// While raised, frontal attacks are completely absorbed for 0 damage.
    /// Shattered by Attack 3 combo finishers, which stuns the enemy for 1.2s.
    /// </summary>
    public class EnemyShield : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] private bool raised = true;
        [SerializeField] private bool frontOnly = true;
        [SerializeField] private float brokenSeconds = 1.2f;
        [Tooltip("If true, automatically re-raises the shield after the broken stun duration ends.")]
        [SerializeField] private bool autoReraise = true;

        [Header("Hooks (Sounds & Effects)")]
        public UnityEvent onBlocked;
        public UnityEvent onBroken;

        private float brokenTimer;
        private bool wasRaisedBeforeBreak = true;

        public float Facing { get; set; } = 1f;
        public bool IsRaised => raised && brokenTimer <= 0f;
        public bool IsBroken => brokenTimer > 0f;

        public void SetRaised(bool value) => raised = value;
        public void SetBrokenSeconds(float seconds) => brokenSeconds = seconds;

        private void Update()
        {
            if (brokenTimer > 0f)
            {
                brokenTimer -= Time.deltaTime;
                if (brokenTimer <= 0f && autoReraise && wasRaisedBeforeBreak)
                {
                    raised = true;
                }
            }
        }

        /// <summary>
        /// Attempts to block an incoming hit. Returns true if blocked; broken is true if shattered by finisher.
        /// </summary>
        public bool TryBlock(in DamageInfo info, out bool broken)
        {
            broken = false;
            if (!IsRaised) return false;

            // info.direction points from the attacker toward us. Attacker is in front
            // when that direction points against our facing.
            bool fromFront = info.direction.x * Facing < 0f;
            if (frontOnly && !fromFront) return false;

            if (info.isFinisher)
            {
                broken = true;
                brokenTimer = brokenSeconds;
                wasRaisedBeforeBreak = raised;
                raised = false;
                onBroken?.Invoke();
                return true;
            }

            onBlocked?.Invoke();
            return true;
        }

        public void ResetShield()
        {
            brokenTimer = 0f;
            raised = true;
        }
    }
}
