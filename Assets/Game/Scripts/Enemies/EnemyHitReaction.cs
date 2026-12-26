using System.Collections;
using Bramblelume.Audio;
using Bramblelume.Core;
using Bramblelume.Level;
using Bramblelume.Save;
using Bramblelume.UI;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Handles hit reactions (white hit-flash, directional knockback with resistance,
    /// micro hit-stop, and camera shake) when EnemyHealth receives damage.
    /// Follows Concept 2.4, 2.5 and Game Feel guidelines.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    [RequireComponent(typeof(Rigidbody2D))]
    public class EnemyHitReaction : MonoBehaviour
    {
        [Header("Components")]
        [SerializeField] private EnemyHealth health;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Rigidbody2D rb;

        private Coroutine flashRoutine;
        private Coroutine hitStopRoutine;
        private Color originalColor = Color.white;
        private EnemyBase cachedEnemyBase;
        private Collider2D cachedBodyCollider;

        private void Awake()
        {
            if (health == null) health = GetComponent<EnemyHealth>();
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (spriteRenderer == null) spriteRenderer = GetComponentInChildren<SpriteRenderer>();
            cachedEnemyBase = GetComponent<EnemyBase>();
            cachedBodyCollider = GetComponent<Collider2D>();

            if (spriteRenderer != null)
            {
                originalColor = spriteRenderer.color;
            }
        }

        private void OnEnable()
        {
            if (health == null) health = GetComponent<EnemyHealth>();
            if (health != null)
            {
                health.OnDamaged += HandleDamaged;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.OnDamaged -= HandleDamaged;
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }

            // Safety guard: ensure Time.timeScale is never frozen if a local fallback hit-stop was running
            if (hitStopRoutine != null)
            {
                StopCoroutine(hitStopRoutine);
                hitStopRoutine = null;
                if (Time.timeScale == 0f)
                {
                    Time.timeScale = 1f;
                }
            }
        }

        private Vector3 GetPopupAnchorPosition()
        {
            if (cachedBodyCollider != null && cachedBodyCollider.enabled)
            {
                return new Vector3(cachedBodyCollider.bounds.center.x, cachedBodyCollider.bounds.max.y + 0.08f, 0f);
            }
            if (spriteRenderer != null)
            {
                return new Vector3(spriteRenderer.bounds.center.x, spriteRenderer.bounds.max.y + 0.06f, 0f);
            }
            return transform.position + Vector3.up * 0.65f;
        }

        private void HandleDamaged(DamageInfo info, DamageResult result)
        {
            EnemyData data = health.Data;

            switch (result)
            {
                case DamageResult.Blocked:
                    TriggerFlash(new Color(0.6f, 0.8f, 1f), 0.08f);
                    AudioManager.Instance?.PlayEnemyShieldBlock();
                    DamageNumberPopup.Spawn(GetPopupAnchorPosition(), "BLOCK", new Color(0.55f, 0.85f, 1f, 1f), yOffset: 0f);
                    ApplyKnockback(info, data, strengthMultiplier: 0.45f, applyVerticalLift: false);
                    break;

                case DamageResult.ShieldBroken:
                    TriggerFlash(new Color(1f, 0.6f, 0.1f), 0.18f);
                    AudioManager.Instance?.PlayEnemyShieldBreak();
                    DamageNumberPopup.Spawn(GetPopupAnchorPosition(), "BREAK!", new Color(1f, 0.65f, 0.15f, 1f), emphasized: true, yOffset: 0f);
                    ApplyKnockback(info, data, strengthMultiplier: 1.15f, applyVerticalLift: true);
                    if (data != null && CameraFollow.Instance != null)
                    {
                        CameraFollow.Instance.Shake(data.shakeAmplitude * 1.5f, data.shakeSeconds * 1.5f);
                    }
                    break;

                case DamageResult.Hit:
                    AudioManager.Instance?.PlayMeleeHitImpact(info.isFinisher);
                    AudioManager.Instance?.PlayEnemyHurt();
                    DamageNumberPopup.Spawn(
                        GetPopupAnchorPosition(),
                        $"-{Mathf.Max(1, info.amount)}",
                        info.isFinisher ? new Color(1f, 0.85f, 0.2f, 1f) : Color.white,
                        emphasized: info.isFinisher,
                        yOffset: 0f);
                    // 1. White Hit Flash
                    float flashDur = data != null ? data.flashDuration : 0.10f;
                    TriggerFlash(Color.white, flashDur);

                    // 2. Directional Knockback with Resistance
                    ApplyKnockback(info, data);

                    // 3. Camera Shake
                    if (data != null && CameraFollow.Instance != null)
                    {
                        CameraFollow.Instance.Shake(data.shakeAmplitude, data.shakeSeconds);
                    }

                    // 4. Micro Hit-Stop
                    float hitStopSec = data != null ? (info.isFinisher ? data.hitStopFinisher : data.hitStop) : 0.05f;
                    TriggerHitStop(hitStopSec);
                    break;

                case DamageResult.Killed:
                    AudioManager.Instance?.PlayMeleeHitImpact(true);
                    AudioManager.Instance?.PlayEnemyDefeat();
                    DamageNumberPopup.Spawn(GetPopupAnchorPosition(), $"-{Mathf.Max(1, info.amount)}!", new Color(1f, 0.85f, 0.2f, 1f), emphasized: true, yOffset: 0f);
                    TriggerFlash(Color.white, data != null ? data.flashDuration * 1.5f : 0.15f);
                    ApplyKnockback(info, data);

                    if (data != null && CameraFollow.Instance != null)
                    {
                        CameraFollow.Instance.Shake(data.shakeKillAmplitude, data.shakeKillSeconds);
                    }

                    TriggerHitStop(data != null ? data.hitStopKill : 0.08f);
                    break;
            }
        }

        private void ApplyKnockback(in DamageInfo info, EnemyData data, float strengthMultiplier = 1f, bool applyVerticalLift = true)
        {
            // Never stall or rubber-band a boss mid-charge / mid-leap with knockback velocity overwrites
            if (cachedEnemyBase != null && cachedEnemyBase.IsBossActionActive) return;

            float resistance = data != null ? Mathf.Clamp01(data.knockbackResistance) : 0f;
            float baseKb = Mathf.Max(2.5f, Mathf.Abs(info.knockback));
            float kbStrength = baseKb * strengthMultiplier * (1f - resistance);

            float dirX;
            if (info.source != null && Mathf.Abs(transform.position.x - info.source.transform.position.x) > 0.06f)
            {
                dirX = Mathf.Sign(transform.position.x - info.source.transform.position.x);
            }
            else
            {
                dirX = Mathf.Abs(info.direction.x) > 0.01f ? Mathf.Sign(info.direction.x) : 1f;
            }

            float upForce = 0f;
            if (applyVerticalLift)
            {
                float baseUp = data != null ? data.knockbackUp : 2.0f;
                upForce = baseUp * (info.isFinisher ? 1.25f : 0.85f) * (1f - resistance);
            }

            Vector2 kbVel = new Vector2(dirX * kbStrength, upForce);
            RbCompat.SetVelocity(rb, kbVel);
        }

        private void TriggerFlash(Color flashColor, float duration)
        {
            if (spriteRenderer == null) return;

            if (SettingsManager.Instance != null && SettingsManager.Instance.ReducedFlashing)
            {
                // Photosensitivity mode: soften blinding white/strobe flashes into subtle tint
                if (flashColor == Color.white)
                {
                    flashColor = new Color(0.85f, 0.85f, 0.85f, 0.85f);
                }
                duration = Mathf.Min(duration, 0.06f);
            }

            if (flashRoutine != null) StopCoroutine(flashRoutine);
            flashRoutine = StartCoroutine(FlashRoutine(flashColor, duration));
        }

        private IEnumerator FlashRoutine(Color flashColor, float duration)
        {
            spriteRenderer.color = flashColor;
            yield return new WaitForSeconds(duration);
            if (spriteRenderer != null)
            {
                spriteRenderer.color = originalColor;
            }
            flashRoutine = null;
        }

        private void TriggerHitStop(float duration)
        {
            if (duration <= 0.001f) return;

            if (CameraFollow.Instance != null)
            {
                CameraFollow.Instance.HitStop(duration);
            }
            else
            {
                if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
                hitStopRoutine = StartCoroutine(FallbackHitStopRoutine(duration));
            }
        }

        private IEnumerator FallbackHitStopRoutine(float duration)
        {
            float prevScale = Time.timeScale > 0.01f ? Time.timeScale : 1f;
            Time.timeScale = 0f;

            yield return new WaitForSecondsRealtime(duration);

            Time.timeScale = prevScale;
            hitStopRoutine = null;
        }
    }
}
