namespace Colony.Economy
{
    /// <summary>
    /// Event bus message: the colony has run out of energy, or has power again. Sent once per
    /// change, after it.
    /// </summary>
    public readonly struct PowerStateChanged
    {
        public PowerStateChanged(bool isPowered)
        {
            IsPowered = isPowered;
        }

        /// <summary>True when the colony has power now, false when it has just run out.</summary>
        public bool IsPowered { get; }
    }
}
