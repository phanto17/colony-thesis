using System.Collections.Generic;
using Colony.Core;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Timing values the simulation is created with, and the game speeds the player can choose.
    /// The tick length is not here: it is a technical constant of <see cref="Simulation"/>,
    /// not a balance number.
    /// </summary>
    [CreateAssetMenu(fileName = "SimulationSettings", menuName = "Colony/Simulation Settings")]
    public sealed class SimulationSettings : ScriptableObject
    {
        /// <summary>The speed every game starts at; it must be one of the choices.</summary>
        public const double NORMAL_SPEED = 1.0;

        private const string LABEL = "Simulation settings";

        [SerializeField] private double _dayLengthSeconds = Simulation.DEFAULT_DAY_LENGTH_SECONDS;

        [Tooltip("Game speeds the player can choose on the HUD, slowest first. 1 is normal speed and must be on the list.")]
        [SerializeField] private double[] _gameSpeeds = { NORMAL_SPEED };

        /// <summary>
        /// Length of one game day in seconds of play at normal speed. Must last at least
        /// one tick; <see cref="Simulation"/> rejects anything shorter.
        /// </summary>
        public double DayLengthSeconds => _dayLengthSeconds;

        /// <summary>
        /// How many times faster than normal the game can run, slowest first. Each one gets
        /// a button on the HUD.
        /// </summary>
        public IReadOnlyList<double> GameSpeeds => _gameSpeeds;

        /// <summary>
        /// Checks the game speeds and describes every problem found, one sentence each.
        /// An empty list means the settings are valid. Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> problemList = new List<string>();
            if (_gameSpeeds == null || _gameSpeeds.Length == 0)
            {
                problemList.Add($"{LABEL} '{name}': the list of game speeds is empty; it needs at least {NORMAL_SPEED}.");
                return problemList;
            }

            bool hasNormalSpeed = false;
            for (int i = 0; i < _gameSpeeds.Length; i++)
            {
                double speed = _gameSpeeds[i];
                if (!IsPositiveFiniteNumber(speed))
                {
                    problemList.Add(
                        $"{LABEL} '{name}': game speed {i + 1} is {speed}; it must be a positive number. " +
                        "Pausing is a separate button.");
                    continue;
                }

                if (speed == NORMAL_SPEED)
                {
                    hasNormalSpeed = true;
                }

                // A bad previous speed has its own problem already; comparing with it would add a second one.
                bool isPreviousSpeedValid = i > 0 && IsPositiveFiniteNumber(_gameSpeeds[i - 1]);
                if (isPreviousSpeedValid && speed <= _gameSpeeds[i - 1])
                {
                    problemList.Add(
                        $"{LABEL} '{name}': game speed {i + 1} is {speed}, not faster than the one before " +
                        $"({_gameSpeeds[i - 1]}); list the speeds slowest first, each once.");
                }
            }

            if (!hasNormalSpeed)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the game speeds do not include normal speed {NORMAL_SPEED}, " +
                    "which every game starts at.");
            }

            return problemList;
        }

        internal static SimulationSettings CreateForTests(double[] gameSpeedArray)
        {
            SimulationSettings settings = CreateInstance<SimulationSettings>();
            settings.name = nameof(SimulationSettings);
            settings._gameSpeeds = gameSpeedArray;
            return settings;
        }

        private static bool IsPositiveFiniteNumber(double value)
        {
            return value > 0.0 && !double.IsInfinity(value);
        }
    }
}
