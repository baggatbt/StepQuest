using System;
using System.Collections.Generic;
using System.Linq;
using StepQuest.Adventure;
using UnityEngine;

public partial class EquipmentCraftingManager : MonoBehaviour
{
    public static EquipmentCraftingManager Instance { get; private set; }
    [SerializeField] private List<EquipmentCraftingRecipe> availableRecipes = new();
    [SerializeField] private BlacksmithSettings settings;
    public IReadOnlyList<EquipmentCraftingRecipe> AvailableRecipes => availableRecipes;
    public BlacksmithSettings Settings => settings != null ? settings : Resources.Load<BlacksmithSettings>("Adventure/Blacksmith");
    public int Level => GameManager.Instance?.Blacksmith.level ?? 1;
    public BlacksmithLevel NextLevel => Settings?.AtLevel(Level + 1);
    public EquipmentRarityOdds CurrentOdds => Settings?.AtLevel(Level)?.odds ?? new EquipmentRarityOdds { common = 100 };
    public IReadOnlyList<SupplyRecipe> Supplies => Settings?.supplies;
    public int SupplyCap => Mathf.Max(0, Settings?.dungeonSupplyCap ?? 0);

    public bool CanCraftSupply(SupplyRecipe recipe) =>
        recipe?.potion != null && Supplies?.Contains(recipe) == true &&
        GameManager.Instance?.FindItemInMasterList(recipe.potion.itemID) == recipe.potion &&
        TryPlan(recipe.gold, recipe.materials, out _, recipe.potion);

    public bool TryCraftSupply(SupplyRecipe recipe)
    {
        if (!CanCraftSupply(recipe) || !TryPlan(recipe.gold, recipe.materials, out var plan, recipe.potion)) return false;
        var game = GameManager.Instance;
        return game.CommitGearChange(-recipe.gold, () =>
        {
            Consume(plan);
            game.TryAddStackableItem(recipe.potion, 1);
        });
    }

    public static bool TryPackDungeonSupplies(IReadOnlyDictionary<int, int> requested, DungeonRun run)
    {
        if (requested == null || requested.Count == 0) return true;
        var smith = Instance;
        var game = GameManager.Instance;
        if (smith == null || game == null || requested.Sum(entry => (long)entry.Value) > smith.SupplyCap ||
            requested.Any(entry => entry.Value <= 0 || game.GetItemCount(entry.Key) < entry.Value ||
                smith.Supplies?.Any(recipe => recipe?.potion?.itemID == entry.Key) != true))
            return false;
        foreach (var entry in requested) run.supplies.Add(new DungeonSupply { itemId = entry.Key, remaining = entry.Value });
        return true;
    }

    public bool TryUseDungeonSupply(string runId, int checkpoint, int itemId, string heroId, int expectedRemaining)
    {
        var game = GameManager.Instance;
        if (game == null || DungeonProgress.InBattle || AdventureProgress.InStandaloneBattle ||
            !HuntProgress.TryDeliverPendingReward() || !game.RecoverSmithReceipt()) return false;
        var run = DungeonProgress.Current;
        if (run == null || run.id != runId || run.encounterIndex != checkpoint || checkpoint < 1) return false;
        var packed = run.supplies.Find(entry => entry.itemId == itemId);
        var vitals = run.party.Find(entry => entry.heroId == heroId);
        var potion = Supplies?.FirstOrDefault(recipe => recipe?.potion?.itemID == itemId)?.potion;
        if (packed == null || expectedRemaining <= 0 || packed.remaining != expectedRemaining || potion == null ||
            vitals == null || vitals.health <= 0 || !game.characterDataDictionary.TryGetValue(heroId, out var hero)) return false;
        int health = (int)Math.Min(hero.maxHealth, (long)vitals.health + Mathf.Max(0, potion.healthRecoveryAmount));
        int energy = (int)Math.Min(hero.maxEnergy, (long)vitals.energy + Mathf.Max(0, potion.energyRecoveryAmount));
        if (health <= vitals.health && energy <= vitals.energy) return false;
        var plan = new Dictionary<Item, int>();
        return PlanRemoval(itemId, 1, plan) && game.CommitGearChange(0, () => Consume(plan),
            supply: new DungeonSupplyUse
            {
                runId = runId, encounterIndex = checkpoint, itemId = itemId, remaining = expectedRemaining - 1,
                vitals = new DungeonVitals { heroId = heroId, health = health, energy = energy }
            });
    }

    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    bool IsReady()
    {
        var game = GameManager.Instance;
        return game != null && PlayerData.Instance != null && !HuntProgress.HasPendingReward &&
            !AdventureProgress.InStandaloneBattle && !DungeonProgress.InBattle && !game.InDungeonRun &&
            game.RecoverSmithReceipt();
    }

