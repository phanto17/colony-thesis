using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>One drill's mining cycle in a save file; see <c>MiningCycleState</c>.</summary>
    [Serializable]
    internal sealed class SavedMiningCycle
    {
        [SerializeField] private int _ticksDone;
        [SerializeField] private int _ticksNeeded;

        public SavedMiningCycle(int ticksDone, int ticksNeeded)
        {
            _ticksDone = ticksDone;
            _ticksNeeded = ticksNeeded;
        }

        public int TicksDone => _ticksDone;

        public int TicksNeeded => _ticksNeeded;

        public static SavedMiningCycle CreateEmpty()
        {
            return new SavedMiningCycle(ticksDone: 0, ticksNeeded: 0);
        }
    }
}
