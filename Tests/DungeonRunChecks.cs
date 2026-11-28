using System;
using System.Collections.Generic;
using System.Text.Json;
using StepQuest.Adventure;

static class DungeonRunChecks
{
    static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }

    public static void Run()
    {
        var ledger = new StepLedger { bank = 650 };
        var run = new DungeonRun { id = "first", dungeonId = "watchtower", creatureId = "Goblin" };
        run.party.Add(new DungeonVitals { heroId = "Knight", health = 20, energy = 6 });
        Check(!ledger.TryStartDungeon(run, 700) && ledger.dungeon == null && ledger.bank == 650,
            "An unaffordable expedition should leave the bank and save untouched.");
        Check(ledger.TryStartDungeon(run, 400) && ledger.bank == 250, "Entry should debit steps once.");
        Check(!ledger.TryStartDungeon(run, 100) && ledger.bank == 250, "An existing expedition should prevent a second payment.");
        var checkpoint = new List<DungeonVitals> { new() { heroId = "Knight", health = 11, energy = 3 } };
        Check(run.TryAdvance(0, checkpoint) && ledger.bank == 250, "Advancing should preserve the bank.");
        Check(!run.TryAdvance(0, checkpoint) && run.encounterIndex == 1, "An already settled encounter cannot advance the run again.");

        var options = new JsonSerializerOptions { IncludeFields = true };
        var restored = JsonSerializer.Deserialize<StepLedger>(JsonSerializer.Serialize(ledger, options), options);
        Check(restored.dungeon.encounterIndex == 1 && restored.dungeon.party[0].health == 11 &&
            restored.dungeon.party[0].energy == 3 && restored.dungeon.creatureId == "Goblin" && restored.bank == 250,
            "A checkpoint should retain the paid balance, encounter, party vitals and creature after reload.");
        Check(!restored.ClearDungeon("old") && restored.dungeon != null, "An old result must not clear another run.");
        Check(restored.ClearDungeon("first") && restored.bank == 250 && restored.dungeon == null,
            "Ending a paid expedition should clear the checkpoint without touching the bank.");
        Console.WriteLine("Dungeon run checks passed (8).");
    }
}
