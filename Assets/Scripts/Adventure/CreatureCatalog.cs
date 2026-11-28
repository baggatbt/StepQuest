using System;
using System.Collections.Generic;
using UnityEngine;

namespace StepQuest.Adventure
{
    public enum CreatureAction { Strike, Guard, Heal }
    public enum CreaturePassive { Attack, Defense, MaxHealth }

    [Serializable]
    public sealed class CreatureDefinition
    {
        public string speciesId;
        public string displayName;
        public GameObject enemyPrefab;
        [Min(1)] public int familiarityRequired;
        [Min(1)] public int tamingSteps;
        [Min(1)] public int bondStepsPerRank;
        [Min(1)] public int maxBondRank;
        [Min(.1f)] public float battleScale = .7f;
        [Min(1)] public int speed;
        public int priority;
        public CreatureAction action;
        public string actionName;
        [Min(1)] public int actionPower;
        [Min(1)] public int powerPerBondRank;
        public CreaturePassive passive;
        public string passiveName;
        [Min(1)] public int passivePower;

        public Sprite Sprite
        {
            get
            {
                var enemy = enemyPrefab != null ? enemyPrefab.GetComponent<Enemy>() : null;
                var renderer = enemy != null && enemy.spriteRenderer != null
                    ? enemy.spriteRenderer : enemyPrefab?.GetComponentInChildren<SpriteRenderer>();
                return renderer != null && renderer.sprite != null ? renderer.sprite : enemy?.enemyIcon;
            }
        }

        public int BondRank(long steps) => (int)Math.Min(maxBondRank, steps / Math.Max(1, bondStepsPerRank));
        public int PowerAt(int bondRank) => actionPower + powerPerBondRank * bondRank;
    }

    [CreateAssetMenu(menuName = "StepQuest/Creature catalog")]
    public sealed class CreatureCatalog : ScriptableObject
    {
        public List<CreatureDefinition> creatures = new();
    }
}
