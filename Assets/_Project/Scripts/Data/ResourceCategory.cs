namespace Colony.Data
{
    /// <summary>
    /// The kind of resource, which decides which part of global storage holds it (GDD section 7).
    /// </summary>
    public enum ResourceCategory
    {
        /// <summary>Raw materials, components and Tools.</summary>
        Item,
        Food,
        Water,
        Energy
    }
}
