using UnityEngine;

namespace StepQuest.Adventure
{
    public sealed class RpgVillageSign : MonoBehaviour
    {
        RectTransform viewport, plaque;
        float preferredWidth;

        public void PlaceWithin(RectTransform artworkViewport, RectTransform sign, float readableWidth)
        {
            viewport = artworkViewport;
            plaque = sign;
            preferredWidth = readableWidth;
            Fit();
        }

        void OnRectTransformDimensionsChange() => Fit();

        void Fit()
        {
            if (viewport == null || plaque == null || viewport.rect.width <= 0) return;
            var target = (RectTransform)transform;
            float left = target.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min)).x;
            float right = target.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max)).x;
            float width = Mathf.Min(Mathf.Max(preferredWidth, target.rect.width * .78f), right - left);
            float halfWidth = width * .5f;
            float center = Mathf.Clamp(target.rect.center.x, left + halfWidth, right - halfWidth);
            plaque.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
            var position = plaque.anchoredPosition;
            position.x = center - target.rect.center.x;
            plaque.anchoredPosition = position;
        }
    }
}
