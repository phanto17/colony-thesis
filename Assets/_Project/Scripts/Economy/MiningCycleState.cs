namespace Colony.Economy
{
    /// <summary>
    /// One drill's mining cycle in a saved game. The ticks the cycle needs are saved with it,
    /// so a cycle started before a change to the deposit's cycle time finishes as it was started.
    /// </summary>
    public sealed class MiningCycleState
    {
        public MiningCycleState(int ticksDone, int ticksNeeded)
        {
            TicksDone = ticksDone;
            TicksNeeded = ticksNeeded;
        }

        public int TicksDone { get; }

        public int TicksNeeded { get; }
    }
}
