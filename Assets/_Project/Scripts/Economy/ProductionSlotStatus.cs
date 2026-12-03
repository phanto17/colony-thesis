namespace Colony.Economy
{
    /// <summary>What one production slot of a factory is doing.</summary>
    public enum ProductionSlotStatus
    {
        /// <summary>No item in the slot: no order, or the inputs are missing.</summary>
        Idle,

        /// <summary>An item is being made; its inputs were taken from storage when it started.</summary>
        Working,

        /// <summary>The item is finished, but storage has no room for all its outputs yet.</summary>
        WaitingForSpace,
    }
}
