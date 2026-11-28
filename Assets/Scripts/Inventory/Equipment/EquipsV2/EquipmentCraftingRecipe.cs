using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "StepQuest/Crafting/Equipment Recipe")]
public class EquipmentCraftingRecipe : ScriptableObject
{
    [Header("Recipe Info")]
    public string recipeName;

    [TextArea]
    public string description;

    [Header("Result")]
    public Equipment resultEquipmentTemplate;

    [Header("Costs")]
    public List<EquipmentMaterialCost> materialCosts = new List<EquipmentMaterialCost>();

    [Min(0)] public int goldCost;
    public string requiredDungeonId;
    public string requiredHuntId;

    public bool IsUnlocked => (string.IsNullOrEmpty(requiredDungeonId) || StepQuest.Adventure.DungeonProgress.IsCompleted(requiredDungeonId)) &&
        (string.IsNullOrEmpty(requiredHuntId) || StepQuest.Adventure.HuntProgress.IsCompleted(requiredHuntId));
}
