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
            scenery.SetAsLastSibling();
            scenery.gameObject.AddComponent<RectMask2D>();
            var surround = Image("Village surround", scenery, null);
            surround.color = ui.Theme.ink;
            var headerBackdrop = ui.HeaderBackdrop(scenery);
            var safe = Rect("Village safe area", scenery);
            safe.gameObject.AddComponent<RpgSafeWindow>().SetBounds(Vector2.zero, Vector2.one, headerBackdrop);

            const float headerHeight = 70, navigationHeight = 76;
            var header = Rect("Village heading", safe);
            PinTop(header, headerHeight);
            (stepBalance, goldBalance) = BuildResourceHeader(header, "Bramble", "Walking", ShowWalkGuide, ui.Steps);

            var viewport = Rect("Village viewport", safe);
            viewport.offsetMin = new Vector2(0, navigationHeight) * UiScale;
            viewport.offsetMax = new Vector2(0, -headerHeight) * UiScale;
            viewport.gameObject.AddComponent<RectMask2D>();
            var art = Resources.Load<Sprite>("Adventure/BrambleVillageReference");
            var backdrop = Image("Village panorama", viewport, art);
            townArtwork = backdrop.rectTransform;
            if (art != null)
            {
                var fit = backdrop.gameObject.AddComponent<AspectRatioFitter>();
                fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
                fit.aspectRatio = art.rect.width / art.rect.height;
            }
            else backdrop.color = ui.Theme.window;

            // These boxes use coordinates in the terrain slice, independent of the phone crop.
            guildSign = TownBuilding(guildBuilding, VillageGuildLabel, new Vector2(.019f, .572f), new Vector2(.342f, .746f), .73f);
            TownBuilding(equipmentBuilding, "Blacksmith", new Vector2(.336f, .456f), new Vector2(.675f, .615f), .77f);
            TownBuilding(heroesBuilding, "Heroes", new Vector2(.639f, .303f), new Vector2(.964f, .484f), .76f);
            if (trainingBuilding != null && townHub.training != null)
            {
                trainingBuilding.gameObject.SetActive(true);
                trainingSign = TownBuilding(trainingBuilding, VillageTrainingLabel, new Vector2(.331f, .697f), new Vector2(.675f, .867f), .76f);
            }
            if (creatureBuilding != null && CreatureProgress.Catalog != null)
            {
                creatureBuilding.gameObject.SetActive(true);
                TownBuilding(creatureBuilding, "Lodge", new Vector2(.675f, .583f), new Vector2(.967f, .744f), .78f);
            }
            if (villageGateButton != null)
            {
                villageGateButton.gameObject.SetActive(true);
                TownBuilding(villageGateButton, "Dungeons", new Vector2(.028f, .045f), new Vector2(.310f, .222f), .77f);
            }
            var stock = ui.QuietButton(townArtwork, "Stock target", OpenBag, Color.clear);
            TownBuilding(stock, "Stock", new Vector2(.028f, .327f), new Vector2(.315f, .485f), .76f);

            var border = ui.Panel(viewport, "Village illustration border");
            ui.ApplyFrame(border, ui.ManorRim);
            border.raycastTarget = false;
            var navigation = ui.Panel(safe, "Village navigation");
            ui.ApplyFrame(navigation, ui.ManorParchment);
            PinBottom(navigation.rectTransform, 0, navigationHeight);
            AddDestination(0, "Explore", ShowAdventureMap, ui.ManorCrest);
            AddDestination(1, "Dungeons", ShowMapDungeon, ui.AttackGlyph);
            AddDestination(2, "Heroes", ShowRoster, ui.DefenseGlyph);
            AddDestination(3, "Bag", OpenBag, ui.BagGlyph);

            void AddDestination(int index, string name, UnityEngine.Events.UnityAction action, Sprite sprite)
            {
                var button = ui.ManorButton(navigation.transform, name, action);
                if (index != 0)
                {
                    ui.ApplyButton(button, RpgButtonKind.Navigation);
                    button.image.color = new Color32(237, 211, 168, 255);
                }
                float x = .015f + index * .244f;
                Place((RectTransform)button.transform, new Vector2(x, .032f), new Vector2(x + .238f, .963f));
                var icon = Image("Destination icon", button.transform, sprite);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Place(icon.rectTransform, new Vector2(.30f, .53f), new Vector2(.70f, .87f));
                var label = button.GetComponentInChildren<TMP_Text>();
                label.enableAutoSizing = false;
                label.fontSize = Mathf.Round(ui.Theme.buttonSize * UiScale);
                label.margin = Vector4.zero;
                label.overflowMode = TextOverflowModes.Overflow;
                Place(label.rectTransform, new Vector2(.03f, .06f), new Vector2(.97f, .49f));
            }
        }

        (TMP_Text steps, TMP_Text gold) BuildResourceHeader(RectTransform header, string identity, string actionName,
            UnityEngine.Events.UnityAction action, Sprite actionIcon)
        {
            var bar = ui.Panel(header, "Resource bar");
            ui.ApplyFrame(bar, ui.ManorWood);
            bar.raycastTarget = false;
            var steps = Counter("Step bank", ui.Steps, .018f, .326f);
            var gold = Counter("Gold", ui.Theme.copperIcon, .552f, .818f);
            var crest = ui.Panel(header, "Keep crest");
            ui.ApplyFrame(crest, ui.GildedPanel);
            crest.raycastTarget = false;
            Place(crest.rectTransform, new Vector2(.338f, .04f), new Vector2(.54f, .943f));
            var emblem = Image("Keep emblem", crest.transform, ui.ManorCrest);
            emblem.preserveAspect = true;
            emblem.raycastTarget = false;
            Place(emblem.rectTransform, new Vector2(.23f, .42f), new Vector2(.77f, .91f));
            var name = ui.Body(crest.transform, identity, ui.Theme.secondarySize);
            name.alignment = TextAlignmentOptions.Midline;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            Place(name.rectTransform, new Vector2(.06f, .05f), new Vector2(.94f, .43f));

            var button = ui.ManorButton(header, actionName, action, actionIcon);
            Place((RectTransform)button.transform, new Vector2(.831f, .05f), new Vector2(.985f, .94f));
            return (steps, gold);

            TMP_Text Counter(string title, Sprite icon, float left, float right)
            {
                var frame = ui.Panel(header, title + " frame");
                ui.ApplyFrame(frame, ui.GildedPanel);
                frame.raycastTarget = false;
                Place(frame.rectTransform, new Vector2(left, .12f), new Vector2(right, .89f));
                var number = ui.IconValue(frame.transform, title, icon, "", ui.Theme.valueSize);
                var inner = (RectTransform)number.transform.parent;
                inner.offsetMin = new Vector2(8 * UiScale, 0);
                inner.offsetMax = new Vector2(-6 * UiScale, 0);
                return number;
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
            Place(plaque.rectTransform, new Vector2(.5f, ribbonHeight), new Vector2(.5f, ribbonHeight));
            plaque.rectTransform.sizeDelta = new Vector2(0, Mathf.Round(43 * UiScale));
            var pin = Image("Building pin", plaque.transform, ui.VillagePin);
            pin.raycastTarget = false;
            pin.rectTransform.anchorMin = pin.rectTransform.anchorMax = new Vector2(.5f, .13f);
            pin.rectTransform.pivot = new Vector2(.5f, 1);
            pin.rectTransform.anchoredPosition = Vector2.zero;
            pin.rectTransform.sizeDelta = new Vector2(12, 8) * UiScale;
            var label = ui.Body(plaque.transform, title, ui.Theme.buildingLabelSize);
            label.alignment = TextAlignmentOptions.Midline;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.offsetMin = new Vector2(12, 5) * UiScale;
            label.rectTransform.offsetMax = new Vector2(-12, -5) * UiScale;
            var placement = button.gameObject.AddComponent<RpgVillageSign>();
            placement.PlaceWithin((RectTransform)townArtwork.parent, plaque.rectTransform,
                label.GetPreferredValues(title).x + 30 * UiScale);
            button.targetGraphic = plaque; button.transition = Selectable.Transition.ColorTint;
            var colors = button.colors;
            colors.normalColor = Color.white; colors.highlightedColor = new Color(1, .94f, .75f);
            colors.pressedColor = new Color(.65f, .64f, .48f); colors.fadeDuration = 0; button.colors = colors;
            return label;
        }

    }
}
