using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Attached to the Visual child GameObject that contains the creature's Animator.
    /// Receives Unity AnimationEvents from attack animation clips and forwards them
    /// directly to the root EnemyBase component to synchronize attack hitboxes and damage.
    /// </summary>
    public class EnemyAnimationEvents : MonoBehaviour
    {
        private EnemyBase enemy;

        private void Awake()
        {
            enemy = GetComponentInParent<EnemyBase>();
        }

        /// <summary>
        /// Animation Event called on the active strike frame (e.g. jaws bite, claws slash).
        /// Enables the AttackHitbox to deliver damage to the player.
        /// </summary>
        public void AnimEvent_EnableHitbox()
        {
            if (enemy == null) enemy = GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                enemy.AnimEvent_EnableHitbox();
            }
        }

        /// <summary>
        /// Animation Event called on the recovery frame to safely disable the AttackHitbox.
        /// </summary>
        public void AnimEvent_DisableHitbox()
        {
            if (enemy == null) enemy = GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                enemy.AnimEvent_DisableHitbox();
            }
        }

        /// <summary>
        /// Optional Animation Event for triggering a forward physical impulse on strike.
        /// </summary>
        public void AnimEvent_AttackLunge()
        {
            if (enemy == null) enemy = GetComponentInParent<EnemyBase>();
            if (enemy != null)
            {
                enemy.AnimEvent_AttackLunge();
            }
        }
    }
}
