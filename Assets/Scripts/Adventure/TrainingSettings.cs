using System;
using System.Collections.Generic;
using UnityEngine;

namespace StepQuest.Adventure
{
    [Serializable]
    public sealed class TrainingProgram
    {
        public TrainingCategory category;
        [Min(1)] public int startingSteps;
        [Min(1)] public int extraStepsPerRank;
        [Min(1)] public int rankCap;
        [Min(1)] public int bonusPerRank;

        public string StatName => category switch
        {
            TrainingCategory.Strength => "Attack",
            TrainingCategory.Endurance => "Max HP",
            TrainingCategory.Defense => "Defense",
            TrainingCategory.Agility => "Speed",
            _ => ""
        };

        public int StepsForRank(int rank)
        {
            long steps = Math.Max(1, startingSteps) + (long)Math.Max(0, rank - 1) * Math.Max(1, extraStepsPerRank);
            return (int)Math.Min(int.MaxValue, steps);
        }
    }

    [CreateAssetMenu(menuName = "StepQuest/Training settings")]
    public sealed class TrainingSettings : ScriptableObject
    {
        public string secondSlotDungeonId;
        public List<TrainingProgram> programs = new();
    }
}
