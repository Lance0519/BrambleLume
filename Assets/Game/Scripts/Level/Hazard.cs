using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Hazard component according to Concept 2.6 for spikes and bottom kill-zone pits.
    /// Deals damage and returns player to checkpoint or safe ground.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class Hazard : MonoBehaviour
    {
        public enum HazardType
        {
            Spikes,
            KillZonePit
        }

        [Header("Hazard Configuration")]
        [Tooltip("Type of hazard.")]
        [SerializeField] private HazardType hazardType = HazardType.Spikes;

        [Tooltip("Hearts deducted on contact (Concept 2.6: 1).")]
        [SerializeField] private int damage = 1;

        [Tooltip("Knockback velocity applied if Spikes.")]
        [SerializeField] private Vector2 spikeKnockback = new Vector2(0f, 4f);

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                ApplyHazard(other.transform.root.gameObject);
            }
        }

        private void OnTriggerStay2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                ApplyHazard(other.transform.root.gameObject);
            }
        }

        private void ApplyHazard(GameObject playerObj)
        {
            var health = playerObj.GetComponent<PlayerHealth>();
            if (health == null || !health.IsAlive) return;

            var pc = playerObj.GetComponent<PlayerController>();
            if (pc != null && pc.IsRecoveringFromHazard) return;

            if (hazardType == HazardType.Spikes)
            {
                // Respect active post-hit or roll invulnerability frames on spikes
                if (health.IsInvulnerable) return;

                health.TakeDamage(damage);

                if (health.IsAlive)
                {
                    if (pc != null)
                    {
                        pc.RecoverToLastSafeGround(isSpikeHazard: true, spikeKnockback: spikeKnockback);
                    }
                    else
                    {
                        var rb = playerObj.GetComponent<Rigidbody2D>();
                        if (rb != null) rb.linearVelocity = spikeKnockback;
                    }
                }
                else
                {
                    var rb = playerObj.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.linearVelocity = Vector2.zero;
                }
            }
            else if (hazardType == HazardType.KillZonePit)
            {
                TriggerKillZoneFall(playerObj, damage);
            }
        }

        /// <summary>
        /// Universal pit-fall damage and safe-ledge rescue handler shared by KillZone colliders
        /// and StageManager's hard Y-floor failsafe so the hero can never fall infinitely.
        /// </summary>
        public static void TriggerKillZoneFall(GameObject playerObj, int fallDamage = 1)
        {
            if (playerObj == null) return;

            var health = playerObj.GetComponent<PlayerHealth>();
            if (health == null || !health.IsAlive) return;

            var pc = playerObj.GetComponent<PlayerController>();
            if (pc != null && pc.IsRecoveringFromHazard) return;

            // Deduct 1 heart if vulnerable; still rescue back to last safe ledge even if i-frames or god-mode absorbed damage
            health.TakeDamage(Mathf.Max(1, fallDamage));

            if (health.IsAlive)
            {
                if (pc != null)
                {
                    pc.RecoverToLastSafeGround(isSpikeHazard: false);
                }
                else if (StageManager.Instance != null)
                {
                    playerObj.transform.position = StageManager.Instance.ActiveRespawnPosition;
                    var rb = playerObj.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.linearVelocity = Vector2.zero;
                }
            }
            else
            {
                // Freeze velocity & gravity on fatal pit fall so the knight doesn't drop off-screen during death anim
                var rb = playerObj.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.gravityScale = 0f;
                }
            }
        }
    }
}
