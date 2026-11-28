using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace StepQuest.Adventure
{
    public static class HuntProgress
    {
        private const string SaveKey = "StepQuest.Hunts.v1";

        [Serializable] private class Record
        {
            public List<string> completed = new();
            public List<string> completedDungeons = new();
            public PendingReward pending;
            public string lastFarmClaimId;
            public bool migratedCreatureFamiliarity;
            public List<SoloClear> soloClears = new();
        }

        [Serializable] private class PendingReward
        {
            public string huntId;
            public string farmId;
            public long goldAfter;
            public int materialId;
            public int quantityAfter;
            public List<HeroReward> heroes = new();
            public string speciesId;
            public int familiarityAfter;
            public string dungeonRunId;
            public int dungeonIndex;
            public bool dungeonCleared;
            public string recruitHeroId;
            public List<DungeonVitals> dungeonCheckpoint;
            public List<FamiliarityReward> encounterFamiliarity;
            public string soloHeroId;
            public string idleFarmId;
            public int idleFarmCycle;
            public long idleFarmSettlementWalking;
            public bool recallIdleHero;
            public FarmFractions idleFractions;
        }

        [Serializable] private class FamiliarityReward
        {
            public string speciesId;
            public int total;
        }

        [Serializable] private class SoloClear { public string heroId, huntId; }
        [Serializable] private class HeroReward
        {
            public string id;
            public string save;
        }

        private static Record record;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetRuntime() => record = null;

        private static Record Load()
        {
            if (record != null) return record;
            record = JsonUtility.FromJson<Record>(PlayerPrefs.GetString(SaveKey, "")) ?? new Record();
            record.completed ??= new List<string>();
            record.completedDungeons ??= new List<string>();
            record.soloClears ??= new List<SoloClear>();
            // Unity can deserialize a missing inline object as an empty instance.
            if (string.IsNullOrEmpty(record.pending?.huntId)) record.pending = null;
            return record;
        }

        private static void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(record));
            PlayerPrefs.Save();
        }

        public static bool IsCompleted(string huntId) => Load().completed.Contains(huntId);
        public static bool HasSoloClear(string heroId, string huntId) => Load().soloClears.Exists(
            entry => entry.heroId == heroId && entry.huntId == huntId);
        public static bool IsUnlocked(HuntDefinition hunt) => hunt != null && (IsCompleted(hunt.id) ||
            RegionProgress.Meets(hunt.minimumKnightLevel, hunt.requiredHuntId, hunt.requiredDungeonId));
        public static bool HasPendingReward => Load().pending != null;
        internal static bool IsDungeonCompleted(string id) => Load().completedDungeons.Contains(id);

        internal static void MigrateCreatureFamiliarity()
        {
            var progress = Load();
            var player = PlayerData.Instance;
            var hub = Resources.Load<TownHubDefinition>("Adventure/TownHub");
            if (progress.migratedCreatureFamiliarity || player == null || hub == null) return;

            var knownClears = new Dictionary<string, int>();
            foreach (var hunt in hub.hunts)
            {
                var speciesId = hunt?.Enemy?.enemyID;
                if (CreatureProgress.Find(speciesId) == null || !progress.completed.Contains(hunt.id)) continue;
                knownClears.TryGetValue(speciesId, out int count);
                knownClears[speciesId] = count + hunt.familiarity;
            }
            foreach (var clear in knownClears) player.Creatures.RaiseFamiliarity(clear.Key, clear.Value);
            if (knownClears.Count > 0) player.SavePlayerData();
            progress.migratedCreatureFamiliarity = true;
            Save();
        }

        internal static void RecordEncounterFamiliarity(IEnumerable<Enemy> defeated)
        {
            var player = PlayerData.Instance;
            foreach (var enemy in defeated)
            {
                if (CreatureProgress.Find(enemy.enemyID) == null) continue;
                int familiarity = player.Creatures.Familiarity(enemy.enemyID);
                if (familiarity < int.MaxValue) player.Creatures.RaiseFamiliarity(enemy.enemyID, familiarity + 1);
            }
        }

        internal static bool AwardVictory(HuntDefinition hunt, IEnumerable<Companion> party)
        {
            var game = GameManager.Instance;
            var player = PlayerData.Instance;
            var progress = Load();
            if (progress.pending != null) return TryDeliverPendingReward();

            var reward = new PendingReward
            {
                huntId = hunt.id,
                goldAfter = player.totalCopper + hunt.gold,
                materialId = hunt.material.itemID,
                quantityAfter = game.GetItemCount(hunt.material.itemID) + hunt.materialQuantity
            };
            SetFamiliarityReward(reward, hunt.Enemy?.enemyID, hunt.familiarity);
            var participants = party.ToArray();
            if (participants.Length == 1 && FarmingProgress.OffersFarm(hunt)) reward.soloHeroId = participants[0].heroID;
            foreach (var hero in participants)
                reward.heroes.Add(CaptureHeroReward(hero, hunt.experience, recoverVitals: true));

            return SaveAndDeliver(reward);
        }

        internal static bool AwardIdleFarm(IdleFarmAssignment assignment, IdleFarmYield payout, bool recall)
        {
            var player = PlayerData.Instance;
            var game = GameManager.Instance;
            if (Load().pending != null || FarmingProgress.ForHero(assignment.heroId) != assignment ||
                !game.characterDataDictionary.TryGetValue(assignment.heroId, out var data) ||
                game.GetCharacterPrefab(assignment.heroId)?.GetComponent<Companion>() is not Companion prefab ||
                player.totalCopper > long.MaxValue - payout.gold) return false;

            var reward = new PendingReward
            {
                huntId = assignment.huntId, idleFarmId = assignment.id, idleFarmCycle = assignment.cycle,
                idleFarmSettlementWalking = player.LifetimeSteps,
                recallIdleHero = recall, idleFractions = payout.fractions,
                goldAfter = player.totalCopper + payout.gold, materialId = assignment.materialId,
                quantityAfter = game.GetItemCount(assignment.materialId) + payout.material
            };
            SetFamiliarityReward(reward, assignment.speciesId, payout.familiarity);
            if (payout.experience > 0)
            {
                var staging = new GameObject("Idle farming XP");
                staging.SetActive(false);
                try
                {
                    var hero = UnityEngine.Object.Instantiate(prefab, staging.transform);
                    hero.SetCharacterData(data);
                    reward.heroes.Add(CaptureHeroReward(hero, payout.experience, recoverVitals: false));
                }
                finally { UnityEngine.Object.Destroy(staging); }
            }
            return SaveAndDeliver(reward);
        }

        internal static bool AwardFarm(FarmAssignment assignment)
        {
            var game = GameManager.Instance;
            var player = PlayerData.Instance;
            if (player.ActiveFarm?.id != assignment.id || Load().pending != null ||
                game.FindItemInMasterList(assignment.materialId) is not MaterialItem)
                return false;

            var recipients = new List<(CharacterData data, Companion prefab)>();
            foreach (var heroId in assignment.heroIds)
            {
                if (!game.characterDataDictionary.TryGetValue(heroId, out var data) ||
                    game.GetCharacterPrefab(heroId)?.GetComponent<Companion>() is not Companion prefab)
                    return false;
                recipients.Add((data, prefab));
            }
            if (recipients.Count == 0) return false;

            var reward = new PendingReward
            {
                huntId = assignment.huntId,
                farmId = assignment.id,
                goldAfter = player.totalCopper + assignment.gold,
                materialId = assignment.materialId,
                quantityAfter = game.GetItemCount(assignment.materialId) + assignment.materialQuantity
            };
            var familiarity = FarmFamiliarity(assignment);
            SetFamiliarityReward(reward, familiarity.speciesId, familiarity.gain);

            // Run the prefab's existing level-up method without spawning a live battle actor.
            var staging = new GameObject("Farming reward calculation");
            staging.SetActive(false);
            try
            {
                foreach (var recipient in recipients)
                {
                    var hero = UnityEngine.Object.Instantiate(recipient.prefab, staging.transform);
                    hero.SetCharacterData(recipient.data);
                    reward.heroes.Add(CaptureHeroReward(hero, assignment.experience, recoverVitals: false));
                }
            }
            finally
            {
                UnityEngine.Object.Destroy(staging);
            }

            return SaveAndDeliver(reward);
        }

        internal static bool AwardDungeonVictory(DungeonRun run, int index, DungeonDefinition dungeon,
            DungeonEncounter encounter, IEnumerable<Companion> party, IEnumerable<Enemy> enemies, List<DungeonVitals> checkpoint)
        {
            var player = PlayerData.Instance;
            var game = GameManager.Instance;
            if (player.ActiveDungeon?.id != run.id || run.encounterIndex != index || Load().pending != null)
                return false;

            bool boss = index == dungeon.encounters.Count - 1;
            var reward = new PendingReward
            {
                huntId = dungeon.id,
                dungeonRunId = run.id,
                dungeonIndex = index,
                dungeonCleared = boss,
                recruitHeroId = boss && !IsDungeonCompleted(dungeon.id) ? dungeon.recruitHeroId : null,
                goldAfter = player.totalCopper + encounter.gold,
                materialId = encounter.material.itemID,
                quantityAfter = game.GetItemCount(encounter.material.itemID) + encounter.materialQuantity,
                dungeonCheckpoint = checkpoint,
                encounterFamiliarity = new List<FamiliarityReward>()
            };
            foreach (var species in enemies.Where(enemy => enemy != null && enemy.health <= 0 &&
                         CreatureProgress.Find(enemy.enemyID) != null).GroupBy(enemy => enemy.enemyID))
            {
                reward.encounterFamiliarity.Add(new FamiliarityReward
                {
                    speciesId = species.Key,
                    total = (int)Math.Min(int.MaxValue, (long)player.Creatures.Familiarity(species.Key) + species.Count())
                });
            }
            foreach (var hero in party)
            {
                int health = hero.health;
                int energy = hero.energy;
                reward.heroes.Add(CaptureHeroReward(hero, encounter.experience, recoverVitals: true));
                // Keep the finished battle's bars stable if the reward levels up this hero.
                hero.health = Mathf.Clamp(health, 0, hero.maxHealth);
                hero.energy = Mathf.Clamp(energy, 0, hero.maxEnergy);
            }
            return SaveAndDeliver(reward);
        }

        internal static (string speciesId, int gain) FarmFamiliarity(FarmAssignment assignment)
        {
            if (!string.IsNullOrEmpty(assignment.speciesId)) return (assignment.speciesId, assignment.familiarity);
            // A paid Phase 4 assignment already stored its hunt and reward quantity.
            var hub = Resources.Load<TownHubDefinition>("Adventure/TownHub");
            var hunt = hub?.hunts.Find(entry => entry != null && entry.id == assignment.huntId);
            if (hunt?.Enemy == null) return (null, 0);
            int runs = Math.Max(1, assignment.materialQuantity / Math.Max(1, hunt.materialQuantity));
            return (hunt.Enemy.enemyID, (int)Math.Min(int.MaxValue, (long)runs * hunt.familiarity));
        }

        private static void SetFamiliarityReward(PendingReward reward, string id, int gain)
        {
            if (gain <= 0 || CreatureProgress.Find(id) == null) return;
            reward.speciesId = id;
            reward.familiarityAfter = (int)Math.Min(int.MaxValue, (long)CreatureProgress.Familiarity(id) + gain);
        }

        private static HeroReward CaptureHeroReward(Companion hero, int experience, bool recoverVitals)
        {
            hero.heroExp += experience;
            hero.LevelUp(save: false);
            hero.CopyProgressToCharacterData(recoverVitals);
            return new HeroReward { id = hero.heroID, save = hero.characterData.CaptureSave() };
        }

        private static bool SaveAndDeliver(PendingReward reward)
        {
            // Persist the destination values before touching any of the existing save stores.
            Load().pending = reward;
            Save();
            return TryDeliverPendingReward();
        }

        internal static bool TryDeliverPendingReward()
        {
            var progress = Load();
            var reward = progress.pending;
            if (reward == null)
            {
                PlayerData.Instance?.ClearFarm(progress.lastFarmClaimId);
                return true;
            }
            var game = GameManager.Instance;
            var player = PlayerData.Instance;
            if (game == null || player == null) return false;

            try
            {
                int missing = reward.quantityAfter - game.GetItemCount(reward.materialId);
                if (missing > 0 &&
                    (game.FindItemInMasterList(reward.materialId) is not MaterialItem material ||
                     !game.TryAddStackableItem(material, missing)))
                    return false;
                // Retry the write even if a previous attempt only updated the in-memory bag.
                game.SaveInventory();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning("Guild rewards are waiting for inventory storage: " + exception.Message);
                return false;
            }

            player.totalCopper = reward.goldAfter;
            player.Creatures.RaiseFamiliarity(reward.speciesId, reward.familiarityAfter);
            if (reward.encounterFamiliarity != null)
                foreach (var familiarity in reward.encounterFamiliarity)
                    player.Creatures.RaiseFamiliarity(familiarity.speciesId, familiarity.total);
            if (!string.IsNullOrEmpty(reward.dungeonRunId))
                player.ApplyDungeonResult(reward.dungeonRunId, reward.dungeonIndex, reward.dungeonCleared, reward.dungeonCheckpoint);
            if (!string.IsNullOrEmpty(reward.idleFarmId))
                player.IdleFarms.Settle(reward.idleFarmId, reward.idleFarmCycle, reward.idleFractions,
                    reward.idleFarmSettlementWalking, reward.recallIdleHero);
            player.SavePlayerData();
            foreach (var hero in reward.heroes)
            {
                PlayerPrefs.SetString("CharacterData_" + hero.id, hero.save);
                if (game.characterDataDictionary.TryGetValue(hero.id, out var data)) data.LoadData();
            }
            if (!string.IsNullOrEmpty(reward.dungeonRunId))
            {
                if (reward.dungeonCleared && !progress.completedDungeons.Contains(reward.huntId))
                    progress.completedDungeons.Add(reward.huntId);
                if (!string.IsNullOrEmpty(reward.recruitHeroId)) game.UnlockHero(reward.recruitHeroId);
            }
            else if (!string.IsNullOrEmpty(reward.farmId))
                progress.lastFarmClaimId = reward.farmId;
            else if (string.IsNullOrEmpty(reward.idleFarmId))
            {
                if (!progress.completed.Contains(reward.huntId)) progress.completed.Add(reward.huntId);
                if (!string.IsNullOrEmpty(reward.soloHeroId) && !HasSoloClear(reward.soloHeroId, reward.huntId))
                    progress.soloClears.Add(new SoloClear { heroId = reward.soloHeroId, huntId = reward.huntId });
            }
            progress.pending = null;
            Save();
            // A durable receipt reconciles an interruption before the separately stored slot is cleared.
            player.ClearFarm(progress.lastFarmClaimId);
            game.RefreshInventory();
            return true;
        }
    }
}
