using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        sealed class TrainingRow
        {
            public TrainingProgram program;
            public TMP_Text title;
            public TMP_Text progress;
            public Button action;
            public TMP_Text actionText;
            public RectTransform fill;
        }

        readonly List<TrainingRow> trainingRows = new();
        CharacterData trainingHero;
        TMP_Text trainingSign, trainingSummary;

        void ShowTrainingGrounds()
        {
            OpenPanel();
            Label("Training Grounds", 32);
            trainingSummary = ui.InfoRow(content, "SHARED SLOTS", "");
            Label("Walking advances active training and also fills your step bank.", 23);
            var game = GameManager.Instance;
            if (game != null)
            {
                foreach (var hero in game.characterDataDictionary.Values)
                {
                    if (!game.IsHeroAvailable(hero)) continue;
                    var active = new List<string>();
                    for (int slot = 0; slot < HeroTraining.SlotCount; slot++)
                    {
                        var goal = HeroTraining.ActiveAt(slot);
                        if (goal?.heroId == hero.heroID) active.Add(goal.category.ToString());
                    }
                    string status = active.Count > 0 ? string.Join(" · ", active) : "Choose training";
                    HeroMenuCard(hero, status, () => ShowTrainingHero(hero));
                }
            }
            MakeButton(content, "Back to town", Close);
            RefreshTrainingDisplay();
        }

        void ShowTrainingHero(CharacterData hero, string notice = null)
        {
            OpenPanel();
            trainingHero = hero;
            Label("Training Grounds", 32);
            HeroMenuCard(hero, "ATK " + hero.attackPower + " · HP " + hero.maxHealth
                + " · DEF " + hero.defensePower + " · SPD " + hero.speed);
            trainingSummary = ui.InfoRow(content, "SHARED SLOTS", "");
            if (notice != null) Label(notice, 23);
            foreach (var program in townHub.training.programs)
                if (program != null) AddTrainingRow(program);
            MakeButton(content, "Back to training", ShowTrainingGrounds);
            RefreshTrainingDisplay();
        }

        void AddTrainingRow(TrainingProgram program)
        {
            var panel = ui.Panel(content, program.category.ToString(), true);
            ui.Height(panel, 108);

            var title = Text(panel.transform, "", 25);
            Place(title.rectTransform, new Vector2(.04f, .52f), new Vector2(.66f, .91f));
            var progress = ui.Text(panel.transform, "", 19, ui.Theme.muted);
            Place(progress.rectTransform, new Vector2(.04f, .19f), new Vector2(.66f, .52f));

            var track = Image("Training progress", panel.transform, null);
            track.color = ui.Theme.inset;
            track.raycastTarget = false;
            Place(track.rectTransform, new Vector2(.04f, .11f), new Vector2(.64f, .16f));
            var fill = Image("Earned progress", track.transform, null);
            fill.color = ui.Theme.gold;
            fill.raycastTarget = false;
            Place(fill.rectTransform, Vector2.zero, Vector2.one);

            var action = ui.Button(panel.transform, "Train", () => UseTrainingRow(program));
            Place(action.GetComponent<RectTransform>(), new Vector2(.68f, .24f), new Vector2(.96f, .80f));
            var actionText = action.GetComponentInChildren<TMP_Text>();
            actionText.fontSize = 19 * UiScale;
            trainingRows.Add(new TrainingRow
            {
                program = program, title = title, progress = progress,
                action = action, actionText = actionText, fill = fill.rectTransform
            });
        }

        void UseTrainingRow(TrainingProgram program)
        {
            var hero = trainingHero;
            var goal = HeroTraining.GetGoal(hero, program.category);
            string notice;
            if (goal != null && HeroTraining.Progress(goal) >= goal.requiredSteps)
            {
                if (HeroTraining.TryClaim(hero, program.category, out notice))
                {
                    SyncHero(hero);
                    notice = program.category + " rank " + goal.rank + " claimed · +" + goal.bonus + " " + program.StatName;
                }
            }
            else if (HeroTraining.SlotCount == 2 && HeroTraining.FreeSlot < 0)
            {
                ShowTrainingSwitch(hero, program);
                return;
            }
            else HeroTraining.TryActivate(hero, program, out notice);

            ShowTrainingHero(hero, notice);
        }

        void ShowTrainingSwitch(CharacterData hero, TrainingProgram program)
        {
            OpenPanel();
            Label("Pause a training assignment", 30);
            Label("Paused assignments keep their progress.", 23);
            for (int i = 0; i < HeroTraining.SlotCount; i++)
            {
                int slot = i;
                var active = HeroTraining.ActiveAt(slot);
                if (active == null) continue;
                MakeButton(content, "Pause " + active.heroId + " · " + active.category, () =>
                {
                    HeroTraining.TryActivate(hero, program, out var notice, slot);
                    ShowTrainingHero(hero, notice);
                });
            }
            MakeButton(content, "Back to training", () => ShowTrainingHero(hero));
        }

        void RefreshTrainingDisplay()
        {
            if (trainingSign != null)
                trainingSign.text = HeroTraining.HasClaimableRank ? VillageTrainingLabel + " !" : VillageTrainingLabel;
            if (trainingSummary == null) return;

            int slots = HeroTraining.SlotCount;
            int activeCount = 0;
            for (int i = 0; i < slots; i++)
                if (HeroTraining.ActiveAt(i) != null) activeCount++;
            trainingSummary.text = activeCount + " / " + slots + " assigned";
            foreach (var row in trainingRows)
            {
                var program = row.program;
                int rank = trainingHero.GetTrainingRank(program.category);
                var goal = HeroTraining.GetGoal(trainingHero, program.category);
                int earned = HeroTraining.Progress(goal);
                int required = goal?.requiredSteps ?? program.StepsForRank(rank + 1);
                bool ready = goal != null && earned >= required;
                bool capped = rank >= program.rankCap && !ready;
                bool running = HeroTraining.IsActive(goal);
                row.title.text = program.category + "  " + rank + "/" + program.rankCap;
                int bonus = goal?.bonus ?? Mathf.Max(1, program.bonusPerRank);
                row.progress.text = capped ? "+" + trainingHero.GetTrainingBonus(program.category) + " " + program.StatName
                    : earned.ToString("N0") + "/" + required.ToString("N0") + " · +" + bonus + " " + program.StatName;
                row.fill.anchorMax = new Vector2(capped ? 1f : Mathf.Clamp01((float)earned / required), 1);
                row.action.interactable = ready || (!capped && !running);
                row.actionText.text = ready ? "Claim" : capped ? "Max rank" : running ? "Training" : activeCount == slots ? "Switch" : "Train";
            }
        }

        void ResetTrainingDisplay()
        {
            trainingHero = null;
            trainingSummary = null;
            trainingRows.Clear();
        }
    }
}
