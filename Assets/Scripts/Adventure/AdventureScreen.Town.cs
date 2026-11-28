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
        TMP_Text stepBalance, goldBalance;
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
            if (stepBalance != null)
                stepBalance.text = (PlayerData.Instance?.inGameSteps ?? 0).ToString("N0");
            RefreshGoldBalance();
        }

        void RefreshGoldBalance()
        {
            if (goldBalance != null)
                goldBalance.text = (PlayerData.Instance?.totalCopper ?? 0).ToString("N0");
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
            var image = Image("Hero portrait", row, HeroPortrait(hero));
            var rect = image.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0, .5f);
            rect.pivot = new Vector2(0, .5f);
            rect.anchoredPosition = new Vector2(7, 0) * UiScale;
            rect.sizeDelta = Vector2.one * 82 * UiScale;
            image.preserveAspect = true; image.raycastTarget = false;
            var title = ui.Body(row, HeroName(hero) + "  Lv " + hero.heroLevel, 26);
            Place(title.rectTransform, new Vector2(0, .48f), new Vector2(1, .89f));
            title.rectTransform.offsetMin = new Vector2(100, 0) * UiScale;
            title.rectTransform.offsetMax = new Vector2(-12, 0) * UiScale;
            var detail = ui.Body(row, status, 21, ui.Theme.muted);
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
            OpenPanel(72);
            ui.ApplyFrame(panelHeader.parent.GetComponent<Image>(), ui.Parchment);
            var title = HeroHeading(HeroName(hero));
            var nameplate = ui.Panel(panelHeader, "Hero nameplate");
            ui.ApplyFrame(nameplate, ui.VillageRibbon);
            nameplate.raycastTarget = false;
            nameplate.transform.SetAsFirstSibling();
            title.alignment = TextAlignmentOptions.Midline;
            Place(title.rectTransform, new Vector2(.16f, .09f), new Vector2(.77f, .98f));
            var level = ui.Body(panelHeader, "Lv " + hero.heroLevel.ToString("N0"), 23, ui.Theme.gold);
            level.alignment = TextAlignmentOptions.MidlineRight;
            level.textWrappingMode = TextWrappingModes.NoWrap;
            level.enableAutoSizing = true;
            level.fontSizeMin = 16 * UiScale;
            level.fontSizeMax = 23 * UiScale;
            Place(level.rectTransform, new Vector2(.77f, .09f), new Vector2(.93f, .98f));

            var game = GameManager.Instance;
            game.currentCompanionData = hero;
            bool canEdit = !HuntProgress.HasPendingReward;
            AddHeroStats(hero);
            AddHeroOverview(hero, canEdit);
            if (canEdit) AddHeroSkills(hero);
            else Label("Your last guild reward is waiting to save.", 24).color = ui.Theme.ink;
            if (notice != null) Label(notice, 22).color = ui.Theme.ink;
            if (FarmingProgress.ForHero(hero.heroID) is { } farm)
                MakeButton(content, "View idle farming", () => ShowIdleFarm(farm, () => ShowHero(hero)));

            var actions = HeroActions("Back to heroes", ShowRoster);
            bool preferred = game.currentPartyHeroIDs.Contains(hero.heroID);
            var preference = ui.Button(actions, preferred ? "Battle preferred" : "Prefer for battle", () =>
            {
                if (preferred) game.RemoveCharacterDataFromParty(hero);
                else if (game.currentPartyHeroIDs.Count < 3) game.AddCharacterDataToParty(hero);
                ShowHero(hero);
            }, preferred ? RpgButtonKind.Primary : RpgButtonKind.Secondary);
            Place((RectTransform)preference.transform, new Vector2(.51f, 0), Vector2.one);
            preference.interactable = canEdit && (preferred || game.IsHeroAvailable(hero) && game.currentPartyHeroIDs.Count < 3);
        }

        TMP_Text HeroHeading(string heading)
        {
            var title = Label(heading, 32);
            if (TMP_Settings.defaultFontAsset != null)
            {
                title.font = TMP_Settings.defaultFontAsset;
                title.fontStyle = FontStyles.Bold;
            }
            return title;
        }

        RectTransform HeroActions(string backLabel, UnityEngine.Events.UnityAction back)
        {
            var actions = Rect("Hero actions", actionFooter);
            ui.Height(actions, 66);
            var returnButton = ui.Button(actions, backLabel, back, RpgButtonKind.Navigation);
            Place((RectTransform)returnButton.transform, Vector2.zero, new Vector2(.49f, 1));
            return actions;
        }

        void AddHeroOverview(CharacterData hero, bool canEdit)
        {
            var overview = Rect("Hero overview", content);
            ui.Height(overview, 300);
            var display = ui.Panel(overview, "Hero display frame");
            ui.ApplyFrame(display, ui.GildedPanel);
            display.raycastTarget = false;
            var backdrop = ui.Panel(overview, "Hero stage");
            ui.ApplyFrame(backdrop, ui.HeroStage);
            backdrop.raycastTarget = false;
            Place(backdrop.rectTransform, new Vector2(.224f, .05f), new Vector2(.776f, .95f));
            AddHeroArtwork(overview, hero.fullHeroImage != null ? hero.fullHeroImage : HeroPortrait(hero));

            AddSlot(EquipmentType.Hand, "Weapon", ui.Theme.handIcon, .026f, .71f);
            AddSlot(EquipmentType.Helm, "Head", ui.Theme.helmIcon, .026f, .29f);
            AddSlot(EquipmentType.Chest, "Body", ui.Theme.chestIcon, .778f, .71f);
            AddSlot(EquipmentType.Foot, "Feet", ui.Theme.footIcon, .778f, .29f);

            void AddSlot(EquipmentType type, string name, Sprite emptyIcon, float left, float center)
            {
                var equipped = hero.GetEquipped(type);
                var slot = ui.QuietButton(overview, name, () => ShowEquipmentSlot(hero, type, name), Color.clear);
                Place((RectTransform)slot.transform, new Vector2(left, center - .163f), new Vector2(left + .196f, center + .163f));
                slot.interactable = canEdit;
                var housing = ui.Panel(slot.transform, "Equipment housing", true);
                housing.raycastTarget = false;
                Place(housing.rectTransform, new Vector2(0, .23f), Vector2.one);
                var well = ui.Panel(housing.transform, "Equipment socket");
                ui.ApplyFrame(well, ui.EquipmentWell);
                well.color = equipped == null ? ui.Theme.parchmentShade : equipped.Rarity switch
                {
                    EquipmentRarity.Rare => new Color32(54, 118, 163, 255),
                    EquipmentRarity.Epic => new Color32(132, 73, 153, 255),
                    EquipmentRarity.Legendary => new Color32(195, 133, 36, 255),
                    _ => new Color32(80, 122, 63, 255)
                };
                well.raycastTarget = false;
                slot.targetGraphic = well;
                Place(well.rectTransform, new Vector2(.055f, .055f), new Vector2(.945f, .945f));
                var backing = Image("Parchment inset", well.transform, null);
                backing.color = equipped == null ? ui.Theme.parchmentShade : ui.Theme.parchment;
                backing.raycastTarget = false;
                Place(backing.rectTransform, new Vector2(.13f, .13f), new Vector2(.87f, .87f));
                var icon = Image(equipped?.DisplayName ?? name + " slot", well.transform, equipped?.itemIcon ?? emptyIcon);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                icon.color = equipped != null ? Color.white : new Color(.65f, .58f, .47f, .74f);
                Place(icon.rectTransform, new Vector2(.16f, .15f), new Vector2(.84f, .85f));
                if (equipped != null && equipped.EnhancementRank > 0)
                {
                    var rank = Image("Enhancement rank", well.transform, null);
                    rank.color = ui.Theme.ink;
                    rank.raycastTarget = false;
                    Place(rank.rectTransform, new Vector2(.57f, .10f), new Vector2(.93f, .40f));
                    var rankValue = ui.Body(rank.transform, "+" + equipped.EnhancementRank, 16);
                    rankValue.alignment = TextAlignmentOptions.Center;
                }
                var label = ui.Body(slot.transform, name, 19, ui.Theme.light);
                label.alignment = TextAlignmentOptions.Center;
                label.transform.SetAsFirstSibling();
                Place(label.rectTransform, Vector2.zero, new Vector2(1, .22f));
            }
        }

        void AddHeroArtwork(RectTransform stage, Sprite sprite)
        {
            if (sprite == null) return;
            var area = Rect("Hero artwork area", stage);
            Place(area, new Vector2(.241f, .082f), new Vector2(.759f, .935f));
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
            ui.ApplyFrame(band, ui.GildedPanel);
            band.raycastTarget = false;
            ui.Height(band, 102);
            var vitals = Rect("Vitals values", band.transform);
            Place(vitals, new Vector2(.035f, .06f), new Vector2(.965f, .94f));
            AddMeter("HP", hero.health, hero.maxHealth, 0, new Color32(95, 189, 115, 255));
            AddMeter("XP", hero.heroExp, hero.ExpToNextLevel(hero.heroLevel), .524f, ui.Theme.gold);
            AddStat("ATK", hero.attackPower, ui.AttackGlyph, 0);
            AddStat("DEF", hero.defensePower, ui.DefenseGlyph, 1);
            AddStat("SPD", hero.speed, ui.SpeedGlyph, 2);

            void AddMeter(string name, int current, int max, float left, Color tint)
            {
                var meter = Rect(name + " meter", vitals);
                Place(meter, new Vector2(left, .02f), new Vector2(left + .476f, .43f));
                var caption = ui.Body(meter, name, 20, ui.Theme.muted);
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                Place(caption.rectTransform, new Vector2(0, .22f), new Vector2(.20f, 1));
                var amount = ui.Body(meter, current.ToString("N0") + " / " + max.ToString("N0"), 21);
                amount.alignment = TextAlignmentOptions.MidlineRight;
                amount.textWrappingMode = TextWrappingModes.NoWrap;
                amount.enableAutoSizing = true;
                amount.fontSizeMin = 15 * UiScale;
                amount.fontSizeMax = 21 * UiScale;
                Place(amount.rectTransform, new Vector2(.22f, .22f), Vector2.one);
                var track = Image("Track", meter, null);
                track.color = ui.Theme.ink;
                track.raycastTarget = false;
                Place(track.rectTransform, Vector2.zero, new Vector2(1, .14f));
                var fill = Image("Progress", track.transform, null);
                fill.color = tint;
                fill.raycastTarget = false;
                Place(fill.rectTransform, Vector2.zero, new Vector2(max > 0 ? Mathf.Clamp01((float)current / max) : 0, 1));
            }

            void AddStat(string name, int value, Sprite glyph, int column)
            {
                var tile = ui.Panel(vitals, name + " stat", true);
                tile.raycastTarget = false;
                float left = column * .34f;
                Place(tile.rectTransform, new Vector2(left, .49f), new Vector2(left + .32f, .985f));
                var icon = Image(name + " icon", tile.transform, glyph);
                icon.preserveAspect = true;
                icon.raycastTarget = false;
                Place(icon.rectTransform, new Vector2(.08f, .22f), new Vector2(.25f, .78f));
                var caption = ui.Body(tile.transform, name, 16, ui.Theme.muted);
                caption.alignment = TextAlignmentOptions.MidlineLeft;
                Place(caption.rectTransform, new Vector2(.33f, .49f), new Vector2(.94f, .96f));
                var stat = ui.Body(tile.transform, value.ToString("N0"), 25, ui.Theme.gold);
                stat.fontStyle = FontStyles.Bold;
                stat.alignment = TextAlignmentOptions.MidlineLeft;
                stat.textWrappingMode = TextWrappingModes.NoWrap;
                stat.enableAutoSizing = true;
                stat.fontSizeMax = 25 * UiScale;
                stat.fontSizeMin = 16 * UiScale;
                Place(stat.rectTransform, new Vector2(.33f, .045f), new Vector2(.94f, .53f));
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

        void AddHeroSkills(CharacterData hero)
        {
            var heading = Label(SkillCount(), 28);
            heading.color = ui.Theme.ink;
            var tiles = Rect("Skill icons", content);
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
                    tile.image.color = equipped ? ui.Theme.selection : ui.Theme.parchmentShade;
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
            ui.ApplyFrame(card, ui.Surface);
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
            var title = ui.Body(heading, skill.skillName, 29);
            title.fontStyle = FontStyles.Bold;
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
            if (!string.IsNullOrWhiteSpace(skill.description)) ui.Body(body, skill.description, 23);

            string cost = "Passive skill";
            if (skill.isActiveSkill)
            {
                cost = skill.energyCost > 0 ? skill.energyCost + " MP" : "No MP cost";
                if (skill.energyGain > 0) cost += " · +" + skill.energyGain + " MP on use";
                if (skill.cooldownTurns > 0)
                    cost += " · " + skill.cooldownTurns + (skill.cooldownTurns == 1 ? " round" : " rounds") + " cooldown";
            }
            ui.Body(body, cost, 20, ui.Theme.muted);
            var notice = ui.Body(body, "", 20, ui.Theme.warning);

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
