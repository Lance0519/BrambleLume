using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Bramblelume.Audio
{
    /// <summary>
    /// Lightweight relay attached to UI Buttons/Toggles so clicks trigger crisp audio feedback
    /// even when menu routers rebind onClick listeners dynamically (zero per-frame allocations).
    /// </summary>
    public class UIButtonAudioRelay : MonoBehaviour, IPointerClickHandler
    {
        private Selectable selectable;

        private void Awake()
        {
            selectable = GetComponent<Selectable>();
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (selectable != null && !selectable.IsInteractable()) return;

            Bramblelume.Save.SettingsManager.TriggerHaptic(Bramblelume.Save.HapticType.Selection);

            if (AudioManager.Instance == null) return;
            AudioManager.Instance.PlayButtonFeedback(gameObject.name);
        }
    }
}
