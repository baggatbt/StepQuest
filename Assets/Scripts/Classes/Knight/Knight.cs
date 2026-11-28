using System;
using System.Collections.Generic;
using UnityEngine;
using StepQuest.Adventure;

[Serializable]
public class Knight : Companion
{
    private const int BASE_HEALTH = 24;
    private const int HEALTH_GROWTH = 5;

    private const int BASE_ATTACK = 5;
    private const float ATTACK_GROWTH_FACTOR = 1.1f;

    private const int BASE_DEFENSE = 2;
    private const float DEFENSE_GROWTH_FACTOR = 0.5f;

private const int BASE_SPEED = 4;

    protected override void Awake()
    {
        base.Awake();

        skillOne = SkillType.Slash;
        
        

        InitializeSkillsBasedOnLevel();
        UpdateStats();
    }

    public override void InitializeSkillsBasedOnLevel()
    {
        availableSkills.Clear();
        bool needsDefaultLoadout = characterData?.equippedSkills is not { Count: > 0 };
        AddAvailableSkill(SkillType.Slash, needsDefaultLoadout);
        if (heroLevel >= 1)
            AddAvailableSkill(SkillType.HeavySlash, needsDefaultLoadout);
        if (heroLevel >= 2)
            AddAvailableSkill(SkillType.TripleHit, needsDefaultLoadout);

        ValidateEquippedSkills();

        if (characterData != null)
        {
            characterData.AvailableSkills = new List<SkillType>(availableSkills);
        }

        Debug.Log($"[Knight] Level {heroLevel} Available skills: {string.Join(", ", availableSkills)}");

        if (characterData != null)
            Debug.Log($"[Knight] Equipped skills: {string.Join(", ", characterData.equippedSkills)}");
    }

    private void AddAvailableSkill(SkillType skill, bool needsDefaultLoadout)
    {
        availableSkills.Add(skill);
        // New unlocks can fill free slots. Rebuilding combat skills preserves a chosen loadout.
        if (needsDefaultLoadout || characterData?.AvailableSkills?.Contains(skill) != true)
            TryAutoEquipSkill(skill);
    }

    private void TryAutoEquipSkill(SkillType skill)
    {
        if (characterData == null)
            return;

        if (characterData.equippedSkills == null)
            characterData.equippedSkills = new List<SkillType>();

        if (characterData.equippedSkills.Contains(skill))
            return;

        int maxSlots = Mathf.Max(1, characterData.maxEquippedSkills);

        if (characterData.equippedSkills.Count < maxSlots)
        {
            characterData.equippedSkills.Add(skill);
            Debug.Log($"[Knight] {skill} unlocked and auto-equipped.");
        }
        else
        {
            Debug.Log($"[Knight] {skill} unlocked but not auto-equipped because skill slots are full.");
        }
    }

    public void UpdateStats()
{
    int previousMaxHealth = maxHealth;

    maxHealth = BASE_HEALTH + ((heroLevel - 1) * HEALTH_GROWTH);

    attackPower = BASE_ATTACK + Mathf.FloorToInt((heroLevel - 1) * ATTACK_GROWTH_FACTOR);

    defensePower = BASE_DEFENSE + Mathf.FloorToInt((heroLevel - 1) * DEFENSE_GROWTH_FACTOR);

    speed = BASE_SPEED;

    ApplyKnightPathStatBonuses();
    ApplyKnightPassiveStatBonuses();

    // These four stats were rebuilt from their base values above. Energy still includes
    // its equipment bonus from CharacterData and must not receive it again.
    if (characterData != null)
    {
        maxHealth += characterData.GetTrainingBonus(TrainingCategory.Endurance);
        attackPower += characterData.GetTrainingBonus(TrainingCategory.Strength);
        defensePower += characterData.GetTrainingBonus(TrainingCategory.Defense);
        speed += characterData.GetTrainingBonus(TrainingCategory.Agility);
        foreach (var item in characterData.GetEquippedDictionary().Values)
        {
            maxHealth += item.maxHealthBonus;
            attackPower += item.attackBonus;
            defensePower += item.defenseBonus;
            speed += item.speedBonus;
        }
    }

    if (health > 0 && previousMaxHealth > 0)
        health += Mathf.Max(0, maxHealth - previousMaxHealth);
    health = Mathf.Clamp(health, 0, maxHealth);
}

    private void ApplyKnightPathStatBonuses()
    {
        if (characterData == null)
            return;

        switch (characterData.knightPath)
        {
            case KnightPath.Guardian:
                maxHealth += 5;
                defensePower += 1;
                break;

            case KnightPath.Duelist:
                attackPower += 1;
                speed += 1;
                break;

            case KnightPath.Spellblade:
                attackPower += 1;
                break;
        }
    }

