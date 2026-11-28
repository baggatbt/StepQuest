using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;

[Serializable]
public abstract class Companion : Character
{
    [SerializeField]
    protected List<SkillType> availableSkills = new List<SkillType>();
    protected List<SkillType> lockedSkills = new List<SkillType>();

    public virtual List<SkillType> AvailableSkills => availableSkills;
    public virtual List<SkillType> LockedSkills => lockedSkills;
    public abstract List<SkillType> AllSkills { get; }
    public abstract List<SkillType> MainSkills { get; }
    public abstract Skill GetSkillInstance(SkillType skillType);

    public string heroID;
    public int heroLevel;
    public int heroExp;
    public GameObject skillTreePanel;
    public Sprite heroIcon;
    public Sprite fullHeroImage;
    public int heroStatPoints;
    public int heroSkillPoints;
    public int stamina;
    public int maxStamina;
    public bool isUnlocked;
    public int atkGrowth;
    public int healthGrowth;
    public int energyGrowth;
    
    public SkillType skillOne;
    public SkillType skillTwo;

    // Implementing Scriptable Objects for hero data
    public CharacterData characterData;
    public Dictionary<string, int> statUpgradeProgress = new Dictionary<string, int>
    {
        {"atk", 0},
        {"hp", 0},
        {"spd", 0},
        {"sp", 0}
    };
    public Dictionary<EquipmentType, Equipment> equippedItems = new Dictionary<EquipmentType, Equipment>();

    [Serializable]
    public struct SerializableCharacterData
    {
        public int health;
        public int maxHealth;
        public int energy;
        public int maxEnergy;
        public int attackPower;
        public int defensePower;
        public int defensePenetration;
        public int speed;
        public int heroLevel;
        public int heroExp;
        public int heroSkillPoints;
        public int heroStatPoints;
        public int stamina;
        public int maxStamina;
    }

    protected override void Awake()
{
    base.Awake();

    if (characterData != null)
    {
        if (GameManager.Instance != null &&
            GameManager.Instance.characterDataDictionary.TryGetValue(characterData.heroID, out var savedHero))
            characterData = savedHero;
        else
        {
            characterData = Instantiate(characterData);
            characterData.LoadData();
        }
        SetCharacterData(characterData);    // apply into this instance
    }
    else
    {
        Debug.LogError("Character data is not assigned.");
    }
}


    public void SetCharacterData(CharacterData data)
{
    characterData = data;
    InitializeCharacterStats();
}


public void InitializeCharacterStats()
{
    if (characterData != null)
    {
        heroID = characterData.heroID;
        heroLevel = characterData.heroLevel;
        heroExp = characterData.heroExp;
        skillTreePanel = characterData.skillTreePanel;
        heroStatPoints = characterData.heroStatPoints;
        heroSkillPoints = characterData.heroSkillPoints;
        stamina = characterData.stamina;
        maxStamina = characterData.maxStamina;
        maxHealth = characterData.maxHealth;
        health = characterData.health;
        maxEnergy = characterData.maxEnergy;
        energy = characterData.energy;
        speed = characterData.speed;
        attackPower = characterData.attackPower;
        defensePower = characterData.defensePower;
       
    }
    else
    {
        Debug.LogError("Character data is not assigned.");
    }
}




    public abstract void LevelUp(bool save = true);

    public abstract void InitializeSkillsBasedOnLevel();

    public void UnlockSkill(SkillType skillType)
    {
        if (LockedSkills.Contains(skillType))
        {
            LockedSkills.Remove(skillType);
            AvailableSkills.Add(skillType);
            Debug.Log(skillType.ToString() + " unlocked.");
        }
        else
        {
            Debug.LogError(skillType.ToString() + " is not in the LockedSkills list.");
        }
    }

    public void SaveCharacterData() => SaveCharacterData(false);

    public void SaveCharacterData(bool recoverVitals)
    {
        CopyProgressToCharacterData(recoverVitals);
        characterData?.SaveData();
    }