    public bool CanCraft(EquipmentCraftingRecipe recipe) =>
        ValidRecipe(recipe) && TryPlan(recipe.goldCost, recipe.materialCosts, out _, recipe.resultEquipmentTemplate);

    bool ValidRecipe(EquipmentCraftingRecipe recipe) =>
        recipe != null && availableRecipes.Contains(recipe) && recipe.IsUnlocked &&
        recipe.resultEquipmentTemplate != null && CurrentOdds.IsValid &&
        (Level != 1 || CurrentOdds.common == 100);

    public bool TryCraft(EquipmentCraftingRecipe recipe, out Equipment craftedEquipment)
    {
        craftedEquipment = null;
        if (!ValidRecipe(recipe) || !TryPlan(recipe.goldCost, recipe.materialCosts, out var plan, recipe.resultEquipmentTemplate)) return false;
        var rarity = CurrentOdds.Pick(UnityEngine.Random.Range(0, 100));
        var quality = Settings?.ForRarity(rarity);
        var result = Instantiate(recipe.resultEquipmentTemplate);
        result.Craft(rarity, quality?.multiplier ?? 1, quality?.primaryGain ?? 0);
        var game = GameManager.Instance;
        if (!game.CommitGearChange(-recipe.goldCost, () =>
        {
            Consume(plan);
            game.itemList.Add(result);
            if (game.Blacksmith.goalKind == SmithGoalKind.Craft && game.Blacksmith.goalItem == result.itemID.ToString())
                ClearGoal(game.Blacksmith);
        }))
        {
            Destroy(result);
            return false;
        }
        craftedEquipment = result;
        return true;
    }

    public bool CanUpgrade(BlacksmithLevel next)
    {
        return next != null && next == NextLevel && next.odds.IsValid &&
            RegionProgress.Meets(0, next.requiredHuntId, next.requiredDungeonId) && TryPlan(next.gold, next.materials, out _);
    }

    public bool TryUpgrade(int expectedLevel)
    {
        var next = NextLevel;
        if (expectedLevel != Level || !CanUpgrade(next) || !TryPlan(next.gold, next.materials, out var plan)) return false;
        var game = GameManager.Instance;
        return game.CommitGearChange(-next.gold, () =>
        {
            Consume(plan);
            game.Blacksmith.level++;
        });
    }

    bool TryPlan(int gold, IEnumerable<EquipmentMaterialCost> materials, out Dictionary<Item, int> plan, Item output = null, int outputQuantity = 1)
    {
        plan = new();
        var game = GameManager.Instance;
        if (!IsReady() || gold < 0 || PlayerData.Instance.totalCopper < gold || outputQuantity <= 0) return false;
        foreach (var cost in materials)
        {
            if (cost?.item is not MaterialItem || cost.amount <= 0) return false;
            if (!PlanRemoval(cost.item.itemID, cost.amount, plan)) return false;
        }
        if (output == null) return true;
        int newSlots = 1;
        if (output.IsStackable())
        {
            var stack = game.itemList.Find(item => item != null && item.IsStackable() && item.itemID == output.itemID);
            if (stack != null)
            {
                plan.TryGetValue(stack, out int consumed);
                if ((long)stack.quantity - consumed + outputQuantity > int.MaxValue) return false;
                newSlots = stack.quantity > consumed ? 0 : 1;
            }
        }
        return game.itemList.Count - plan.Count(entry => entry.Key.quantity == entry.Value) + newSlots <= game.maxInventorySlots;
    }

    bool PlanRemoval(int itemId, int count, Dictionary<Item, int> plan)
    {
        foreach (var stack in GameManager.Instance.itemList)
        {
            if (stack == null || !stack.IsStackable() || stack.itemID != itemId) continue;
            plan.TryGetValue(stack, out int planned);
            int take = Mathf.Min(count, stack.quantity - planned);
            if (take <= 0) continue;
            plan[stack] = planned + take;
            count -= take;
            if (count == 0) return true;
        }
        return false;
    }

    static void Consume(Dictionary<Item, int> plan)
    {
        foreach (var entry in plan)
        {
            entry.Key.quantity -= entry.Value;
            if (entry.Key.quantity == 0) GameManager.Instance.itemList.Remove(entry.Key);
        }
    }
}
