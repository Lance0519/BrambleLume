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

        private void ApplyHazard(GameObject playerObj)
        {
            var health = playerObj.GetComponent<PlayerHealth>();
            if (health == null || !health.IsAlive) return;

            health.TakeDamage(damage);

            if (hazardType == HazardType.KillZonePit)
            {
                // If alive after falling in pit, return to checkpoint
                if (health.IsAlive && StageManager.Instance != null)
                {
                    Vector3 respawnPos = StageManager.Instance.ActiveRespawnPosition;
                    var pc = playerObj.GetComponent<PlayerController>();
                    if (pc != null)
                    {
                        pc.Teleport(respawnPos);
                    }
                    else
                    {
                        playerObj.transform.position = respawnPos;
                        var rb = playerObj.GetComponent<Rigidbody2D>();
                        if (rb != null) rb.linearVelocity = Vector2.zero;
                    }
                }
                else
                {
                    // If killed by pit fall, freeze velocity so they don't fall forever during death sequence
                    var rb = playerObj.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.linearVelocity = Vector2.zero;
                }
            }
            else if (hazardType == HazardType.Spikes)
            {
                var rb = playerObj.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = spikeKnockback;
                }
            }
        }
    }
}
