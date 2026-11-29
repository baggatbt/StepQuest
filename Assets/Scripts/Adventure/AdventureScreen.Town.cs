using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        [Header("Town hub")]
        [SerializeField] TownHubDefinition townHub;
        [SerializeField] Button villageGateButton, guildBuilding, equipmentBuilding, heroesBuilding, trainingBuilding, creatureBuilding;
        [SerializeField] GameObject[] townOverlays;
        TMP_Text stepBalance, goldBalance, heroStepBalance, heroGoldBalance;
        GameObject skillPopup;

        void InitializeTownHub()
        {
            if (townHub == null) return;
            Bind(guildBuilding, ShowAdventureMap);
            Bind(equipmentBuilding, () => ShowBlacksmith());
            Bind(heroesBuilding, ShowRoster);
            Bind(villageGateButton, ShowMapDungeon);
            if (townHub.training != null) Bind(trainingBuilding, ShowTrainingGrounds);
            Bind(creatureBuilding, ShowCreatureLodge);
            BuildAdventureTown();
            PlayerData.OnStepBalanceChanged += RefreshStepDisplays;
            PlayerData.OnGoldBalanceChanged += RefreshGoldBalance;
            RefreshStepDisplays();
            WatchFarming();
        }

        static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button == null) return;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(action);
        }

        void CloseTownOverlays()
        {
            if (townOverlays == null) return;
            foreach (var overlay in townOverlays) if (overlay != null) overlay.SetActive(false);
        }

        void RefreshStepDisplays()
        {
            RefreshTownBalance();
            RefreshTrainingDisplay();
            RefreshFarmingDisplay();
            RefreshCreatureDisplay();
            RefreshWalkingDisplay();
        }

        void RefreshTownBalance()
        {
            string steps = (PlayerData.Instance?.inGameSteps ?? 0).ToString("N0");
            if (stepBalance != null) stepBalance.text = steps;
            if (heroStepBalance != null) heroStepBalance.text = steps;
            RefreshGoldBalance();
        }

        void RefreshGoldBalance()
        {
            string gold = (PlayerData.Instance?.totalCopper ?? 0).ToString("N0");
            if (goldBalance != null) goldBalance.text = gold;
            if (heroGoldBalance != null) heroGoldBalance.text = gold;
        }

        Sprite[] menuPortraits;
        static string HeroName(CharacterData hero) => hero.heroID == Buffmage.HeroID ? "Buff Mage" : hero.heroID;

        Sprite HeroPortrait(CharacterData hero)
        {
            if (menuPortraits == null) menuPortraits = Resources.LoadAll<Sprite>("Adventure/Portraits/HeroPortraits");
            string identity = hero.heroID == Buffmage.HeroID ? "Buffmage" : hero.heroID.StartsWith("Knight") ? "Knight" : hero.heroID;
            return menuPortraits.FirstOrDefault(s => s.name == "HeroPortrait_" + identity) ?? hero.heroIcon;
        }

        Button HeroMenuCard(CharacterData hero, string status, UnityEngine.Events.UnityAction action = null)
        {
            var button = action == null ? null : ui.QuietButton(content, "Hero portrait - " + hero.heroID,
                action, ui.Theme.window);
            var row = button == null ? Rect("Hero portrait - " + hero.heroID, content) : (RectTransform)button.transform;
            ui.Height(row, 96);
            var portrait = ui.Slot(row, HeroPortrait(hero), 78);
            ui.ApplyFrame(portrait, ui.EquipmentWell);
            portrait.raycastTarget = false;
            var rect = portrait.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
            rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = new Vector2(11, 0) * UiScale;
            rect.sizeDelta = Vector2.one * 78 * UiScale;
            var title = ui.Body(row, HeroName(hero) + "  Lv " + hero.heroLevel, ui.Theme.headingSize);
            Place(title.rectTransform, new Vector2(0, .48f), new Vector2(1, .89f));
            title.rectTransform.offsetMin = new Vector2(100, 0) * UiScale;
            title.rectTransform.offsetMax = new Vector2(-12, 0) * UiScale;
            var detail = ui.Body(row, status, ui.Theme.secondarySize, ui.Theme.muted);
            Place(detail.rectTransform, new Vector2(0, .07f), new Vector2(1, .51f));
            detail.rectTransform.offsetMin = new Vector2(100, 0) * UiScale;
            detail.rectTransform.offsetMax = new Vector2(-12, 0) * UiScale;
            return button;
        }

        void ShowRoster()
        {
            OpenPanel(66); Label("Heroes", 32);
            var gm = GameManager.Instance;
            foreach (var hero in gm.allCharacterData.Where(h => h != null).GroupBy(h => h.heroID).Select(g => g.First()))
            {
                var selected = hero;
                var farm = FarmingProgress.ForHero(hero.heroID);
                bool onExpedition = DungeonProgress.Current?.party.Any(member => member.heroId == hero.heroID) == true;
                var status = farm != null ? FarmStatus(farm) : onExpedition ? "On a dungeon expedition" :
                    gm.GetHeroUnlockStatus(hero) + (gm.currentPartyHeroIDs.Contains(hero.heroID) ? " · Preferred" : "");
                var entry = HeroMenuCard(hero, status, () => ShowHero(selected));
                entry.interactable = gm.IsHeroAvailable(hero) || gm.currentPartyHeroIDs.Contains(hero.heroID);
                if (farm != null) AddIdleBar(content, FarmingProgress.Progress(farm), farm.target);
            }
            ui.Height(MakeButton(content, "Back to town", Close), 60);
        }
        void ShowHero(CharacterData hero, string notice = null)
        {
            OpenHeroProfile();
            var game = GameManager.Instance;
            game.currentCompanionData = hero;
            bool canEdit = !HuntProgress.HasPendingReward;

            AddHeroStats(hero);
            var banner = ui.Panel(content, "Hero name ribbon");
            ui.ApplyFrame(banner, ui.VillageRibbon);
            banner.raycastTarget = false;
            ui.Height(banner, 44);
            var title = ui.Text(banner.transform, HeroName(hero), ui.Theme.titleSize);
            title.alignment = TextAlignmentOptions.Center;
            Place(title.rectTransform, new Vector2(.13f, .03f), new Vector2(.73f, .96f));
            var level = ui.Body(banner.transform, "Lv " + hero.heroLevel.ToString("N0"), ui.Theme.bodySize);
            level.alignment = TextAlignmentOptions.MidlineRight;
            level.textWrappingMode = TextWrappingModes.NoWrap;
            level.enableAutoSizing = true;
            level.fontSizeMin = ui.Theme.secondarySize * UiScale;
            level.fontSizeMax = ui.Theme.bodySize * UiScale;
            Place(level.rectTransform, new Vector2(.73f, .03f), new Vector2(.94f, .96f));

            var stage = Rect("Hero overview", content);
            var sizing = stage.gameObject.AddComponent<RpgHeroDisplayLayout>();
            sizing.viewport = panelViewport;
            sizing.reserve = 253 * UiScale;
            sizing.minHeight = 285 * UiScale;
            sizing.limit = 465 * UiScale;
            AddHeroOverview(stage, hero, canEdit);
            var tray = Rect("Hero skill tray", panelViewport);
            PinBottom(tray, 0, 0);
            tray.pivot = new Vector2(.5f, 0);
            tray.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            ui.Stack(tray, 4, 0);
            var skills = ui.ManorButton(stage, "Skills", null);
            skills.onClick.AddListener(() => ShowSkillTray(true));
            Place((RectTransform)skills.transform, new Vector2(.266f, .045f), new Vector2(.734f, .045f));
            ((RectTransform)skills.transform).sizeDelta = new Vector2(0, 66 * UiScale);
            ((RectTransform)skills.transform).anchoredPosition = new Vector2(0, 33 * UiScale);
            skills.interactable = canEdit;
            if (canEdit) AddHeroSkills(hero, tray, () => ShowSkillTray(false));
            tray.gameObject.SetActive(false);

            AddHeroMeters(hero);
            if (!canEdit) Label("Your last guild reward is waiting to save.", 24).color = ui.Theme.ink;
            if (notice != null) Label(notice, 22).color = ui.Theme.ink;
            if (FarmingProgress.ForHero(hero.heroID) is { } farm)
                ui.ManorButton(content, "View idle farming", () => ShowIdleFarm(farm, () => ShowHero(hero)));

            var back = ui.ManorButton(actionFooter, "Back to heroes", ShowRoster, ui.BackArrow);
            Place((RectTransform)back.transform, new Vector2(.022f, .035f), new Vector2(.197f, .965f));
            bool preferred = game.currentPartyHeroIDs.Contains(hero.heroID);
            var preference = ui.ManorButton(actionFooter, preferred ? "Battle preferred" : "Prefer for battle", () =>
            {
                if (preferred) game.RemoveCharacterDataFromParty(hero);
                else if (game.currentPartyHeroIDs.Count < 3) game.AddCharacterDataToParty(hero);
                ShowHero(hero);
            });
            if (!preferred) ui.ApplyButton(preference, RpgButtonKind.Secondary);
            Place((RectTransform)preference.transform, new Vector2(.216f, .035f), new Vector2(.978f, .965f));
            preference.interactable = canEdit && (preferred || game.IsHeroAvailable(hero) && game.currentPartyHeroIDs.Count < 3);

            void ShowSkillTray(bool visible)
            {
                tray.gameObject.SetActive(visible);
                skills.gameObject.SetActive(!visible);
                if (!visible) EventSystem.current?.SetSelectedGameObject(skills.gameObject);
            }
        }

        void OpenHeroProfile()
        {
            Close();
            ui.Scale = UiScale;
            var overlay = Image("Hero profile overlay", transform, null);
            overlay.color = ui.Theme.ink;
            modal = overlay.gameObject;
            var headerBackdrop = ui.HeaderBackdrop(overlay.transform);
            var profile = ui.Panel(overlay.transform, "Hero profile");
            ui.ApplyFrame(profile, ui.ManorParchment);
            profile.gameObject.AddComponent<RpgSafeWindow>().SetBounds(Vector2.zero, Vector2.one, headerBackdrop);

            const float headerHeight = 70, footerHeight = 72;
            panelHeader = Rect("Hero header", profile.transform);
            PinTop(panelHeader, headerHeight);
            (heroStepBalance, heroGoldBalance) = BuildResourceHeader(panelHeader, "Heroes", "Town", OpenTown, ui.ManorCrest);
            RefreshTownBalance();

            var viewport = Image("Viewport", profile.transform, null);
            viewport.color = Color.clear;
            panelViewport = viewport.rectTransform;
            panelViewport.offsetMin = new Vector2(9, footerHeight + 4) * UiScale;
            panelViewport.offsetMax = new Vector2(-9, -headerHeight - 4) * UiScale;
            panelViewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = panelViewport;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var body = Rect("Hero profile content", panelViewport);
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = Vector2.one;
            body.pivot = new Vector2(.5f, 1);
            body.sizeDelta = body.anchoredPosition = Vector2.zero;
            ui.Stack(body, 4, 5);
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = body;
            content = body;

            var footer = ui.Panel(profile.transform, "Hero navigation");
            ui.ApplyFrame(footer, ui.ManorWood);
            PinBottom(footer.rectTransform, 0, footerHeight);
            actionFooter = footer.transform;
        }

        void AddHeroOverview(RectTransform overview, CharacterData hero, bool canEdit)
        {
            var display = ui.Panel(overview, "Hero display frame");
            ui.ApplyFrame(display, ui.ManorStone);
            display.color = new Color32(235, 213, 177, 255);
            display.raycastTarget = false;
            var backdrop = ui.Panel(overview, "Hero stage");
            ui.ApplyFrame(backdrop, ui.GildedPanel);
            backdrop.raycastTarget = false;
            Place(backdrop.rectTransform, new Vector2(.25f, .025f), new Vector2(.75f, .975f));
            AddHeroArtwork(overview, hero.fullHeroImage != null ? hero.fullHeroImage : HeroPortrait(hero));

            AddSlot(EquipmentType.Hand, "Weapon", ui.Theme.handIcon, .028f, .72f);
            AddSlot(EquipmentType.Helm, "Head", ui.Theme.helmIcon, .028f, .30f);
            AddSlot(EquipmentType.Chest, "Body", ui.Theme.chestIcon, .761f, .72f);
            AddSlot(EquipmentType.Foot, "Feet", ui.Theme.footIcon, .761f, .30f);

            void AddSlot(EquipmentType type, string name, Sprite emptyIcon, float left, float center)
            {
                var equipped = hero.GetEquipped(type);
                var slot = ui.QuietButton(overview, name, () => ShowEquipmentSlot(hero, type, name), Color.clear);
                Place((RectTransform)slot.transform, new Vector2(left, center - .16f), new Vector2(left + .211f, center + .16f));
                slot.interactable = canEdit;
                var housing = ui.Panel(slot.transform, "Equipment housing", true);
                ui.ApplyFrame(housing, ui.ManorParchment);
                housing.raycastTarget = false;
                Place(housing.rectTransform, new Vector2(0, .18f), Vector2.one);
                var well = ui.Panel(housing.transform, "Equipment socket");
                ui.ApplyFrame(well, equipped != null && equipped.Rarity >= EquipmentRarity.Rare ? ui.RareWell : ui.EquipmentWell);
                well.raycastTarget = false;
                slot.targetGraphic = well;
                Place(well.rectTransform, new Vector2(.065f, .065f), new Vector2(.935f, .935f));
                var icon = Image(equipped?.DisplayName ?? name + " silhouette", well.transform, equipped?.itemIcon ?? emptyIcon);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = equipped != null ? Color.white : new Color(.77f, .69f, .54f, .62f);
                Place(icon.rectTransform, new Vector2(.15f, .12f), new Vector2(.85f, .87f));
                if (equipped != null)
                {
                    var rarity = Image("Equipment rarity", housing.transform, null);
                    rarity.color = equipped.Rarity switch
                    {
                        EquipmentRarity.Rare => new Color32(54, 118, 163, 255),
                        EquipmentRarity.Epic => new Color32(132, 73, 153, 255),
                        EquipmentRarity.Legendary => new Color32(164, 102, 25, 255),
                        _ => new Color32(62, 105, 47, 255)
                    };
                    rarity.raycastTarget = false;
                    Place(rarity.rectTransform, new Vector2(.03f, .72f), new Vector2(.29f, .975f));
                    var rarityValue = ui.Body(rarity.transform, equipped.Rarity.ToString().Substring(0, 1), 21);
                    rarityValue.alignment = TextAlignmentOptions.Center;
                    if (equipped.EnhancementRank > 0)
                    {
                        var rank = Image("Enhancement rank", housing.transform, null);
                        rank.color = ui.Theme.ink;
                        rank.raycastTarget = false;
                        Place(rank.rectTransform, new Vector2(.55f, .07f), new Vector2(.94f, .31f));
                        var rankValue = ui.Body(rank.transform, "+" + equipped.EnhancementRank, 22, ui.Theme.gold);
                        rankValue.alignment = TextAlignmentOptions.Center;
                    }
                }
                var label = ui.Body(slot.transform, name, ui.Theme.secondarySize);
                label.alignment = TextAlignmentOptions.Center;
                label.transform.SetAsFirstSibling();
                Place(label.rectTransform, Vector2.zero, new Vector2(1, .18f));
            }
        }

        void AddHeroArtwork(RectTransform stage, Sprite sprite)
        {
            if (sprite == null) return;
            var area = Rect("Hero artwork area", stage);
            Place(area, new Vector2(.26f, .25f), new Vector2(.74f, .935f));
            var bounds = Rect("Hero artwork bounds", area);
            var fit = bounds.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;

            // Fit the visible sprite mesh between the slots, including sprites with large transparent margins.
            var vertices = sprite.vertices;
            var minimum = sprite.rect.size;
            var maximum = Vector2.zero;
            foreach (var vertex in vertices)
            {
                var pixel = vertex * sprite.pixelsPerUnit + sprite.pivot;
                minimum = Vector2.Min(minimum, pixel);
                maximum = Vector2.Max(maximum, pixel);
            }
            minimum = Vector2.Max(Vector2.zero, minimum);
            maximum = Vector2.Min(sprite.rect.size, maximum);
            var size = maximum - minimum;
            var artwork = Image("Hero artwork", bounds, sprite);
            artwork.raycastTarget = false;
            if (size.x <= 0 || size.y <= 0)
            {
                fit.aspectRatio = sprite.rect.width / sprite.rect.height;
                return;
            }
            fit.aspectRatio = size.x / size.y;
            Place(artwork.rectTransform, -Vector2.Scale(minimum, new Vector2(1 / size.x, 1 / size.y)),
                Vector2.Scale(sprite.rect.size - minimum, new Vector2(1 / size.x, 1 / size.y)));
        }

        void AddHeroStats(CharacterData hero)
        {
            var band = ui.Panel(content, "Hero vitals");
            ui.ApplyFrame(band, ui.Inset);
            band.raycastTarget = false;
            ui.Height(band, 92);
            var heading = ui.Text(band.transform, "Hero Stats", ui.Theme.headingSize);
            heading.alignment = TextAlignmentOptions.Center;
            Place(heading.rectTransform, new Vector2(.10f, .59f), new Vector2(.90f, .99f));

            AddStat("ATK", hero.attackPower, ui.AttackGlyph, 0);
            AddStat("DEF", hero.defensePower, ui.DefenseGlyph, 1);
            AddStat("SPD", hero.speed, ui.SpeedGlyph, 2);

            void AddStat(string name, int value, Sprite glyph, int column)
            {
                var tile = ui.Panel(band.transform, name + " stat");
                ui.ApplyFrame(tile, ui.GildedPanel);
                tile.raycastTarget = false;
                float left = .027f + column * .32f;
                Place(tile.rectTransform, new Vector2(left, .07f), new Vector2(left + .306f, .61f));
                var icon = Image(name + " icon", tile.transform, glyph);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Place(icon.rectTransform, new Vector2(.085f, .22f), new Vector2(.29f, .78f));
                var caption = ui.Body(tile.transform, name, ui.Theme.secondarySize);
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                Place(caption.rectTransform, new Vector2(.35f, .51f), new Vector2(.94f, .94f));
                var stat = ui.Body(tile.transform, value.ToString("N0"), ui.Theme.valueSize);
                stat.alignment = TextAlignmentOptions.MidlineLeft;
                stat.textWrappingMode = TextWrappingModes.NoWrap;
                stat.enableAutoSizing = true;
                stat.fontSizeMax = ui.Theme.valueSize * UiScale;
                stat.fontSizeMin = 20 * UiScale;
                Place(stat.rectTransform, new Vector2(.35f, .04f), new Vector2(.94f, .59f));
            }
        }

        void AddHeroMeters(CharacterData hero)
        {
            AddMeter("HP", hero.health, hero.maxHealth, ui.HealthFill, ui.Theme.health);
            AddMeter("XP", hero.heroExp, hero.ExpToNextLevel(hero.heroLevel), ui.ExperienceFill, ui.Theme.gold);

            void AddMeter(string name, int current, int max, Sprite art, Color fallback)
            {
                var meter = ui.Panel(content, name + " meter");
                ui.ApplyFrame(meter, ui.MeterFrame);
                ui.Height(meter, 42);
                meter.raycastTarget = false;
                var caption = ui.Body(meter.transform, name, ui.Theme.buttonSize);
                caption.alignment = TextAlignmentOptions.Center;
                Place(caption.rectTransform, new Vector2(.02f, 0), new Vector2(.17f, 1));
                var track = Image("Meter track", meter.transform, null);
                track.color = ui.Theme.ink;
                track.raycastTarget = false;
                Place(track.rectTransform, new Vector2(.19f, .20f), new Vector2(.966f, .80f));
                var fill = Image("Progress", track.transform, art);
                fill.color = art == null ? fallback : Color.white;
                fill.raycastTarget = false;
                Place(fill.rectTransform, Vector2.zero, new Vector2(max > 0 ? Mathf.Clamp01((float)current / max) : 0, 1));
                var amount = ui.Body(track.transform, current.ToString("N0") + " / " + max.ToString("N0"), ui.Theme.valueSize);
                amount.alignment = TextAlignmentOptions.Center;
            }
        }

        void ShowEquipmentSlot(CharacterData hero, EquipmentType type, string name, string notice = null)
        {
            OpenPanel(66);
            Label(name + " · " + HeroName(hero), 32);
            var game = GameManager.Instance;
            game.currentCompanionData = hero;
            var manager = game.equipmentManager != null ? game.equipmentManager : FindFirstObjectByType<EquipmentManager>();
            var equipped = hero.GetEquipped(type);
            if (notice != null) Label(notice, 22);
            if (HuntProgress.HasPendingReward)
                Label("Your last guild reward is waiting to save.", 24);
            else
            {
                if (equipped != null)
                {
                    AddGearCard(equipped, hero, null);
                    MakeButton(content, "Unequip " + equipped.DisplayName, () =>
                    {
                        bool saved = manager?.TryUnequip(hero, type) == true;
                        if (saved) SyncHero(hero);
                        ShowEquipmentSlot(hero, type, name, saved ? "Moved " + equipped.DisplayName + " to the bag." : "Could not unequip this item.");
                    }).interactable = manager != null && game.itemList.Count < game.maxInventorySlots;
                }
                Label("In your bag", 28);
                var choices = game.itemList.OfType<Equipment>().Where(item => item.equipmentType == type).ToArray();
                if (choices.Length == 0) Label("No gear for this slot.", 22);
                foreach (var item in choices)
                {
                    var equip = ItemCard(item.itemIcon, item.Rarity + " " + item.DisplayName,
                        "Equip · " + Equipment.Describe(item.Stats), () =>
                        {
                            bool saved = manager?.TryEquip(item) == true;
                            if (saved) SyncHero(hero);
                            ShowEquipmentSlot(hero, type, name, saved ? "Equipped " + item.DisplayName + "." : "Could not equip this item.");
                        }, RarityColor(item.Rarity));
                    equip.interactable = manager != null;
                }
            }
            ui.Height(MakeButton(content, "Back to " + HeroName(hero), () => ShowHero(hero)), 60);
        }

        void AddHeroSkills(CharacterData hero, Transform parent, UnityEngine.Events.UnityAction close)
        {
            var strip = ui.Panel(parent, "Skill tray frame");
            ui.ApplyFrame(strip, ui.ManorStone);
            strip.raycastTarget = false;
            ui.Stack(strip.transform, 8, 4);
            var header = Rect("Skill tray heading", strip.transform);
            ui.Height(header, 58);
            var heading = ui.Body(header, SkillCount(), ui.Theme.headingSize);
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            Place(heading.rectTransform, new Vector2(.02f, 0), new Vector2(.60f, 1));
            var hide = ui.ManorButton(header, "Hide skills", close);
            Place((RectTransform)hide.transform, new Vector2(.63f, .01f), new Vector2(.98f, .99f));
            var tiles = Rect("Skill icons", strip.transform);
            var grid = tiles.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = Vector2.one * 68 * UiScale;
            grid.spacing = Vector2.one * 9 * UiScale;
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = 5;

            foreach (var type in hero.AvailableSkills)
            {
                var skill = hero.GetSkillInstance(type);
                if (skill == null) continue;
                var tile = ui.QuietButton(tiles, skill.skillName, null, ui.Theme.inset);
                ui.ApplyFrame(tile.image, ui.EquipmentWell);
                var icon = Image("Skill icon", tile.transform, skill.iconImage != null ? skill.iconImage : ui.Theme.handIcon);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Place(icon.rectTransform, new Vector2(.10f, .10f), new Vector2(.90f, .90f));
                var badge = Image("Equipped marker", tile.transform, null);
                badge.color = ui.Theme.ink;
                badge.raycastTarget = false;
                Place(badge.rectTransform, new Vector2(.68f, .015f), new Vector2(.985f, .32f));
                var mark = Image("Equipped skill", badge.transform, ui.Check);
                mark.color = ui.Theme.gold;
                mark.preserveAspect = true;
                mark.raycastTarget = false;
                Place(mark.rectTransform, new Vector2(.16f, .16f), new Vector2(.84f, .84f));

                RefreshTile();
                tile.onClick.AddListener(() => ShowHeroSkill(hero, type, skill, tile, RefreshTile));

                void RefreshTile()
                {
                    bool equipped = hero.equippedSkills.Contains(type);
                    ui.ApplyFrame(tile.image, equipped ? ui.RareWell : ui.EquipmentWell);
                    badge.gameObject.SetActive(equipped);
                    heading.text = SkillCount();
                }
            }

            string SkillCount() => hero.equippedSkills.Count == 0 ? "Skills" :
                "Skills  " + hero.equippedSkills.Count + "/" + hero.maxEquippedSkills;
        }

        void ShowHeroSkill(CharacterData hero, SkillType type, Skill skill, Button tile, System.Action refreshTile)
        {
            if (skillPopup != null || panelHeader == null) return;

            var heroWindow = panelHeader.parent;
            var overlay = Rect("Skill popup overlay", heroWindow);
            skillPopup = overlay.gameObject;
            overlay.gameObject.AddComponent<CanvasGroup>().ignoreParentGroups = true;
            var heroControls = heroWindow.GetComponent<CanvasGroup>();
            if (heroControls == null) heroControls = heroWindow.gameObject.AddComponent<CanvasGroup>();
            bool wasInteractable = heroControls.interactable;
            heroControls.interactable = false;

            var shade = Image("Dismiss skill popup outside", overlay, null);
            var dim = ui.Theme.ink;
            dim.a = .24f;
            shade.color = dim;
            var dismiss = shade.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.onClick.AddListener(Dismiss);

            const float padding = 14, gap = 8, headingHeight = 51, actionHeight = 66;
            var card = ui.Panel(overlay, "Skill popup");
            ui.ApplyFrame(card, ui.Inset);
            Place(card.rectTransform, new Vector2(.045f, .025f), new Vector2(.955f, .025f));
            card.rectTransform.pivot = new Vector2(.5f, 0);
            ui.Stack(card.transform, padding, gap);
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var heading = Rect("Skill heading", card.transform);
            ui.Height(heading, headingHeight);
            var icon = Image("Skill icon", heading, skill.iconImage != null ? skill.iconImage : ui.Theme.handIcon);
            icon.preserveAspect = true;
            icon.raycastTarget = false;
            icon.rectTransform.anchorMin = Vector2.zero;
            icon.rectTransform.anchorMax = new Vector2(0, 1);
            icon.rectTransform.offsetMin = Vector2.zero;
            icon.rectTransform.offsetMax = new Vector2(48 * UiScale, 0);
            var title = ui.Body(heading, skill.skillName, ui.Theme.headingSize);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.rectTransform.offsetMin = new Vector2(60 * UiScale, 0);

            var viewport = Image("Skill description viewport", card.transform, null);
            viewport.color = Color.clear;
            viewport.gameObject.AddComponent<RectMask2D>();
            var scroll = viewport.gameObject.AddComponent<RpgPopupScroll>();
            scroll.viewport = viewport.rectTransform;
            scroll.safeArea = overlay;
            scroll.fixedHeight = (headingHeight + actionHeight + 2 * padding + 2 * gap) * UiScale;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            var body = Rect("Skill description", viewport.transform);
            body.anchorMin = new Vector2(0, 1);
            body.anchorMax = Vector2.one;
            body.pivot = new Vector2(.5f, 1);
            body.sizeDelta = body.anchoredPosition = Vector2.zero;
            ui.Stack(body, 0, 5);
            body.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.content = body;
            if (!string.IsNullOrWhiteSpace(skill.description)) ui.Body(body, skill.description, ui.Theme.bodySize);

            string cost = "Passive skill";
            if (skill.isActiveSkill)
            {
                cost = skill.energyCost > 0 ? skill.energyCost + " MP" : "No MP cost";
                if (skill.energyGain > 0) cost += " · +" + skill.energyGain + " MP on use";
                if (skill.cooldownTurns > 0)
                    cost += " · " + skill.cooldownTurns + (skill.cooldownTurns == 1 ? " round" : " rounds") + " cooldown";
            }
            ui.Body(body, cost, ui.Theme.secondarySize, ui.Theme.muted);
            var notice = ui.Body(body, "", ui.Theme.secondarySize, ui.Theme.warning);

            var actions = Rect("Skill popup actions", card.transform);
            ui.Height(actions, actionHeight);
            var close = ui.Button(actions, "Close", Dismiss, RpgButtonKind.Navigation);
            Place((RectTransform)close.transform, Vector2.zero, new Vector2(.39f, 1));
            var change = ui.Button(actions, "", null, RpgButtonKind.Primary);
            Place((RectTransform)change.transform, new Vector2(.42f, 0), Vector2.one);
            var changeLabel = change.GetComponentInChildren<TMP_Text>();
            change.onClick.AddListener(ToggleSkill);
            change.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = close };
            RefreshControls();
            EventSystem.current?.SetSelectedGameObject(close.gameObject);

            string Restriction(bool equipped)
            {
                if (HuntProgress.HasPendingReward) return "Your last guild reward is waiting to save.";
                int count = hero.equippedSkills.Count;
                if (equipped && count <= 1) return "Keep at least one skill equipped.";
                if (!equipped && count >= hero.maxEquippedSkills) return "Unequip a skill to make room.";
                return null;
            }

            void RefreshControls()
            {
                bool equipped = hero.equippedSkills.Contains(type);
                string reason = Restriction(equipped);
                changeLabel.text = equipped ? "Unequip skill" : "Equip skill";
                change.interactable = reason == null;
                close.navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = reason == null ? change : null };
                notice.text = reason ?? "";
                notice.gameObject.SetActive(reason != null);
            }

            void ToggleSkill()
            {
                bool equipped = hero.equippedSkills.Contains(type);
                if (Restriction(equipped) == null)
                {
                    if (equipped) hero.equippedSkills.Remove(type);
                    else hero.equippedSkills.Add(type);
                    hero.SaveData();
                    SyncHero(hero);
                    refreshTile();
                }
                RefreshControls();
            }

            void Dismiss()
            {
                if (skillPopup != overlay.gameObject) return;
                skillPopup = null;
                overlay.gameObject.SetActive(false);
                heroControls.interactable = wasInteractable;
                EventSystem.current?.SetSelectedGameObject(tile.gameObject);
                Destroy(overlay.gameObject);
            }
        }

        static void SyncHero(CharacterData hero)
        {
            foreach (var companion in GameManager.Instance.companions)
                if (companion != null && companion.heroID == hero.heroID) companion.SetCharacterData(hero);
            foreach (var companion in GameManager.Instance.currentParty)
                if (companion != null && companion.heroID == hero.heroID) companion.SetCharacterData(hero);
        }
    }
}
