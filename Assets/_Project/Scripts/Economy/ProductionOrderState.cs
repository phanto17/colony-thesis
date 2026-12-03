using Colony.Data;

namespace Colony.Economy
{
    /// <summary>One order of a factory's queue in a saved game.</summary>
    public readonly struct ProductionOrderState
    {
        public ProductionOrderState(RecipeDefinition recipe, int itemsLeftToStart)
        {
            Recipe = recipe;
            ItemsLeftToStart = itemsLeftToStart;
        }

        /// <summary>May be null in a damaged save; <see cref="ProductionQueue.Restore"/> rejects it.</summary>
        public RecipeDefinition Recipe { get; }

        public int ItemsLeftToStart { get; }
    }
}
