using System;
using System.Text.Json;

static class EquipmentProgressionChecks
{
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static void Run()
    {
        var stats = new EquipmentStats { attack = 2, speed = -1, defense = 1 };
        Check(stats.WithQuality(1, 0, EquipmentStatType.Attack).attack == 2, "Common preserves its definition stats.");
        Check(stats.WithQuality(1.15f, 1, EquipmentStatType.Attack).attack == 3, "Rare improves even a low stat.");
        var quality = stats.WithQuality(1.5f, 3, EquipmentStatType.Attack);
        Check(quality.attack == 5 && quality.speed == -1, "Legendary boosts positives and preserves the speed penalty.");
        var instance = new EquipmentInstanceProgress { version = 1, baseStats = quality, bonusPerRank = 1,
            rarity = EquipmentRarity.Legendary, enhancementRank = 4, locked = true };
        Check(instance.AtRank(4).attack == 9 && instance.AtRank(0).attack == 5, "Enhancement is separate from the roll.");
        var json = new JsonSerializerOptions { IncludeFields = true };
        var saved = JsonSerializer.Deserialize<EquipmentInstanceProgress>(JsonSerializer.Serialize(instance, json), json);
        Check(saved.rarity == instance.rarity && saved.locked && saved.AtRank(saved.enhancementRank).attack == 9 &&
            saved.AtRank(saved.enhancementRank).speed == -1, "Instance fields round trip without rerolling or accumulation.");
        Console.WriteLine("PASS: 5 equipment quality and enhancement checks.");
        var starter = new EquipmentRarityOdds { common = 100 };
        for (int ticket = 0; ticket < 100; ticket++)
            Check(starter.Pick(ticket) == EquipmentRarity.Common, "The first smith never rolls a higher rarity.");
        var later = new EquipmentRarityOdds { common = 40, rare = 35, epic = 23, legendary = 2 };
        Check(later.Pick(39) == EquipmentRarity.Common && later.Pick(40) == EquipmentRarity.Rare &&
            later.Pick(75) == EquipmentRarity.Epic && later.Pick(98) == EquipmentRarity.Legendary,
            "Rarity bands meet at the correct ticket boundaries.");
        Check(!(new EquipmentRarityOdds { common = 101, rare = -1 }).IsValid &&
            !(new EquipmentRarityOdds { common = 99 }).IsValid, "Invalid odds cannot be used.");
        Console.WriteLine("PASS: rarity distribution validation and all 100 Level 1 tickets.");
    }
}
