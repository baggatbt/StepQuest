using System;
using System.Collections.Generic;

namespace StepQuest.Adventure
{
    [Serializable]
    public sealed class FarmAssignment
    {
        public string id;
        public string huntId;
        public string title;
        public int stepCost;
        public int experience;
        public int gold;
        public int materialId;
        public int materialQuantity;
        public string speciesId;
        public int familiarity;
        public List<string> heroIds = new();
        public long startsAtUtc;
        public long endsAtUtc;

        public long RemainingSeconds(long utcNow)
        {
            return endsAtUtc - Math.Max(startsAtUtc, Math.Min(endsAtUtc, utcNow));
        }

        public bool IsReady(long utcNow) => RemainingSeconds(utcNow) == 0;
    }
}
