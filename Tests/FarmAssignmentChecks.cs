using System;
using System.Text.Json;
using StepQuest.Adventure;

public static class FarmAssignmentChecks
{
    public static void Run()
    {
        var ledger = new StepLedger();
        var farm = new FarmAssignment
        {
            id = "first",
            huntId = "forest-road",
            stepCost = 200,
            startsAtUtc = 1000,
            endsAtUtc = 2800
        };
        Check(!ledger.TryStartFarm(farm) && ledger.farm == null, "An unaffordable assignment is rejected.");
        ledger.Credit(500);
        Check(ledger.TryStartFarm(farm) && ledger.bank == 300 && ledger.earned == 500, "Starting charges only the bank.");
        Check(!ledger.TryStartFarm(farm) && ledger.bank == 300, "Repeated start does not duplicate the charge.");
        Check(!farm.IsReady(2799) && farm.IsReady(2800), "The end time is the collection boundary.");
        Check(farm.RemainingSeconds(950) == 1800 && farm.RemainingSeconds(3000) == 0, "Clock changes cannot create negative or excess remaining time.");
        Check(ledger.TrySpend(100) && ledger.farm == farm, "The bank stays available for active hunts.");

        var json = new JsonSerializerOptions { IncludeFields = true };
        ledger = JsonSerializer.Deserialize<StepLedger>(JsonSerializer.Serialize(ledger, json), json);
        Check(ledger.farm.id == "first" && ledger.bank == 200 && ledger.farm.IsReady(3000), "The paid assignment and end time survive reload.");
        Check(!ledger.ClearFarm("stale"), "A stale collection cannot clear the current slot.");
        Check(ledger.ClearFarm("first") && !ledger.ClearFarm("first") && ledger.bank == 200, "Clearing the same receipt twice has no effect.");
        Console.WriteLine("PASS: 9 farming timing and payment checks.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
