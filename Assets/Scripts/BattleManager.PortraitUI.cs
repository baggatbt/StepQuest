using System.Collections;
using System.Collections.Generic;
using System.Linq;
using StepQuest.Adventure;
using UnityEngine;

public partial class BattleManager
{
    [SerializeField] bool usePortraitHud;
    PortraitBattleHud portraitHud;
    int portraitRound;
    float portraitFormationAspect;

    internal string PortraitEncounterTitle => DungeonProgress.InBattle ? DungeonProgress.Encounter?.title ?? "Expedition" :
        AdventureProgress.ActiveHunt?.title ?? "Battle";
    internal string PortraitEncounterContext => DungeonProgress.InBattle
        ? DungeonProgress.BattleDungeon.title + "  /  " + (DungeonProgress.BattleIndex + 1) + " of " + DungeonProgress.BattleDungeon.encounters.Count
        : playerParty.Count + " vs " + enemies.Count;
    internal int PortraitRound => portraitRound;
    internal IReadOnlyList<Character> PortraitTurnOrder => resolvingPhase ? turnOrderList : System.Array.Empty<Character>();
    internal Character PortraitResolvingActor => resolvingPhase && turnOrderList.Count != 0 ? turnOrderList[0] : null;

    internal string PortraitActorName(Character actor)
    {
        int slot = enemies.IndexOf(actor);
        string title = PortraitBattleHud.Display(actor);
        return enemies.Count > 1 && slot >= 0 ? (char)('A' + slot) + " " + title : title;
    }

    internal int PortraitPlansAgainst(Character target)
    {
        if (!planningPhase) return 0;
        int count = 0;
        foreach (var hero in playerParty)
            if (hero != null && plannedActions.TryGetValue(hero, out var plan) && plan.target == target.transform) count++;
        return count;
    }

