using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StepQuest.Adventure
{
    public enum StoryQuestState { Available, Accepted, Won, Complete }
    public static class AdventureProgress
    {
        const string Key = "StepQuest.Adventure.v1";
        [Serializable] class Record { public int version = 1; public StoryQuestState quest; }
        static Record record;
        static bool returningToVillage;
        public static HuntDefinition ActiveHunt { get; private set; }
        public static bool InVillageBattle => ActiveHunt != null;
        public static bool InStandaloneBattle => InStoryBattle || InVillageBattle;
        public static bool InStoryBattle { get; private set; }
        public static IReadOnlyList<string> BattleHeroIds { get; private set; }
        public static StoryQuestState State { get { Ensure(); return record.quest; } }
        static void Ensure()
        {
            if (record != null) return;
            try { record = JsonUtility.FromJson<Record>(PlayerPrefs.GetString(Key, "")); }
            catch (ArgumentException) { record = null; }
            if (record == null) record = new Record();
        }
        static void Set(StoryQuestState state)
        {
            Ensure(); record.quest = state;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(record)); PlayerPrefs.Save();
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRuntime()
        {
            SceneManager.sceneLoaded -= FinishVillageReturn;
            record = null;
            ActiveHunt = null;
            BattleHeroIds = null;
            InStoryBattle = returningToVillage = false;
        }
        public static void Accept() { if (State == StoryQuestState.Available) Set(StoryQuestState.Accepted); }
        public static bool Claim(int copper)
        {
            if (State != StoryQuestState.Won || PlayerData.Instance == null) return false;
            // Only a won quest can grant its reward; completing it disables further claims.
            PlayerData.Instance.totalCopper += Math.Max(0, copper);
            PlayerData.Instance.SavePlayerData();
            Set(StoryQuestState.Complete); return true;
        }
        public static bool Launch(AdventureDialogue dialogue, out string error)
        {
            error = null;
            if (State != StoryQuestState.Accepted) { error = "Speak to the mayor first."; return false; }
            var gm = GameManager.Instance;
            if (gm == null) { error = "Your guild is still loading."; return false; }
            var stage = gm.GetStageData(dialogue.encounterStageId);
            if (stage == null || stage.stageBattleConfig == null || !Application.CanStreamedLevelBeLoaded(stage.battleSceneName))
            { error = "This encounter is not configured. Check the dialogue asset's encounter stage ID."; return false; }
            if (gm.currentPartyHeroIDs.Count == 0) { error = "Choose a hero for your party first."; return false; }
            foreach (var id in gm.currentPartyHeroIDs)
                if (!CanFight(gm, id))
                { error = "A selected hero is unavailable. Choose an available party at the guild hall."; return false; }
            if (gm.InDungeonRun || DungeonProgress.InBattle) { error = "Finish your current dungeon run first."; return false; }
            gm.SaveCurrentParty();
            gm.currentStage = stage; gm.CurrentBattleConfig = stage.stageBattleConfig;
            InStoryBattle = true; Time.timeScale = 1;
            SceneManager.LoadScene(stage.battleSceneName, LoadSceneMode.Single); return true;
        }
        public static bool LaunchHunt(TownHubDefinition hub, HuntDefinition hunt, out string error, IReadOnlyList<string> selected = null)
        {
            var gm = GameManager.Instance;
            var player = PlayerData.Instance;
            if (gm == null || player == null || hub == null)
            { error = "Your party is still loading."; return false; }
            if (InStandaloneBattle || gm.InDungeonRun || DungeonProgress.InBattle)
            { error = "Finish the current encounter first."; return false; }
            if (hunt == null || !hub.hunts.Contains(hunt) || !HuntProgress.IsUnlocked(hunt))
            { error = "This hunt is locked."; return false; }

            var stage = gm.GetStageData(hunt.stageId);
            if (stage?.stageBattleConfig == null || stage.stageBattleConfig.maxEnemiesToSpawn != 1 ||
                !Application.CanStreamedLevelBeLoaded(stage.battleSceneName) || string.IsNullOrWhiteSpace(hunt.id)
                || hunt.Enemy == null || hunt.material == null || hunt.materialQuantity <= 0
                || hunt.stepCost <= 0 || hunt.experience <= 0 || hunt.gold <= 0
                || gm.FindItemInMasterList(hunt.material.itemID) != hunt.material)
            { error = "This hunt is unavailable."; return false; }
            if (!TryBattleParty(gm, hunt.minimumHeroes, hunt.maximumHeroes, selected, out var party, out error)) return false;
            if (!HuntProgress.TryDeliverPendingReward())
            { error = "Your last reward is waiting for save storage."; return false; }
            if (gm.itemList.Count >= gm.maxInventorySlots && gm.GetItemCount(hunt.material.itemID) == 0)
            { error = "Make room in your bag for " + hunt.material.itemName + "."; return false; }

            // Hold the attempt before syncing, since a walking credit can refresh the Guild Hall.
            ActiveHunt = hunt;
            player.SyncWalkingSteps();
            if (player.inGameSteps < hunt.stepCost)
            {
                ActiveHunt = null;
                error = "Walk to earn more steps.";
                return false;
            }

            var load = SceneManager.LoadSceneAsync(stage.battleSceneName, LoadSceneMode.Single);
            if (load == null)
            {
                ActiveHunt = null;
                error = "The battle scene could not be opened.";
                return false;
            }

            gm.currentStage = stage;
            gm.CurrentBattleConfig = stage.stageBattleConfig;
            BattleHeroIds = party;
            foreach (var id in party)
            {
                var hero = gm.characterDataDictionary[id];
                hero.health = hero.maxHealth;
                hero.energy = hero.maxEnergy;
                hero.SaveData();
            }
            player.UseSteps(hunt.stepCost);
            Time.timeScale = 1;
            error = null;
            return true;
        }

        internal static bool CanFight(GameManager game, string id) => !string.IsNullOrEmpty(id) &&
            game.characterDataDictionary.TryGetValue(id, out var hero) && game.IsHeroAvailable(hero) &&
            game.GetCharacterPrefab(id) != null && FarmingProgress.ForHero(id) == null;

        internal static string[] DefaultBattleParty(GameManager game, int minimum, int maximum)
        {
            maximum = Mathf.Clamp(maximum, 1, 3);
            var prior = PlayerPrefs.GetString("StepQuest.Party." + maximum, "");
            var defaults = string.IsNullOrEmpty(prior) ? game.currentPartyHeroIDs :
                JsonUtility.FromJson<GameManager.SerializableStringList>(prior)?.items ?? game.currentPartyHeroIDs;
            var eligible = defaults.Where(id => CanFight(game, id)).Distinct().Take(maximum).ToList();
            foreach (var id in game.characterDataDictionary.Keys)
            {
                if (eligible.Count >= Mathf.Clamp(minimum, 1, maximum)) break;
                if (!eligible.Contains(id) && CanFight(game, id)) eligible.Add(id);
            }
            return eligible.ToArray();
        }

        internal static bool TryBattleParty(GameManager game, int minimum, int maximum,
            IReadOnlyList<string> selected, out string[] party, out string error)
        {
            maximum = Mathf.Clamp(maximum, 1, 3);
            minimum = Mathf.Clamp(minimum, 1, maximum);
            party = selected?.ToArray() ?? DefaultBattleParty(game, minimum, maximum);
            if (party.Length < minimum || party.Length > maximum || party.Distinct().Count() != party.Length ||
                !party.All(id => CanFight(game, id)))
            { error = "Choose " + minimum + (minimum == maximum ? "" : "–" + maximum) + " available heroes."; return false; }
            error = null;
            return true;
        }

        internal static void RememberParty(int maximum, IReadOnlyList<string> heroes)
        {
            PlayerPrefs.SetString("StepQuest.Party." + Mathf.Clamp(maximum, 1, 3),
                JsonUtility.ToJson(new GameManager.SerializableStringList(heroes.ToList())));
            PlayerPrefs.Save();
        }
        public static void Victory() { if (InStoryBattle && State == StoryQuestState.Accepted) Set(StoryQuestState.Won); }
        public static void ReturnToVillage()
        {
            if (!InStandaloneBattle || returningToVillage) return;
            returningToVillage = true;
            OverworldVisit.QueueReturn();
            Time.timeScale = 1;
            SceneManager.sceneLoaded += FinishVillageReturn;
            SceneManager.LoadScene("CharacterInfoPage", LoadSceneMode.Single);
        }

        static void FinishVillageReturn(Scene scene, LoadSceneMode mode)
        {
            SceneManager.sceneLoaded -= FinishVillageReturn;
            ActiveHunt = null;
            BattleHeroIds = null;
            returningToVillage = InStoryBattle = false;
        }
    }
}
