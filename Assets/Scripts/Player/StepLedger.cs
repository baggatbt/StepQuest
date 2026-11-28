using System;
using StepQuest.Adventure;

[Serializable]
public sealed class StepLedger
{
    public int bank;
    public long earned;
    public int sensorTotal = -1;
    public int sensorBoot = -1;
    public FarmAssignment farm;
    public IdleFarmLedger idleFarms = new();
    public CreatureLedger creatures = new();
    public DungeonRun dungeon;

    public static StepLedger FromLegacy(int balance, int cursor, bool hasHardwareCounter)
    {
        return new StepLedger
        {
            bank = Math.Max(0, balance),
            sensorTotal = hasHardwareCounter && cursor > 0 ? cursor : -1
        };
    }

    // False means the sample made no change and needs no save.
    public bool AcceptReading(int total, int boot, out int credit)
    {
        credit = 0;
        if (total < 0) return false;

        if (sensorTotal >= 0)
        {
            if (sensorBoot >= 0 && boot >= 0 && boot != sensorBoot)
                credit = total;
            else if (total >= sensorTotal)
                credit = total - sensorTotal;
            else if (sensorBoot >= 0 || boot < 0)
                return false;
            // A legacy cursor has no boot identity. Rebase a lower first reading without granting it again.
        }

        if (total == sensorTotal && (boot < 0 || boot == sensorBoot)) return false;
        sensorTotal = total;
        if (boot >= 0) sensorBoot = boot;
        Credit(credit);
        return true;
    }

    public void Credit(int amount)
    {
        if (amount <= 0) return;
        bank = (int)Math.Min(int.MaxValue, (long)bank + amount);
        earned += amount;
    }

    public bool TrySpend(int amount)
    {
        if (amount <= 0 || amount > bank) return false;
        bank -= amount;
        return true;
    }

    public bool TryStartFarm(FarmAssignment assignment)
    {
        if (farm != null || string.IsNullOrEmpty(assignment?.id) || !TrySpend(assignment.stepCost)) return false;
        farm = assignment;
        return true;
    }

    public bool ClearFarm(string id)
    {
        if (farm == null || string.IsNullOrEmpty(id) || farm.id != id) return false;
        farm = null;
        return true;
    }

    public bool TryTameCreature(string id, int familiarityRequired, int stepCost)
    {
        var entry = creatures.Find(id);
        if (entry == null || entry.tamed || entry.familiarity < familiarityRequired || !TrySpend(stepCost)) return false;
        entry.tamed = true;
        return true;
    }

    public bool TryStartDungeon(DungeonRun run, int stepCost)
    {
        if (dungeon != null || string.IsNullOrEmpty(run?.id) || !TrySpend(stepCost)) return false;
        dungeon = run;
        return true;
    }

    public bool ClearDungeon(string id)
    {
        if (dungeon == null || string.IsNullOrEmpty(id) || dungeon.id != id) return false;
        dungeon = null;
        return true;
    }
}
