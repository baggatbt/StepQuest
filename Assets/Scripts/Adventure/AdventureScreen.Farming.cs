using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        TMP_Text guildSign, idleProgressLabel, idleClaimLabel;
        RectTransform idleProgressFill;
        Button idleClaim;
        IdleFarmAssignment displayedFarm;

        void WatchFarming() => RefreshFarmingDisplay();

        void RefreshFarmingDisplay()
        {
            bool ready = FarmingProgress.Assignments.Any(entry => FarmingProgress.Progress(entry) == entry.target);
            if (guildSign != null) guildSign.text = ready ? VillageGuildLabel + " !" : VillageGuildLabel;
            RefreshMap();
            if (displayedFarm == null || idleProgressLabel == null) return;
            int steps = FarmingProgress.Progress(displayedFarm);
            bool readyToClaim = steps == displayedFarm.target;
            idleProgressLabel.text = steps.ToString("N0") + " / " + displayedFarm.target.ToString("N0") +
                (readyToClaim ? " steps · Rewards ready" : " steps");
            idleProgressLabel.color = readyToClaim ? ui.Theme.gold : ui.Theme.light;
            idleProgressFill.anchorMax = new Vector2((float)steps / displayedFarm.target, 1);
            var material = GameManager.Instance.FindItemInMasterList(displayedFarm.materialId);
            var reward = FarmingProgress.Rewards(displayedFarm);
            idleClaimLabel.text = reward.HasRewards ? "Claim now · " + RewardText(reward, material) :
                "Walk a little farther to earn the first reward.";
            idleClaim.interactable = reward.HasRewards;
            idleClaim.GetComponentInChildren<TMP_Text>().text = readyToClaim ? "Claim bonus" : "Claim early";
        }

        void ResetIdleDisplay()
        {
            idleProgressLabel = idleClaimLabel = null;
            idleProgressFill = null;
            idleClaim = null;
            displayedFarm = null;
        }

        void ShowIdleFarmLocation(HuntDefinition hunt, Action back)
        {
            OpenPanel();
            Label(hunt.title + " · Idle farming", 31);
            Label("Solo victories unlock farming for each hero. Creature support is allowed.", 22);
            var game = GameManager.Instance;
            foreach (var hero in game.characterDataDictionary.Values.Where(game.IsHeroAvailable))
            {
                var assignment = FarmingProgress.ForHero(hero.heroID);
                var blocker = FarmingProgress.Blocker(hunt, hero);
                string status = assignment?.huntId == hunt.id ? FarmStatus(assignment) : blocker ?? "Available to assign";
                var button = HeroMenuCard(hero, status, () =>
                {
                    if (assignment != null)
                        ShowIdleFarm(assignment, () => ShowIdleFarmLocation(hunt, back),
                            assignment.huntId == hunt.id ? null : () => ShowIdleTarget(hunt, hero, back, 0));
                    else ShowIdleTarget(hunt, hero, back, 0);
                });
                button.interactable = blocker == null || assignment != null;
                if (assignment?.huntId == hunt.id) AddIdleBar(content, FarmingProgress.Progress(assignment), assignment.target);
            }
            MakeButton(content, "Back to encounter", () => back());
        }

        void ShowIdleTarget(HuntDefinition hunt, CharacterData hero, Action back, int index, string notice = null)
        {
            OpenPanel();
            Label("Assign to " + hunt.title, 31);
            HeroMenuCard(hero, "New walks fill this target · Step bank stays available");
            if (notice != null) Label(notice, 23);
            var targets = townHub.idleFarmTargets;
            if (targets.Count == 0) { MakeButton(content, "Back", () => back()); return; }
            var target = targets[index];
            var options = RpgUi.Rect("Walking targets", content);
            ui.Height(options, 62);
            var row = options.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.spacing = 5 * UiScale;
            row.childForceExpandWidth = row.childControlWidth = true;
            row.childControlHeight = true;
            for (int i = 0; i < targets.Count; i++)
            {
                int chosen = i;
                var option = targets[i];
                ui.Button(options, option.steps.ToString("N0") + "\n+" + option.completionBonus + "%", () =>
                    ShowIdleTarget(hunt, hero, back, chosen), i == index ? RpgButtonKind.Primary : RpgButtonKind.Secondary);
            }
            var preview = new IdleFarmAssignment { target = target.steps, completionBonus = target.completionBonus,
                rateSteps = hunt.idleYieldSteps, gold = hunt.gold, experience = hunt.experience,
                material = hunt.materialQuantity, familiarity = hunt.familiarity };
            Label("At completion · " + RewardText(preview.Quote(target.steps), hunt.material), 23);
            ui.Button(content, "Assign hero", () =>
            {
                if (FarmingProgress.TryAssign(townHub, hunt, hero, target, out var error))
                    ShowIdleFarm(FarmingProgress.ForHero(hero.heroID), () => ShowIdleFarmLocation(hunt, back));
                else ShowIdleTarget(hunt, hero, back, index, error);
            }, RpgButtonKind.Primary);
            MakeButton(content, "Back to idle farming", () => ShowIdleFarmLocation(hunt, back));
        }

        void ShowIdleFarm(IdleFarmAssignment assignment, Action back, Action afterRecall = null, string notice = null)
        {
            OpenPanel();
            if (assignment == null) { Label("Assignment ended", 29); MakeButton(content, "Back", () => back()); return; }
            var game = GameManager.Instance;
            var hero = game.characterDataDictionary[assignment.heroId];
            var hunt = townHub.hunts.Find(entry => entry.id == assignment.huntId);
            var material = game.FindItemInMasterList(assignment.materialId);
            displayedFarm = assignment;
            Label(hunt?.title ?? "Idle farming", 32);
            HeroMenuCard(hero, "+" + assignment.completionBonus + "% completion bonus");
            if (notice != null) Label(notice, 23);
            idleProgressLabel = Label("", 25);
            idleProgressFill = AddIdleBar(content, FarmingProgress.Progress(assignment), assignment.target);
            idleClaimLabel = Label("", 22);
            Label("At completion · " + RewardText(assignment.Quote(assignment.startedAt + assignment.target), material), 22);
            int cycle = assignment.cycle;
            idleClaim = ui.Button(content, "Claim", () =>
            {
                if (!FarmingProgress.TryClaim(assignment.heroId, assignment.id, cycle, false, out var error))
                    ShowIdleFarm(assignment, back, afterRecall, error);
                else ShowIdleFarm(FarmingProgress.ForHero(assignment.heroId), back, afterRecall, "Rewards collected. A new cycle is open.");
            }, RpgButtonKind.Primary);
            MakeButton(content, "Recall hero", () => ConfirmRecall(assignment, back, afterRecall));
            MakeButton(content, "Change target", () => ConfirmRecall(assignment, back,
                () => ShowIdleTarget(hunt, hero, back, 0)));
            MakeButton(content, "Back", () => back());
            RefreshFarmingDisplay();
        }

        void ConfirmRecall(IdleFarmAssignment assignment, Action back, Action afterRecall)
        {
            OpenPanel();
            Label("Recall " + assignment.heroId, 32);
            int steps = FarmingProgress.Progress(assignment);
            Label(steps.ToString("N0") + " of " + assignment.target.ToString("N0") + " steps", 26);
            Label(steps == assignment.target ? "Collect the full reward and make this hero available." :
                "Collect current rewards now, or leave this hero farming for the +" + assignment.completionBonus + "% completion bonus.", 23);
            int cycle = assignment.cycle;
            ui.Button(content, "Collect and recall", () =>
            {
                if (FarmingProgress.TryClaim(assignment.heroId, assignment.id, cycle, true, out var error))
                    (afterRecall ?? back)();
                else ShowIdleFarm(assignment, back, afterRecall, error);
            }, RpgButtonKind.Primary);
            MakeButton(content, "Keep farming", () => ShowIdleFarm(assignment, back, afterRecall));
        }

        string FarmStatus(IdleFarmAssignment assignment)
        {
            var hunt = townHub.hunts.Find(entry => entry.id == assignment.huntId);
            int progress = FarmingProgress.Progress(assignment);
            return (hunt?.title ?? "Idle farming") + " · " + (progress == assignment.target ? "Rewards ready" : progress.ToString("N0") + " / " + assignment.target.ToString("N0"));
        }

        RectTransform AddIdleBar(Transform parent, int current, int target)
        {
            var track = ui.Panel(parent, "Walking progress", true);
            ui.Height(track, 14);
            var fill = Image("Earned walking", track.transform, null);
            fill.color = ui.Theme.gold;
            fill.raycastTarget = false;
            Place(fill.rectTransform, Vector2.zero, new Vector2(target <= 0 ? 0 : Mathf.Clamp01((float)current / target), 1));
            return fill.rectTransform;
        }

        static string RewardText(IdleFarmYield reward, Item material)
        {
            return reward.gold + " gold · " + reward.experience + " XP · " +
                (material == null ? "Materials" : material.itemName) + " ×" + reward.material +
                (reward.familiarity > 0 ? " · +" + reward.familiarity + " familiarity" : "");
        }
    }
}
