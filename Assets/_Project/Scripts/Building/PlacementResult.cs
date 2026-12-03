namespace Colony.Building
{
    /// <summary>
    /// Answer to "may a building stand on these cells?".
    /// </summary>
    public enum PlacementResult
    {
        Allowed,
        OutsideGrid,

        /// <summary>At least one cell is an obstacle on the ground, for example a rock.</summary>
        Obstacle,

        /// <summary>At least one cell is covered by a building already standing.</summary>
        Occupied,

        /// <summary>
        /// The building needs a deposit (a mining drill), and not every cell lies on that
        /// kind of deposit.
        /// </summary>
        NotOnRequiredDeposit,

        /// <summary>The cells are free, but global storage cannot pay the build cost.</summary>
        NotEnoughResources,
    }
}
