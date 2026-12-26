using System.Collections.Generic;
using Bramblelume.Save;
using TMPro;
using UnityEngine;

namespace Bramblelume.UI
{
    /// <summary>
    /// Pooled world-space floating damage and heal text popups using the project's Hearth TMP pixel font.
    /// Controlled live by SettingsManager.ShowDamageText (toggleable in Settings and In-Game Settings).
    /// Zero per-frame allocations in Update (AGENTS.md Section 4).
    /// </summary>
    public class DamageNumberPopup : MonoBehaviour
    {
        private const int PoolSize = 16;
        private const float DefaultDuration = 0.65f;
        private const float RiseSpeed = 1.10f;

        private static DamageNumberPopup instance;

        private sealed class PopupEntry
        {
            public GameObject go;
            public Transform tr;
            public TextMeshPro tmp;
            public Color baseColor;
            public float elapsed;
            public float duration;
            public float baseScale;
            public bool active;
        }

        private readonly List<PopupEntry> pool = new List<PopupEntry>(PoolSize);
        private int nextIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        /// <summary>
        /// Spawns a floating damage/status number in world space if SettingsManager.ShowDamageText is enabled.
        /// </summary>
        public static void Spawn(Vector3 worldPos, string text, Color color, bool emphasized = false, float yOffset = 0.85f)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (SettingsManager.Instance != null && !SettingsManager.Instance.ShowDamageText) return;

            EnsureInstance();
            if (instance == null) return;

            instance.ShowInternal(worldPos, text, color, emphasized, yOffset);
        }

        /// <summary>
        /// Spawns an always-visible pickup or quest clarity popup (e.g. "+1 HEART", "+1 ENERGY", "TORCH FOUND!", "NEED KEY!").
        /// </summary>
        public static void SpawnPickupLabel(Vector3 worldPos, string text, Color color, bool emphasized = false)
        {
            if (string.IsNullOrEmpty(text)) return;

            EnsureInstance();
            if (instance == null) return;

            instance.ShowInternal(worldPos, text, color, emphasized);
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;

            GameObject host = new GameObject("_DamageNumberPool");
            instance = host.AddComponent<DamageNumberPopup>();
            instance.InitializePool();
        }

        private void InitializePool()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            int uiSortingLayer = SortingLayer.NameToID("UI");

            for (int i = 0; i < PoolSize; i++)
            {
                GameObject go = new GameObject($"DmgPopup_{i}");
                go.transform.SetParent(transform, false);

                TextMeshPro tmp = go.AddComponent<TextMeshPro>();
                if (font != null) tmp.font = font;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.fontStyle = FontStyles.Bold;
                tmp.fontSize = 3.4f;
                tmp.outlineWidth = 0.24f;
                tmp.outlineColor = new Color32(10, 12, 18, 255);
                tmp.sortingLayerID = uiSortingLayer;
                tmp.sortingOrder = 25;

                RectTransform rt = tmp.rectTransform;
                rt.sizeDelta = new Vector2(6.5f, 1.4f);

                go.SetActive(false);

                pool.Add(new PopupEntry
                {
                    go = go,
                    tr = go.transform,
                    tmp = tmp,
                    active = false
                });
            }
        }

        private void ShowInternal(Vector3 worldPos, string text, Color color, bool emphasized, float yOffset = 0.85f)
        {
            if (pool.Count == 0) InitializePool();

            PopupEntry entry = pool[nextIndex];
            nextIndex = (nextIndex + 1) % pool.Count;

            float jitterX = ((nextIndex % 5) - 2) * 0.10f;
            entry.tr.position = new Vector3(worldPos.x + jitterX, worldPos.y + yOffset, -0.5f);
            entry.baseScale = emphasized ? 1.25f : 1.0f;
            entry.tr.localScale = Vector3.one * (entry.baseScale * 1.2f);

            entry.baseColor = color;
            entry.tmp.text = text;
            entry.tmp.color = color;
            entry.elapsed = 0f;
            entry.duration = emphasized ? DefaultDuration + 0.15f : DefaultDuration;
            entry.active = true;
            entry.go.SetActive(true);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            for (int i = 0; i < pool.Count; i++)
            {
                PopupEntry entry = pool[i];
                if (!entry.active) continue;

                entry.elapsed += dt;
                float t = entry.elapsed / entry.duration;
                if (t >= 1f)
                {
                    entry.active = false;
                    entry.go.SetActive(false);
                    continue;
                }

                // Gentle rise that slows near peak
                Vector3 p = entry.tr.position;
                p.y += RiseSpeed * (1f - t * 0.65f) * dt;
                entry.tr.position = p;

                // Quick punch-in scale settling back to baseScale
                float scale = t < 0.18f
                    ? Mathf.Lerp(entry.baseScale * 1.3f, entry.baseScale, t / 0.18f)
                    : entry.baseScale;
                entry.tr.localScale = new Vector3(scale, scale, 1f);

                // Fade out over final 40%
                Color c = entry.baseColor;
                c.a = t > 0.6f ? Mathf.Clamp01(1f - ((t - 0.6f) / 0.4f)) : 1f;
                entry.tmp.color = c;
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
