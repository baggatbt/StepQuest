using System.Collections;
using System.Linq;
using UnityEngine;

namespace StepQuest.Adventure
{
    public sealed class CreatureActor : Character
    {
        public CreatureDefinition Definition { get; private set; }
        public Sprite Portrait => spriteRenderer.sprite;

        internal static CreatureActor Spawn(CreatureDefinition definition, Transform anchor)
        {
            if (definition?.Sprite == null || anchor == null) return null;
            var root = new GameObject(definition.displayName + " companion");
            root.transform.position = anchor.position;
            var visual = new GameObject("Creature visual");
            visual.transform.SetParent(root.transform, false);
            visual.transform.localScale = Vector3.one * definition.battleScale;
            var renderer = visual.AddComponent<SpriteRenderer>();
            renderer.sprite = definition.Sprite;
            renderer.sortingOrder = 2;
            if (definition.enemyPrefab.GetComponent<Enemy>()?.spriteRenderer is SpriteRenderer source)
            {
                renderer.sharedMaterial = source.sharedMaterial;
                renderer.sortingLayerID = source.sortingLayerID;
                renderer.flipX = !source.flipX;
            }
            var actor = root.AddComponent<CreatureActor>();
            actor.Definition = definition;
            actor.speed = definition.speed;
            actor.spriteRenderer = renderer;
            actor.currentSkill = new AutomaticCreatureSkill(definition,
                definition.PowerAt(definition.BondRank(CreatureProgress.BondSteps(definition.speciesId))));
            return actor;
        }

        internal Character ChooseTarget(BattleManager battle)
        {
            if (Definition.action == CreatureAction.Strike)
                return battle.enemies.Where(enemy => enemy != null && enemy.health > 0)
                    .OrderBy(enemy => enemy.health).FirstOrDefault();

            return battle.playerParty.Where(hero => hero != null && hero.health > 0)
                .OrderBy(hero => (float)hero.health / Mathf.Max(hero.maxHealth, 1)).FirstOrDefault();
        }

        internal void ApplyPassive(BattleManager battle)
        {
            foreach (var hero in battle.playerParty)
            {
                if (hero == null || hero.health <= 0) continue;
                battle.statusEffectController.AddEffect(
                    new CreatureStatEffect(Definition.passiveName, Definition.passive, Definition.passivePower),
                    hero, float.PositiveInfinity);
            }
        }
    }

    sealed class AutomaticCreatureSkill : Skill
    {
        readonly CreatureAction action;
        readonly int power;

        public AutomaticCreatureSkill(CreatureDefinition definition, int power)
        {
            action = definition.action;
            this.power = power;
            skillName = definition.actionName;
            priority = definition.priority;
        }

        public override IEnumerator Execute(Character user, Character target, BattleManager battle)
        {
            if (action == CreatureAction.Heal && target.health >= target.maxHealth) yield break;
            var visual = user.spriteRenderer.transform;
            var idle = visual.localPosition;
            yield return BattleSeq.HopArc(visual, idle, .25f, .28f);
            battle.ShowTimingResult(skillName);
            switch (action)
            {
                case CreatureAction.Strike:
                    target.TakeDamage(power, user);
                    target.CheckForDeath();
                    battle.CameraShakeMagnitude(TimingEventResult.Early);
                    break;
                case CreatureAction.Guard:
                    battle.statusEffectController?.AddEffect(new CreatureStatEffect(skillName, CreaturePassive.Defense, power), target, 1f);
                    break;
                case CreatureAction.Heal:
                    target.health = Mathf.Min(target.maxHealth, target.health + power);
                    break;
            }
            yield return BattleSeq.Wait(.18f);
        }
    }

    sealed class CreatureStatEffect : StatusEffect
    {
        readonly CreaturePassive stat;
        readonly int amount;

        public CreatureStatEffect(string name, CreaturePassive stat, int amount)
        {
            effectName = name;
            this.stat = stat;
            this.amount = amount;
        }

        public override void ApplyEffect(Character target)
        {
            switch (stat)
            {
                case CreaturePassive.Attack: target.attackPower += amount; break;
                case CreaturePassive.Defense: target.defensePower += amount; break;
                case CreaturePassive.MaxHealth:
                    target.maxHealth += amount;
                    target.health += amount;
                    break;
            }
        }

        public override void RemoveEffect(Character target)
        {
            switch (stat)
            {
                case CreaturePassive.Attack: target.attackPower -= amount; break;
                case CreaturePassive.Defense: target.defensePower -= amount; break;
                case CreaturePassive.MaxHealth:
                    target.maxHealth -= amount;
                    target.health = Mathf.Min(target.health, target.maxHealth);
                    break;
            }
        }
    }
}
