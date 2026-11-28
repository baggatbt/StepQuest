using System;

public enum EquipmentRarity { Common, Rare, Epic, Legendary }
public enum EquipmentStatType { Attack, Defense, MaxHealth, MaxEnergy, Speed }

[Serializable]
public struct EquipmentRarityOdds
{
    public int common, rare, epic, legendary;
    public bool IsValid => common >= 0 && rare >= 0 && epic >= 0 && legendary >= 0 &&
        (long)common + rare + epic + legendary == 100;

    public EquipmentRarity Pick(int ticket)
    {
        if (!IsValid || ticket < 0 || ticket >= 100) throw new ArgumentOutOfRangeException(nameof(ticket));
        if (ticket < common) return EquipmentRarity.Common;
        if (ticket < common + rare) return EquipmentRarity.Rare;
        return ticket < common + rare + epic ? EquipmentRarity.Epic : EquipmentRarity.Legendary;
    }
}

[Serializable]
public struct EquipmentStats
{
    public int attack, defense, health, energy, speed;

    public int Get(EquipmentStatType stat) => stat switch
    {
        EquipmentStatType.Attack => attack, EquipmentStatType.Defense => defense,
        EquipmentStatType.MaxHealth => health, EquipmentStatType.MaxEnergy => energy,
        EquipmentStatType.Speed => speed, _ => 0
    };

    public void Add(EquipmentStatType stat, int value)
    {
        switch (stat)
        {
            case EquipmentStatType.Attack: attack += value; break;
            case EquipmentStatType.Defense: defense += value; break;
            case EquipmentStatType.MaxHealth: health += value; break;
            case EquipmentStatType.MaxEnergy: energy += value; break;
            case EquipmentStatType.Speed: speed += value; break;
        }
    }

    public EquipmentStats WithQuality(float multiplier, int minimumPrimaryGain, EquipmentStatType preferredStat)
    {
        var result = this;
        var primary = preferredStat;
        foreach (EquipmentStatType stat in Enum.GetValues(typeof(EquipmentStatType)))
        {
            int value = Get(stat);
            if (Get(primary) <= 0 && value > 0) primary = stat;
            if (value > 0) result.Add(stat, (int)Math.Round(value * Math.Max(1, multiplier), MidpointRounding.AwayFromZero) - value);
        }
        if (Get(primary) > 0) result.Add(primary, Math.Max(0, minimumPrimaryGain - (result.Get(primary) - Get(primary))));
        return result;
    }
}

[Serializable]
public sealed class EquipmentInstanceProgress
{
    public int version;
    public EquipmentRarity rarity;
    public int enhancementRank;
    public bool locked;
    public EquipmentStats baseStats;
    public EquipmentStatType enhancementStat;
    public int bonusPerRank;

    public EquipmentStats AtRank(int rank)
    {
        var result = baseStats;
        result.Add(enhancementStat, Math.Max(0, rank) * Math.Max(0, bonusPerRank));
        return result;
    }
}
