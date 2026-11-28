using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class EquipmentCraftingManager
{
    public IEnumerable<(Equipment item, CharacterData hero)> OwnedGear()
    {
        var game = GameManager.Instance;
        if (game == null) yield break;
        foreach (var hero in game.characterDataDictionary.Values)
            foreach (var item in hero.GetEquippedDictionary().Values) yield return (item, hero);
        foreach (var item in game.itemList.OfType<Equipment>()) yield return (item, null);
    }

    public (Equipment item, CharacterData hero) FindGear(string id) =>
        string.IsNullOrEmpty(id) ? default : OwnedGear().FirstOrDefault(entry => entry.item.uniqueInstanceId == id);

    public int RankCap(Equipment item) => item.enhancementCap > 0 ? item.enhancementCap : Mathf.Max(1, Settings?.enhancementCap ?? 10);

    public List<EquipmentMaterialCost> EnhancementCosts(Equipment item, int rank)
    {
        var costs = new List<EquipmentMaterialCost>();
        var settings = Settings;
        if (settings == null || item == null || rank < 1) return costs;
        var main = item.enhancementMaterial ?? settings.fallbackEnhancementMaterial;
        Add(main, 1 + (rank - 1) / Mathf.Max(1, settings.extraMaterialEvery));
        if (rank >= settings.secondaryMaterialRank) Add(item.secondaryEnhancementMaterial ?? settings.advancedEnhancementMaterial, 1);
        if (rank >= settings.advancedMaterialRank) Add(settings.advancedEnhancementMaterial, 1);
        return costs;

        void Add(MaterialItem material, int amount)
        {
            if (material == null) return;
            var cost = costs.Find(entry => entry.item == material);
            if (cost == null) costs.Add(new EquipmentMaterialCost { item = material, amount = amount });
            else cost.amount += amount;
        }
    }

    public int EnhancementGold(Equipment item, int rank)
    {
        var settings = Settings;
        if (settings == null || rank <= 0) return 0;
        return (int)Math.Min(int.MaxValue, Math.Max(0, (long)settings.enhancementGold +
            (long)Math.Max(1, settings.enhancementGoldPerRank) * (rank - 1) + Mathf.Max(1, item.equipmentTier)));
    }

    public bool CanEnhance(Equipment item) => PlanEnhancement(item, out _);

    bool PlanEnhancement(Equipment item, out Dictionary<Item, int> plan)
    {
        plan = null;
        if (item == null || FindGear(item.uniqueInstanceId).item != item || item.EnhancementRank >= RankCap(item)) return false;
        int next = item.EnhancementRank + 1;
        var costs = EnhancementCosts(item, next);
        return costs.Count > 0 && TryPlan(EnhancementGold(item, next), costs, out plan);
    }

    public bool TryEnhance(string id, int expectedRank)
    {
        var (item, hero) = FindGear(id);
        if (item == null || item.EnhancementRank != expectedRank || !PlanEnhancement(item, out var plan)) return false;
        int next = expectedRank + 1;
        var game = GameManager.Instance;
        return game.CommitGearChange(-EnhancementGold(item, next), () =>
        {
            Consume(plan);
            ApplyRank(item, hero, next);
        }, hero, item);
    }

    public bool CanInherit(Equipment source, Equipment target) =>
        source != null && target != null && source != target && source.itemID == target.itemID && !source.IsLocked &&
        source.EnhancementRank > target.EnhancementRank && source.EnhancementRank <= RankCap(target) &&
        GameManager.Instance != null && GameManager.Instance.itemList.Contains(source) &&
        FindGear(target.uniqueInstanceId).item == target && TryPlan(Settings?.inheritanceGold ?? 0, Array.Empty<EquipmentMaterialCost>(), out _);

    public bool TryInherit(string sourceId, string targetId)
    {
        var source = FindGear(sourceId).item;
        var (target, owner) = FindGear(targetId);
        if (!CanInherit(source, target)) return false;
        var game = GameManager.Instance;
        int rank = source.EnhancementRank;
        return game.CommitGearChange(-(Settings?.inheritanceGold ?? 0), () =>
        {
            game.itemList.Remove(source);
            ApplyRank(target, owner, rank);
        }, owner, target);
    }

    static void ApplyRank(Equipment item, CharacterData hero, int rank)
    {
        if (hero == null) item.SetRank(rank);
        else hero.SetEquippedEnhancement(item, rank);
    }

    public bool TrySetLock(string id, bool locked)
    {
        var (item, hero) = FindGear(id);
        return IsReady() && item != null && item.IsLocked != locked &&
            GameManager.Instance.CommitGearChange(0, () => item.SetLocked(locked), hero, item);
    }

    public int SellValue(Equipment item)
    {
        if (item == null) return 0;
        var quality = Settings?.ForRarity(item.Rarity);
        long unenhanced = Mathf.CeilToInt((Mathf.Max(0, item.sellBaseGold) + Mathf.Max(0, item.equipmentTier - 1)) *
            (quality?.sellMultiplier ?? 1));
        var recipe = availableRecipes.Where(recipe => recipe != null && recipe.resultEquipmentTemplate?.itemID == item.itemID)
            .OrderBy(recipe => recipe.goldCost).FirstOrDefault();
        if (recipe != null) unenhanced = Math.Min(unenhanced, Math.Max(0, recipe.goldCost - 1));
        return (int)Math.Min(int.MaxValue, Math.Max(0, unenhanced) + item.EnhancementRank);
    }

    public bool CanSell(Equipment item) => IsReady() && item != null && !item.IsLocked &&
        GameManager.Instance.itemList.Contains(item) && SellValue(item) > 0;

    public bool TrySell(string id)
    {
        var item = FindGear(id).item;
        if (!CanSell(item)) return false;
        var game = GameManager.Instance;
        return game.CommitGearChange(SellValue(item), () => game.itemList.Remove(item));
    }

    public bool TrySellMaterial(int id, int quantity, int expectedOwned)
    {
        var game = GameManager.Instance;
        if (!IsReady() || quantity <= 0 || game.GetItemCount(id) != expectedOwned ||
            game.FindItemInMasterList(id) is not MaterialItem material || material.sellGoldPerUnit <= 0) return false;
        var plan = new Dictionary<Item, int>();
        return PlanRemoval(id, quantity, plan) &&
            game.CommitGearChange((long)quantity * material.sellGoldPerUnit, () => Consume(plan));
    }
}
