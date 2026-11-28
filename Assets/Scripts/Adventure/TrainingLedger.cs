using System;
using System.Collections.Generic;

namespace StepQuest.Adventure
{
    public enum TrainingCategory { Strength, Endurance, Defense, Agility }

    [Serializable]
    public sealed class TrainingGoal
    {
        public string heroId;
        public TrainingCategory category;
        public int rank;
        public int requiredSteps;
        public int bonus;
        public int retainedSteps;
    }

    [Serializable]
    public sealed class TrainingSlot
    {
        public string heroId;
        public TrainingCategory category;
        public int rank;
        public long startedAt;
    }

    [Serializable]
    public sealed class TrainingLedger
    {
        public List<TrainingGoal> goals = new();
        public List<TrainingSlot> slots = new();
        // Phase 3–6 saved the assignment on the ledger itself.
        public string activeHeroId;
        public TrainingCategory activeCategory;
        public int activeRank;
        public long startedAt;

        public TrainingGoal Active => ActiveAt(0);

        TrainingSlot SlotAt(int index)
        {
            slots ??= new();
            while (slots.Count <= index) slots.Add(new TrainingSlot());
            var slot = slots[index] ??= new TrainingSlot();
            if (index == 0 && !string.IsNullOrEmpty(activeHeroId))
            {
                if (string.IsNullOrEmpty(slot.heroId))
                {
                    slot.heroId = activeHeroId;
                    slot.category = activeCategory;
                    slot.rank = activeRank;
                    slot.startedAt = startedAt;
                }
                activeHeroId = null;
            }
            return slot;
        }

        public TrainingGoal ActiveAt(int index)
        {
            var slot = SlotAt(index);
            return string.IsNullOrEmpty(slot.heroId) ? null : Find(slot.heroId, slot.category, slot.rank);
        }

        public int ActiveSlot(TrainingGoal goal)
        {
            if (goal == null) return -1;
            SlotAt(0);
            return slots.FindIndex(slot => slot != null && slot.heroId == goal.heroId &&
                slot.category == goal.category && slot.rank == goal.rank);
        }

        public TrainingGoal Find(string heroId, TrainingCategory category, int rank)
        {
            return goals.Find(goal => goal.heroId == heroId && goal.category == category && goal.rank == rank);
        }

        public int Progress(TrainingGoal goal, long lifetimeSteps)
        {
            if (goal == null) return 0;
            int index = ActiveSlot(goal);
            long earned = index >= 0 ? Math.Max(0, lifetimeSteps - slots[index].startedAt) : 0;
            return (int)Math.Min(goal.requiredSteps, goal.retainedSteps + Math.Min(earned, goal.requiredSteps));
        }

        public bool Activate(TrainingGoal goal, long lifetimeSteps, int index = 0)
        {
            if (index < 0 || goal == null || ActiveSlot(goal) >= 0 || Progress(goal, lifetimeSteps) >= goal.requiredSteps) return false;

            var previous = ActiveAt(index);
            if (previous != null) previous.retainedSteps = Progress(previous, lifetimeSteps);
            if (!goals.Contains(goal))
            {
                goals.RemoveAll(saved => saved.heroId == goal.heroId && saved.category == goal.category);
                goals.Add(goal);
            }
            var slot = SlotAt(index);
            slot.heroId = goal.heroId;
            slot.category = goal.category;
            slot.rank = goal.rank;
            slot.startedAt = lifetimeSteps;
            return true;
        }

        public void ClearClaimed(TrainingGoal goal)
        {
            int index = ActiveSlot(goal);
            if (index >= 0) slots[index].heroId = null;
            goals.Remove(goal);
        }
    }
}
