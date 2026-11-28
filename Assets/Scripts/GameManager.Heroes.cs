using System.Collections.Generic;
using UnityEngine;

public partial class GameManager
{
    readonly Dictionary<string, PlayableHeroDefinition> registeredHeroes = new Dictionary<string, PlayableHeroDefinition>();
    readonly List<CharacterData> runtimeHeroData = new List<CharacterData>();

    void LoadHeroRoster()
    {
        for (int i = 0; i < allCharacterData.Count; i++)
        {
            var source = allCharacterData[i];
            if (source == null) continue;
            var data = Instantiate(source);
            allCharacterData[i] = data;
            runtimeHeroData.Add(data);
            if (source == knightData) knightData = data;
            if (source == archerData) archerData = data;
        }

        RegisterAdditionalHeroes();
        foreach (var data in allCharacterData)
        {
            if (data == null) continue;
            data.LoadData();
            if (data == knightData) data.isUnlocked = true;
            characterDataDictionary[data.heroID] = data;
        }
    }

    void RegisterAdditionalHeroes()
    {
        foreach (var definition in Resources.LoadAll<PlayableHeroDefinition>("Heroes"))
        {
            if (definition == null || string.IsNullOrEmpty(definition.heroID) || definition.characterData == null || definition.prefab == null)
            { Debug.LogError("A registered hero is missing its ID, data, or prefab."); continue; }
            if (registeredHeroes.ContainsKey(definition.heroID)) continue;
            registeredHeroes.Add(definition.heroID, definition);
            // Keep authored defaults immutable; discover the new hero independently
            // of the contents of an older save's character or party lists.
            var data = Instantiate(definition.characterData);
            data.name = definition.characterData.name + " (runtime)";
            data.heroID = definition.heroID;
            if (data.heroID == Buffmage.HeroID && !PlayerPrefs.HasKey("CharacterData_" + data.heroID))
                Buffmage.InitializeNewData(data, BuffmageSettings.Load());
            allCharacterData.RemoveAll(h => h != null && h.heroID == data.heroID);
            allCharacterData.Add(data); runtimeHeroData.Add(data);
        }
    }

    public bool IsHeroAvailable(CharacterData data)
    {
        return data != null && (data.isUnlocked ||
            (registeredHeroes.TryGetValue(data.heroID, out var definition) && (definition.DevelopmentAvailable ||
            (definition.HasMilestone && StepQuest.Adventure.RegionProgress.Meets(0, definition.requiredHuntId, definition.requiredDungeonId)))));
    }

    public string GetHeroUnlockStatus(CharacterData data)
    {
        if (data == null) return "Unavailable";
        if (data.isUnlocked) return "Unlocked";
        if (registeredHeroes.TryGetValue(data.heroID, out var definition) && definition.HasMilestone)
        {
            if (IsHeroAvailable(data)) return "Recruited";
            var hub = Resources.Load<StepQuest.Adventure.TownHubDefinition>("Adventure/TownHub");
            if (hub != null) return StepQuest.Adventure.RegionProgress.Requirements(hub, 0, definition.requiredHuntId, definition.requiredDungeonId);
        }
        return IsHeroAvailable(data) ? "Development testing" : "Locked - quest reward";
    }

    public IEnumerable<string> RecruitsForHunt(string huntId)
    {
        foreach (var hero in registeredHeroes.Values)
            if (hero.requiredHuntId == huntId && characterDataDictionary.TryGetValue(hero.heroID, out var data) &&
                IsHeroAvailable(data)) yield return hero.heroID;
    }

    // Future quest rewards can call UnlockHero("Buffmage"). Only this explicit
    // permanent unlock writes isUnlocked; the development override never does.
    public bool UnlockHero(string heroID)
    {
        if (!characterDataDictionary.TryGetValue(heroID, out var data)) return false;
        data.isUnlocked = true; data.SaveData(); return true;
    }

    void FilterUnavailablePartyMembers()
    {
        var seen = new HashSet<string>();
        currentPartyHeroIDs.RemoveAll(id => string.IsNullOrEmpty(id) || !seen.Add(id)
            || !characterDataDictionary.TryGetValue(id, out var data) || !IsHeroAvailable(data)
            || GetCharacterPrefab(id) == null);
        if (currentPartyHeroIDs.Count > 3) currentPartyHeroIDs.RemoveRange(3, currentPartyHeroIDs.Count - 3);
    }
}
