using System.Collections.Generic;
using UnityEngine;
using System;

[Serializable]
public class Slime : Enemy
{
    [SerializeField, Min(1)] int startingHealth = 12;
    [SerializeField, Min(0)] int healthPerLevel = 3;
    [SerializeField, Min(1)] int startingAttack = 6;
    [SerializeField, Min(0)] float attackPerLevel = 1.5f;
    [SerializeField, Min(0)] int startingDefense;
    [SerializeField, Min(1)] int startingSpeed = 5;
    [SerializeField] string pounceName = "Pounce";
    [SerializeField, Min(.1f)] float leapHeight = .65f;
    [SerializeField, Min(.1f)] float leapTime = .18f;

    private const int BASE_GOLD = 5;
    private const int GOLD_PER_LEVEL = 2;

    private const int BASE_EXP = 10;
    private const float EXP_GROWTH_FACTOR = 1.1f;

    protected override void Awake()
    {
        base.Awake();
        level = 1; UpdateStats();

        speed = startingSpeed;
        maxEnergy = 1; energy = 0;
        attacksBeforeSpecial = 3;

        var pounce = new MeleeContactSkill
        {
            skillName = pounceName,
            description = "Hop onto the target.",
            motion = MotionStyle.HopArc,
            arcHeight = leapHeight,
            inTime = leapTime,
            outTime = 0.16f,
            overlapX = 0.16f,
            sortingBump = 8,
            dmgMultiplier = 1.0f,
            attackTrigger = "Attack1Trigger"
        };

        skills = new List<Skill> { pounce };
        normalSkill = skills[0];
    }

    public override void UpdateStats()
    {
        base.UpdateStats();

        this.maxHealth = startingHealth + (this.level - 1) * healthPerLevel;
        this.health = this.maxHealth;

        this.attackPower = startingAttack + Mathf.FloorToInt((this.level - 1) * attackPerLevel);
        defensePower = startingDefense;

        this.goldReward = BASE_GOLD + GOLD_PER_LEVEL * this.level;
        this.expReward = Mathf.RoundToInt(BASE_EXP * Mathf.Pow(EXP_GROWTH_FACTOR, this.level - 1));
    }
}
