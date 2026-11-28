using System;
using System.Text.Json;
using StepQuest.Adventure;

public static class CreatureLedgerChecks
{
    public static void Run()
    {
        var steps = new StepLedger();
        steps.Credit(1500);
        Check(!steps.TryTameCreature("Goblin", 3, 250) && steps.bank == 1500, "Familiarity gates the payment.");
        steps.creatures.RaiseFamiliarity("Goblin", 3);
        steps.creatures.RaiseFamiliarity("Goblin", 3);
        Check(steps.creatures.Familiarity("Goblin") == 3, "Replaying a reward destination is idempotent.");
        Check(steps.TryTameCreature("Goblin", 3, 250) && steps.bank == 1250, "Taming spends exactly the authored cost.");
        Check(!steps.TryTameCreature("Goblin", 3, 250) && steps.bank == 1250, "A tamed species cannot be purchased twice.");
        Check(!steps.creatures.Select("Slime", steps.earned), "Only tamed species can be selected.");
        Check(steps.creatures.Select("Goblin", steps.earned) && steps.creatures.BondSteps("Goblin", steps.earned) == 0,
            "Selecting excludes earlier earned and banked steps.");
        steps.Credit(150);
        Check(steps.creatures.BondSteps("Goblin", steps.earned) == 150, "New walking advances the selected species and bank.");
        steps.creatures.RaiseFamiliarity("Slime", 3);
        Check(steps.TryTameCreature("Slime", 3, 300) && steps.creatures.BondSteps("Goblin", steps.earned) == 150,
            "Taming a different creature does not change selected bonding.");
        Check(steps.creatures.Select("Slime", steps.earned), "A second species takes the same slot.");
        steps.Credit(200);
        Check(steps.creatures.BondSteps("Goblin", steps.earned) == 150 && steps.creatures.BondSteps("Slime", steps.earned) == 200,
            "Switching retains previous bond and isolates the new steps.");
        var options = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
        steps = JsonSerializer.Deserialize<StepLedger>(JsonSerializer.Serialize(steps, options), options);
        Check(steps.creatures.selectedSpeciesId == "Slime" && steps.creatures.Find("Goblin").tamed &&
            steps.creatures.BondSteps("Slime", steps.earned) == 200, "Reload preserves ownership, selection and its cursor.");
        Check(steps.creatures.Select(null, steps.earned), "The companion slot can be emptied.");
        steps.Credit(100);
        Check(steps.creatures.BondSteps("Slime", steps.earned) == 200 && steps.creatures.BondSteps("Goblin", steps.earned) == 150,
            "Walking with no selected species advances neither bond.");
        Console.WriteLine("PASS: 13 creature familiarity, taming and bond checks.");
    }

    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
