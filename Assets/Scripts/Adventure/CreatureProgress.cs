using UnityEngine;

namespace StepQuest.Adventure
{
    public static class CreatureProgress
    {
        static CreatureCatalog catalog;
        public static CreatureCatalog Catalog => catalog != null ? catalog :
            (catalog = Resources.Load<CreatureCatalog>("Adventure/CreatureCatalog"));

        public static CreatureDefinition Find(string id) => Catalog?.creatures.Find(creature => creature.speciesId == id);
        public static CreatureDefinition Selected => Find(PlayerData.Instance?.Creatures.selectedSpeciesId);
        public static int Familiarity(string id) => PlayerData.Instance?.Creatures.Familiarity(id) ?? 0;
        public static bool IsTamed(string id) => PlayerData.Instance?.Creatures.Find(id)?.tamed == true;
        public static long BondSteps(string id)
        {
            var player = PlayerData.Instance;
            return player != null ? player.Creatures.BondSteps(id, player.LifetimeSteps) : 0;
        }

        public static bool TryTame(string id, out string error)
        {
            var creature = Find(id);
            var player = PlayerData.Instance;
            if (creature == null || player == null || !InVillage())
            {
                error = "Tame creatures at the Creature Lodge.";
                return false;
            }
            if (IsTamed(id) || Familiarity(id) < creature.familiarityRequired)
            {
                error = IsTamed(id) ? "This creature is already tamed." : "Earn more familiarity first.";
                return false;
            }
            player.SyncWalkingSteps();
            if (!player.TryTameCreature(creature))
            {
                error = "Walk to earn more steps.";
                return false;
            }
            error = null;
            return true;
        }

        public static bool TrySelect(string id, out string error)
        {
            var player = PlayerData.Instance;
            if (player == null || !InVillage() || (!string.IsNullOrEmpty(id) && (Find(id) == null || !IsTamed(id))))
            {
                error = "Choose a tamed creature at the Creature Lodge.";
                return false;
            }
            if (!player.SyncWalkingSteps() && Application.platform == RuntimePlatform.Android)
            {
                error = "Waiting for your phone's step counter.";
                return false;
            }
            if (!player.SelectCreature(id))
            {
                error = "The creature slot already has this selection.";
                return false;
            }
            error = null;
            return true;
        }

        static bool InVillage() =>
            GameManager.Instance != null && !GameManager.Instance.InDungeonRun && !AdventureProgress.InStandaloneBattle && !DungeonProgress.InBattle;
    }
}
