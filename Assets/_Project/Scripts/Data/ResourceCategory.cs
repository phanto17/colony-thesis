namespace Colony.Data
{
    /// <summary>
    /// The kind of resource. Rules that apply to a whole kind use it, e.g. a silo raises
    /// the storage capacity of every item (GDD section 7).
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
