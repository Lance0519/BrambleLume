using Bramblelume.Core;
using Bramblelume.Level;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Handles item drops (Coins, Apples, Gems) upon enemy defeat (Concept 2.5 & 2.6).
    /// Subscribes to EnemyHealth.OnDied and spawns pickups with physical fanning arc.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class EnemyDrops : MonoBehaviour
    {
        [Header("Drop Prefabs (Assets/Game/Prefabs/Pickups)")]
        [SerializeField] private GameObject coinPrefab;
        [SerializeField] private GameObject applePrefab;
        [SerializeField] private GameObject gemPrefab;
        [SerializeField] private GameObject torchPrefab;

        private EnemyHealth health;
        private EnemyBase enemyBase;
        private bool hasDropped = false;

        private void Awake()
        {
            health = GetComponent<EnemyHealth>();
            enemyBase = GetComponent<EnemyBase>();
            LoadDefaultPrefabsIfNull();
        }

        private void OnEnable()
        {
            if (health == null) health = GetComponent<EnemyHealth>();
            if (health != null)
            {
                health.OnDied += HandleDied;
            }
            hasDropped = false;
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.OnDied -= HandleDied;
            }
        }

        private void LoadDefaultPrefabsIfNull()
        {
#if UNITY_EDITOR
            if (coinPrefab == null)
                coinPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Coin.prefab");
            if (applePrefab == null)
                applePrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Apple.prefab");
            if (gemPrefab == null)
                gemPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Gem.prefab");
            if (torchPrefab == null)
                torchPrefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/Pickups/Torch.prefab");
#endif
            if (torchPrefab == null)
            {
                torchPrefab = Resources.Load<GameObject>("Pickups/Torch");
            }
        }

        public void SetPrefabs(GameObject coin, GameObject apple, GameObject gem)
        {
            coinPrefab = coin;
            applePrefab = apple;
            gemPrefab = gem;
        }

        private void HandleDied(DamageInfo info)
        {
            if (hasDropped) return;
            hasDropped = true;

            EnemyData data = health != null ? health.Data : null;
            Vector3 spawnOrigin = transform.position + new Vector3(0f, 0.4f, 0f);

            // 1. Coins Drop (Range from coinDrop.x to coinDrop.y)
            int numCoins = 1;
            if (data != null && data.coinDrop.y >= data.coinDrop.x)
            {
                numCoins = Random.Range(data.coinDrop.x, data.coinDrop.y + 1);
            }

            if (coinPrefab != null)
            {
                for (int i = 0; i < numCoins; i++)
                {
                    float angle = (i - (numCoins - 1) * 0.5f) * 0.35f;
                    Vector3 offset = new Vector3(Mathf.Sin(angle) * 0.5f, Mathf.Cos(angle) * 0.3f, 0f);
                    Instantiate(coinPrefab, spawnOrigin + offset, Quaternion.identity);
                }
            }

            // 2. Healing Apple Roll
            float appleChance = data != null ? data.appleChance : 0.1f;
            if (applePrefab != null && Random.value <= appleChance)
            {
                Vector3 appleOffset = new Vector3(Random.Range(-0.4f, 0.4f), 0.5f, 0f);
                Instantiate(applePrefab, spawnOrigin + appleOffset, Quaternion.identity);
            }

            // 3. Gem Drop (Bosses / Skeleton Warden)
            bool isBoss = data != null && (data.isBoss || data.displayName.Contains("Warden"));
            if (isBoss && gemPrefab != null)
            {
                Vector3 gemOffset = new Vector3(0f, 0.75f, 0f);
                GameObject gemObj = Instantiate(gemPrefab, spawnOrigin + gemOffset, Quaternion.identity);
                Pickup gemPickup = gemObj.GetComponent<Pickup>();
                // Gem 3 default for boss defeat
            }

            // 4. Lantern Quest Torch Roll (escalating chance -> 100% guaranteed on final remaining enemy)
            if (StageManager.Instance != null)
            {
                if (enemyBase == null) enemyBase = GetComponent<EnemyBase>();
                Vector3 safeFallback = enemyBase != null ? enemyBase.SpawnPosition : transform.position;
                if (StageManager.Instance.TryRollTorchDrop(health, transform.position, safeFallback, out Vector3 dropPos))
                {
                    StageManager.Instance.SpawnTorchPickup(dropPos, torchPrefab);
                }
            }
        }
    }
}
