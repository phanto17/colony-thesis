namespace Colony.Building
{
    /// <summary>
    /// Answer to "may a building stand on these cells?".
    /// </summary>
    public enum PlacementResult
    {
        Allowed,
        OutsideGrid,
        Occupied,

        /// <summary>The cells are free, but global storage cannot pay the build cost.</summary>
        NotEnoughResources,
    }
}
