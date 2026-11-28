using System;
using System.Collections.Generic;

namespace StepQuest.Adventure
{
    [Serializable]
    public sealed class IdleFarmTarget
    {
        public int steps;
        public int completionBonus;
    }

    [Serializable]
    public sealed class FarmFractions
    {
        public long gold, experience, material, familiarity;
    }

    [Serializable]
    public sealed class IdleFarmAssignment
    {
        public string id, heroId, huntId, speciesId;
        public long startedAt;
        public int target, completionBonus, cycle, materialId, rateSteps;
        public int gold, experience, material, familiarity;
        public FarmFractions fractions = new();

        public int Progress(long lifetime) => (int)Math.Min(target, Math.Max(0, lifetime - startedAt));

        public IdleFarmYield Quote(long lifetime)
        {
            int steps = Progress(lifetime);
            long multiplier = steps == target ? 100L + completionBonus : 100L;
            long denominator = Math.Max(1, rateSteps) * 100L;
            FarmFractions prior = fractions ?? new FarmFractions();
            long goldValue = steps * (long)gold * multiplier + prior.gold;
            long xpValue = steps * (long)experience * multiplier + prior.experience;
            long materialValue = steps * (long)material * multiplier + prior.material;
            long familiarityValue = steps * (long)familiarity * multiplier + prior.familiarity;
            return new IdleFarmYield
            {
                gold = (int)Math.Min(int.MaxValue, goldValue / denominator),
                experience = (int)Math.Min(int.MaxValue, xpValue / denominator),
                material = (int)Math.Min(int.MaxValue, materialValue / denominator),
                familiarity = (int)Math.Min(int.MaxValue, familiarityValue / denominator),
                fractions = new FarmFractions { gold = goldValue % denominator, experience = xpValue % denominator,
                    material = materialValue % denominator, familiarity = familiarityValue % denominator }
            };
        }
    }

    public sealed class IdleFarmYield
    {
        public int gold, experience, material, familiarity;
        public FarmFractions fractions;
        public bool HasRewards => gold != 0 || experience != 0 || material != 0 || familiarity != 0;
    }

    [Serializable]
    public sealed class IdleFarmCarry
    {
        public string heroId, huntId;
        public int rateSteps;
        public FarmFractions fractions;
    }

    [Serializable]
    public sealed class IdleFarmLedger
    {
        public List<IdleFarmAssignment> assignments = new();
        public List<IdleFarmCarry> carried = new();

        public IdleFarmAssignment ForHero(string heroId) => assignments.Find(entry => entry.heroId == heroId);

        public bool Assign(IdleFarmAssignment assignment, long lifetime)
        {
            if (assignment == null || assignment.target <= 0 || assignment.rateSteps <= 0 ||
                string.IsNullOrEmpty(assignment.id) || ForHero(assignment.heroId) != null) return false;
            var prior = carried.Find(entry => entry.heroId == assignment.heroId && entry.huntId == assignment.huntId);
            if (prior != null)
            {
                if (prior.rateSteps == assignment.rateSteps) assignment.fractions = prior.fractions;
                carried.Remove(prior);
            }
            assignment.startedAt = lifetime;
            assignments.Add(assignment);
            return true;
        }

        public bool Settle(string id, int cycle, FarmFractions fractions, long lifetime, bool recall)
        {
            var assignment = assignments.Find(entry => entry.id == id);
            if (assignment == null || assignment.cycle != cycle) return false;
            if (recall)
            {
                carried.Add(new IdleFarmCarry { heroId = assignment.heroId, huntId = assignment.huntId,
                    rateSteps = assignment.rateSteps, fractions = fractions });
                assignments.Remove(assignment);
            }
            else
            {
                assignment.cycle++;
                assignment.startedAt = lifetime;
                assignment.fractions = fractions;
            }
            return true;
        }
    }
}
