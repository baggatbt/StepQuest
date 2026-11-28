using System.Collections;
using UnityEngine;

public class ShootArrow : Skill
{
    readonly GameObject arrowPrefab = Resources.Load<GameObject>("PreFab/Projectiles_Effects/Arrow");
    const float FlightSpeed = 40f;

    public ShootArrow()
    {
        skillName = "Arrow";
        description = "Hold and release with good timing to fire an arrow.";
        Type = SkillType.ShootArrow;
        requiresMovement = false;
        iconImage = LoadIconImage("SkillIcons/attack3");
    }

    protected override int CalculateBaseDamage(Character user) => user.attackPower;

    public override IEnumerator Execute(Character user, Character target, BattleManager battleManager)
    {
        var spawn = user.transform.Find("ArrowSpawnLocation");
        if (spawn == null || arrowPrefab == null || target == null) yield break;
        user.isAttacking = true;
        user.isAnimationDone = false;
        user.animator.SetBool("isHoldOver", false);
        user.animator.SetTrigger("IsHolding");

        Projectile arrow = null;
        float flightSeconds = 0;
        try
        {
            yield return battleManager.PlayerHoldReleaseTimeEvent(0, 1, timing =>
            {
                user.animator.SetBool("isHoldOver", true);
                if (target == null || target.health <= 0) return;
                var collider = target.GetComponent<Collider2D>();
                Vector2 aim = (collider != null ? collider.bounds.center : target.transform.position) - spawn.position;
                var rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
                var projectile = Object.Instantiate(arrowPrefab, spawn.position, rotation);
                if (!projectile.TryGetComponent(out arrow)) { Object.Destroy(projectile); return; }
                arrow.damage = CalculateBaseDamage(user);
                arrow.Target = target;
                arrow.speed = FlightSpeed;
                arrow.Initialize(aim, user);
                HandlePlayerRangedAttack(user, arrow, timing);
                flightSeconds = aim.magnitude / FlightSpeed;
            });

            // Short portrait volleys can cross a collider between two physics updates.
            if (arrow != null)
            {
                yield return new WaitForSeconds(Mathf.Max(.05f, flightSeconds));
                if (arrow != null) arrow.TryHit(target);
            }
            yield return TimingManager.Instance.WaitForAnimationEnd(user);
        }
        finally
        {
            if (arrow != null) Object.Destroy(arrow.gameObject);
            user.animationDamageTime = false;
            user.isAnimationDone = false;
            user.isAttacking = false;
        }
    }
}
