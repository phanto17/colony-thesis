namespace Colony.Population
{
    /// <summary>
    /// Event bus message: the number of colonists has changed (colonists starved, or a saved
    /// game was loaded). Sent once per change, after it.
    /// </summary>
    public readonly struct ColonistCountChanged
    {
        public ColonistCountChanged(int colonistCount)
        {
            ColonistCount = colonistCount;
        }

        /// <summary>Colonists alive now.</summary>
        public int ColonistCount { get; }
    }
}
