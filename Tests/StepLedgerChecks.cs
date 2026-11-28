using System;
using System.Text.Json;

public static class StepLedgerChecks
{
    public static void Run()
    {
        var steps = new StepLedger();
        Check(!steps.AcceptReading(-1, 8, out _), "Waiting for Android's first sample changes nothing.");
        Check(steps.AcceptReading(2000, 8, out int credit) && credit == 0, "First sample establishes the baseline.");
        Check(steps.AcceptReading(2300, 8, out credit) && credit == 300, "The live delta is credited.");
        Check(steps.bank == 300 && steps.earned == 300, "Walking advances both balances by the same delta.");
        Check(!steps.AcceptReading(2300, 8, out _), "Polling the same sample does not award steps.");
        Check(!steps.AcceptReading(0, 8, out _), "An older sample cannot lower the current boot's cursor.");
        Check(!steps.TrySpend(-100) && !steps.TrySpend(301), "Invalid and unaffordable spends leave the bank intact.");
        Check(steps.TrySpend(100) && steps.bank == 200 && steps.earned == 300, "Spending changes only the bank.");

        var options = new JsonSerializerOptions { IncludeFields = true };
        steps = JsonSerializer.Deserialize<StepLedger>(JsonSerializer.Serialize(steps, options), options);
        Check(steps.bank == 200 && steps.earned == 300, "Reload preserves the bank and lifetime total.");
        Check(!steps.AcceptReading(2300, 8, out _), "Reload does not credit the last saved reading.");
        Check(steps.AcceptReading(2400, 8, out credit) && credit == 100, "A later sample catches up from the saved cursor.");
        Check(steps.AcceptReading(2500, 9, out credit) && credit == 2500, "A detected reboot can have a larger cumulative reading.");
        Check(steps.AcceptReading(0, 10, out credit) && credit == 0, "A real zero on a new boot establishes its cursor.");
        Check(steps.AcceptReading(10, 10, out credit) && credit == 10, "The first increment after a zero is credited.");

        var legacy = StepLedger.FromLegacy(975, 9050, true);
        Check(legacy.bank == 975 && legacy.earned == 0, "Legacy bank is retained and lifetime starts at migration.");
        Check(legacy.AcceptReading(9400, 5, out credit) && credit == 350 && legacy.bank == 1325,
            "Migration credits only new steps and removes the old town cap.");
        legacy = StepLedger.FromLegacy(975, 9050, true);
        Check(legacy.AcceptReading(22, 5, out credit) && credit == 0 && legacy.bank == 975,
            "A lower first legacy sample is rebased without replaying steps.");
        var debug = StepLedger.FromLegacy(975, 9050, false);
        debug.Credit(100);
        Check(debug.bank == 1075 && debug.earned == 100 && debug.sensorTotal == -1,
            "Editor simulation runs through walking credit without changing the hardware cursor.");
        Console.WriteLine("PASS: 18 StepQuest step ledger checks.");
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
