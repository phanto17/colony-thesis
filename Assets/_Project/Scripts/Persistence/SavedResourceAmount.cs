using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>How much of one resource storage held, in a save file.</summary>
    [Serializable]
    internal sealed class SavedResourceAmount
    {
        [SerializeField] private string _resourceId;
        [SerializeField] private int _amount;

        public SavedResourceAmount(string resourceId, int amount)
        {
            _resourceId = resourceId;
            _amount = amount;
        }

        public string ResourceId => _resourceId;

        public int Amount => _amount;
    }
}
