using System.Collections;
using Bramblelume.Core;
using Bramblelume.Player;
using UnityEngine;

namespace Bramblelume.Level
{
    /// <summary>
    /// Dual-mode combat target dummy for testing player combat combos, hit-stop, knockback,
    /// block stamina drain, guard break, and 0.15s perfect parry stun.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class TargetDummy : MonoBehaviour, IStunnable
    {
        public enum DummyType
        {
            PassivePunchingBag,
            StrikingDummy
        }

        [Header("Dummy Mode")]
        [Tooltip("Type of dummy: Passive (takes hits/combos) or Striking (attacks to test blocks).")]
        [SerializeField] private DummyType dummyType = DummyType.PassivePunchingBag;

        [Header("Striking Dummy Settings")]
        [Tooltip("Seconds between strikes.")]
        [SerializeField] private float strikeInterval = 2.8f;

        [Tooltip("Windup telegraph duration before strike (turns orange).")]
        [SerializeField] private float windupDuration = 0.6f;

        [Tooltip("Duration the strike hitbox remains active.")]
        [SerializeField] private float strikeActiveDuration = 0.15f;

        [Tooltip("Hitbox child used by striking dummy.")]
        [SerializeField] private Hitbox strikeHitbox;

        [Header("Feedback Components")]
        [Tooltip("Hurtbox component that receives player hits.")]
        [SerializeField] private Hurtbox hurtbox;

        [Tooltip("SpriteRenderer for visual telegraphs and white hit flash.")]
        [SerializeField] private SpriteRenderer spriteRenderer;

        private Rigidbody2D rb;
        private Vector3 spawnPosition;
        private Color originalColor = Color.white;
        private Coroutine flashCoroutine;
        private Coroutine strikeCycleCoroutine;
        private bool isStunned = false;
        private float stunRemaining = 0f;
        private int totalDamageReceived = 0;

        public DummyType Mode => dummyType;
        public int TotalDamageReceived => totalDamageReceived;

        private void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.freezeRotation = true;

            if (hurtbox == null) hurtbox = GetComponentInChildren<Hurtbox>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();

            spawnPosition = transform.position;
            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
            }
        }

        private void OnEnable()
        {
            if (hurtbox != null)
            {
                hurtbox.OnHitReceived += HandleHitReceived;
            }

            if (dummyType == DummyType.StrikingDummy)
            {
                strikeCycleCoroutine = StartCoroutine(StrikeCycleRoutine());
            }
        }

        private void OnDisable()
        {
            if (hurtbox != null)
            {
                hurtbox.OnHitReceived -= HandleHitReceived;
            }

            if (strikeCycleCoroutine != null)
            {
                StopCoroutine(strikeCycleCoroutine);
                strikeCycleCoroutine = null;
            }

            if (flashCoroutine != null)
            {
                StopCoroutine(flashCoroutine);
                flashCoroutine = null;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }
        }

        private void Update()
        {
            // Stun recovery
            if (isStunned)
            {
                stunRemaining -= Time.deltaTime;
                if (stunRemaining <= 0f)
                {
                    isStunned = false;
                    if (spriteRenderer != null) spriteRenderer.color = originalColor;
                }
            }

            // Passive dummy returns to spawn position after knockback
            if (dummyType == DummyType.PassivePunchingBag && Vector3.Distance(transform.position, spawnPosition) > 0.05f)
            {
                transform.position = Vector3.MoveTowards(transform.position, spawnPosition, 2f * Time.deltaTime);
            }
        }

        private void HandleHitReceived(DamageInfo info)
        {
            totalDamageReceived += info.amount;

            // Apply knockback
            if (rb != null)
            {
                rb.linearVelocity = info.KnockbackVector;
            }

            // White hit flash
            if (flashCoroutine != null) StopCoroutine(flashCoroutine);
            flashCoroutine = StartCoroutine(HitFlashRoutine());

            string breakTag = info.breaksShield ? " [SHIELD BREAK FINISHER!]" : "";
            Debug.Log($"[TargetDummy] {gameObject.name} took {info.amount} dmg{breakTag}. Total: {totalDamageReceived}");
        }

        private IEnumerator HitFlashRoutine()
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.color = Color.white * 2f;
                yield return new WaitForSeconds(0.08f);
                spriteRenderer.color = isStunned ? Color.cyan : originalColor;
            }
            flashCoroutine = null;
        }

        private IEnumerator StrikeCycleRoutine()
        {
            while (true)
            {
                // Wait for interval
                yield return new WaitForSeconds(strikeInterval);

                if (isStunned) continue;

                // 1. Windup (telegraph: turn warning orange)
                if (spriteRenderer != null) spriteRenderer.color = new Color(1f, 0.5f, 0.1f);
                yield return new WaitForSeconds(windupDuration);

                if (isStunned)
                {
                    if (spriteRenderer != null) spriteRenderer.color = Color.cyan;
                    continue;
                }

                // 2. Active Strike
                if (spriteRenderer != null) spriteRenderer.color = Color.red;
                if (strikeHitbox != null) strikeHitbox.EnableHitbox();

                yield return new WaitForSeconds(strikeActiveDuration);

                if (strikeHitbox != null) strikeHitbox.DisableHitbox();
                if (spriteRenderer != null) spriteRenderer.color = originalColor;
            }
        }

        public void Stun(float duration)
        {
            isStunned = true;
            stunRemaining = duration;

            if (strikeHitbox != null) strikeHitbox.DisableHitbox();
            if (spriteRenderer != null) spriteRenderer.color = Color.cyan;

            Debug.Log($"[TargetDummy] {gameObject.name} was STUNNED by a Perfect Block for {duration} seconds!");
        }

        public void ResetDummy()
        {
            transform.position = spawnPosition;
            totalDamageReceived = 0;
            isStunned = false;
            if (spriteRenderer != null) spriteRenderer.color = originalColor;
        }
    }
}
