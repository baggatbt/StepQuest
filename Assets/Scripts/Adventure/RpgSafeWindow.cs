using UnityEngine;

namespace StepQuest.Adventure
{
    // Keep controls in the device safe area and let the header background reach the screen edge.
    public sealed class RpgSafeWindow : MonoBehaviour
    {
        Rect previousSafe;
        Vector2 previousSize;
        Vector2 minimum = Vector2.zero, maximum = Vector2.one;
        RectTransform headerBackdrop;

        public void SetBounds(Vector2 min, Vector2 max, RectTransform backdrop = null)
        {
            minimum = min;
            maximum = max;
            headerBackdrop = backdrop;
            Fit(Screen.safeArea);
        }
        void OnEnable() => Fit(Screen.safeArea);
        void LateUpdate()
        {
            var parent = transform.parent as RectTransform;
            if (parent != null && (previousSafe != Screen.safeArea || previousSize != parent.rect.size)) Fit(Screen.safeArea);
        }
        void Fit(Rect safe)
        {
            var rect = transform as RectTransform;
            var parent = transform.parent as RectTransform;
            var canvas = GetComponentInParent<Canvas>();
            if (parent == null || canvas == null || parent.rect.width <= 0 || parent.rect.height <= 0) return;
            var camera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.min, camera, out var min) ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, safe.max, camera, out var max)) return;
            min = (min - parent.rect.min) / parent.rect.size;
            max = (max - parent.rect.min) / parent.rect.size;
            rect.anchorMin = Vector2.Max(minimum, min + Vector2.one * .012f);
            rect.anchorMax = Vector2.Min(maximum, max - new Vector2(.012f, 0));
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            if (headerBackdrop != null)
            {
                headerBackdrop.anchorMin = new Vector2(0, rect.anchorMax.y);
                headerBackdrop.anchorMax = Vector2.one;
                headerBackdrop.offsetMin = new Vector2(0, -2);
                headerBackdrop.offsetMax = Vector2.zero;
            }
            previousSafe = safe; previousSize = parent.rect.size;
        }
    }
}
