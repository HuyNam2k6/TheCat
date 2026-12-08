using UnityEngine;

namespace Ottershi.UI
{
    /// <summary>
    /// Zero-GC SafeArea adapter for mobile notches and home indicators.
    /// Recomputes normalized anchors only when Screen.safeArea or screen dimensions change.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform m_RectTransform;
        private Rect m_LastSafeArea;
        private int m_LastScreenWidth;
        private int m_LastScreenHeight;

        private void Awake()
        {
            m_RectTransform = GetComponent<RectTransform>();
            ApplyIfChanged();
        }

        private void OnEnable()
        {
            if (m_RectTransform == null)
            {
                m_RectTransform = GetComponent<RectTransform>();
            }

            ApplyIfChanged();
        }

        private void Update()
        {
            ApplyIfChanged();
        }

        public void ApplyIfChanged()
        {
            int w = Screen.width;
            int h = Screen.height;
            if (w <= 0 || h <= 0 || m_RectTransform == null)
            {
                return;
            }

            Rect safe = Screen.safeArea;
            if (safe == m_LastSafeArea && w == m_LastScreenWidth && h == m_LastScreenHeight)
            {
                return;
            }

            m_LastSafeArea = safe;
            m_LastScreenWidth = w;
            m_LastScreenHeight = h;

            Vector2 anchorMin = safe.position;
            Vector2 anchorMax = safe.position + safe.size;
            anchorMin.x = Mathf.Clamp01(anchorMin.x / w);
            anchorMin.y = Mathf.Clamp01(anchorMin.y / h);
            anchorMax.x = Mathf.Clamp01(anchorMax.x / w);
            anchorMax.y = Mathf.Clamp01(anchorMax.y / h);

            m_RectTransform.anchorMin = anchorMin;
            m_RectTransform.anchorMax = anchorMax;
            m_RectTransform.offsetMin = Vector2.zero;
            m_RectTransform.offsetMax = Vector2.zero;
        }
    }
}
