using System.Collections.Generic;
using System.Linq;

public partial class EquipmentCraftingManager
{
    public sealed class GearGoal
    {
        public string title;
        public int gold;
        public IReadOnlyList<EquipmentMaterialCost> costs;

        public string ShortProgress
        {
            get
            {
                var game = GameManager.Instance;
                long missingGold = System.Math.Max(0, gold - PlayerData.Instance.totalCopper);
                int missingUnits = costs.GroupBy(cost => cost.item.itemID).Sum(group =>
                    System.Math.Max(0, group.Sum(cost => cost.amount) - game.GetItemCount(group.Key)));
                if (missingUnits == 0) return missingGold == 0 ? "Ready" : missingGold + " gold left";
                return missingUnits + (missingUnits == 1 ? " material left" : " materials left");
            }
        }
    }

    public GearGoal TrackedGoal => GameManager.Instance == null ? null : DescribeGoal(GameManager.Instance.Blacksmith);

    public bool TryTrack(SmithGoalKind kind, string itemId = null)
    {
        if (!IsReady()) return false;
        var game = GameManager.Instance;
        var desired = new BlacksmithSave { goalKind = kind, goalItem = itemId, goalTarget = kind switch
        {
            SmithGoalKind.Enhance => (FindGear(itemId).item?.EnhancementRank ?? -1) + 1,
            SmithGoalKind.Upgrade => Level + 1,
            _ => 0
        }};
        if (kind != SmithGoalKind.None && DescribeGoal(desired) == null) return false;
        return game.CommitGearChange(0, () =>
        {
            var state = game.Blacksmith;
            state.goalKind = desired.goalKind;
            state.goalItem = desired.goalItem;
            state.goalTarget = desired.goalTarget;
        });
    }

    GearGoal DescribeGoal(BlacksmithSave state)
    {
        switch (state.goalKind)
        {
            case SmithGoalKind.Craft:
                var recipe = availableRecipes.Find(entry => entry != null && entry.IsUnlocked &&
                    entry.resultEquipmentTemplate?.itemID.ToString() == state.goalItem);
                return recipe == null ? null : new GearGoal { title = "Craft " + recipe.recipeName, gold = recipe.goldCost, costs = recipe.materialCosts };
            case SmithGoalKind.Enhance:
                var gear = FindGear(state.goalItem).item;
                if (gear == null || state.goalTarget <= gear.EnhancementRank || state.goalTarget > RankCap(gear)) return null;
                return new GearGoal { title = gear.itemName + " +" + state.goalTarget,
                    gold = EnhancementGold(gear, state.goalTarget), costs = EnhancementCosts(gear, state.goalTarget) };
            case SmithGoalKind.Upgrade:
                var stage = Settings?.AtLevel(state.goalTarget);
                return stage == null || state.goalTarget != Level + 1 ? null :
                    new GearGoal { title = "Blacksmith level " + state.goalTarget, gold = stage.gold, costs = stage.materials };
            default:
                return null;
        }
    }

    internal void PruneGoal()
    {
        var state = GameManager.Instance.Blacksmith;
        if (state.goalKind != SmithGoalKind.None && DescribeGoal(state) == null) ClearGoal(state);
    }

    internal static void ClearGoal(BlacksmithSave state)
    {
        state.goalKind = SmithGoalKind.None;
        state.goalItem = null;
        state.goalTarget = 0;
    }
}
