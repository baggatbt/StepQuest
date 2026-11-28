using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        RectTransform townArtwork;
        const string VillageGuildLabel = "Guild Hall", VillageTrainingLabel = "Training";

        void BuildAdventureTown()
        {
            if (townView == null) return;
            var canvas = townView.GetComponentInParent<Canvas>();
            if (canvas != null) canvas.pixelPerfect = true;
            var scenery = Rect("Bramble village scenery", townView.transform);
            // Move the village service buttons above the retained prototype controls.
            scenery.SetAsLastSibling();
            var safe = Rect("Village safe area", scenery);
            safe.gameObject.AddComponent<RpgSafeWindow>().SetBounds(Vector2.zero, Vector2.one);
            scenery.gameObject.AddComponent<RectMask2D>();
            const float headerHeight = 88, navigationHeight = 66;
            var viewport = Rect("Village viewport", safe);
            viewport.offsetMin = new Vector2(0, navigationHeight) * UiScale;
            viewport.offsetMax = new Vector2(0, -headerHeight) * UiScale;
            viewport.gameObject.AddComponent<RectMask2D>();
            var backdrop = Image("Village panorama", viewport, Resources.Load<Sprite>("Adventure/BrambleVillagePixel"));
            townArtwork = backdrop.rectTransform;
            townArtwork.pivot = new Vector2(.5f, .60f);
            backdrop.raycastTarget = true;
            if (backdrop.sprite != null)
            {
                var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = backdrop.sprite.rect.width / backdrop.sprite.rect.height;
            }
            else backdrop.color = ui.Theme.window;
            var surround = Image("Village surround", scenery, null);
            surround.color = ui.Theme.inset;
            surround.transform.SetAsFirstSibling();
            var header = ui.Panel(safe, "Village heading");
            ui.ApplyFrame(header, ui.GildedPanel);
            header.raycastTarget = false;
            PinTop(header.rectTransform, headerHeight);
            var title = Text(header.transform, "Bramble Village", 34);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            Place(title.rectTransform, new Vector2(.045f, .51f), new Vector2(.70f, .95f));
            stepBalance = VillageResource("Step bank", ui.Steps, .032f, .355f, ui.Theme.light);
            goldBalance = VillageResource("Gold", ui.Theme.copperIcon, .369f, .698f, ui.Theme.gold);
            var walking = ui.Button(header.transform, "Walking", ShowWalkGuide, RpgButtonKind.Secondary);
            Place((RectTransform)walking.transform, new Vector2(.72f, .105f), new Vector2(.972f, .895f));

            // Artwork-space coordinates keep signs attached to the same roofs
            // when the portrait viewport crops the illustration differently.
            guildSign = TownBuilding(guildBuilding, VillageGuildLabel, new Vector2(.075f, .669f), new Vector2(.525f, .922f), .45f);
            TownBuilding(equipmentBuilding, "Blacksmith", new Vector2(.55f, .466f), new Vector2(.96f, .634f), .73f);
            TownBuilding(heroesBuilding, "Heroes", new Vector2(.048f, .31f), new Vector2(.502f, .525f), .79f);
            if (trainingBuilding != null && townHub.training != null)
            {
                trainingBuilding.gameObject.SetActive(true);
                trainingSign = TownBuilding(trainingBuilding, VillageTrainingLabel, new Vector2(.548f, .241f), new Vector2(.96f, .417f), .82f);
            }
            if (creatureBuilding != null && CreatureProgress.Catalog != null)
            {
                creatureBuilding.gameObject.SetActive(true);
                TownBuilding(creatureBuilding, "Lodge", new Vector2(.61f, .662f), new Vector2(.95f, .83f), .66f);
            }

            if (villageGateButton != null) villageGateButton.gameObject.SetActive(false);
            var border = ui.Panel(viewport, "Village illustration border");
            ui.ApplyFrame(border, ui.PictureRim);
            border.raycastTarget = false;
            var navigation = ui.Panel(safe, "Village navigation");
            ui.ApplyFrame(navigation, ui.Parchment);
            PinBottom(navigation.rectTransform, 0, navigationHeight);
            AddDestination(0, "Explore", ShowAdventureMap);
            AddDestination(1, "Dungeons", ShowMapDungeon);
            AddDestination(2, "Heroes", ShowRoster);
            AddDestination(3, "Bag", OpenBag);

            TMP_Text VillageResource(string name, Sprite icon, float left, float right, Color color)
            {
                var frame = ui.Panel(header.transform, name + " frame");
                ui.ApplyFrame(frame, ui.GildedPanel);
                frame.raycastTarget = false;
                Place(frame.rectTransform, new Vector2(left, .06f), new Vector2(right, .54f));
                var value = ui.IconValue(frame.transform, name, icon, "", 23, color);
                var counter = (RectTransform)value.transform.parent;
                counter.offsetMin = new Vector2(8 * UiScale, 0);
                counter.offsetMax = new Vector2(-6 * UiScale, 0);
                return value;
            }

            void AddDestination(int index, string name, UnityEngine.Events.UnityAction action)
            {
                var button = ui.Button(navigation.transform, name, action, index == 0 ? RpgButtonKind.Primary : RpgButtonKind.Navigation);
                float x = .013f + index * .244f;
                Place((RectTransform)button.transform, new Vector2(x, .05f), new Vector2(x + .242f, .95f));
                var label = button.GetComponentInChildren<TMP_Text>();
                label.margin = new Vector4(4, 3, 4, 3) * UiScale;
            }
        }

        TMP_Text TownBuilding(Button button, string title, Vector2 min, Vector2 max, float ribbonHeight)
        {
            if (button == null || button.image == null) return null;
            foreach (var oldLabel in button.GetComponentsInChildren<TMP_Text>(true)) oldLabel.gameObject.SetActive(false);
            var rect = button.GetComponent<RectTransform>();
            rect.SetParent(townArtwork, false); Place(rect, min, max); rect.SetAsLastSibling();
            button.image.sprite = null; button.image.color = Color.clear; button.image.raycastTarget = true;
            var plaque = ui.Panel(rect, "Building title - " + title);
            ui.ApplyFrame(plaque, ui.VillageRibbon);
            Place(plaque.rectTransform, new Vector2(.045f, ribbonHeight), new Vector2(.955f, ribbonHeight));
            plaque.rectTransform.sizeDelta = new Vector2(0, Mathf.Round(35 * UiScale));
            var pin = Image("Building pin", plaque.transform, ui.VillagePin);
            pin.raycastTarget = false;
            pin.rectTransform.anchorMin = pin.rectTransform.anchorMax = new Vector2(.5f, .13f);
            pin.rectTransform.pivot = new Vector2(.5f, 1);
            pin.rectTransform.anchoredPosition = Vector2.zero;
            pin.rectTransform.sizeDelta = new Vector2(12, 8) * UiScale;
            var label = Text(plaque.transform, title, 34);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 22 * UiScale;
            label.fontSizeMax = 34 * UiScale;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.rectTransform.offsetMin = new Vector2(15, 5) * UiScale;
            label.rectTransform.offsetMax = new Vector2(-15, -2) * UiScale;
            button.targetGraphic = plaque; button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1, .94f, .75f);
            colors.pressedColor = new Color(.65f, .64f, .48f); colors.fadeDuration = 0; button.colors = colors;
            return label;
        }

    }
}
