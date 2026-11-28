using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        enum SmithTab { Craft, Enhance, Supplies }
        [SerializeField] AudioClip rareCraftSound;
        const string SmithError = "Check the requirements and make room in your bag.";
        EquipmentCraftingManager Smith => EquipmentCraftingManager.Instance;

        RectTransform MenuRow(string name)
        {
            var row = Rect(name, content);
            var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 7 * UiScale;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = true;
            return row;
        }

        Button ItemCard(Sprite icon, string title, string details, Action open, Color? tint = null)
        {
            var row = ui.Panel(content, title, open == null);
            ui.Height(row, 88);
            Button button = null;
            if (open != null)
            {
                button = row.gameObject.AddComponent<Button>();
                ui.ApplyButton(button, RpgButtonKind.Secondary);
                button.onClick.AddListener(() => open());
            }
            var sprite = Image("Item icon", row.transform, icon);
            sprite.preserveAspect = true;
            sprite.enabled = icon != null;
            sprite.raycastTarget = false;
            Place(sprite.rectTransform, new Vector2(.03f, .16f), new Vector2(.18f, .84f));
            var heading = ui.Body(row.transform, title, 23);
            heading.color = tint ?? ui.Theme.light;
            heading.raycastTarget = false;
            heading.alignment = TextAlignmentOptions.MidlineLeft;
            Place(heading.rectTransform, new Vector2(.21f, .48f), new Vector2(.98f, .94f));
            var description = ui.Body(row.transform, details, 19);
            description.color = ui.Theme.muted;
            description.raycastTarget = false;
            description.alignment = TextAlignmentOptions.MidlineLeft;
            Place(description.rectTransform, new Vector2(.21f, .06f), new Vector2(.98f, .52f));
            return button;
        }

        static Color RarityColor(EquipmentRarity rarity) => rarity switch
        {
            EquipmentRarity.Rare => new Color32(138, 205, 255, 255),
            EquipmentRarity.Epic => new Color32(218, 164, 255, 255),
            EquipmentRarity.Legendary => new Color32(255, 207, 112, 255),
            _ => new Color32(235, 223, 196, 255)
        };

        static string OddsLabel(EquipmentRarityOdds odds) =>
            $"Common {odds.common}% · Rare {odds.rare}%\nEpic {odds.epic}% · Legendary {odds.legendary}%";

        void ShowBlacksmith(string notice = null, SmithTab tab = SmithTab.Craft)
        {
            OpenPanel(60);
            Label("Blacksmith", 32);
            if (notice != null) Label(notice, 23);
            if (Smith != null)
            {
                var summary = Rect("Blacksmith summary", content);
                ui.Height(summary, 38);
                var level = ui.Body(summary, "Level " + Smith.Level, 25);
                level.alignment = TextAlignmentOptions.MidlineLeft;
                Place(level.rectTransform, Vector2.zero, new Vector2(.53f, 1));
                var gold = ui.IconValue(summary, "Gold", ui.Theme.copperIcon, PlayerData.Instance.totalCopper.ToString("N0"));
                Place((RectTransform)gold.transform.parent, new Vector2(.56f, 0), Vector2.one);
                Label(OddsLabel(Smith.CurrentOdds), 23);
                var header = MenuRow("Blacksmith progress");
                if (Smith.NextLevel != null) MakeButton(header, "Upgrade level", () => ShowSmithUpgrade(tab));
                if (Smith.TrackedGoal is { } goal) MakeButton(header, "Gear goal · " + goal.ShortProgress,
                    () => ShowGearGoal(() => ShowBlacksmith(tab: tab)));
                var tabs = MenuRow("Blacksmith tabs");
                foreach (SmithTab current in Enum.GetValues(typeof(SmithTab)))
                    ui.Button(tabs, current.ToString(), () => { if (current != tab) ShowBlacksmith(tab: current); },
                        tab == current ? RpgButtonKind.Primary : RpgButtonKind.Secondary);

                switch (tab)
                {
                    case SmithTab.Craft:
                        foreach (var recipe in Smith.AvailableRecipes.Where(recipe => recipe?.resultEquipmentTemplate != null && recipe.IsUnlocked))
                        {
                            var gear = recipe.resultEquipmentTemplate;
                            ItemCard(gear.itemIcon, recipe.recipeName, gear.equipmentType + " · " + Equipment.Describe(gear.DefinitionStats),
                                () => ShowCraftRecipe(recipe));
                        }
                        break;
                    case SmithTab.Enhance:
                        bool owned = false;
                        foreach (var (item, hero) in Smith.OwnedGear())
                        {
                            owned = true;
                            AddGearCard(item, hero, () => ShowEnhance(item.uniqueInstanceId));
                        }
                        if (!owned) Label("Craft equipment to unlock enhancements.", 22);
                        break;
                    case SmithTab.Supplies:
                        Label("Pack up to " + Smith.SupplyCap + " potions when entering a dungeon.", 23);
                        foreach (var recipe in Smith.Supplies ?? Array.Empty<SupplyRecipe>())
                            if (recipe?.potion != null) ItemCard(recipe.potion.itemIcon, recipe.potion.itemName,
                                recipe.potion.itemDescription, () => ShowSupplyRecipe(recipe));
                        break;
                }
            }
            var footer = actionFooter;
            MakeButton(footer, "Back to town", Close);
        }

        void ShowSmithUpgrade(SmithTab tab, string notice = null)
        {
            var next = Smith.NextLevel;
            if (next == null) { ShowBlacksmith(tab: tab); return; }
            int level = Smith.Level;
            Action back = () => ShowSmithUpgrade(tab);
            OpenPanel();
            Label("Blacksmith level " + level + " → " + (level + 1), 32);
            if (notice != null) Label(notice, 23);
            Label("Current odds\n" + OddsLabel(Smith.CurrentOdds), 23);
            Label("Next level odds\n" + OddsLabel(next.odds), 25);
            if (!RegionProgress.Meets(0, next.requiredHuntId, next.requiredDungeonId))
                Label(RegionProgress.Requirements(townHub, 0, next.requiredHuntId, next.requiredDungeonId), 24);
            AddSmithCosts(next.gold, next.materials, back);
            ui.Button(content, "Upgrade to level " + (level + 1), () =>
            {
                if (Smith.TryUpgrade(level)) ShowBlacksmith("Blacksmith reached level " + (level + 1) + ".", tab);
                else ShowSmithUpgrade(tab, SmithError);
            }, RpgButtonKind.Primary).interactable = Smith.CanUpgrade(next);
            AddTrackButton(SmithGoalKind.Upgrade, null, () => ShowGearGoal(back));
            MakeButton(content, "Back to Blacksmith", () => ShowBlacksmith(tab: tab));
        }

        void ShowCraftRecipe(EquipmentCraftingRecipe recipe, string notice = null)
        {
            Action back = () => ShowCraftRecipe(recipe);
            var item = recipe.resultEquipmentTemplate;
            OpenPanel();
            Label(recipe.recipeName, 32);
            Art(item.itemIcon, 100);
            Label(recipe.description, 23);
            Label(item.equipmentType + " · " + Equipment.Describe(item.DefinitionStats), 25);
            var hero = GameManager.Instance.currentCompanionData;
            if (hero?.GetEquipped(item.equipmentType) is { } worn)
                Label(hero.heroID + " wears " + worn.DisplayName + " · " + Equipment.Describe(worn.Stats), 22);
            Label(OddsLabel(Smith.CurrentOdds), 23);
            if (notice != null) Label(notice, 23);
            AddSmithCosts(recipe.goldCost, recipe.materialCosts, back);
            ui.Button(content, "Craft", () =>
            {
                if (Smith.TryCraft(recipe, out var crafted)) ShowCraftReveal(crafted, back);
                else ShowCraftRecipe(recipe, SmithError);
            }, RpgButtonKind.Primary).interactable = Smith.CanCraft(recipe);
            AddTrackButton(SmithGoalKind.Craft, item.itemID.ToString(), () => ShowGearGoal(back));
            MakeButton(content, "Back to Blacksmith", () => ShowBlacksmith());
        }

        void ShowCraftReveal(Equipment item, Action back)
        {
            OpenPanel(60);
            Label("Crafted", 30);
            Label(item.Rarity + " " + item.DisplayName, 30).color = RarityColor(item.Rarity);
            Art(item.itemIcon, 150);
            Label(Equipment.Describe(item.Stats), 26);
            var hero = GameManager.Instance.currentCompanionData;
            if (hero?.GetEquipped(item.equipmentType) is { } worn)
                Label(hero.heroID + " wears " + worn.DisplayName + " · " + Equipment.Describe(worn.Stats), 22);
            if (item.Rarity != EquipmentRarity.Common && rareCraftSound != null)
            {
                var sound = modal.AddComponent<AudioSource>();
                sound.pitch = 1 + .12f * (int)item.Rarity;
                sound.PlayOneShot(rareCraftSound);
            }
            ui.Button(actionFooter, "Continue", () => back(), RpgButtonKind.Primary);
            StartCoroutine(RevealItem(content.gameObject.AddComponent<CanvasGroup>()));
        }

        System.Collections.IEnumerator RevealItem(CanvasGroup panel)
        {
            const float duration = .38f;
            float elapsed = 0;
            while (panel != null && elapsed < duration)
            {
                panel.alpha = Mathf.Lerp(.35f, 1, elapsed / duration);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            if (panel != null) panel.alpha = 1;
        }

        void ShowSupplyRecipe(SupplyRecipe recipe, string notice = null)
        {
            OpenPanel();
            var potion = recipe.potion;
            Label(potion.itemName, 32);
            Art(potion.itemIcon, 85);
            Label(potion.itemDescription, 24);
            Label(GameManager.Instance.GetItemCount(potion.itemID) + " in your bag", 23);
            if (notice != null) Label(notice, 23);
            AddSmithCosts(recipe.gold, recipe.materials, () => ShowSupplyRecipe(recipe));
            ui.Button(content, "Prepare potion", () => ShowSupplyRecipe(recipe,
                Smith.TryCraftSupply(recipe) ? potion.itemName + " added to your bag." : SmithError),
                RpgButtonKind.Primary).interactable = Smith.CanCraftSupply(recipe);
            MakeButton(content, "Back to supplies", () => ShowBlacksmith(tab: SmithTab.Supplies));
        }

        void AddTrackButton(SmithGoalKind kind, string id, Action done) =>
            MakeButton(content, "Track materials", () => { if (Smith.TryTrack(kind, id)) done(); });

        void ShowGearGoal(Action back)
        {
            OpenPanel();
            Label("Gear goal", 32);
            if (Smith?.TrackedGoal is { } goal)
            {
                Label(goal.title + " · " + goal.ShortProgress, 27);
                AddSmithCosts(goal.gold, goal.costs, () => ShowGearGoal(back));
                MakeButton(content, "Stop tracking", () => { if (Smith.TryTrack(SmithGoalKind.None)) back(); });
            }
            MakeButton(content, "Back", () => back());
        }

        void AddSmithCosts(int gold, IEnumerable<EquipmentMaterialCost> costs, Action back)
        {
            GoldLine(PlayerData.Instance.totalCopper, gold);
            foreach (var group in costs.Where(cost => cost?.item is MaterialItem).GroupBy(cost => (MaterialItem)cost.item))
            {
                var material = group.Key;
                int quantity = group.Sum(cost => cost.amount);
                int owned = GameManager.Instance.GetItemCount(material.itemID);
                ItemCard(material.itemIcon, material.itemName + " · " + owned + "/" + quantity, "Find sources",
                    () => ShowMaterialSources(material, quantity, back), owned < quantity ? RarityColor(EquipmentRarity.Legendary) : null);
            }
        }

        void ShowMaterialSources(MaterialItem material, int quantity, Action back)
        {
            OpenPanel();
            Label(material.itemName, 32);
            Art(material.itemIcon, 76);
            int owned = GameManager.Instance.GetItemCount(material.itemID);
            Label(owned + " owned" + (quantity > 0 ? " · " + Mathf.Max(0, quantity - owned) + " still needed" : ""), 24);
            var sources = townHub.SourcesFor(material).ToArray();
            if (sources.Length == 0) Label("No active sources in this region.", 23);
            foreach (var (region, node, amount, farmable) in sources)
            {
                string status = node.IsAvailable(townHub) ? (farmable ? "Hunt or idle farm" : node.type == RegionNodeType.Dungeon ? "Dungeon" : "Hunt") :
                    node.Requirements(townHub);
                var button = ItemCard(node.landmark ?? node.Hunt(townHub)?.Portrait ?? region.dungeonMarker,
                    node.Title(townHub) + " · ×" + amount, status,
                    () => OpenAdventureMap(node.encounterId));
                button.interactable = node.IsAvailable(townHub);
            }
            MakeButton(content, "Back", () => back());
        }

        void AddGearCard(Equipment item, CharacterData owner, Action open)
        {
            string status = owner != null ? owner.heroID + " · Equipped" : item.equipmentType.ToString();
            if (item.IsLocked) status += " · Locked";
            ItemCard(item.itemIcon, item.Rarity + " " + item.DisplayName, status + " · " + Equipment.Describe(item.Stats), open, RarityColor(item.Rarity));
        }

        void ShowEnhance(string id, string notice = null)
        {
            var (item, owner) = Smith.FindGear(id);
            if (item == null) { ShowBlacksmith(tab: SmithTab.Enhance); return; }
            Action back = () => ShowEnhance(id);
            OpenPanel();
            Label("Enhance", 32);
            AddGearCard(item, owner, null);
            if (notice != null) Label(notice, 23);
            int rank = item.EnhancementRank;
            int next = rank + 1;
            if (rank < Smith.RankCap(item))
            {
                Label("+" + next + "  " + Equipment.Describe(item.StatsAtRank(next)), 27);
                AddSmithCosts(Smith.EnhancementGold(item, next), Smith.EnhancementCosts(item, next), back);
                ui.Button(content, "Enhance to +" + next, () => ShowEnhance(id,
                    Smith.TryEnhance(id, rank) ? "Enhanced to +" + next + "." : SmithError), RpgButtonKind.Primary)
                    .interactable = Smith.CanEnhance(item);
                AddTrackButton(SmithGoalKind.Enhance, id, () => ShowGearGoal(back));
                MakeButton(content, "Inherit enhancement", () => ShowInheritance(id));
            }
            else Label("Maximum enhancement", 25);
            AddGearLock(item, back);
            if (owner != null) MakeButton(content, "Unequip", () => ShowEnhance(id,
                FindFirstObjectByType<EquipmentManager>()?.TryUnequip(owner, item.equipmentType) == true ?
                    "Moved to your bag." : "Make room in your bag."));
            MakeButton(content, "Back to Enhance", () => ShowBlacksmith(tab: SmithTab.Enhance));
        }

        void AddGearLock(Equipment item, Action refresh)
        {
            bool locked = item.IsLocked;
            MakeButton(content, locked ? "Unlock item" : "Lock item", () =>
            {
                Smith.TrySetLock(item.uniqueInstanceId, !locked);
                refresh();
            });
        }

        void ShowInheritance(string targetId, string sourceId = null)
        {
            var (target, owner) = Smith.FindGear(targetId);
            if (target == null) { ShowBlacksmith(tab: SmithTab.Enhance); return; }
            OpenPanel();
            Label("Inherit enhancement", 32);
            AddGearCard(target, owner, null);
            if (sourceId == null)
            {
                var matches = Smith.OwnedGear().Where(entry => entry.item.itemID == target.itemID &&
                    entry.item.EnhancementRank > target.EnhancementRank && entry.item.EnhancementRank <= Smith.RankCap(target)).ToArray();
                Label(matches.Length == 0 ? "Enhance another " + target.itemName + " to a higher rank first." :
                    "Choose a higher-ranked copy to give up.", 23);
                foreach (var (source, wornBy) in matches)
                {
                    AddGearCard(source, wornBy, () => ShowEnhance(source.uniqueInstanceId));
                    if (Smith.CanInherit(source, target))
                        MakeButton(content, "Transfer +" + source.EnhancementRank, () => ShowInheritance(targetId, source.uniqueInstanceId));
                    else if (source.IsLocked || wornBy != null)
                        Label("Unlock or unequip the source first.", 22);
                }
            }
            else if (Smith.FindGear(sourceId).item is { } source)
            {
                AddGearCard(source, null, null);
                Label("Consumes " + source.DisplayName + ".", 24);
                Label("Result +" + source.EnhancementRank + " · " + Equipment.Describe(target.StatsAtRank(source.EnhancementRank)), 24);
                ui.Button(content, "Confirm transfer", () =>
                {
                    bool saved = Smith.TryInherit(sourceId, targetId);
                    ShowEnhance(targetId, saved ? "Enhancement transferred." : "The source is no longer available.");
                }, RpgButtonKind.Primary).interactable = Smith.CanInherit(source, target);
            }
            MakeButton(content, "Back", () => { if (sourceId == null) ShowEnhance(targetId); else ShowInheritance(targetId); });
        }
    }
}
