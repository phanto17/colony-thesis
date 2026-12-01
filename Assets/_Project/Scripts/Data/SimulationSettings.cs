using Colony.Core;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Timing values the simulation is created with. The tick length is not here: it is a
    /// technical constant of <see cref="Simulation"/>, not a balance number.
    /// </summary>
    [CreateAssetMenu(fileName = "SimulationSettings", menuName = "Colony/Simulation Settings")]
    public sealed class SimulationSettings : ScriptableObject
    {
        [SerializeField] private double _dayLengthSeconds = Simulation.DEFAULT_DAY_LENGTH_SECONDS;

        /// <summary>
        /// Length of one game day in seconds of play at normal speed. Must last at least
        /// one tick; <see cref="Simulation"/> rejects anything shorter.
        /// </summary>
        public double DayLengthSeconds => _dayLengthSeconds;
    }
}
