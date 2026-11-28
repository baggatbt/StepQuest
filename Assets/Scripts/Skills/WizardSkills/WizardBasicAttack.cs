using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WizardBasicAttack : Skill
{
    private int numberOfAttacks;
    public WizardBasicAttack()
    {
        skillName = "Staff Strike";
        description = "Time a strike with the Wizard’s staff.";
        Type = SkillType.WizardBasicAttack;
        iconImage = LoadIconImage("SkillIcons/attack1");
        energyCost = 0; 
        energyGain = 1;
        skillLevel = 1; 
        requiresMovement = true; 
        skillExecutionComplete = false;
        numberOfAttacks = 1;
        
    }

    protected override int CalculateBaseDamage(Character user)
    {
        return user.attackPower; // 100% of user's attack power
    }

     public override IEnumerator Execute(Character user, Character target, BattleManager battleManager)
    {
        user.isAttacking = true;
        user.isAnimationDone = false;  // Reset the flag at the start of each attack



        int baseDamage = CalculateBaseDamage(user);

        user.animator.SetTrigger("Attack1Trigger");
        for( int i = 0; i < numberOfAttacks; i++)
        {
             

             yield return TimingWindow(user, target, battleManager, 0.0f, 0.9f);
             

             HandleTimingResultForPlayerAttack(user, target, result, baseDamage);
             user.GainEnergy(energyGain);
             AudioManager.instance?.PlaySlashSound();
             
        }
        yield return TimingManager.Instance.WaitForAnimationEnd(user);
        user.animationDamageTime = false;
        user.isAnimationDone = false;
        user.isAttacking = false;
       
    }


    private IEnumerator TimingWindow(Character user, Character target, BattleManager battleManager, float windowStart, float windowEnd)
    {
       
        yield return battleManager.StartCoroutine(battleManager.PlayerActiveTimeEvent(windowStart, windowEnd, (timingResult) =>
        {
            result = timingResult;
        }));
         
    }


}
