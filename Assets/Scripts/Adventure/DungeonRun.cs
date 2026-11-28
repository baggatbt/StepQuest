using System;
using System.Collections.Generic;

namespace StepQuest.Adventure
{
    [Serializable]
    public sealed class DungeonVitals
    {
        public string heroId;
        public int health;
        public int energy;
    }

    [Serializable]
    public sealed class DungeonRun
    {
        public string id;
        public string dungeonId;
        public int encounterIndex;
        public string creatureId;
        public List<DungeonVitals> party = new();
        public List<DungeonSupply> supplies = new();

        public bool TryAdvance(int expectedIndex, List<DungeonVitals> checkpoint)
        {
            if (encounterIndex != expectedIndex || checkpoint == null || checkpoint.Count != party.Count)
                return false;
            party = checkpoint;
            encounterIndex++;
            return true;
        }
    }

    [Serializable]
    public sealed class DungeonSupply
    {
        public int itemId;
        public int remaining;
    }

    [Serializable]
    public sealed class DungeonSupplyUse
    {
        public string runId;
        public int encounterIndex;
        public int itemId;
        public int remaining;
        public DungeonVitals vitals;

        public void Apply(DungeonRun run)
        {
            if (run == null || vitals == null || run.id != runId || run.encounterIndex != encounterIndex) return;
            var packed = run.supplies.Find(entry => entry.itemId == itemId);
            int index = run.party.FindIndex(entry => entry.heroId == vitals.heroId);
            if (packed == null || index < 0) return;
            packed.remaining = remaining;
            run.party[index] = vitals;
        }
    }
}
