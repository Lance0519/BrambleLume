using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Proximity trigger collider placed at each training station in HowToPlay.unity.
    /// Informs HowToPlayController of the player's current training step.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class StationTrigger : MonoBehaviour
    {
        [Tooltip("Station index (0 = Movement, 1 = Attack Combo, 2 = Block & Parry, 3 = Roll Evasion, 4 = Lantern Goal).")]
        [SerializeField] private int stationIndex = 0;

        public int StationIndex => stationIndex;

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.CompareTag("Player") || other.transform.root.CompareTag("Player"))
            {
                if (HowToPlayController.Instance != null)
                {
                    HowToPlayController.Instance.EnterStation(stationIndex);
                }
            }
        }
    }
}
