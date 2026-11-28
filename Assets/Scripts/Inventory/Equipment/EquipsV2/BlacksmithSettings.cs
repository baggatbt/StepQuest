using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class BlacksmithLevel
{
    [Min(0)] public int gold;
    public List<EquipmentMaterialCost> materials = new();
    public string requiredHuntId, requiredDungeonId;
    public EquipmentRarityOdds odds;
}

[Serializable]
public sealed class EquipmentQuality
{
    [Min(1)] public float multiplier = 1;
    [Min(0)] public int primaryGain;
    [Min(1)] public float sellMultiplier = 1;
}

[CreateAssetMenu(menuName = "StepQuest/Blacksmith settings")]
public sealed class BlacksmithSettings : ScriptableObject
{
    public List<SupplyRecipe> supplies = new();
    [Min(0)] public int dungeonSupplyCap = 3;
    public List<BlacksmithLevel> levels = new();
    public List<EquipmentQuality> qualities = new();
    [Min(1)] public int enhancementCap = 10;
    [Min(0)] public int enhancementGold = 3;
    [Min(1)] public int enhancementGoldPerRank = 3;
    [Min(1)] public int extraMaterialEvery = 3;
    [Min(2)] public int secondaryMaterialRank = 4;
    [Min(2)] public int advancedMaterialRank = 7;
    public MaterialItem fallbackEnhancementMaterial;
    public MaterialItem advancedEnhancementMaterial;
    [Min(0)] public int inheritanceGold;

    public BlacksmithLevel AtLevel(int level) => level > 0 && level <= levels.Count ? levels[level - 1] : null;
    public EquipmentQuality ForRarity(EquipmentRarity rarity) => (int)rarity >= 0 && (int)rarity < qualities.Count ? qualities[(int)rarity] : null;

    void OnValidate()
    {
        for (int i = 0; i < levels.Count; i++)
            if (levels[i] == null || !levels[i].odds.IsValid || (i == 0 && levels[i].odds.common != 100))
                Debug.LogError("Blacksmith level " + (i + 1) + " has invalid rarity odds.", this);
    }
}

[Serializable]
public sealed class SupplyRecipe
{
    public ConsumableItem potion;
    [Min(0)] public int gold;
    public List<EquipmentMaterialCost> materials = new();
}

public enum SmithGoalKind { None, Craft, Enhance, Upgrade }

[Serializable]
public sealed class BlacksmithSave
{
    public int level = 1;
    public long sequence;
    public SmithGoalKind goalKind;
    public string goalItem;
    public int goalTarget;

    internal BlacksmithSave Copy() => (BlacksmithSave)MemberwiseClone();
}

[Serializable]
sealed class SmithReceipt
{
    public long sequence;
    public long goldAfter;
    public string heroId;
    public string heroSave;
    public StepQuest.Adventure.DungeonSupplyUse supply;
}
