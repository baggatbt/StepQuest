using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public sealed class RpgHeroDisplayLayout : LayoutElement
    {
        public RectTransform viewport;
        public float reserve, limit;

        public override float preferredHeight => viewport == null ? minHeight :
            Mathf.Clamp(viewport.rect.height - reserve, minHeight, limit);
    }
}
