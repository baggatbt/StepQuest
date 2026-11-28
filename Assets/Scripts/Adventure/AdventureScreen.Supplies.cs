using System;
using System.Collections.Generic;
using System.Linq;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        void AddSupplyPacking(EquipmentCraftingManager smith, Dictionary<int, int> supplies, Action refresh)
        {
            if (smith.SupplyCap == 0 || smith.Supplies == null) return;
            int packed = supplies.Values.Sum();
            Label("Pack supplies · " + packed + "/" + smith.SupplyCap, 28);
            foreach (var recipe in smith.Supplies.Where(entry => entry?.potion != null))
            {
                var potion = recipe.potion;
                int owned = GameManager.Instance.GetItemCount(potion.itemID);
                supplies.TryGetValue(potion.itemID, out var count);
                if (owned == 0) continue;
                Label(potion.itemName + " · " + count + " packed / " + owned + " owned", 22);
                var row = MenuRow("Pack " + potion.itemName);
                MakeButton(row, "− Remove", () =>
                {
                    if (count == 1) supplies.Remove(potion.itemID);
                    else supplies[potion.itemID] = count - 1;
                    refresh();
                }).interactable = count > 0;
                MakeButton(row, "+ Pack", () => { supplies[potion.itemID] = count + 1; refresh(); })
                    .interactable = count < owned && packed < smith.SupplyCap;
            }
        }

        void ShowDungeonSupplies(OverworldVisit visit, int? chosenItem = null, string notice = null)
        {
            var run = DungeonProgress.Current;
            var smith = EquipmentCraftingManager.Instance;
            OpenPanel();
            Label("Expedition supplies", 32);
            if (notice != null) Label(notice, 24);
            if (run != null && run.encounterIndex > 0 && smith != null)
            {
                Label("Battle " + (run.encounterIndex + 1) + " · " + run.supplies.Sum(entry => entry.remaining) + " left", 24);
                foreach (var supply in run.supplies.Where(entry => entry.remaining > 0))
                {
                    var potion = smith.Supplies?.FirstOrDefault(entry => entry?.potion?.itemID == supply.itemId)?.potion;
                    if (potion == null) continue;
                    if (chosenItem != supply.itemId)
                    {
                        ItemCard(potion.itemIcon, potion.itemName + " ×" + supply.remaining, potion.itemDescription,
                            () => ShowDungeonSupplies(visit, supply.itemId));
                        continue;
                    }
                    int expectedRemaining = supply.remaining;
                    Label("Use " + potion.itemName + " on", 28);
                    foreach (var member in run.party)
                    {
                        if (!GameManager.Instance.characterDataDictionary.TryGetValue(member.heroId, out var hero)) continue;
                        var button = HeroMenuCard(hero, member.health + "/" + hero.maxHealth + " HP · " +
                            member.energy + "/" + hero.maxEnergy + " MP", () =>
                        {
                            bool used = smith.TryUseDungeonSupply(run.id, run.encounterIndex, supply.itemId, member.heroId, expectedRemaining);
                            ShowDungeonSupplies(visit, notice: used ? potion.itemName + " used." : "Supply could not be used.");
                        });
                        button.interactable = member.health > 0 &&
                            (potion.healthRecoveryAmount > 0 && member.health < hero.maxHealth ||
                             potion.energyRecoveryAmount > 0 && member.energy < hero.maxEnergy);
                    }
                }
            }
            MakeButton(content, "Back to map", () => OpenAdventureMap(visit: visit));
        }
    }
}
