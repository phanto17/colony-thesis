namespace Colony.Population
{
    /// <summary>
    /// Event bus message: the colonists have had their daily food and water. Sent once at the
    /// start of every day until the colony is lost.
    /// </summary>
    public readonly struct DailyUpkeepDone
    {
        public DailyUpkeepDone(int dayIndex, int fedCount, int starvedCount)
        {
            DayIndex = dayIndex;
            FedCount = fedCount;
            StarvedCount = starvedCount;
        }

        /// <summary>The day that has just started (1 for the first upkeep).</summary>
        public int DayIndex { get; }

        /// <summary>Colonists who ate and drank, and are alive.</summary>
        public int FedCount { get; }

        /// <summary>Colonists outside the food budget, who died.</summary>
        public int StarvedCount { get; }
    }
}
