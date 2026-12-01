using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// Event bus message: the stored amount of one resource has changed. Sent once per
    /// resource whose amount really changed, after the change.
    /// </summary>
    public readonly struct StoredAmountChanged
    {
        public StoredAmountChanged(ResourceDefinition resource, int amount)
        {
            Resource = resource;
            Amount = amount;
        }

        public ResourceDefinition Resource { get; }

        /// <summary>The amount in storage now, in whole units.</summary>
        public int Amount { get; }
    }
}