    internal void CopyProgressToCharacterData(bool recoverVitals)
{
    if (characterData != null)
    {
        characterData.health = recoverVitals ? maxHealth : health;
        characterData.maxHealth = maxHealth;
        characterData.energy = recoverVitals ? maxEnergy : energy;
        characterData.maxEnergy = maxEnergy;
        characterData.attackPower = attackPower;
        characterData.defensePower = defensePower;
        characterData.speed = speed;
        characterData.heroLevel = heroLevel;
        characterData.heroExp = heroExp;
        characterData.heroSkillPoints = heroSkillPoints;
        characterData.heroStatPoints = heroStatPoints;
        characterData.stamina = stamina;
        characterData.maxStamina = maxStamina;
   

       

    }
}

    public void LoadCharacterData()
    {
        if (characterData != null)
        {
            characterData.LoadData();
            
        }
    }

    public void DeleteCharacterData()
{
    if (characterData == null)
    {
        Debug.LogWarning("No characterData assigned. Cannot delete character data.");
        return;
    }

    string key = "CharacterData_" + characterData.heroID;

    if (PlayerPrefs.HasKey(key))
    {
        PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
        Debug.Log("Deleted saved data for " + characterData.heroID);
    }
    else
    {
        Debug.Log("No saved data found for " + characterData.heroID);
    }
}


    public int baseExp = 30; // Starting value for experience points
    public float growthFactor = 1.1f; // Growth factor for exponential increase
    public int ExpToNextLevel(int heroLevel)
    {
        int exp = Mathf.RoundToInt(baseExp * Mathf.Pow(growthFactor, heroLevel));
        Debug.Log($"EXP to next level (Level {heroLevel}): {exp}");
        return exp;
    }

    public void RecoverHealth(int amount)
    {
        health += amount;
        health = Mathf.Clamp(health, 0, maxHealth);
    }

    public void RecoverEnergy(int amount)
    {
        energy = Mathf.Min(energy + amount, maxEnergy);
    }

    public bool TrySpendStamina(int amount)
{
    if (stamina >= amount)
    {
        stamina -= amount;
        SaveCharacterData();
        return true;
    }
    return false;
}


    public void EquipItem(Equipment equipment)
    {
        if (equippedItems.ContainsKey(equipment.equipmentType))
        {
            UnequipItem(equipment.equipmentType);
        }

        equippedItems[equipment.equipmentType] = equipment;
        ApplyStatBonuses(equipment);
    }

    public void UnequipItem(EquipmentType equipmentType)
    {
        if (equippedItems.ContainsKey(equipmentType))
        {
            Equipment equipment = equippedItems[equipmentType];
            RemoveStatBonuses(equipment);
            equippedItems.Remove(equipmentType);
        }
    }

    private void ApplyStatBonuses(Equipment equipment)
    {
        attackPower += equipment.attackBonus;
        defensePower += equipment.defenseBonus;
    }

    private void RemoveStatBonuses(Equipment equipment)
    {
        attackPower -= equipment.attackBonus;
        defensePower -= equipment.defenseBonus;
    }

    public int expToLevel
    {
        get
        {
            return ExpToNextLevel(heroLevel);
        }
    }

    public void ValidateEquippedSkills()
{
    if (characterData == null)
        return;

    if (characterData.equippedSkills == null)
        characterData.equippedSkills = new List<SkillType>();

    // Remove equipped skills that are not actually unlocked yet.
    characterData.equippedSkills.RemoveAll(skill => !AvailableSkills.Contains(skill));

    // Always make sure the character has at least one usable skill.
    if (characterData.equippedSkills.Count == 0 && AvailableSkills.Count > 0)
    {
        characterData.equippedSkills.Add(AvailableSkills[0]);
    }

    // Optional loadout limit.
    while (characterData.equippedSkills.Count > characterData.maxEquippedSkills)
    {
        characterData.equippedSkills.RemoveAt(characterData.equippedSkills.Count - 1);
    }
}
    
}
