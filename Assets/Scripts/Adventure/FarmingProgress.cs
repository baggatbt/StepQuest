using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StepQuest.Adventure
{
    public static class FarmingProgress
    {
        public static IEnumerable<IdleFarmAssignment> Assignments => PlayerData.Instance != null
            ? PlayerData.Instance.IdleFarms.assignments : Array.Empty<IdleFarmAssignment>();
        public static IdleFarmAssignment ForHero(string heroId) => PlayerData.Instance?.IdleFarms.ForHero(heroId);
        public static int Progress(IdleFarmAssignment assignment) => assignment?.Progress(PlayerData.Instance?.LifetimeSteps ?? 0) ?? 0;
        public static IdleFarmYield Rewards(IdleFarmAssignment assignment) => assignment.Quote(PlayerData.Instance.LifetimeSteps);
        public static bool OffersFarm(HuntDefinition hunt) => hunt != null && !hunt.disableFarming &&
            hunt.maximumHeroes == 1 && hunt.minimumHeroes <= 1 && hunt.idleYieldSteps > 0;

        public static string Blocker(HuntDefinition hunt, CharacterData hero)
        {
            var game = GameManager.Instance;
            if (game == null || !game.IsHeroAvailable(hero)) return "Hero is locked.";
            if (!OffersFarm(hunt) || !HuntProgress.IsUnlocked(hunt) || !HuntProgress.IsCompleted(hunt.id)) return "Clear this hunt first.";
            if (DungeonProgress.Current?.party.Any(member => member.heroId == hero.heroID) == true) return "On a dungeon expedition.";
            if (ForHero(hero.heroID) != null) return "Already farming.";
            if (!HuntProgress.HasSoloClear(hero.heroID, hunt.id)) return "Win this fight with this hero alone.";
            return null;
        }

        static bool AtVillage() => PlayerData.Instance != null && GameManager.Instance != null &&
            !AdventureProgress.InStandaloneBattle && !DungeonProgress.InBattle && !GameManager.Instance.InDungeonRun;

        public static bool TryAssign(TownHubDefinition hub, HuntDefinition hunt, CharacterData hero, IdleFarmTarget target, out string error)
        {
            error = Blocker(hunt, hero);
            if (error != null) return false;
            if (!AtVillage() || hub == null || !hub.hunts.Contains(hunt) || target == null ||
                !hub.idleFarmTargets.Contains(target) || target.steps <= 0 || target.completionBonus < 0 ||
                hunt.material == null || !HuntProgress.TryDeliverPendingReward())
            { error = "This farm is unavailable."; return false; }

            var player = PlayerData.Instance;
            if (!player.SyncWalkingSteps() && Application.platform == RuntimePlatform.Android)
            { error = "Waiting for your phone's step counter."; return false; }

            var assignment = new IdleFarmAssignment
            {
                id = Guid.NewGuid().ToString("N"), heroId = hero.heroID, huntId = hunt.id, speciesId = hunt.Enemy?.enemyID,
                target = target.steps, completionBonus = target.completionBonus, rateSteps = hunt.idleYieldSteps,
                materialId = hunt.material.itemID, gold = hunt.gold, experience = hunt.experience,
                material = hunt.materialQuantity, familiarity = hunt.familiarity
            };
            if (!player.IdleFarms.Assign(assignment, player.LifetimeSteps))
            { error = "This hero already has an assignment."; return false; }
            player.SavePlayerData();
            return true;
        }

        public static bool TryClaim(string heroId, string id, int cycle, bool recall, out string error)
        {
            if (!AtVillage())
            { error = "Finish the current fight first."; return false; }
            var assignment = ForHero(heroId);
            if (assignment == null || assignment.id != id || assignment.cycle != cycle)
            { error = "This farm cycle has ended."; return false; }
            if (!HuntProgress.TryDeliverPendingReward())
            { error = "Your last reward is waiting to save."; return false; }
            if (ForHero(heroId)?.id != id || assignment.cycle != cycle)
            { error = null; return true; }

            var player = PlayerData.Instance;
            player.SyncWalkingSteps();
            var reward = Rewards(assignment);
            if (!recall && !reward.HasRewards)
            { error = "Walk a little farther to earn the first reward."; return false; }
            var game = GameManager.Instance;
            if (reward.material > 0 && ((long)game.GetItemCount(assignment.materialId) + reward.material > int.MaxValue ||
                (game.itemList.Count >= game.maxInventorySlots && game.GetItemCount(assignment.materialId) == 0)))
            { error = "Make room in your bag for farming rewards."; return false; }

            if (!HuntProgress.AwardIdleFarm(assignment, reward, recall))
            { error = "Rewards are waiting to save. Try again."; return false; }
            error = null;
            return true;
        }
    }
}
