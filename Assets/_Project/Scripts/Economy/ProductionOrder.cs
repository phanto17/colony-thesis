using System;
using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// One order in a factory's queue: which item to make and how many of them have not been
    /// started yet. The order leaves the queue when its last item starts.
    /// </summary>
    public sealed class ProductionOrder
    {
        internal ProductionOrder(RecipeDefinition recipe, int itemsLeftToStart)
        {
            Recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
            ItemsLeftToStart = itemsLeftToStart;
        }

        public RecipeDefinition Recipe { get; }

        /// <summary>Items of this order that no slot has started yet; at least 1 while queued.</summary>
        public int ItemsLeftToStart { get; private set; }

        internal void TakeOneItem()
        {
            ItemsLeftToStart--;
        }
    }
}
