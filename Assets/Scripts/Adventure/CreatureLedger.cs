using System;
using System.Collections.Generic;

namespace StepQuest.Adventure
{
    [Serializable]
    public sealed class CreatureRecord
    {
        public string speciesId;
        public int familiarity;
        public bool tamed;
        public long bondSteps;
    }

    [Serializable]
    public sealed class CreatureLedger
    {
        public List<CreatureRecord> species = new();
        public string selectedSpeciesId;
        public long selectedAt;

        public CreatureRecord Find(string id) => species.Find(entry => entry.speciesId == id);
        public int Familiarity(string id) => Find(id)?.familiarity ?? 0;

        public void RaiseFamiliarity(string id, int enough)
        {
            if (string.IsNullOrEmpty(id) || enough <= 0) return;
            var entry = Find(id);
            if (entry == null)
            {
                entry = new CreatureRecord { speciesId = id };
                species.Add(entry);
            }
            entry.familiarity = Math.Max(entry.familiarity, enough);
        }

        public long BondSteps(string id, long earned)
        {
            var entry = Find(id);
            if (entry == null || !entry.tamed) return 0;
            return entry.bondSteps + (selectedSpeciesId == id ? Math.Max(0, earned - selectedAt) : 0);
        }

        public bool Select(string id, long earned)
        {
            if (string.IsNullOrEmpty(id)) id = null;
            if (selectedSpeciesId == id || (id != null && Find(id)?.tamed != true)) return false;
            var previous = Find(selectedSpeciesId);
            if (previous != null) previous.bondSteps = BondSteps(previous.speciesId, earned);
            selectedSpeciesId = id;
            selectedAt = earned;
            return true;
        }
    }
}
