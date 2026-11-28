using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace StepQuest.Adventure
{
    public enum RegionNodeType { Standard, Elite, Dungeon }

    [Serializable]
    public sealed class RegionNode
    {
        public string encounterId;
        public RegionNodeType type;
        public Vector2 position;
        public Sprite landmark;
        [Min(1)] public int recommendedLevel = 1;
        public bool countsForCompletion = true;

        public HuntDefinition Hunt(TownHubDefinition hub) => type == RegionNodeType.Dungeon ? null :
            hub.hunts.Find(hunt => hunt?.id == encounterId);
        public DungeonDefinition Dungeon(TownHubDefinition hub) => type != RegionNodeType.Dungeon ? null :
            hub.dungeons.Find(dungeon => dungeon?.id == encounterId);
        public string Title(TownHubDefinition hub) => Hunt(hub)?.title ?? Dungeon(hub)?.title ?? encounterId;
        public bool IsAvailable(TownHubDefinition hub) => type == RegionNodeType.Dungeon ?
            DungeonProgress.IsUnlocked(Dungeon(hub)) : HuntProgress.IsUnlocked(Hunt(hub));
        public bool IsCleared => type == RegionNodeType.Dungeon ? DungeonProgress.IsCompleted(encounterId) :
            HuntProgress.IsCompleted(encounterId);

        public string Requirements(TownHubDefinition hub)
        {
            var hunt = Hunt(hub);
            var dungeon = Dungeon(hub);
            return RegionProgress.Requirements(hub, hunt?.minimumKnightLevel ?? dungeon?.minimumKnightLevel ?? 0,
                hunt?.requiredHuntId ?? dungeon?.requiredHuntId, hunt?.requiredDungeonId ?? dungeon?.requiredDungeonId);
        }
    }

    [Serializable]
    public sealed class RegionPath
    {
        public string from;
        public string to;
        public List<Vector2> bends = new();
    }

    [CreateAssetMenu(menuName = "StepQuest/Adventure Region")]
    public sealed class RegionMapDefinition : ScriptableObject
    {
        public string id;
        public string title;
        public Sprite background;
        public Sprite dungeonMarker;
        public Sprite goldIcon;
        public string requiredDungeonId;
        public string requiredRegionId;
        public List<RegionNode> nodes = new();
        public List<RegionPath> paths = new();

        public RegionNode Find(string encounterId) => nodes.Find(node => node?.encounterId == encounterId);
        public bool Complete => nodes.Any(node => node != null && node.countsForCompletion) &&
            nodes.All(node => node == null || !node.countsForCompletion || node.IsCleared);
        public bool IsUnlocked(TownHubDefinition hub) => RegionProgress.Meets(0, null, requiredDungeonId) &&
            (string.IsNullOrEmpty(requiredRegionId) || hub.regions.Exists(region => region?.id == requiredRegionId && region.Complete));
    }

    static class RegionProgress
    {
        public static int KnightLevel => GameManager.Instance != null &&
            GameManager.Instance.characterDataDictionary.TryGetValue("Knight", out var knight) ? knight.heroLevel : 1;

        public static bool Meets(int minimum, string huntId, string dungeonId) => KnightLevel >= minimum &&
            (string.IsNullOrEmpty(huntId) || HuntProgress.IsCompleted(huntId)) &&
            (string.IsNullOrEmpty(dungeonId) || DungeonProgress.IsCompleted(dungeonId));

        public static string Requirements(TownHubDefinition hub, int minimum, string huntId, string dungeonId)
        {
            var unmet = new List<string>();
            if (KnightLevel < minimum) unmet.Add("Reach Knight level " + minimum);
            if (!string.IsNullOrEmpty(huntId) && !HuntProgress.IsCompleted(huntId))
                unmet.Add("Clear " + (hub.hunts.Find(hunt => hunt?.id == huntId)?.title ?? huntId));
            if (!string.IsNullOrEmpty(dungeonId) && !DungeonProgress.IsCompleted(dungeonId))
                unmet.Add("Clear " + (hub.dungeons.Find(dungeon => dungeon?.id == dungeonId)?.title ?? dungeonId));
            return string.Join("  ·  ", unmet);
        }
    }
}
