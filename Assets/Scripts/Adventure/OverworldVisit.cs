using System.Collections.Generic;
using UnityEngine;

namespace StepQuest.Adventure
{
    // Keeps transient navigation separate from the existing durable reward journal.
    sealed class OverworldVisit
    {
        static OverworldVisit remembered;
        static bool returning;
        public string regionId;
        public string nodeId;
        public float scroll;
        public HashSet<string> openBefore;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { remembered = null; returning = false; }

        internal static void Remember(OverworldVisit visit) => remembered = visit;
        internal static void QueueReturn() => returning = true;

        internal static bool TryTake(out OverworldVisit visit)
        {
            visit = remembered;
            bool result = returning;
            remembered = null;
            returning = false;
            return result;
        }
    }
}
