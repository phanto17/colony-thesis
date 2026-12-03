using System;
using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// One place in a factory where one item is made at a time. A level 1 factory has one
    /// slot, a level 2 factory two (GDD section 9). Only <see cref="ProductionQueue"/> changes it.
    /// </summary>
    public sealed class ProductionSlot
    {
        internal ProductionSlot()
        {
        }

        /// <summary>The item in the slot, or null while the slot is idle.</summary>
        public RecipeDefinition Recipe { get; private set; }

        /// <summary>Ticks the item has been made for so far; 0 while idle.</summary>
        public int TicksDone { get; private set; }

        /// <summary>Ticks the item takes in all; 0 while idle.</summary>
        public int TicksNeeded { get; private set; }

        public ProductionSlotStatus Status
        {
            get
            {
                if (Recipe == null)
                {
                    return ProductionSlotStatus.Idle;
                }

                return TicksDone < TicksNeeded ? ProductionSlotStatus.Working : ProductionSlotStatus.WaitingForSpace;
            }
        }

        internal void Start(RecipeDefinition recipe, int ticksNeeded)
        {
            Recipe = recipe ?? throw new ArgumentNullException(nameof(recipe));
            TicksDone = 0;
            TicksNeeded = ticksNeeded;
        }

        internal void Advance()
        {
            TicksDone++;
        }

        internal void Clear()
        {
            Recipe = null;
            TicksDone = 0;
            TicksNeeded = 0;
        }

        internal ProductionSlotState CaptureState()
        {
            return new ProductionSlotState(Recipe, TicksDone, TicksNeeded);
        }

        // The state is checked by ProductionQueue.Restore before any slot is changed.
        internal void Restore(ProductionSlotState state)
        {
            Recipe = state.Recipe;
            TicksDone = state.TicksDone;
            TicksNeeded = state.TicksNeeded;
        }
    }
}
