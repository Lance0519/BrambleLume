using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Bramblelume.Enemies
{
    /// <summary>
    /// Pooled world-space floating AI intent indicators (! Alert, ? Searching, !! Heavy Telegraph)
    /// rendered above monsters using the project's Hearth pixel font.
    /// Zero per-frame heap allocations in Update (AGENTS.md Section 4).
    /// </summary>
    public class EnemyIntentIndicator : MonoBehaviour
    {
        public enum IntentType
        {
            Alert,
            Search,
            Telegraph,
            PhaseEnrage,
            Phase3Frenzy,
            BossExhausted,
            ShieldCounter
        }

        private const int PoolSize = 14;

        private static EnemyIntentIndicator instance;

        private static readonly Color AlertColor = new Color(1.00f, 0.62f, 0.12f, 1f);
        private static readonly Color SearchColor = new Color(1.00f, 0.90f, 0.32f, 1f);
        private static readonly Color TelegraphColor = new Color(1.00f, 0.24f, 0.20f, 1f);
        private static readonly Color EnrageColor = new Color(1.00f, 0.62f, 0.14f, 1f);
        private static readonly Color FrenzyColor = new Color(0.95f, 0.32f, 1.00f, 1f);
        private static readonly Color ExhaustedColor = new Color(0.55f, 0.92f, 1.00f, 1f);
        private static readonly Color CounterColor = new Color(0.84f, 0.45f, 1.00f, 1f);

        private sealed class IndicatorEntry
        {
            public GameObject go;
            public Transform tr;
            public TextMeshPro tmp;
            public Transform followTarget;
            public float heightOffset;
            public Color baseColor;
            public float elapsed;
            public float duration;
            public float baseScale;
            public bool active;
        }

        private readonly List<IndicatorEntry> pool = new List<IndicatorEntry>(PoolSize);
        private int nextIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        /// <summary>
        /// Displays a brief pooled intent icon above the given enemy transform.
        /// </summary>
        public static void Show(Transform enemyTransform, IntentType type, float heightOffset = 1.05f, float duration = 0.65f)
        {
            if (enemyTransform == null) return;

            EnsureInstance();
            if (instance == null) return;

            string glyph;
            Color color;
            float scale;

            switch (type)
            {
                case IntentType.Alert:
                    glyph = "!";
                    color = AlertColor;
                    scale = 1.05f;
                    break;
                case IntentType.Search:
                    glyph = "?";
                    color = SearchColor;
                    scale = 0.95f;
                    break;
                case IntentType.Telegraph:
                    glyph = "!!";
                    color = TelegraphColor;
                    scale = 1.15f;
                    break;
                case IntentType.PhaseEnrage:
                    glyph = "PHASE 2!";
                    color = EnrageColor;
                    scale = 1.25f;
                    break;
                case IntentType.Phase3Frenzy:
                    glyph = "PHASE 3!";
                    color = FrenzyColor;
                    scale = 1.35f;
                    break;
                case IntentType.BossExhausted:
                    glyph = "OPEN!";
                    color = ExhaustedColor;
                    scale = 1.10f;
                    break;
                case IntentType.ShieldCounter:
                    glyph = "BASH!";
                    color = CounterColor;
                    scale = 1.0f;
                    break;
                default:
                    glyph = "!";
                    color = AlertColor;
                    scale = 1.0f;
                    break;
            }

            instance.ShowInternal(enemyTransform, glyph, color, heightOffset, duration, scale);
        }

        private static void EnsureInstance()
        {
            if (instance != null) return;

            GameObject host = new GameObject("_EnemyIntentPool");
            instance = host.AddComponent<EnemyIntentIndicator>();
            instance.InitializePool();
        }

        private void InitializePool()
        {
            TMP_FontAsset font = TMP_Settings.defaultFontAsset;
            int uiSortingLayer = SortingLayer.NameToID("UI");

            for (int i = 0; i < PoolSize; i++)
            {
                GameObject go = new GameObject($"EnemyIntent_{i}");
                go.transform.SetParent(transform, false);

                TextMeshPro tmp = go.AddComponent<TextMeshPro>();
                if (font != null) tmp.font = font;
                tmp.alignment = TextAlignmentOptions.Center;
                tmp.textWrappingMode = TextWrappingModes.NoWrap;
                tmp.fontStyle = FontStyles.Bold;
                tmp.fontSize = 3.1f;
                tmp.outlineWidth = 0.26f;
                tmp.outlineColor = new Color32(10, 12, 18, 255);
                tmp.sortingLayerID = uiSortingLayer;
                tmp.sortingOrder = 24;

                RectTransform rt = tmp.rectTransform;
                rt.sizeDelta = new Vector2(5.5f, 1.5f);

                go.SetActive(false);

                pool.Add(new IndicatorEntry
                {
                    go = go,
                    tr = go.transform,
                    tmp = tmp,
                    active = false
                });
            }
        }

        private void ShowInternal(Transform target, string glyph, Color color, float heightOffset, float duration, float baseScale)
        {
            if (pool.Count == 0) InitializePool();

            // Reuse an existing active slot for the same enemy so indicators never stack on top of each other
            IndicatorEntry entry = null;
            for (int i = 0; i < pool.Count; i++)
            {
                if (pool[i].active && pool[i].followTarget == target)
                {
                    entry = pool[i];
                    break;
                }
            }

            if (entry == null)
            {
                entry = pool[nextIndex];
                nextIndex = (nextIndex + 1) % pool.Count;
            }

            entry.followTarget = target;
            entry.heightOffset = heightOffset;
            entry.baseColor = color;
            entry.baseScale = baseScale;
            entry.duration = Mathf.Max(0.2f, duration);
            entry.elapsed = 0f;
            entry.tmp.text = glyph;
            entry.tmp.color = color;
            entry.tr.position = target.position + new Vector3(0f, heightOffset, -0.4f);
            entry.tr.localScale = Vector3.one * (baseScale * 1.22f);
            entry.active = true;
            entry.go.SetActive(true);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            for (int i = 0; i < pool.Count; i++)
            {
                IndicatorEntry e = pool[i];
                if (!e.active) continue;

                e.elapsed += dt;
                if (e.elapsed >= e.duration || e.followTarget == null || !e.followTarget.gameObject.activeInHierarchy)
                {
                    e.active = false;
                    e.followTarget = null;
                    e.go.SetActive(false);
                    continue;
                }

                float t = e.elapsed / e.duration;
                float bobY = Mathf.Sin(t * Mathf.PI) * 0.08f;
                Vector3 pos = e.followTarget.position;
                e.tr.position = new Vector3(pos.x, pos.y + e.heightOffset + bobY, -0.4f);

                // Pop-in scale settles quickly, then gently fades out in last 30%
                float scalePop = t < 0.2f ? Mathf.Lerp(1.22f, 1.0f, t / 0.2f) : 1.0f;
                e.tr.localScale = Vector3.one * (e.baseScale * scalePop);

                Color c = e.baseColor;
                c.a = t > 0.7f ? Mathf.Lerp(e.baseColor.a, 0f, (t - 0.7f) / 0.3f) : e.baseColor.a;
                e.tmp.color = c;
            }
        }
    }
}
