using System;
using UnityEngine;

namespace StepQuest.Adventure
{
    public static class HeroTraining
    {
        const string SaveKey = "StepQuest.Training.v1";
        static TrainingLedger ledger;
        static bool unreadable;
        static TrainingSettings settings;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetRuntime()
        {
            ledger = null;
            settings = null;
            unreadable = false;
        }

        static TrainingLedger Load()
        {
            if (ledger != null) return ledger;
            try
            {
                ledger = JsonUtility.FromJson<TrainingLedger>(PlayerPrefs.GetString(SaveKey, ""));
            }
            catch (ArgumentException)
            {
                unreadable = true;
                Debug.LogWarning("Hero training save data could not be loaded.");
            }
            ledger ??= new TrainingLedger();
            ledger.goals ??= new();
            return ledger;
        }

        static void Save()
        {
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(ledger));
            PlayerPrefs.Save();
        }

        static TrainingSettings Settings => settings != null ? settings :
            settings = Resources.Load<TrainingSettings>("Adventure/TrainingSettings");

        public static bool UnlocksSecondSlot(string dungeonId) =>
            !string.IsNullOrEmpty(dungeonId) && Settings?.secondSlotDungeonId == dungeonId;

        public static int SlotCount => !string.IsNullOrEmpty(Settings?.secondSlotDungeonId) &&
            DungeonProgress.IsCompleted(Settings.secondSlotDungeonId) ? 2 : 1;

        public static TrainingGoal ActiveAt(int index)
        {
            if (index < 0 || index >= SlotCount) return null;
            var goal = Load().ActiveAt(index);
            return IsCurrentRank(goal) ? goal : null;
        }

        public static int FreeSlot
        {
            get
            {
                for (int i = 0; i < SlotCount; i++)
                    if (ActiveAt(i) == null) return i;
                return -1;
            }
        }

        public static bool IsActive(TrainingGoal goal) => Load().ActiveSlot(goal) >= 0;

        public static TrainingGoal GetGoal(CharacterData hero, TrainingCategory category)
        {
            return Load().Find(hero.heroID, category, hero.GetTrainingRank(category) + 1);
        }

        public static int Progress(TrainingGoal goal)
        {
            return Load().Progress(goal, PlayerData.Instance != null ? PlayerData.Instance.LifetimeSteps : 0);
        }

        public static bool HasClaimableRank
        {
            get
            {
                return Load().goals.Exists(goal => IsCurrentRank(goal) && Progress(goal) >= goal.requiredSteps);
            }
        }

        static bool IsCurrentRank(TrainingGoal goal)
        {
            return goal != null && GameManager.Instance != null
                && GameManager.Instance.characterDataDictionary.TryGetValue(goal.heroId, out var hero)
                && hero.GetTrainingRank(goal.category) + 1 == goal.rank;
        }

        static string GetBlocker(CharacterData hero)
        {
            var game = GameManager.Instance;
            if (unreadable) return "Training save data is unavailable.";
            if (game == null || PlayerData.Instance == null || !game.IsHeroAvailable(hero)
                || !game.characterDataDictionary.TryGetValue(hero.heroID, out var registered) || registered != hero)
                return "Choose an unlocked hero.";
            if (AdventureProgress.InStandaloneBattle || game.InDungeonRun || DungeonProgress.InBattle) return "Finish the current battle first.";
            return null;
        }

        public static bool TryActivate(CharacterData hero, TrainingProgram program, out string error, int slot = -1)
        {
            var state = Load();
            error = GetBlocker(hero);
            if (error != null || program == null) return false;
            if (slot == -1) slot = SlotCount == 1 ? 0 : FreeSlot;
            if (slot < 0 || slot >= SlotCount)
            { error = "Choose a training assignment to pause."; return false; }
            int rank = hero.GetTrainingRank(program.category) + 1;
            if (rank > program.rankCap)
            {
                error = "This training is at its rank cap.";
                return false;
            }

            var player = PlayerData.Instance;
            // Credit the latest device reading to the previous assignment before taking a new baseline.
            if (!player.SyncWalkingSteps() && Application.platform == RuntimePlatform.Android)
            {
                error = "Waiting for your phone's step counter.";
                return false;
            }
            var goal = GetGoal(hero, program.category);
            goal ??= new TrainingGoal
            {
                heroId = hero.heroID,
                category = program.category,
                rank = rank,
                requiredSteps = program.StepsForRank(rank),
                bonus = Mathf.Max(1, program.bonusPerRank)
            };
            if (!state.Activate(goal, player.LifetimeSteps, slot))
            {
                error = "This training is active or ready to claim.";
                return false;
            }
            Save();
            return true;
        }

        public static bool TryClaim(CharacterData hero, TrainingCategory category, out string error)
        {
            Load();
            error = GetBlocker(hero);
            if (error != null) return false;
            if (HuntProgress.HasPendingReward)
            {
                error = "Your guild rewards need to save before you can claim training.";
                return false;
            }

            PlayerData.Instance.SyncWalkingSteps();
            var goal = GetGoal(hero, category);
            if (goal == null || Progress(goal) < goal.requiredSteps)
            {
                error = "This rank is still in progress.";
                return false;
            }

            // Rank and stat bonus are saved together on the hero. If interrupted before clearing
            // the goal, the claimed rank will no longer match the hero's next available rank.
            if (!hero.ClaimTrainingRank(category, goal.rank, goal.bonus))
            {
                error = "This rank has already been claimed.";
                return false;
            }
            ledger.ClearClaimed(goal);
            Save();
            return true;
        }
    }
}
