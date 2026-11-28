using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        CreatureDefinition displayedCreature;
        TMP_Text creatureBalance, creatureBond, creaturePower;
        RectTransform bondFill;
        Button tameButton;

        void ShowCreatureLodge()
        {
            HuntProgress.TryDeliverPendingReward();
            OpenPanel();
            Label("Creature Lodge", 32);
            ui.InfoRow(content, "CREATURE SLOT", CreatureProgress.Selected?.displayName ?? "Empty");
            var catalog = CreatureProgress.Catalog;
            if (catalog != null)
            {
                foreach (var creature in catalog.creatures)
                {
                    if (creature == null) continue;
                    Art(creature.Sprite, 80);
                    string status = CreatureProgress.IsTamed(creature.speciesId) ? "Tamed"
                        : CreatureProgress.Familiarity(creature.speciesId) + "/" + creature.familiarityRequired + " familiarity";
                    MakeButton(content, creature.displayName + " · " + status, () => ShowCreature(creature));
                }
            }
            MakeButton(content, "Back to town", Close);
        }

        void ShowCreature(CreatureDefinition creature, string notice = null)
        {
            OpenPanel();
            displayedCreature = creature;
            string id = creature.speciesId;
            bool owned = CreatureProgress.IsTamed(id);
            bool selected = CreatureProgress.Selected == creature;
            Label(creature.displayName, 32);
            Art(creature.Sprite, 135);
            if (notice != null) Label(notice, 24);
            creaturePower = ui.InfoRow(content, creature.actionName.ToUpperInvariant(), "");
            string passive = creature.passive == CreaturePassive.MaxHealth ? "max HP" : creature.passive.ToString().ToLowerInvariant();
            ui.InfoRow(content, creature.passiveName.ToUpperInvariant(), "Party +" + creature.passivePower + " " + passive);
            if (owned)
            {
                creatureBond = ui.InfoRow(content, "BOND", "");
                var track = ui.Panel(content, "Bond progress", true);
                ui.Height(track, 14);
                var fill = Image("Earned bond", track.transform, null);
                fill.color = ui.Theme.gold;
                fill.raycastTarget = false;
                bondFill = fill.rectTransform;
                Label(selected ? "Selected · Acts automatically in battle" : "Select to bring it into battle and earn bond steps.", 23);
                MakeButton(content, selected ? "Empty creature slot" : "Select companion", () =>
                {
                    CreatureProgress.TrySelect(selected ? null : id, out string error);
                    ShowCreature(creature, error);
                });
            }
            else
            {
                ui.InfoRow(content, "FAMILIARITY", CreatureProgress.Familiarity(id) + "/" + creature.familiarityRequired);
                creatureBalance = ui.InfoRow(content, "STEP BANK", "", ui.Steps);
                if (CreatureProgress.Familiarity(id) < creature.familiarityRequired)
                    Label("Earn familiarity from hunt victories and farming rewards.", 23);
                tameButton = MakeButton(content, "Tame for " + creature.tamingSteps.ToString("N0") + " steps", () =>
                {
                    bool tamed = CreatureProgress.TryTame(id, out string error);
                    ShowCreature(creature, tamed ? "Tamed. Select it to begin bonding." : error);
                });
            }
            MakeButton(content, "Back to lodge", ShowCreatureLodge);
            RefreshCreatureDisplay();
        }

        void RefreshCreatureDisplay()
        {
            var creature = displayedCreature;
            if (creature == null) return;
            string id = creature.speciesId;
            long steps = CreatureProgress.BondSteps(id);
            int rank = creature.BondRank(steps);
            int power = creature.PowerAt(rank);
            creaturePower.text = creature.action switch
            {
                CreatureAction.Strike => power + " base damage",
                CreatureAction.Guard => "+" + power + " defense this round",
                CreatureAction.Heal => "Restore " + power + " HP",
                _ => ""
            };
            if (creatureBond != null)
            {
                long next = (long)(rank + 1) * creature.bondStepsPerRank;
                bool capped = rank >= creature.maxBondRank;
                creatureBond.text = capped ? "Max rank " + rank : "Rank " + rank + " · " + steps.ToString("N0") + "/" + next.ToString("N0");
                float earned = capped ? 1f : (float)(steps - (long)rank * creature.bondStepsPerRank) / creature.bondStepsPerRank;
                Place(bondFill, Vector2.zero, new Vector2(Mathf.Clamp01(earned), 1));
            }
            if (tameButton != null)
            {
                int bank = PlayerData.Instance != null ? PlayerData.Instance.inGameSteps : 0;
                creatureBalance.text = bank.ToString("N0");
                tameButton.interactable = bank >= creature.tamingSteps && CreatureProgress.Familiarity(id) >= creature.familiarityRequired;
            }
        }

        void ResetCreatureDisplay()
        {
            displayedCreature = null;
            creatureBalance = creatureBond = creaturePower = null;
            bondFill = null;
            tameButton = null;
        }
    }
}
