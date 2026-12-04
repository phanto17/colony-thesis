namespace Colony.Population
{
    /// <summary>
    /// What the population needs from a saved game: how many colonists are alive and whether the
    /// colony is already lost.
    /// </summary>
    public sealed class PopulationState
    {
        public PopulationState(int colonistCount, bool isLost)
        {
            ColonistCount = colonistCount;
            IsLost = isLost;
        }

        public int ColonistCount { get; }

        public bool IsLost { get; }
    }
}
