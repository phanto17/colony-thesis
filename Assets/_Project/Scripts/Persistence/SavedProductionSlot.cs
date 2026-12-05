using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>One production slot in a save file: the item being made and how far it is.</summary>
    [Serializable]
    internal sealed class SavedProductionSlot
    {
        [SerializeField] private string _recipeId;
        [SerializeField] private int _ticksDone;
        [SerializeField] private int _ticksNeeded;

        /// <param name="recipeId">The item's recipe, or null when the slot was idle.</param>
        public SavedProductionSlot(string recipeId, int ticksDone, int ticksNeeded)
        {
            // JsonUtility cannot write null text, so an idle slot is stored with an empty id.
            _recipeId = recipeId ?? string.Empty;
            _ticksDone = ticksDone;
            _ticksNeeded = ticksNeeded;
        }

        public bool IsIdle => string.IsNullOrEmpty(_recipeId);

        /// <summary>Empty when the slot was idle.</summary>
        public string RecipeId => _recipeId;

        public int TicksDone => _ticksDone;

        public int TicksNeeded => _ticksNeeded;
    }
}
