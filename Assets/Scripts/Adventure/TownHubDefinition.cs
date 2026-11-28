using System;
using System.Collections.Generic;
using UnityEngine;
namespace StepQuest.Adventure
{
    [Serializable]
    public class HuntDefinition
    {
        public string id;
        public string title;
        public string stageId;
        public string requiredHuntId;
        public string requiredDungeonId;
        [Min(0)] public int minimumKnightLevel;
        public EquipmentCraftingRecipe firstClearRecipe;
        public bool disableFarming;
        [Range(1, 3)] public int maximumHeroes = 2;
        [Range(1, 3)] public int minimumHeroes = 1;
        [Min(0)] public int idleYieldSteps;
        public GameObject enemyPrefab;
        public string difficulty;
        [Min(1)] public int stepCost;
        [Min(1)] public int experience;
        [Min(1)] public int gold;
        public MaterialItem material;
        [Min(1)] public int materialQuantity;
        [Min(1)] public int familiarity = 1;

        public Enemy Enemy => enemyPrefab != null ? enemyPrefab.GetComponent<Enemy>() : null;
        public Sprite Portrait => Enemy?.spriteRenderer?.sprite ?? enemyPrefab?.GetComponentInChildren<SpriteRenderer>()?.sprite ?? Enemy?.enemyIcon;
        public string EnemyName => string.IsNullOrWhiteSpace(Enemy?.enemyName) ? enemyPrefab?.name : Enemy.enemyName;
    }

    [Serializable]
    public sealed class DungeonEncounter
    {
        public string stageId;
        public string title;
        [Min(1)] public int experience;
        [Min(1)] public int gold;
        public MaterialItem material;
        [Min(1)] public int materialQuantity;
    }

    [Serializable]
    public sealed class DungeonDefinition
    {
        public string id;
        public string title;
        public string requiredHuntId;
        public string requiredDungeonId;
        [Min(0)] public int minimumKnightLevel;
        [Range(1, 3)] public int maximumHeroes = 2;
        [Range(1, 3)] public int minimumHeroes = 1;
        [Min(1)] public int stepCost;
        public string recruitHeroId;
        public string recruitDisplayName;
        public EquipmentCraftingRecipe rewardRecipe;
        public GameObject bossPrefab;
        public List<DungeonEncounter> encounters = new();
    }

    [CreateAssetMenu(menuName = "StepQuest/Town hub")]
    public class TownHubDefinition : ScriptableObject
    {
        public List<HuntDefinition> hunts = new();
        public List<IdleFarmTarget> idleFarmTargets = new();
        public List<DungeonDefinition> dungeons = new();
        public List<RegionMapDefinition> regions = new();
        public TrainingSettings training;

        public IEnumerable<(RegionMapDefinition region, RegionNode node, int amount, bool farmable)> SourcesFor(MaterialItem material)
        {
            if (material == null) yield break;
            foreach (var region in regions)
            {
                if (region == null) continue;
                foreach (var node in region.nodes)
                {
                    if (node == null) continue;
                    var hunt = node.Hunt(this);
                    if (hunt?.material?.itemID == material.itemID)
                        yield return (region, node, hunt.materialQuantity, FarmingProgress.OffersFarm(hunt) && node.IsCleared);
                    var dungeon = node.Dungeon(this);
                    if (dungeon == null) continue;
                    int amount = 0;
                    foreach (var encounter in dungeon.encounters)
                        if (encounter?.material?.itemID == material.itemID) amount += encounter.materialQuantity;
                    if (amount > 0) yield return (region, node, amount, false);
                }
            }
        }
    }
}
