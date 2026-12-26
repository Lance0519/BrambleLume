using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Bramblelume.Core
{
    /// <summary>
    /// Configures the Physics2D layer collision matrix to eliminate physical body pushing
    /// between Player and Enemies, and between Enemies themselves, while maintaining
    /// solid ground/platform footing and trigger-based combat/pickup detection.
    /// </summary>
    public static class BramblelumePhysicsSettings
    {
#if UNITY_EDITOR
        [InitializeOnLoadMethod]
        private static void InitEditorPhysics()
        {
            ApplyPhysics2DCollisionMatrix();
        }

        [MenuItem("Tools/Bramblelume/Apply No-Pushing Physics Collision Matrix", false, 15)]
        public static void ApplyAndSaveEditorPhysics()
        {
            ApplyPhysics2DCollisionMatrix();
            Debug.Log("[Physics] Applied No-Pushing Physics Collision Matrix. Player and Enemies will no longer push each other!");
        }
#endif

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        public static void ApplyPhysics2DCollisionMatrix()
        {
            int defaultLayer = 0;
            int groundLayer = LayerMask.NameToLayer("Ground");
            int platformLayer = LayerMask.NameToLayer("Platform");
            int playerLayer = LayerMask.NameToLayer("Player");
            int enemyLayer = LayerMask.NameToLayer("Enemy");
            int hazardLayer = LayerMask.NameToLayer("Hazard");
            int pickupLayer = LayerMask.NameToLayer("Pickup");
            int triggerLayer = LayerMask.NameToLayer("Trigger");
            int playerAttackLayer = LayerMask.NameToLayer("PlayerAttack");
            int enemyAttackLayer = LayerMask.NameToLayer("EnemyAttack");

            if (groundLayer == -1) groundLayer = 8;
            if (platformLayer == -1) platformLayer = 9;
            if (playerLayer == -1) playerLayer = 10;
            if (enemyLayer == -1) enemyLayer = 11;
            if (hazardLayer == -1) hazardLayer = 12;
            if (pickupLayer == -1) pickupLayer = 13;
            if (triggerLayer == -1) triggerLayer = 14;
            if (playerAttackLayer == -1) playerAttackLayer = 15;
            if (enemyAttackLayer == -1) enemyAttackLayer = 16;

            // =========================================================
            // 1. ELIMINATE ALL PHYSICAL BODY PUSHING BETWEEN CHARACTERS
            // =========================================================
            // Player never pushes Enemy, Enemy never pushes Player (enables rolling through enemies)
            Physics2D.IgnoreLayerCollision(playerLayer, enemyLayer, true);

            // Enemies never push each other (no crowding or pushing each other off ledges)
            Physics2D.IgnoreLayerCollision(enemyLayer, enemyLayer, true);

            // Player never pushes other Player bodies
            Physics2D.IgnoreLayerCollision(playerLayer, playerLayer, true);

            // =========================================================
            // 2. SOLID GROUND & PLATFORMS (MUST COLLIDE SO BODIES STAND)
            // =========================================================
            Physics2D.IgnoreLayerCollision(groundLayer, playerLayer, false);
            Physics2D.IgnoreLayerCollision(groundLayer, enemyLayer, false);
            Physics2D.IgnoreLayerCollision(platformLayer, playerLayer, false);
            Physics2D.IgnoreLayerCollision(platformLayer, enemyLayer, false);

            // Default layer (scenery/terrain fallback)
            Physics2D.IgnoreLayerCollision(defaultLayer, playerLayer, false);
            Physics2D.IgnoreLayerCollision(defaultLayer, enemyLayer, false);

            // =========================================================
            // 3. COMBAT HITBOXES & HURTBOXES (TRIGGERS)
            // =========================================================
            // PlayerAttack (sword) delivers damage to Enemy Hurtbox
            Physics2D.IgnoreLayerCollision(playerAttackLayer, enemyLayer, false);
            Physics2D.IgnoreLayerCollision(playerAttackLayer, defaultLayer, false);
            Physics2D.IgnoreLayerCollision(playerAttackLayer, playerLayer, true);

            // EnemyAttack (strikes & contact damage) delivers damage to Player Hurtbox
            Physics2D.IgnoreLayerCollision(enemyAttackLayer, playerLayer, false);
            Physics2D.IgnoreLayerCollision(enemyAttackLayer, defaultLayer, false);
            Physics2D.IgnoreLayerCollision(enemyAttackLayer, enemyLayer, true);

            // Attacks do not push or collide with each other or terrain
            Physics2D.IgnoreLayerCollision(playerAttackLayer, enemyAttackLayer, true);
            Physics2D.IgnoreLayerCollision(playerAttackLayer, playerAttackLayer, true);
            Physics2D.IgnoreLayerCollision(enemyAttackLayer, enemyAttackLayer, true);
            Physics2D.IgnoreLayerCollision(playerAttackLayer, groundLayer, true);
            Physics2D.IgnoreLayerCollision(enemyAttackLayer, groundLayer, true);
            Physics2D.IgnoreLayerCollision(playerAttackLayer, platformLayer, true);
            Physics2D.IgnoreLayerCollision(enemyAttackLayer, platformLayer, true);

            // =========================================================
            // 4. LEVEL TRIGGERS (PICKUPS, HAZARDS, CHECKPOINTS)
            // =========================================================
            // Player interacts with pickups, hazards, and triggers
            Physics2D.IgnoreLayerCollision(playerLayer, pickupLayer, false);
            Physics2D.IgnoreLayerCollision(playerLayer, hazardLayer, false);
            Physics2D.IgnoreLayerCollision(playerLayer, triggerLayer, false);

            // Universal Default layer fallback interactions (guarantees triggers work even if unassigned)
            Physics2D.IgnoreLayerCollision(defaultLayer, defaultLayer, false);
            Physics2D.IgnoreLayerCollision(defaultLayer, pickupLayer, false);
            Physics2D.IgnoreLayerCollision(defaultLayer, hazardLayer, false);
            Physics2D.IgnoreLayerCollision(defaultLayer, triggerLayer, false);
            Physics2D.IgnoreLayerCollision(playerLayer, defaultLayer, false);

            // Enemies do NOT interact with pickups, hazards, or triggers
            Physics2D.IgnoreLayerCollision(enemyLayer, pickupLayer, true);
            Physics2D.IgnoreLayerCollision(enemyLayer, hazardLayer, true);
            Physics2D.IgnoreLayerCollision(enemyLayer, triggerLayer, true);
        }
    }
}
