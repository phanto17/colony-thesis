using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>
    /// One building in a save file: what it is, where it stands, its level, a factory's queue
    /// and a drill's mining cycle.
    /// </summary>
    [Serializable]
    internal sealed class SavedBuilding
    {
        [SerializeField] private string _buildingId;
        [SerializeField] private int _column;
        [SerializeField] private int _row;
        [SerializeField] private int _level;
        [SerializeField] private bool _hasProduction;
        [SerializeField] private SavedProductionQueue _production;
        [SerializeField] private bool _hasMining;
        [SerializeField] private SavedMiningCycle _mining;

        /// <param name="production">The factory's queue, or null for a building that makes nothing.</param>
        /// <param name="mining">The drill's mining cycle, or null for a building that stands on no deposit.</param>
        public SavedBuilding(
            string buildingId,
            int column,
            int row,
            int level,
            SavedProductionQueue production,
            SavedMiningCycle mining)
        {
            _buildingId = buildingId;
            _column = column;
            _row = row;
            _level = level;
            // JsonUtility cannot write "no object": it writes an empty one instead. The flags
            // keep "no queue" apart from "a queue with nothing in it", and "no mining cycle"
            // apart from "a cycle at zero".
            _hasProduction = production != null;
            _production = production ?? SavedProductionQueue.CreateEmpty();
            _hasMining = mining != null;
            _mining = mining ?? SavedMiningCycle.CreateEmpty();
        }

        public string BuildingId => _buildingId;

        public int Column => _column;

        public int Row => _row;

        public int Level => _level;

        /// <summary>The factory's queue, or null for a building that makes nothing.</summary>
        public SavedProductionQueue Production => _hasProduction ? _production : null;

        /// <summary>The drill's mining cycle, or null for a building that stands on no deposit.</summary>
        public SavedMiningCycle Mining => _hasMining ? _mining : null;
    }
}
