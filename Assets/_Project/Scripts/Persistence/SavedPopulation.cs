using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>The colonists in a save file: how many are alive and whether the colony is lost.</summary>
    [Serializable]
    internal sealed class SavedPopulation
    {
        [SerializeField] private int _colonistCount;
        [SerializeField] private bool _isLost;

        public SavedPopulation(int colonistCount, bool isLost)
        {
            _colonistCount = colonistCount;
            _isLost = isLost;
        }

        public int ColonistCount => _colonistCount;

        public bool IsLost => _isLost;
    }
}
