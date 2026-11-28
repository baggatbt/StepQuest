using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;


public class GoblinElite : Enemy
{
    [SerializeField, Min(1)] private int startingHealth = 28;
    [SerializeField, Min(0)] private int healthPerLevel = 2;
    [SerializeField, Min(1)] private int bossAttack = 7;
    [SerializeField, Min(0)] private int bossDefense = 2;
    //This is because HP must intialize before the data in Start()
    protected override void Awake()
    {
        base.Awake(); // Calls Enemy.Awake(), which now includes the call to UpdateExpAndGoldRewards
        this.level = 1;
        this.maxHealth = startingHealth;
        this.health = this.maxHealth;
        this.maxEnergy = 3;
        this.speed = 9;
        
        this.attacksBeforeSpecial = 2;
        this.attackPower = bossAttack;
        this.defensePower = bossDefense;
        this.energy = 0;
    }
     protected override void Start()
    {
        base.Start();
       // not necessary UpdateStats();
        // Assign the skills to this specific type of character
        this.skills = new List<Skill> // Make sure to initialize the skills list before adding to it
        {
            new GoblinEliteAttack(),
            new GoblinEliteSpecial()
        };
        
        

        // Assign the skills
        this.normalSkill = this.skills[0]; // Normal skill
        this.specialSkill = this.skills[1]; // Special skill

        // Set the default currentSkill
        this.currentSkill = this.normalSkill;
    }

    public override void UpdateStats()
    {
        base.UpdateStats(); // Ensures that any updates that happen in the base class, including expReward and goldReward updates, are applied

        //specific updates
        maxHealth = startingHealth + (Mathf.Max(1, level) - 1) * healthPerLevel;
        health = maxHealth;
        this.goldReward = 10 + (this.level * 2); 
        this.expReward = 20 + (this.level * 3);
        this.attacksBeforeSpecial = 2;
       // this.attackPower = 9 + (this.level * 2); 
       // this.defensePower = 5 + (this.level + 1);
        this.energy = 0;
    }

   
}

