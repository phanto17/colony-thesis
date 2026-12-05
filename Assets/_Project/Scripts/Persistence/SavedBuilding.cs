using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>One building in a save file: what it is, where it stands, its level and its queue.</summary>
    [Serializable]
    internal sealed class SavedBuilding
    {
        [SerializeField] private string _buildingId;
        [SerializeField] private int _column;
        [SerializeField] private int _row;
        [SerializeField] private int _level;
        [SerializeField] private bool _hasProduction;
        [SerializeField] private SavedProductionQueue _production;

        /// <param name="production">The factory's queue, or null for a building that makes nothing.</param>
        public SavedBuilding(string buildingId, int column, int row, int level, SavedProductionQueue production)
        {
            _buildingId = buildingId;
            _column = column;
            _row = row;
            _level = level;
            // JsonUtility cannot write "no object": it writes an empty one instead. The flag
            // keeps "no queue" apart from "a queue with nothing in it".
            _hasProduction = production != null;
            _production = production ?? SavedProductionQueue.CreateEmpty();
        }

        public string BuildingId => _buildingId;

        public int Column => _column;

        public int Row => _row;

        public int Level => _level;

        /// <summary>The factory's queue, or null for a building that makes nothing.</summary>
        public SavedProductionQueue Production => _hasProduction ? _production : null;
    }
}
