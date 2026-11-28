using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Wizard : Companion
{
    protected override void Awake()
    {
        base.Awake();
        
        
        

        // Initialize with default values if no data is loaded
        if (this.health <= 0)
        {
           // this.level = 1;
            this.attackPower = 9;
            this.maxHealth = 12;
            this.health = this.maxHealth;
            this.defensePower = 6;
            this.speed = 4;
            this.maxEnergy = 10;
            this.energy = this.maxEnergy;
            
            this.heroID = "Wizard";
            this.heroLevel = 1;
            this.heroExp = 0;
            this.heroSkillPoints = 0;
            this.heroStatPoints = 0;
            this.characterIDNumber = "3";
             this.stamina = 10;
        
        }  
    }

    public override void LevelUp(bool save = true)
    {
        int cost = ExpToNextLevel(heroLevel);
        while (heroExp >= cost)
        {
            heroExp -= cost;
            heroLevel++;
            attackPower += 2;
            maxHealth += 2;
            if (heroLevel % 2 == 0) maxEnergy++;
            health = maxHealth;
            energy = maxEnergy;
            heroStatPoints += 2;
            heroSkillPoints++;
            cost = ExpToNextLevel(heroLevel);
        }
    }

    public override void InitializeSkillsBasedOnLevel()
    {
        
    }

    public override List<SkillType> AvailableSkills => new List<SkillType>
    {
        SkillType.WizardBasicAttack,
        SkillType.FirePillar,
        // ... other skills ...
    };

    public override List<SkillType> LockedSkills => new List<SkillType>
    {
        // ... skills
    };

    public override List<SkillType> AllSkills => new List<SkillType>
    {
        SkillType.WizardBasicAttack,
        SkillType.FirePillar,
        // ... other skills ...
    };

    private List<SkillType> mainSkills = new List<SkillType>()
    {
        SkillType.Slash,
        SkillType.TripleHit,
        SkillType.Taunt,
        SkillType.SpeedBreak
    };

    public override List<SkillType> MainSkills
    {
        get { return mainSkills; }
    }

    public override Skill GetSkillInstance(SkillType skillType)
    {
        switch(skillType)
        {
            case SkillType.WizardBasicAttack:
                return new WizardBasicAttack();
            // ... other cases ..
            
            case SkillType.FirePillar:
                return new FirePillar();
          
            default:
                Debug.LogError("Unknown skill type for Wizard: " + skillType);
                return null;
        }
    }
    // Additional companion-specific properties and behavior
}
