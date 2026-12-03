using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// One production slot in a saved game. The ticks an item needs are saved with it, so an
    /// item started before a change to the recipe's duration finishes as it was started.
    /// </summary>
    public readonly struct ProductionSlotState
    {
        public ProductionSlotState(RecipeDefinition recipe, int ticksDone, int ticksNeeded)
        {
            Recipe = recipe;
            TicksDone = ticksDone;
            TicksNeeded = ticksNeeded;
        }

        /// <summary>The item in the slot, or null when the slot was idle.</summary>
        public RecipeDefinition Recipe { get; }

        public int TicksDone { get; }

        public int TicksNeeded { get; }
    }
}
