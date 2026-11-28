using System;
using StepQuest.Adventure;

public static class IdleFarmLedgerChecks
{
    static void Require(bool condition, string description)
    {
        if (!condition) throw new Exception(description);
    }

    public static void Run()
    {
        var ledger = new IdleFarmLedger();
        var shortFarm = Farm("Knight", "short", 2000, 20);
        var longFarm = Farm("Archer", "long", 5000, 60);
        Require(ledger.Assign(shortFarm, 9000) && ledger.Assign(longFarm, 9000), "Two heroes can farm the same encounter concurrently.");
        Require(!ledger.Assign(Farm("Knight", "duplicate", 2000, 20), 9000), "Only one assignment per hero.");
        Require(shortFarm.Progress(9000) == 0 && !shortFarm.Quote(9000).HasRewards, "Earlier banked walking is excluded.");
        Require(shortFarm.Progress(11500) == 2000 && longFarm.Progress(11500) == 2500, "Both assignments use the same delta and respect their cap.");
        var shortPayout = shortFarm.Quote(11500);
        Require(shortPayout.gold == 6 && shortPayout.experience == 48 && shortPayout.material == 1, "Completed short rewards include their bonus.");
        Require(longFarm.Quote(11500).experience == 50, "Partial payout uses base rate.");
        Require(ledger.Settle("short", 0, shortPayout.fractions, 11500, false) &&
            !ledger.Settle("short", 0, shortPayout.fractions, 11500, false) &&
            shortFarm.Progress(11500) == 0, "Each claim is settled once and drops step overflow.");
        var partial = longFarm.Quote(11500);
        Require(ledger.Settle("long", 0, partial.fractions, 11500, true) && ledger.ForHero("Archer") == null, "Recall frees the hero.");
        var replacement = Farm("Archer", "replacement", 10000, 120);
        Require(ledger.Assign(replacement, 11500) && replacement.Progress(11500) == 0 &&
            replacement.fractions.material == partial.fractions.material, "Replacement starts at the new checkpoint and preserves only fractional earnings.");
        var maximum = Farm("Wizard", "max", 10000, 120).Quote(10000);
        Require(maximum.gold == 61 && maximum.experience == 440 && maximum.material == 12, "Long completion uses the full 120 percent bonus.");
        Console.WriteLine("Idle farming logic checks passed (10 assertions).");
    }

    static IdleFarmAssignment Farm(string hero, string id, int target, int bonus) => new()
    {
        heroId = hero, id = id, huntId = "forest-road", target = target, completionBonus = bonus,
        rateSteps = 1800, gold = 5, experience = 36, material = 1
    };
}
