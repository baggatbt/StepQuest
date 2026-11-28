using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "New Equipment", menuName = "Inventory/Equipment")]
public class Equipment : Item
{
    [Header("Equipment")]
    public EquipmentType equipmentType;
    [Min(1)] public int equipmentTier = 1;
    public string playstyle;
    public EquipmentStatType enhancementStat;
    [Min(1)] public int enhancementBonusPerRank = 1;
    [Min(0)] public int enhancementCap;
    public MaterialItem enhancementMaterial;
    public MaterialItem secondaryEnhancementMaterial;
    [Min(0)] public int sellBaseGold = 1;

    [Header("Rolled Stats")]
    public int attackBonus;
    public int defenseBonus;
    public int maxHealthBonus;
    public int maxEnergyBonus;
    public int speedBonus;

    [Header("Roll Setup")]
    public List<EquipmentStatRange> guaranteedStatRanges = new List<EquipmentStatRange>();
    public List<SecretEquipmentStatRange> secretStatRanges = new List<SecretEquipmentStatRange>();

    [Header("Instance Data")]
    public bool hasBeenRolled;
    public string uniqueInstanceId;
    [SerializeField] EquipmentInstanceProgress progress;

    public EquipmentRarity Rarity => progress?.rarity ?? EquipmentRarity.Common;
    public int EnhancementRank => progress?.enhancementRank ?? 0;
    public bool IsLocked => progress?.locked == true;
    public string DisplayName => EnhancementRank == 0 ? itemName : itemName + " +" + EnhancementRank;
    public EquipmentStats Stats => new() { attack = attackBonus, defense = defenseBonus, health = maxHealthBonus,
        energy = maxEnergyBonus, speed = speedBonus };

    public EquipmentStats DefinitionStats
    {
        get
        {
            if (guaranteedStatRanges.Count == 0) return Stats;
            var stats = new EquipmentStats();
            foreach (var range in guaranteedStatRanges)
                stats.Add(range.statType, (int)Math.Round(((double)range.minValue + range.maxValue) / 2, MidpointRounding.AwayFromZero));
            return stats;
        }
    }

    private void OnValidate()
    {
        itemType = ItemType.Equipment;
    }

    public override bool IsStackable()
    {
        return false;
    }

    public void RollNewStats()
    {
        uniqueInstanceId = Guid.NewGuid().ToString();
        hasBeenRolled = true;

        attackBonus = 0;
        defenseBonus = 0;
        maxHealthBonus = 0;
        maxEnergyBonus = 0;
        speedBonus = 0;

        foreach (EquipmentStatRange range in guaranteedStatRanges)
        {
            int rolledValue = UnityEngine.Random.Range(range.minValue, range.maxValue + 1);
            AddStat(range.statType, rolledValue);
        }

        foreach (SecretEquipmentStatRange secretRange in secretStatRanges)
        {
            float roll = UnityEngine.Random.Range(0f, 100f);

            if (roll <= secretRange.chancePercent)
            {
                int rolledValue = UnityEngine.Random.Range(secretRange.minValue, secretRange.maxValue + 1);
                AddStat(secretRange.statType, rolledValue);
                Debug.Log($"Secret stat rolled on {itemName}: +{rolledValue} {secretRange.statType}");
            }
        }

        progress = NewProgress(Stats, EquipmentRarity.Common);
        quantity = 1;
    }

    internal void Craft(EquipmentRarity rarity, float multiplier, int primaryGain)
    {
        var stats = DefinitionStats.WithQuality(multiplier, primaryGain, enhancementStat);
        LoadRolledData(Guid.NewGuid().ToString("N"), stats.attack, stats.defense, stats.health, stats.energy, stats.speed,
            NewProgress(stats, rarity));
    }

    internal EquipmentInstanceProgress CaptureProgress()
    {
        EnsureProgress();
        return progress;
    }

    internal void EnsureProgress()
    {
        if (progress == null || progress.version == 0) progress = NewProgress(Stats, EquipmentRarity.Common);
    }

    EquipmentInstanceProgress NewProgress(EquipmentStats stats, EquipmentRarity rarity) => new()
    {
        version = 1, rarity = rarity, baseStats = stats, enhancementStat = enhancementStat,
        bonusPerRank = Mathf.Max(1, enhancementBonusPerRank)
    };

    public EquipmentStats StatsAtRank(int rank) => CaptureProgress().AtRank(rank);

    internal void SetRank(int rank)
    {
        EnsureProgress();
        progress.enhancementRank = rank;
        SetStats(progress.AtRank(rank));
    }

    internal void SetLocked(bool locked)
    {
        EnsureProgress();
        progress.locked = locked;
    }

    public void AddStat(EquipmentStatType statType, int amount)
    {
        switch (statType)
        {
            case EquipmentStatType.Attack:
                attackBonus += amount;
                break;

            case EquipmentStatType.Defense:
                defenseBonus += amount;
                break;

            case EquipmentStatType.MaxHealth:
                maxHealthBonus += amount;
                break;

            case EquipmentStatType.MaxEnergy:
                maxEnergyBonus += amount;
                break;

            case EquipmentStatType.Speed:
                speedBonus += amount;
                break;
        }
    }

    public string GetStatDescription()
        => Describe(Stats, "\n");

    public static string Describe(EquipmentStats stats, string separator = " · ")
    {
        List<string> lines = new List<string>();
        Add(stats.attack, "ATK"); Add(stats.defense, "DEF"); Add(stats.health, "HP");
        Add(stats.energy, "Energy"); Add(stats.speed, "SPD");

        if (lines.Count == 0)
            return "No bonus stats.";

        return string.Join(separator, lines);

        void Add(int value, string label)
        {
            if (value != 0) lines.Add(value.ToString("+0;-0") + " " + label);
        }
    }

    public void LoadRolledData(
        string savedInstanceId,
        int savedAttack,
        int savedDefense,
        int savedMaxHealth,
        int savedMaxEnergy,
        int savedSpeed,
        EquipmentInstanceProgress savedProgress = null)
    {
        uniqueInstanceId = savedInstanceId;
        hasBeenRolled = true;

        var oldStats = new EquipmentStats { attack = savedAttack, defense = savedDefense, health = savedMaxHealth,
            energy = savedMaxEnergy, speed = savedSpeed };
        progress = savedProgress?.version > 0 ? savedProgress : NewProgress(oldStats, EquipmentRarity.Common);
        SetStats(progress.AtRank(progress.enhancementRank));
        quantity = 1;
    }

    void SetStats(EquipmentStats stats)
    {
        attackBonus = stats.attack; defenseBonus = stats.defense; maxHealthBonus = stats.health;
        maxEnergyBonus = stats.energy; speedBonus = stats.speed;
    }
}

public enum EquipmentType
{
    Helm,
    Chest,
    Hand,
    Foot
}

[Serializable]
public class EquipmentStatRange
{
    public EquipmentStatType statType;
    public int minValue;
    public int maxValue;
}

[Serializable]
public class SecretEquipmentStatRange
{
    public EquipmentStatType statType;
    public int minValue;
    public int maxValue;

    [Range(0f, 100f)]
    public float chancePercent = 5f;
}