    private void ApplyKnightPassiveStatBonuses()
    {
        if (characterData == null)
            return;

        switch (characterData.knightPassive)
        {
            case KnightPassive.IronBody:
                maxHealth = Mathf.RoundToInt(maxHealth * 1.10f);
                break;
        }
    }

    public override void LevelUp(bool save = true)
    {
        while (heroExp >= ExpToNextLevel(heroLevel))
        {
            heroExp -= ExpToNextLevel(heroLevel);
            heroLevel++;

            UpdateStats();
            InitializeSkillsBasedOnLevel();

            energy = maxEnergy;

            CheckMilestoneUnlocks();

            if (save) SaveCharacterData();

            Debug.Log($"[Knight] Leveled up to {heroLevel}");
        }
    }

    private void CheckMilestoneUnlocks()
    {
        if (characterData == null)
            return;

        if (heroLevel == 3)
        {
            Debug.Log("[Knight] Milestone reached: Triple Slash unlocked!");
        }

        if (heroLevel == 5)
        {
            Debug.Log("[Knight] Milestone reached: Taunt unlocked!");
        }

        if (heroLevel >= 6 && !characterData.hasChosenLevel6Modifier)
        {
            Debug.Log("[Knight] Level 6 reached. Player should choose a Slash modifier.");
            // Later: open modifier choice UI here.
        }

        if (heroLevel >= 8 && !characterData.hasChosenLevel8Passive)
        {
            Debug.Log("[Knight] Level 8 reached. Player should choose a passive.");
            // Later: open passive choice UI here.
        }

        if (heroLevel >= 10 && !characterData.hasChosenLevel10Path)
        {
            Debug.Log("[Knight] Level 10 reached. Player should choose a Knight path.");
            // Later: open path choice UI here.
        }
    }

    public void ChooseSlashModifier(KnightSlashModifier modifier)
    {
        if (characterData == null)
            return;

        if (heroLevel < 6)
        {
            Debug.LogWarning("[Knight] Slash modifier requires level 6.");
            return;
        }

        if (characterData.hasChosenLevel6Modifier)
        {
            Debug.LogWarning("[Knight] Slash modifier already chosen.");
            return;
        }

        characterData.knightSlashModifier = modifier;
        characterData.hasChosenLevel6Modifier = true;

        SaveCharacterData();

        Debug.Log($"[Knight] Chose Slash modifier: {modifier}");
    }

    public void ChoosePassive(KnightPassive passive)
    {
        if (characterData == null)
            return;

        if (heroLevel < 8)
        {
            Debug.LogWarning("[Knight] Passive choice requires level 8.");
            return;
        }

        if (characterData.hasChosenLevel8Passive)
        {
            Debug.LogWarning("[Knight] Passive already chosen.");
            return;
        }

        characterData.knightPassive = passive;
        characterData.hasChosenLevel8Passive = true;

        UpdateStats();
        SaveCharacterData();

        Debug.Log($"[Knight] Chose passive: {passive}");
    }

    public void ChoosePath(KnightPath path)
    {
        if (characterData == null)
            return;

        if (heroLevel < 10)
        {
            Debug.LogWarning("[Knight] Path choice requires level 10.");
            return;
        }

        if (characterData.hasChosenLevel10Path)
        {
            Debug.LogWarning("[Knight] Path already chosen.");
            return;
        }

        characterData.knightPath = path;
        characterData.hasChosenLevel10Path = true;

        UpdateStats();
        SaveCharacterData();

        Debug.Log($"[Knight] Chose path: {path}");
    }

    public override List<SkillType> AvailableSkills => availableSkills;

    public override List<SkillType> LockedSkills => new List<SkillType>
    {
        SkillType.ReflectDamagePassive,
        SkillType.SpeedBreak,
    };

    public override List<SkillType> AllSkills => new List<SkillType>
{
    SkillType.Slash,
    SkillType.HeavySlash,
    SkillType.TripleHit,
    SkillType.Taunt,
    SkillType.SpeedBreak,
};

    private List<SkillType> mainSkills = new List<SkillType>
{
    SkillType.Slash,
    SkillType.HeavySlash,
    SkillType.TripleHit,
    SkillType.Taunt,
    SkillType.SpeedBreak,
};

    public override List<SkillType> MainSkills => mainSkills;

    public override Skill GetSkillInstance(SkillType skillType)
    {
        switch (skillType)
        {
            case SkillType.Slash:
                return new Slash();

            case SkillType.TripleHit:
                return new TripleHitSkill();

            case SkillType.Taunt:
                return new Taunt();
                
            case SkillType.HeavySlash:
                return new HeavySlash();

            case SkillType.ReflectDamagePassive:
                return new ReflectDamagePassive();

            case SkillType.SpeedBreak:
                return new SpeedBreak();

            default:
                Debug.LogError("Unknown skill type for Knight: " + skillType);
                return null;
        }
    }
}
