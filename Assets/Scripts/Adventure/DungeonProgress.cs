using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StepQuest.Adventure
{
    public static class DungeonProgress
    {
        public static DungeonRun Current => PlayerData.Instance?.ActiveDungeon;
        public static DungeonDefinition BattleDungeon { get; private set; }
        public static DungeonEncounter Encounter => BattleDungeon?.encounters[BattleIndex];
        public static int BattleIndex { get; private set; }
        public static bool InBattle => BattleDungeon != null;
        public static bool IsBoss => InBattle && BattleIndex == BattleDungeon.encounters.Count - 1;
        static DungeonRun battleRun;
        static bool transitioning;
        static bool returning;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRuntime()
        {
            SceneManager.sceneLoaded -= FinishTransition;
            BattleDungeon = null;
            battleRun = null;
            BattleIndex = 0;
            transitioning = returning = false;
        }

        public static bool IsCompleted(string id) => HuntProgress.IsDungeonCompleted(id);

        public static bool IsUnlocked(DungeonDefinition dungeon) => dungeon != null && (IsCompleted(dungeon.id) ||
            RegionProgress.Meets(dungeon.minimumKnightLevel, dungeon.requiredHuntId, dungeon.requiredDungeonId));

        public static bool TryEnter(TownHubDefinition hub, DungeonDefinition dungeon, out string error,
            IReadOnlyList<string> selected = null, IReadOnlyDictionary<int, int> supplies = null)
        {
            var game = GameManager.Instance;
            var player = PlayerData.Instance;
            if (game == null || player == null || hub == null || !hub.dungeons.Contains(dungeon) || !IsUnlocked(dungeon))
            { error = "This dungeon is locked."; return false; }
            if (Current != null || InBattle || AdventureProgress.InStandaloneBattle || game.InDungeonRun)
            { error = "Finish your current expedition first."; return false; }
            if (!AdventureProgress.TryBattleParty(game, dungeon.minimumHeroes, dungeon.maximumHeroes, selected, out var party, out error)) return false;
            if (!HuntProgress.TryDeliverPendingReward())
            { error = "Your last reward is waiting to save."; return false; }
            if (!CanOpen(game, dungeon, 0, out error)) return false;

            var run = new DungeonRun
            {
                id = Guid.NewGuid().ToString("N"), dungeonId = dungeon.id,
                creatureId = CreatureProgress.Selected?.speciesId
            };
            if (!EquipmentCraftingManager.TryPackDungeonSupplies(supplies, run))
            { error = "Check your bag and the expedition supply limit."; return false; }
            foreach (var id in party)
            {
                var hero = game.characterDataDictionary[id];
                run.party.Add(new DungeonVitals { heroId = id, health = hero.maxHealth, energy = hero.maxEnergy });
            }
            player.SyncWalkingSteps();
            if (!player.TryStartDungeon(run, dungeon.stepCost))
            { error = "Walk to earn more steps."; return false; }

            // A paid run stays available at the Gate if the scene cannot open immediately.
            return OpenBattle(dungeon, run, out error);
        }

        public static bool TryResume(TownHubDefinition hub, out string error)
        {
            var game = GameManager.Instance;
            if (game == null || InBattle || transitioning || AdventureProgress.InStandaloneBattle || game.InDungeonRun)
            { error = "There is no expedition to resume."; return false; }
            if (!HuntProgress.TryDeliverPendingReward())
            { error = "Your last reward is waiting to save."; return false; }
            var run = Current;
            var dungeon = hub?.dungeons.Find(entry => entry != null && entry.id == run?.dungeonId);
            if (run == null || dungeon == null)
            { error = "There is no expedition to resume."; return false; }
            if (run.party == null || run.party.Count == 0 ||
                run.party.Any(entry => !AdventureProgress.CanFight(game, entry.heroId)))
            { error = "A saved hero is unavailable."; return false; }
            if (!CanOpen(game, dungeon, run.encounterIndex, out error)) return false;
            return OpenBattle(dungeon, run, out error);
        }

        public static bool TryAbandon()
        {
            var run = Current;
            return !InBattle && !AdventureProgress.InStandaloneBattle && run != null &&
                HuntProgress.TryDeliverPendingReward() && PlayerData.Instance.ClearDungeon(run.id);
        }

        static bool CanOpen(GameManager game, DungeonDefinition dungeon, int index, out string error)
        {
            if (dungeon.encounters.Count < 2 || index < 0 || index >= dungeon.encounters.Count || dungeon.stepCost <= 0 ||
                dungeon.encounters.Skip(index).Any(encounter => !IsConfigured(game, encounter)))
            { error = "One of the dungeon battles is unavailable."; return false; }
            int neededSlots = dungeon.encounters.Skip(index).Select(encounter => encounter.material.itemID)
                .Distinct().Count(material => game.GetItemCount(material) == 0);
            if (game.itemList.Count + neededSlots > game.maxInventorySlots)
            { error = "Make room in your bag for dungeon materials."; return false; }
            error = null;
            return true;
        }

        static bool IsConfigured(GameManager game, DungeonEncounter encounter)
        {
            var stage = encounter == null ? null : game.GetStageData(encounter.stageId);
            return stage?.stageBattleConfig != null && stage.stageBattleConfig.maxEnemiesToSpawn > 0 &&
                Application.CanStreamedLevelBeLoaded(stage.battleSceneName) && encounter.material != null &&
                encounter.materialQuantity > 0 && encounter.experience > 0 && encounter.gold > 0 &&
                game.FindItemInMasterList(encounter.material.itemID) == encounter.material;
        }

        static bool OpenBattle(DungeonDefinition dungeon, DungeonRun run, out string error)
        {
            var game = GameManager.Instance;
            var stage = game.GetStageData(dungeon.encounters[run.encounterIndex].stageId);
            transitioning = true;
            var load = SceneManager.LoadSceneAsync(stage.battleSceneName, LoadSceneMode.Single);
            if (load == null)
            {
                transitioning = false;
                error = "Your entry is saved. Resume it at the Village Gate.";
                return false;
            }
            BattleDungeon = dungeon;
            battleRun = run;
            BattleIndex = run.encounterIndex;
            game.currentStage = stage;
            game.CurrentBattleConfig = stage.stageBattleConfig;
            Time.timeScale = 1f;
            SceneManager.sceneLoaded += FinishTransition;
            error = null;
            return true;
        }

        static void FinishTransition(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= FinishTransition;
            if (returning) ResetRuntime();
            transitioning = false;
        }

        internal static IEnumerable<string> BattleHeroIds => battleRun.party.Select(hero => hero.heroId);
        internal static CreatureDefinition BattleCreature => CreatureProgress.Find(battleRun.creatureId);

        internal static void RestoreVitals(Companion hero)
        {
            var checkpoint = battleRun.party.Find(entry => entry.heroId == hero.heroID);
            hero.health = Mathf.Clamp(checkpoint.health, 0, hero.maxHealth);
            hero.energy = Mathf.Clamp(checkpoint.energy, 0, hero.maxEnergy);
        }

        internal static bool AwardVictory(IEnumerable<Companion> heroes, IEnumerable<Enemy> enemies, List<DungeonVitals> checkpoint) =>
            HuntProgress.AwardDungeonVictory(battleRun, BattleIndex, BattleDungeon, Encounter, heroes, enemies, checkpoint);

        internal static bool Continue(out string error)
        {
            if (!InBattle || transitioning)
            { error = null; return false; }
            if (!HuntProgress.TryDeliverPendingReward())
            { error = "Rewards are waiting to save. Try again."; return false; }
            var run = Current;
            if (run == null) { ReturnToVillage(); error = null; return true; }
            if (run.id != battleRun.id || run.encounterIndex != BattleIndex + 1)
            { error = "Win this battle to advance."; return false; }
            return OpenBattle(BattleDungeon, run, out error);
        }

        internal static void Defeat()
        {
            PlayerData.Instance.ClearDungeon(battleRun.id);
            ReturnToVillage();
        }

        internal static void ReturnToVillage()
        {
            if (!InBattle || transitioning) return;
            transitioning = returning = true;
            OverworldVisit.QueueReturn();
            Time.timeScale = 1f;
            SceneManager.sceneLoaded += FinishTransition;
            SceneManager.LoadScene("CharacterInfoPage", LoadSceneMode.Single);
        }
    }
}
