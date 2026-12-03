using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// Event bus message: the storage capacity of one resource has changed, for example
    /// because a silo was placed or removed. Sent once per resource, after the change.
    /// </summary>
    public readonly struct StorageCapacityChanged
    {
        public StorageCapacityChanged(ResourceDefinition resource, int capacity)
        {
            Resource = resource;
            Capacity = capacity;
        }

        public ResourceDefinition Resource { get; }

        /// <summary>The capacity now, in whole units.</summary>
        public int Capacity { get; }
    }
}