    IEnumerator InitializePortraitHud()
    {
        yield return null;
        if (!usePortraitHud || mainCamera == null || enemies.Count == 0 || playerParty.Count == 0) yield break;
        if (portraitHud != null)
        {
            timedActionPrompt?.Dispose();
            timedActionPrompt = null;
            portraitHud.Dispose();
        }
        foreach (var root in new[] { heroSelectionPanel, battleStartButton, skillDescriptionPanel, companionSkillsPanel,
            SkillsPanel, heroUIPanels, enemyUIPanel, turnOrderBarPanel, endOfBattlePanel, endOfBattleLossPanel })
        {
            if (root == null) continue;
            if (!root.TryGetComponent<CanvasGroup>(out var mask)) mask = root.AddComponent<CanvasGroup>();
            mask.alpha = 0;
            mask.interactable = mask.blocksRaycasts = false;
        }
        // These behaviours belong to the earlier scene controls. Health references remain
        // assigned for animation and combat callers, while the HUD reads the actor state.
        foreach (var controller in FindObjectsByType<ButtonController>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (controller.gameObject.scene == gameObject.scene) controller.enabled = false;
        ArrangePortraitFormation();
        portraitHud = new PortraitBattleHud(this, mainCamera);
    }

    internal bool TryPlanPortraitAction(Companion hero, Skill skill, Character enemy)
    {
        if (hero == null || skill == null || enemy == null || enemy.health <= 0 || !enemies.Contains(enemy) ||
            !CanPlanAction(hero) || !hero.IsSkillReady(skill) || hero.energy < skill.energyCost) return false;
        currentTarget = enemy.gameObject;
        skillQueue.Clear();
        skillQueue.Enqueue(skill);
        ExecuteQueuedSkills();
        return true;
    }

    void ArrangePortraitFormation()
    {
        if (!usePortraitHud || mainCamera == null) return;
        portraitFormationAspect = mainCamera.aspect;
        Arrange(playerParty, false);
        Arrange(enemies, true);
        if (BattleCreature != null) SetPortraitPosition(BattleCreature, new Vector2(.135f, .36f));
    }

    void Arrange(List<Character> actors, bool enemy)
    {
        Vector2[] slots = actors.Count switch
        {
            1 => enemy ? new[] { new Vector2(.69f, .60f) } : new[] { new Vector2(.30f, .43f) },
            2 => enemy ? new[] { new Vector2(.64f, .64f), new Vector2(.80f, .52f) } :
                new[] { new Vector2(.36f, .49f), new Vector2(.19f, .41f) },
            _ => enemy ? new[] { new Vector2(.63f, .68f), new Vector2(.79f, .56f), new Vector2(.63f, .44f) } :
                new[] { new Vector2(.30f, .60f), new Vector2(.205f, .48f), new Vector2(.39f, .36f) }
        };
        for (int i = 0; i < actors.Count && i < slots.Length; i++)
            if (actors[i] != null) SetPortraitPosition(actors[i], slots[i]);
    }

    void SetPortraitPosition(Character actor, Vector2 slot)
    {
        var plane = new Plane(Vector3.forward, actor.transform.position);
        var ray = mainCamera.ViewportPointToRay(slot);
        if (plane.Raycast(ray, out float distance))
        {
            actor.transform.position = ray.GetPoint(distance);
            actor.originalPosition = actor.transform.position;
        }
    }

    void FitPortraitCreature()
    {
        if (!usePortraitHud || BattleCreature?.spriteRenderer == null) return;
        var avatar = playerParty.FirstOrDefault(hero => hero != null && hero.spriteRenderer != null)?.spriteRenderer;
        if (avatar == null) return;
        var art = BattleCreature.spriteRenderer;
        float height = avatar.bounds.size.y * .46f * BattleCreature.Definition.battleScale;
        art.transform.localScale *= Mathf.Clamp(height / Mathf.Max(.01f, art.bounds.size.y), .25f, 12f);
    }

    void ShowPortraitVictory(HuntDefinition hunt, DungeonDefinition dungeon, DungeonEncounter encounter,
        bool firstClear, bool delivered)
    {
        if (portraitHud == null) return;
        var rewards = new List<string>();
        var material = encounter?.material ?? hunt?.material;
        int units = encounter?.materialQuantity ?? hunt?.materialQuantity ?? 0;
        if (delivered && material != null && units > 0) rewards.Add(material.itemName + "  ×" + units);
        var species = CreatureProgress.Find(hunt?.Enemy?.enemyID);
        if (delivered && species != null && hunt.familiarity > 0)
            rewards.Add(species.displayName + " familiarity  +" + hunt.familiarity);
        if (firstClear && delivered)
        {
            var recipe = dungeon?.rewardRecipe ?? hunt?.firstClearRecipe;
            if (recipe != null) rewards.Add("Recipe unlocked  ·  " + recipe.recipeName);
            if (dungeon != null && !string.IsNullOrEmpty(dungeon.recruitDisplayName))
                rewards.Add("Recruited  ·  " + dungeon.recruitDisplayName);
            if (dungeon != null && HeroTraining.UnlocksSecondSlot(dungeon.id)) rewards.Add("Second training slot unlocked");
            if (hunt != null)
                foreach (string hero in GameManager.Instance.RecruitsForHunt(hunt.id)) rewards.Add("Recruited  ·  " + hero);
        }
        if (!delivered) rewards.Add("Rewards waiting to save");

        bool checkpoint = dungeon != null && !DungeonProgress.IsBoss;
        System.Action camp = checkpoint ? ReturnToMapAfterVictory : null;
        System.Action next = dungeon != null ? GoToNextStage :
            AdventureProgress.InStandaloneBattle ? AdventureProgress.ReturnToVillage : ReturnToMapAfterVictory;
        string totals = delivered ? (expGainedTextComponent?.text ?? "0") + " XP   ·   " +
            (goldGainedTextComponent?.text ?? "0") + " gold" : "";
        portraitHud.ShowResult(checkpoint ? "Checkpoint cleared" : "Victory", PortraitEncounterTitle, totals, rewards,
            checkpoint ? "Next battle" : "Return to map", next, camp);
    }

    void ShowPortraitDefeat()
    {
        if (DungeonProgress.InBattle && DungeonProgress.Current is { } run) PlayerData.Instance.ClearDungeon(run.id);
        portraitHud.ShowResult("Defeat", DungeonProgress.InBattle ? "The expedition has ended." : "The party returns to town.",
            "", System.Array.Empty<string>(), "Return to map", CompleteDefeatTransition);
    }
}
