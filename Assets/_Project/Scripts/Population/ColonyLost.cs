namespace Colony.Population
{
    /// <summary>
    /// Event bus message: starvation has left too few colonists and the game is lost
    /// (GDD section 15). Sent once.
    /// </summary>
    public readonly struct ColonyLost
    {
        public ColonyLost(int dayIndex)
        {
            DayIndex = dayIndex;
        }

        /// <summary>The day on which the colony was lost.</summary>
        public int DayIndex { get; }
    }
}
