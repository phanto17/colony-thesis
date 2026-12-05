using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>One factory's queue in a save file: its orders, in order, and its slots.</summary>
    [Serializable]
    internal sealed class SavedProductionQueue
    {
        [SerializeField] private SavedProductionOrder[] _orderArray;
        [SerializeField] private SavedProductionSlot[] _slotArray;

        public SavedProductionQueue(SavedProductionOrder[] orderArray, SavedProductionSlot[] slotArray)
        {
            _orderArray = orderArray;
            _slotArray = slotArray;
        }

        /// <summary>Null when the file has no such part.</summary>
        public IReadOnlyList<SavedProductionOrder> Orders => _orderArray;

        /// <summary>Null when the file has no such part.</summary>
        public IReadOnlyList<SavedProductionSlot> Slots => _slotArray;

        public static SavedProductionQueue CreateEmpty()
        {
            return new SavedProductionQueue(Array.Empty<SavedProductionOrder>(), Array.Empty<SavedProductionSlot>());
        }
    }
}
