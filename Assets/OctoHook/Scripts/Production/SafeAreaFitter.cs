using UnityEngine;

namespace OctoHook.Production
{
    [RequireComponent(typeof(RectTransform))]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        RectTransform rect;
        Canvas canvas;
        Rect previousViewport;
        Rect previousSafeArea;

        void Awake()
        {
            rect = (RectTransform)transform;
            canvas = GetComponentInParent<Canvas>();
            Apply();
        }

        void LateUpdate() => Apply();

        void Apply()
        {
            Rect viewport = canvas != null ? canvas.pixelRect : default;
            if (viewport.width <= 0 || viewport.height <= 0)
                viewport = new Rect(0, 0, Mathf.Max(1, Screen.width), Mathf.Max(1, Screen.height));

            Rect area = Screen.safeArea;
            if (viewport == previousViewport && area == previousSafeArea)
                return;

            previousViewport = viewport;
            previousSafeArea = area;

            ApplyAnchors(rect, viewport, area);
        }

        internal static void ApplyAnchors(RectTransform rect, Rect viewport, Rect area)
        {
            // The Editor simulator can report an inset from a different display size than this canvas.
            if (area.width <= 0 || area.height <= 0 || area.xMin < viewport.xMin - 1f ||
                area.yMin < viewport.yMin - 1f || area.xMax > viewport.xMax + 1f ||
                area.yMax > viewport.yMax + 1f)
                area = viewport;

            rect.anchorMin = Normalize(area.min, viewport);
            rect.anchorMax = Normalize(area.max, viewport);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static Vector2 Normalize(Vector2 point, Rect viewport) => new Vector2(
            Mathf.Clamp01((point.x - viewport.xMin) / viewport.width),
            Mathf.Clamp01((point.y - viewport.yMin) / viewport.height));
    }
}
