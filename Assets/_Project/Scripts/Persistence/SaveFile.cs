using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>
    /// The shape of a save file, as <see cref="JsonUtility"/> writes and reads it. Resources,
    /// buildings and recipes are stored by their id, never as Unity asset references, so a file
    /// stays readable outside the Editor and after assets move.
    /// </summary>
    /// <remarks>
    /// The field names of this class and of the Saved... classes are the keys in the file.
    /// Renaming one makes older files unreadable: change <see cref="CURRENT_FORMAT_VERSION"/>
    /// together with it. The version also changes when the same keys start to mean something
    /// else: version 2 came with the grid fitted to the map, where a building's column and
    /// row name a different place than in version 1. Version 3 came with mining: a drill in the
    /// file carries its mining cycle, which older files do not have.
    /// </remarks>
    [Serializable]
    internal sealed class SaveFile
    {
        /// <summary>The version this game writes and the only one it reads.</summary>
        public const int CURRENT_FORMAT_VERSION = 3;

        [SerializeField] private int _formatVersion;
        [SerializeField] private long _tickCount;
        [SerializeField] private SavedResourceAmount[] _storedAmountArray;
        [SerializeField] private SavedBuilding[] _buildingArray;
        [SerializeField] private SavedPower _power;
        [SerializeField] private SavedPopulation _population;

        public SaveFile(
            int formatVersion,
            long tickCount,
            SavedResourceAmount[] storedAmountArray,
            SavedBuilding[] buildingArray,
            SavedPower power,
            SavedPopulation population)
        {
            _formatVersion = formatVersion;
            _tickCount = tickCount;
            _storedAmountArray = storedAmountArray;
            _buildingArray = buildingArray;
            _power = power;
            _population = population;
        }

        public int FormatVersion => _formatVersion;

        public long TickCount => _tickCount;

        /// <summary>Null when the file has no such part.</summary>
        public IReadOnlyList<SavedResourceAmount> StoredAmounts => _storedAmountArray;

        /// <summary>Null when the file has no such part.</summary>
        public IReadOnlyList<SavedBuilding> Buildings => _buildingArray;

        /// <summary>Null when the file has no such part.</summary>
        public SavedPower Power => _power;

        /// <summary>Null when the file has no such part.</summary>
        public SavedPopulation Population => _population;
    }
}
