namespace Colony.Economy
{
    /// <summary>
    /// What the power balance needs from a saved game: whether the colony had power, and the
    /// part of an energy unit that had not been moved to or from storage yet. The totals of
    /// use and production are not saved; the buildings bring them back when they are restored.
    /// </summary>
    public sealed class PowerSystemState
    {
        public PowerSystemState(bool isPowered, long pendingEnergyPieces)
        {
            IsPowered = isPowered;
            PendingEnergyPieces = pendingEnergyPieces;
        }

        public bool IsPowered { get; }

        /// <summary>
        /// Energy waiting to be added (positive) or taken (negative), in pieces of a unit; less
        /// than one whole unit either way. See <see cref="PowerSystem.PiecesPerEnergyUnit"/>.
        /// </summary>
        public long PendingEnergyPieces { get; }
    }
}
