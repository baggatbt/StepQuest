using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        enum BagSort { Recent, Rarity, Rank, Slot }
        enum BagFilter { All, Gear, Materials, Supplies, Locked }

        public static bool TryOpenBag()
        {
            if (current == null || current.townHub == null || GameManager.Instance == null) return false;
            current.OpenBag();
            return true;
        }

        void OpenBag() => ShowBag(BagFilter.All, BagSort.Recent);

        void ShowBag(BagFilter filter, BagSort sort, string notice = null)
        {
            OpenPanel(60);
            var game = GameManager.Instance;
            Label("Bag · " + game.itemList.Count + "/" + game.maxInventorySlots, 32);
            GoldLine(PlayerData.Instance.totalCopper);
            if (notice != null) Label(notice, 24);
            var row = MenuRow("Bag controls");
            MakeButton(row, "Filter · " + filter, () => ShowBag((BagFilter)(((int)filter + 1) % 5), sort));
            MakeButton(row, "Sort · " + sort, () => ShowBag(filter, (BagSort)(((int)sort + 1) % 4)));
            var items = game.itemList.AsEnumerable().Reverse().Where(item => item != null && Matches(item, filter));
            items = sort switch
            {
                BagSort.Rarity => items.OrderByDescending(item => (item as Equipment)?.Rarity),
                BagSort.Rank => items.OrderByDescending(item => (item as Equipment)?.EnhancementRank),
                BagSort.Slot => items.OrderBy(item => (item as Equipment)?.equipmentType).ThenBy(item => item.itemName),
                _ => items
            };
            var choices = items.ToArray();
            Action back = () => ShowBag(filter, sort);
            if (choices.Length == 0) Label("No items in this view.", 24);
            foreach (var item in choices)
            {
                if (item is Equipment gear) AddGearCard(gear, null, () => ShowBagGear(gear.uniqueInstanceId, back));
                else ItemCard(item.itemIcon, item.itemName + " ×" + item.quantity, item.itemDescription,
                    () => ShowBagStack(item, back));
            }
            MakeButton(actionFooter, "Back to town", Close);
        }

        static bool Matches(Item item, BagFilter filter) => filter switch
        {
            BagFilter.Gear => item is Equipment,
            BagFilter.Materials => item is MaterialItem,
            BagFilter.Supplies => item is ConsumableItem,
            BagFilter.Locked => item is Equipment { IsLocked: true },
            _ => true
        };

        void ShowBagGear(string id, Action back, bool confirm = false)
        {
            var (gear, owner) = Smith.FindGear(id);
            if (gear == null || owner != null) { back(); return; }
            OpenPanel();
            Label(gear.itemName, 32);
            AddGearCard(gear, null, null);
            Art(gear.itemIcon, 115);
            if (confirm)
            {
                Label("Sell " + gear.DisplayName + " for " + Smith.SellValue(gear) + " gold?", 25);
                ui.Button(content, "Confirm sale", () =>
                {
                    if (Smith.TrySell(id)) back();
                    else ShowBagGear(id, back);
                }, RpgButtonKind.Primary).interactable = Smith.CanSell(gear);
                MakeButton(content, "Back", () => ShowBagGear(id, back));
                return;
            }
            AddGearLock(gear, () => ShowBagGear(id, back));
            MakeButton(content, "Equip on hero", () => ShowBagEquip(gear, back));
            MakeButton(content, "Sell for " + Smith.SellValue(gear) + " gold", () => ShowBagGear(id, back, true))
                .interactable = Smith.CanSell(gear);
            MakeButton(content, "Back to bag", () => back());
        }

        void ShowBagEquip(Equipment gear, Action back, string notice = null)
        {
            var game = GameManager.Instance;
            OpenPanel();
            Label("Equip " + gear.DisplayName, 32);
            Label(Equipment.Describe(gear.Stats), 24);
            if (notice != null) Label(notice, 23);
            foreach (var hero in game.characterDataDictionary.Values.Where(game.IsHeroAvailable))
            {
                var worn = hero.GetEquipped(gear.equipmentType);
                HeroMenuCard(hero, worn == null ? "Empty slot" : "Wears " + worn.DisplayName, () =>
                {
                    game.currentCompanionData = hero;
                    var manager = game.equipmentManager != null ? game.equipmentManager : FindFirstObjectByType<EquipmentManager>();
                    if (manager?.TryEquip(gear) == true) ShowHero(hero, "Equipped " + gear.DisplayName + ".");
                    else ShowBagEquip(gear, back, "Equipment could not be saved.");
                });
            }
            MakeButton(content, "Back", () => ShowBagGear(gear.uniqueInstanceId, back));
        }

        void ShowBagStack(Item item, Action back, int sell = 0, int? expectedCount = null)
        {
            int owned = GameManager.Instance.GetItemCount(item.itemID);
            if (owned <= 0) { back(); return; }
            OpenPanel();
            Label(item.itemName + " ×" + owned, 32);
            Art(item.itemIcon, 100);
            Label(item.itemDescription, 24);
            if (item is MaterialItem material)
            {
                if (sell > 0)
                {
                    Label("Sell " + sell + " for " + (long)sell * material.sellGoldPerUnit + " gold?", 25);
                    ui.Button(content, "Confirm sale", () =>
                    {
                        if (Smith.TrySellMaterial(item.itemID, sell, expectedCount ?? owned)) back();
                        else ShowBagStack(item, back);
                    }, RpgButtonKind.Primary);
                    MakeButton(content, "Back", () => ShowBagStack(item, back));
                    return;
                }
                MakeButton(content, "Find sources", () => ShowMaterialSources(material, 0, () => ShowBagStack(item, back)));
                if (material.sellGoldPerUnit > 0)
                {
                    MakeButton(content, "Sell one · " + material.sellGoldPerUnit + " gold", () => ShowBagStack(item, back, 1, owned));
                    if (owned > 1) MakeButton(content, "Sell all · " + (long)owned * material.sellGoldPerUnit + " gold",
                        () => ShowBagStack(item, back, owned, owned));
                }
            }
            MakeButton(content, "Back to bag", () => back());
        }
    }
}
