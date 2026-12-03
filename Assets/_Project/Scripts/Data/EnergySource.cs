namespace Colony.Data
{
    /// <summary>
    /// What a building's energy production depends on (GDD section 10). Only matters for a
    /// building that produces energy.
    /// </summary>
    public enum EnergySource
    {
        /// <summary>Full output at all times.</summary>
        Steady,

        /// <summary>Full output between sunrise and sunset, nothing at night, for example a solar panel.</summary>
        Solar,

        /// <summary>Output scaled by the wind strength, for example a wind turbine.</summary>
        Wind
    }
}
