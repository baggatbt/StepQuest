using System;
using System.Text.Json;
using StepQuest.Adventure;

public static class TrainingLedgerChecks
{
    public static void Run()
    {
        var steps = StepLedger.FromLegacy(2000, 0, false);
        steps.Credit(3000);
        var training = new TrainingLedger();
        var strength = Goal("Knight", TrainingCategory.Strength, 1, 500);
        var defense = Goal("Buffmage", TrainingCategory.Defense, 1, 600);
        Check(training.Activate(strength, steps.earned), "A fresh slot can be assigned.");
        Check(steps.bank == 5000 && training.Progress(strength, steps.earned) == 0, "Existing bank and lifetime steps are excluded.");
        steps.Credit(125);
        Check(steps.bank == 5125 && training.Progress(strength, steps.earned) == 125, "New walking credits both the bank and training.");
        Check(steps.TrySpend(100) && training.Progress(strength, steps.earned) == 125, "Spending never advances or reduces training.");
        Check(!training.Activate(strength, steps.earned) && training.Progress(strength, steps.earned) == 125, "Re-selecting a running assignment retains its cursor.");
        Check(training.Activate(defense, steps.earned) && training.Active == defense, "A second hero uses the same slot.");
        steps.Credit(60);
        Check(training.Progress(strength, steps.earned) == 125 && training.Progress(defense, steps.earned) == 60, "Only the active hero advances.");
        Check(training.Activate(strength, steps.earned) && training.Progress(strength, steps.earned) == 125, "A paused assignment resumes without waiting-credit.");

        var json = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
        training = JsonSerializer.Deserialize<TrainingLedger>(JsonSerializer.Serialize(training, json), json);
        strength = training.Find("Knight", TrainingCategory.Strength, 1);
        defense = training.Find("Buffmage", TrainingCategory.Defense, 1);
        Check(training.Active == strength && training.Progress(defense, steps.earned) == 60, "Relaunch preserves active and paused assignments.");
        Check(training.Progress(strength, steps.earned) == 125, "Relaunch does not replay walking.");
        steps.Credit(1000);
        Check(training.Progress(strength, steps.earned) == 500, "Catch-up stops at completion pending claim.");
        Check(training.Activate(defense, steps.earned), "A ready rank can be set aside for later claim.");
        Check(training.Progress(strength, steps.earned) == 500 && !training.Activate(strength, steps.earned), "A ready rank cannot receive further steps.");
        training.ClearClaimed(strength);
        Check(training.Active == defense, "Claiming a paused rank leaves the active hero unchanged.");
        var nextStrength = Goal("Knight", TrainingCategory.Strength, 2, 1000);
        Check(training.Activate(nextStrength, steps.earned) && training.Progress(nextStrength, steps.earned) == 0, "A manually started next rank gets a new baseline.");
        training.ClearClaimed(nextStrength);
        Check(training.Active == null, "Claiming the active rank frees the shared slot.");
        Console.WriteLine("PASS: 16 shared training ledger checks.");

        // A Phase 6 save stores the active cursor at the root of the ledger.
        training = JsonSerializer.Deserialize<TrainingLedger>(
            "{\"activeHeroId\":\"Knight\",\"activeCategory\":0,\"activeRank\":1,\"startedAt\":1000," +
            "\"goals\":[{\"heroId\":\"Knight\",\"category\":0,\"rank\":1,\"requiredSteps\":500,\"bonus\":1,\"retainedSteps\":50}]} ", json);
        strength = training.Find("Knight", TrainingCategory.Strength, 1);
        defense = Goal("Buffmage", TrainingCategory.Defense, 1, 600);
        Check(training.ActiveAt(0) == strength && training.Progress(strength, 1125) == 175, "A legacy cursor migrates intact.");
        Check(training.Activate(defense, 1125, 1) && training.Progress(defense, 1125) == 0, "An unlocked slot starts at today's cursor.");
        Check(!training.Activate(strength, 1125, 1), "A running rank cannot occupy both slots.");
        Check(training.Progress(strength, 1225) == 275 && training.Progress(defense, 1225) == 100, "The same new walk advances both ranks.");
        var agility = Goal("Knight", TrainingCategory.Agility, 1, 800);
        Check(training.Activate(agility, 1225, 1), "Only the chosen assignment switches.");
        training = JsonSerializer.Deserialize<TrainingLedger>(JsonSerializer.Serialize(training, json), json);
        Check(training.ActiveAt(0).category == TrainingCategory.Strength && training.ActiveAt(1).category == TrainingCategory.Agility &&
            training.Progress(training.Find("Buffmage", TrainingCategory.Defense, 1), 1325) == 100,
            "Both slots persist and the paused assignment keeps its earned progress.");
        training.ClearClaimed(training.ActiveAt(1));
        Check(training.ActiveAt(1) == null && training.ActiveAt(0) != null, "Claiming a rank only frees its own slot.");
        Console.WriteLine("PASS: 7 launch training-slot and migration checks.");
    }

    private static TrainingGoal Goal(string heroId, TrainingCategory category, int rank, int requiredSteps)
    {
        return new TrainingGoal { heroId = heroId, category = category, rank = rank, requiredSteps = requiredSteps, bonus = 1 };
    }

    private static void Check(bool condition, string message)
    {
        if (!condition) throw new Exception(message);
    }
}
