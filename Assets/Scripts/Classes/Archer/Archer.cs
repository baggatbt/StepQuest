using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Archer : Companion
{
    public override void InitializeSkillsBasedOnLevel()
    {
        availableSkills.Clear();
        availableSkills.Add(SkillType.ShootArrow);
    }

    public override void LevelUp(bool save = true)
    {
        int cost = ExpToNextLevel(heroLevel);
        while (heroExp >= cost)
        {
            heroExp -= cost;
            heroLevel++;
            maxHealth += 2;
            if (heroLevel % 2 == 0) attackPower++;
            health = maxHealth;
            energy = maxEnergy;
            heroStatPoints++;
            heroSkillPoints++;
            cost = ExpToNextLevel(heroLevel);
        }
    }

    public override List<SkillType> AvailableSkills => availableSkills;
    

    public override List<SkillType> LockedSkills => new List<SkillType>
    {
        SkillType.ArrowRain,
        SkillType.MeleeCombo,
    };
    public override List<SkillType> AllSkills => new List<SkillType>
    {
        SkillType.ShootArrow,
       SkillType.ArrowRain,
       SkillType.MeleeCombo,
       
        
        
        
    };

    private List<SkillType> mainSkills = new List<SkillType>()
    {
       SkillType.ShootArrow,
       SkillType.ArrowRain,
       SkillType.MeleeCombo,
       
    };

     public override List<SkillType> MainSkills => mainSkills;

    public override Skill GetSkillInstance(SkillType skillType)
    {
        switch(skillType)
        {
            case SkillType.ShootArrow:
                return new ShootArrow();

            case SkillType.ArrowRain:
                return new ArrowRain();

            case SkillType.MeleeCombo:
                return new MeleeCombo();

             
            // ... other cases ..
            
        
            default:
                Debug.LogError("Unknown skill type for Archer: " + skillType);
                return null;
        }
    }
    // Additional companion-specific properties and behavior
}
