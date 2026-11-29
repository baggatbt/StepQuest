using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    // Adventure windows share the home Canvas and retain existing gameplay bindings.
    public partial class AdventureScreen : MonoBehaviour
    {
        [SerializeField] AdventureDialogue dialogue;
        [SerializeField] ScrollRect travelMap;
        [SerializeField] GameObject locationRoot;
        [SerializeField] GameObject locationSelect;
        [SerializeField] GameObject townView;
        [SerializeField] Button mayorButton;
        [SerializeField] Button townNode;
        [SerializeField] Button forestNode;
        [SerializeField] GameObject nodePanelTemplate;
        [SerializeField] Button buttonTemplate;
        static AdventureScreen current;
        GameObject modal;
        Transform content;
        Transform actionFooter;
        RectTransform panelHeader, panelViewport;
        RpgUi ui;
        float UiScale => Mathf.Max(1f, ((RectTransform)transform).rect.width / 480f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRuntime() => current = null;
        IEnumerator Start()
        {
            current = this;
            yield return null;
            if (townView == null || townHub == null)
            { Debug.LogError("Bramble Village needs its view and hub definition assigned.", this); yield break; }
            ui = new RpgUi(UiScale);
            InitializeTownHub();
            OpenTown();
            if (OverworldVisit.TryTake(out var visit)) OpenAdventureMap(visit: visit);
            else ShowFirstVisitGuide();
        }
        void OnDestroy()
        {
            SaveMapPosition();
            ReleaseMapIcons();
            PlayerData.OnStepBalanceChanged -= RefreshStepDisplays;
            PlayerData.OnGoldBalanceChanged -= RefreshGoldBalance;
            if (current == this) current = null;
            ui?.Dispose();
        }
        public static bool OwnsQuestNode(Node node)
        {
            return current != null && current.forestNode != null && node.gameObject == current.forestNode.gameObject
                && AdventureProgress.State != StoryQuestState.Complete;
        }
        public static bool OpenTravelMap()
        {
            if (current == null || current.townHub == null) return false;
            current.ShowAdventureMap();
            return true;
        }
        void OpenTown()
        {
            Close();
            if (travelMap != null) travelMap.gameObject.SetActive(false);
            townView.SetActive(true);
            CloseTownOverlays();
        }
        public void OpenMayor()
        {
            ShowNode(EntryNode());
        }
        void OpenForest()
        {
            OpenPanel(); Label("Forest Road", 32);
            Art(dialogue.forestBackdrop, 130);
            Label(dialogue.questTitle, 26);
            if (AdventureProgress.State == StoryQuestState.Accepted)
            {
                Label("Investigate the missing road signs with your party.", 25);
                MakeButton(content, "Investigate", () =>
                {
                    string error;
                    if (!AdventureProgress.Launch(dialogue, out error)) Label(error, 24);
                });
            }
            else Label(AdventureProgress.State == StoryQuestState.Won ? "The road is clear. Return to the mayor in town." : "Ask Mayor Bramble in town about the missing road signs.", 25);
            MakeButton(content, "Back", Close);
        }
        string EntryNode()
        {
            switch (AdventureProgress.State)
            {
                case StoryQuestState.Accepted: return dialogue.activeNode;
                case StoryQuestState.Won: return dialogue.victoryNode;
                case StoryQuestState.Complete: return dialogue.completeNode;
                default: return dialogue.offerNode;
            }
        }
        void ShowNode(string id)
        {
            var node = dialogue.Find(id);
            if (node == null) { Debug.LogError("Missing dialogue node: " + id); return; }
            OpenPanel(); Art(dialogue.npcPortrait, 110); Label(node.speaker, 30); Label(node.text, 26);
            foreach (var reply in node.replies)
            {
                var choice = reply;
                MakeButton(content, choice.text, () =>
                {
                    if (choice.action == DialogueAction.AcceptQuest) AdventureProgress.Accept();
                    if (choice.action == DialogueAction.ClaimReward && !AdventureProgress.Claim(dialogue.copperReward))
                    { Label("Reward is not available yet.", 24); return; }
                    if (string.IsNullOrEmpty(choice.nextNode)) Close(); else ShowNode(choice.nextNode);
                });
            }
            MakeButton(content, "Close", Close);
        }
        void OpenPanel(float footerHeight = 0)
        {
            Close();
            ui.Scale = UiScale;
            footerHeight = Mathf.Max(56, footerHeight);
            // Block taps through the window while retaining the existing home Canvas.
            modal = Image("Adventure overlay", transform, null).gameObject;
            var veil = ui.Theme.ink;
            veil.a = .90f;
            modal.GetComponent<Image>().color = veil;
            modal.transform.SetAsLastSibling();
            var headerBackdrop = ui.HeaderBackdrop(modal.transform);
            var window = ui.Panel(modal.transform, "RPG window");
            ui.ApplyFrame(window, ui.Surface);
            window.gameObject.AddComponent<RpgSafeWindow>().SetBounds(new Vector2(.025f, .035f), new Vector2(.975f, 1), headerBackdrop);
            var lining = ui.Panel(window.transform, "Window lining", true);
            lining.raycastTarget = false;
            lining.rectTransform.offsetMin = Vector2.one * 9 * UiScale;
            lining.rectTransform.offsetMax = -lining.rectTransform.offsetMin;
            var viewport = Rect("Viewport", window.transform);
            panelViewport = viewport;
            viewport.offsetMin = new Vector2(15, 16 + footerHeight) * UiScale;
            viewport.offsetMax = new Vector2(-15, -14) * UiScale;
            viewport.gameObject.AddComponent<RectMask2D>();
            var hit = viewport.gameObject.AddComponent<Image>(); hit.color = Color.clear;
            var scroll = viewport.gameObject.AddComponent<ScrollRect>(); scroll.viewport = viewport; scroll.horizontal = false; scroll.movementType = ScrollRect.MovementType.Clamped;
            var body = Rect("Content", viewport); body.anchorMin = new Vector2(0, 1); body.anchorMax = Vector2.one; body.pivot = new Vector2(.5f, 1); body.sizeDelta = Vector2.zero;
            ui.Stack(body, 5, ui.Theme.spacing);
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = body; content = body;
            var footer = Rect("Fixed actions", window.transform);
            footer.anchorMax = new Vector2(1, 0);
            footer.offsetMin = new Vector2(15, 12) * UiScale;
            footer.offsetMax = new Vector2(-15, 12 + footerHeight) * UiScale;
            ui.Stack(footer, 0, 6); actionFooter = footer;
            panelHeader = Rect("Panel heading", window.transform);
            panelHeader.anchorMin = new Vector2(0, 1);
            panelHeader.offsetMin = new Vector2(20, -66) * UiScale;
            panelHeader.offsetMax = new Vector2(-20, -8) * UiScale;
        }
        void Close()
        {
            CloseOverworld();
            ResetIdleDisplay();
            ResetTrainingDisplay();
            ResetCreatureDisplay();
            ResetWalkingDisplay();
            skillPopup = null;
            heroStepBalance = heroGoldBalance = null;
            panelHeader = panelViewport = null;
            actionFooter = null;
            if (modal != null) { modal.SetActive(false); Destroy(modal); modal = null; }
            RefreshTownBalance();
        }
        void Art(Sprite sprite, float height, bool fillWidth = false)
        {
            var frame = ui.Panel(content, "Artwork", true); frame.raycastTarget = false;
            ui.Height(frame, height);
            if (fillWidth && sprite != null)
            {
                var aspect = frame.gameObject.AddComponent<RpgArtworkLayout>();
                aspect.aspect = sprite.rect.width / sprite.rect.height;
                aspect.padding = 16 * UiScale;
            }
            var image = Image("Portrait", frame.transform, sprite); image.preserveAspect = true; image.raycastTarget = false;
            if (sprite == null)
            {
                image.enabled = false;
                var unknown = ui.Text(frame.transform, "?", 30, ui.Theme.gold);
                unknown.alignment = TextAlignmentOptions.Center;
            }
            image.rectTransform.offsetMin = Vector2.one * 8 * UiScale;
            image.rectTransform.offsetMax = Vector2.one * -8 * UiScale;
        }
        TMP_Text Label(string value, float size)
        {
            if (size >= 30 && panelHeader != null && panelHeader.childCount == 0)
            {
                var plate = ui.Panel(panelHeader, "Title plate");
                ui.ApplyFrame(plate, ui.GildedPanel);
                plate.raycastTarget = false;
                var heading = ui.Text(panelHeader, value, ui.Theme.titleSize);
                heading.alignment = TextAlignmentOptions.Center;
                heading.margin = new Vector4(14, 4, 14, 4) * UiScale;
                heading.enableAutoSizing = true;
                heading.fontSizeMin = 22 * UiScale;
                heading.fontSizeMax = ui.Theme.titleSize * UiScale;
                heading.textWrappingMode = TextWrappingModes.NoWrap;
                heading.overflowMode = TextOverflowModes.Ellipsis;
                panelViewport.offsetMax = new Vector2(-15, -70) * UiScale;
                return heading;
            }
            var textSize = size >= 28 ? ui.Theme.headingSize : Mathf.Clamp(size, ui.Theme.secondarySize, ui.Theme.bodySize);
            var t = ui.Body(content, value, textSize, size >= 28 ? ui.Theme.light : ui.Theme.muted);
            t.gameObject.AddComponent<LayoutElement>().minHeight = (textSize + 6) * UiScale;
            return t;
        }
        Button MakeButton(Transform parent, string title, UnityEngine.Events.UnityAction action)
        {
            bool back = title.StartsWith("Back") || title == "Close";
            if (back && parent == content && actionFooter != null) parent = actionFooter;
            return ui.Button(parent, title, action, back ? RpgButtonKind.Navigation : RpgButtonKind.Secondary);
        }
        void GoldLine(long balance, int? cost = null)
        {
            string amount = balance.ToString("N0") + (cost.HasValue ? " / " + cost.Value.ToString("N0") : "");
            var value = ui.IconValue(content, "Gold", ui.Theme.copperIcon, amount, 24,
                cost.HasValue && balance < cost.Value ? ui.Theme.warning : ui.Theme.light);
            ui.Height((RectTransform)value.transform.parent, 36);
        }
        static Image Image(string name, Transform parent, Sprite sprite)
        { var rect = Rect(name, parent); var image = rect.gameObject.AddComponent<Image>(); image.sprite = sprite; return image; }
        static RectTransform Rect(string name, Transform parent)
        { return RpgUi.Rect(name, parent); }
        static void Place(RectTransform r, Vector2 min, Vector2 max)
        { r.anchorMin = min; r.anchorMax = max; r.offsetMin = r.offsetMax = Vector2.zero; r.localScale = Vector3.one; }
    }
}
