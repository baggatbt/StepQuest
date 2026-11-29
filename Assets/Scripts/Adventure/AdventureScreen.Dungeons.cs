using System;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace StepQuest.Adventure
{
    public partial class AdventureScreen
    {
        void RenderMapDetails(string notice = null)
        {
            ClearMapDetailRows();
            if (selectedNode == null) return;
            if (selectedNode.type == RegionNodeType.Dungeon) RenderDungeonDetails(notice);
            else RenderHuntDetails(notice);
        }

        void ClearMapDetailRows()
        {
            mapEntry = null;
            if (mapDetails == null) return;
            foreach (Transform child in mapDetails)
            {
                child.gameObject.SetActive(false);
                Destroy(child.gameObject);
            }
        }

        void MapDetailHeading(string title, string subtitle, Sprite portrait = null, int? steps = null)
        {
            var image = Image("Encounter portrait", mapDetails, portrait);
            image.preserveAspect = true;
            image.raycastTarget = false;
            image.enabled = portrait != null;
            Place(image.rectTransform, new Vector2(.03f, .68f), new Vector2(.18f, .97f));
            float left = portrait == null ? .035f : .20f;
            var main = MapText(mapDetails, title, ui.Theme.headingSize, new Vector2(left, .80f), new Vector2(.86f, .98f), true);
            main.alignment = TextAlignmentOptions.MidlineLeft;
            var sub = MapText(mapDetails, subtitle, ui.Theme.secondarySize, new Vector2(left, .64f), new Vector2(steps.HasValue ? .74f : .96f, .81f));
            sub.alignment = TextAlignmentOptions.MidlineLeft;
            sub.color = ui.Theme.muted;
            if (steps.HasValue)
            {
                var cost = ui.IconValue(mapDetails, "Entry steps", ui.Steps, steps.Value.ToString("N0"), 20);
                Place((RectTransform)cost.transform.parent, new Vector2(.76f, .65f), new Vector2(.96f, .80f));
            }
            var close = ui.Button(mapDetails, "X", HideMapDetails, RpgButtonKind.Navigation);
            Place(close.GetComponent<RectTransform>(), new Vector2(.866f, .77f), new Vector2(.985f, .977f));
        }

        void RenderHuntDetails(string notice)
        {
            var node = selectedNode;
            var hunt = node.Hunt(townHub);
            if (hunt == null) { MapDetailHeading(node.encounterId, "Encounter unavailable"); return; }
            bool unlocked = node.IsAvailable(townHub);
            string subtitle = (node.type == RegionNodeType.Elite ? "Elite · " : "") + hunt.EnemyName +
                " x1 · Rec. Lv " + node.recommendedLevel;
            MapDetailHeading(hunt.title, subtitle, hunt.Portrait, hunt.stepCost);
            MapRewards(hunt.experience, hunt.gold, new[] { (hunt.material, hunt.materialQuantity) });

            if (!unlocked)
            {
                MapDetailMessage(notice ?? RegionProgress.Requirements(townHub, hunt.minimumKnightLevel,
                    hunt.requiredHuntId, hunt.requiredDungeonId), true, .18f, .44f);
                return;
            }

            bool cleared = node.IsCleared;
            bool farmable = cleared && node.type == RegionNodeType.Standard && FarmingProgress.OffersFarm(hunt);
            var farmers = FarmingProgress.Assignments.Where(entry => entry.huntId == hunt.id).ToArray();
            string status = notice ?? (hunt.firstClearRecipe != null && !cleared ?
                "First clear · " + hunt.firstClearRecipe.recipeName + " recipe" :
                farmers.Length > 0 ? farmers.Length + (farmers.Length == 1 ? " hero farming" : " heroes farming") :
                !cleared && ReferenceEquals(hunt, FirstHunt) ? "Choose a skill, then tap the enemy." : "");
            string capacity = PartyCapacity(hunt.minimumHeroes, hunt.maximumHeroes);
            MapDetailMessage(capacity + (string.IsNullOrEmpty(status) ? "" : " · " + status), notice != null, .24f, .44f);

            mapEntryCost = hunt.stepCost;
            mapEntry = MapAction(cleared ? "Replay battle" : "Battle", .04f, farmable ? .55f : .96f,
                () => OpenPartySelection(node, CaptureMapVisit()), RpgButtonKind.Primary);
            if (farmable)
                MapAction("Idle farm", .57f, .96f, () =>
                {
                    var visit = CaptureMapVisit();
                    ShowIdleFarmLocation(hunt, () => OpenAdventureMap(visit: visit));
                });
        }

        void RenderDungeonDetails(string notice)
        {
            var node = selectedNode;
            var dungeon = node.Dungeon(townHub);
            if (dungeon == null) { MapDetailHeading(node.encounterId, "Expedition unavailable"); return; }
            var boss = dungeon.bossPrefab;
            string bossName = boss?.GetComponent<Enemy>()?.enemyName ?? dungeon.encounters.LastOrDefault()?.title ?? "Boss";
            var run = DungeonProgress.Current;
            bool resume = run?.dungeonId == dungeon.id;
            string subtitle = resume ? "Battle " + (run.encounterIndex + 1) + "/" + dungeon.encounters.Count + " · Entry paid" :
                dungeon.encounters.Count + " battles · Rec. Lv " + node.recommendedLevel;
            MapDetailHeading(dungeon.title, subtitle, boss?.GetComponentInChildren<SpriteRenderer>()?.sprite,
                resume ? null : dungeon.stepCost);
            var materials = dungeon.encounters.Where(encounter => encounter?.material != null).GroupBy(encounter => encounter.material)
                .Select(group => (group.Key, group.Sum(encounter => encounter.materialQuantity))).Take(2).ToArray();
            MapRewards(dungeon.encounters.Sum(encounter => encounter.experience), dungeon.encounters.Sum(encounter => encounter.gold), materials);

            if (!node.IsAvailable(townHub))
            {
                MapDetailMessage("Boss · " + bossName, false, .30f, .46f);
                MapDetailMessage(notice ?? RegionProgress.Requirements(townHub, dungeon.minimumKnightLevel,
                    dungeon.requiredHuntId, dungeon.requiredDungeonId), true, .10f, .30f);
                return;
            }

            var milestones = new[] { dungeon.recruitDisplayName, dungeon.rewardRecipe?.recipeName,
                HeroTraining.UnlocksSecondSlot(dungeon.id) ? "+1 training slot" : null }.Where(text => !string.IsNullOrEmpty(text));
            string reward = string.Join(" · ", milestones);
            string status = resume ? string.Join(" · ", run.party.Select(hero => hero.heroId + " " + hero.health + " HP")) :
                run != null ? "Finish or abandon the paid expedition first." :
                "Boss · " + bossName + (node.IsCleared ? "  ·  Cleared" :
                    string.IsNullOrEmpty(reward) ? "" : "\nFirst clear · " + reward);
            MapDetailMessage(notice ?? (resume ? status : PartyCapacity(dungeon.minimumHeroes, dungeon.maximumHeroes) + " · " + status),
                notice != null, .235f, .46f);

            if (resume)
            {
                bool hasSupplies = run.encounterIndex > 0 && run.supplies.Any(entry => entry.remaining > 0);
                MapAction("Resume", .04f, hasSupplies ? .37f : .55f, () => LaunchFromMap(() =>
                {
                    if (DungeonProgress.TryResume(townHub, out var error)) return true;
                    RenderMapDetails(error);
                    return false;
                }), RpgButtonKind.Primary);
                if (hasSupplies)
                    MapAction("Supplies", .39f, .67f, () => ShowDungeonSupplies(CaptureMapVisit()));
                MapAction("Abandon", hasSupplies ? .69f : .57f, .96f, ConfirmMapAbandon);
            }
            else if (run != null)
                MapAction("View expedition", .04f, .96f, () => OpenAdventureMap(run.dungeonId));
            else
            {
                mapEntryCost = dungeon.stepCost;
                mapEntry = MapAction("Enter dungeon", .04f, .96f, () => OpenPartySelection(node, CaptureMapVisit()), RpgButtonKind.Primary);
            }
        }

        void ConfirmMapAbandon()
        {
            ClearMapDetailRows();
            MapDetailHeading("Abandon expedition?", "Earned rewards stay in your bag.");
            MapDetailMessage("The entry steps have already been spent.", true, .28f, .60f);
            MapAction("Keep expedition", .04f, .55f, () => RenderMapDetails());
            MapAction("Abandon", .57f, .96f, () =>
            {
                RenderMapDetails(DungeonProgress.TryAbandon() ? "Expedition ended." : "Rewards are waiting to save.");
                RefreshMap();
            });
        }

        void MapRewards(int xp, int gold, (MaterialItem item, int amount)[] materials)
        {
            var rewards = new[] { (ui.Theme.copperIcon, gold.ToString("N0")), ((Sprite)null, xp + " XP") }
                .Concat(materials.Where(entry => entry.item != null).Select(entry => (entry.item.itemIcon, entry.item.itemName + " x" + entry.amount)))
                .ToArray();
            float width = .92f / rewards.Length;
            for (int i = 0; i < rewards.Length; i++)
            {
                var box = ui.Panel(mapDetails, "Potential reward", true);
                box.raycastTarget = false;
                Place(box.rectTransform, new Vector2(.04f + i * width, .47f),
                    new Vector2(.04f + (i + 1) * width - .008f, .644f));
                var icon = Image("Reward icon", box.transform, rewards[i].Item1);
                icon.enabled = icon.sprite != null;
                icon.raycastTarget = false;
                icon.preserveAspect = true;
                Place(icon.rectTransform, new Vector2(.06f, .19f), new Vector2(.28f, .81f));
                var label = MapText(box.transform, rewards[i].Item2, ui.Theme.secondarySize,
                    new Vector2(icon.enabled ? .28f : .04f, .11f), new Vector2(.97f, .89f));
                label.textWrappingMode = TextWrappingModes.NoWrap;
                label.enableAutoSizing = true;
                label.fontSizeMin = 15 * UiScale;
                label.fontSizeMax = ui.Theme.secondarySize * UiScale;
            }
        }

        TMP_Text MapDetailMessage(string message, bool warning, float low, float high)
        {
            var label = MapText(mapDetails, message, ui.Theme.secondarySize, new Vector2(.04f, low), new Vector2(.96f, high));
            label.color = warning ? ui.Theme.warning : ui.Theme.muted;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            return label;
        }

        Button MapAction(string text, float left, float right, UnityEngine.Events.UnityAction action,
            RpgButtonKind kind = RpgButtonKind.Secondary)
        {
            var button = ui.Button(mapDetails, text, action, kind);
            Place(button.GetComponent<RectTransform>(), new Vector2(left, .025f), new Vector2(right, .235f));
            return button;
        }

    }
}
