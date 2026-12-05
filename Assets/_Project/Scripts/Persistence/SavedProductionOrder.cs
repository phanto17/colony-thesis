using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>One order of a factory's queue in a save file.</summary>
    [Serializable]
    internal sealed class SavedProductionOrder
    {
        [SerializeField] private string _recipeId;
        [SerializeField] private int _itemsLeftToStart;

        public SavedProductionOrder(string recipeId, int itemsLeftToStart)
        {
            _recipeId = recipeId;
            _itemsLeftToStart = itemsLeftToStart;
        }

        public string RecipeId => _recipeId;

        public int ItemsLeftToStart => _itemsLeftToStart;
    }
}
