using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    // Fit the description when it is short and scroll when it would cover the hero.
    public sealed class RpgPopupScroll : ScrollRect
    {
        public RectTransform safeArea;
        public float fixedHeight;

        public override int layoutPriority => 1;
        public override float preferredHeight => content == null || safeArea == null ? 0 :
            Mathf.Min(LayoutUtility.GetPreferredHeight(content), Mathf.Max(0, safeArea.rect.height * .47f - fixedHeight));
    }
}
