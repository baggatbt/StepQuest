using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        static string PartyCapacity(int minimum, int maximum) => maximum == 1 ? "Solo" :
            minimum == maximum ? maximum + " heroes required" :
            minimum > 1 ? minimum + "-" + maximum + " heroes" : "Up to " + maximum + " heroes";

        void OpenPartySelection(RegionNode node, OverworldVisit visit, List<string> selected = null, string notice = null,
            Dictionary<int, int> supplies = null)
        {
            var game = GameManager.Instance;
            var hunt = node.Hunt(townHub);
            var dungeon = node.Dungeon(townHub);
            int max = Mathf.Clamp(hunt?.maximumHeroes ?? dungeon.maximumHeroes, 1, 3);
            int min = Mathf.Clamp(hunt?.minimumHeroes ?? dungeon.minimumHeroes, 1, max);
            selected ??= AdventureProgress.DefaultBattleParty(game, min, max).ToList();
            supplies ??= new Dictionary<int, int>();
            OpenPanel(118);
            Label(node.Title(townHub), 32);
            Label("Party · " + selected.Count + "/" + max + " · " + PartyCapacity(min, max), 24);
            if (notice != null) Label(notice, 22);
            foreach (var hero in game.characterDataDictionary.Values.Where(game.IsHeroAvailable))
            {
                var farm = FarmingProgress.ForHero(hero.heroID);
                bool chosen = selected.Contains(hero.heroID);
                var text = farm != null ? FarmStatus(farm) : (chosen ? "Selected" : "Available") +
                    " · " + hero.maxHealth + " HP · " + hero.attackPower + " ATK";
                var entry = HeroMenuCard(hero, text, () =>
                {
                    if (farm != null)
                        ShowIdleFarm(farm, () => OpenPartySelection(node, visit, selected, supplies: supplies),
                            () => OpenPartySelection(node, visit, selected, supplies: supplies));
                    else
                    {
                        if (chosen) selected.Remove(hero.heroID);
                        else if (selected.Count < max) selected.Add(hero.heroID);
                        OpenPartySelection(node, visit, selected, supplies: supplies);
                    }
                });
                entry.interactable = farm != null || chosen || selected.Count < max;
            }
            if (CreatureProgress.Selected is { } creature) Label("Companion · " + creature.displayName, 22);
            if (dungeon != null && EquipmentCraftingManager.Instance is { } smith)
                AddSupplyPacking(smith, supplies, () => OpenPartySelection(node, visit, selected, supplies: supplies));
            int cost = hunt?.stepCost ?? dungeon.stepCost;
            var start = ui.Button(actionFooter, dungeon == null ? "Start battle" : "Enter dungeon", () =>
            {
                string error;
                bool entered = hunt != null ? AdventureProgress.LaunchHunt(townHub, hunt, out error, selected) :
                    DungeonProgress.TryEnter(townHub, dungeon, out error, selected, supplies);
                if (entered)
                {
                    AdventureProgress.RememberParty(max, selected);
                    OverworldVisit.Remember(visit);
                }
                else OpenPartySelection(node, visit, selected, error, supplies);
            }, RpgButtonKind.Primary);
            var startLabel = start.GetComponentInChildren<TMP_Text>();
            startLabel.alignment = TextAlignmentOptions.MidlineLeft;
            Place(startLabel.rectTransform, new Vector2(.02f, 0), new Vector2(.67f, 1));
            bool canStart = selected.Count >= min && PlayerData.Instance.inGameSteps >= cost;
            var price = ui.IconValue(start.transform, "Entry steps", canStart ? ui.StepsInk : ui.Steps,
                cost.ToString("N0"), 22, canStart ? ui.Theme.ink : ui.Theme.muted);
            Place((RectTransform)price.transform.parent, new Vector2(.71f, 0), new Vector2(.97f, 1));
            start.interactable = canStart;
            MakeButton(actionFooter, "Back to map", () => OpenAdventureMap(visit: visit));
        }
    }
}
