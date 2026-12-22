using System.Collections.Generic;
using Colony.Core;
using UnityEngine;
using UnityEngine.Serialization;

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
        private const string LABEL = "Simulation settings";

        [SerializeField] private double _dayLengthSeconds = Simulation.DEFAULT_DAY_LENGTH_SECONDS;

        [Tooltip("Game speeds the player can choose on the HUD, slowest first. 1 is normal speed and must be on the list.")]
        [FormerlySerializedAs("_gameSpeeds")]
        [SerializeField] private double[] _gameSpeedArray = { SimulationClock.NORMAL_SPEED };

        /// <summary>
        /// Length of one game day in seconds of play at normal speed. Must last at least
        /// one tick.
        /// </summary>
        public double DayLengthSeconds => _dayLengthSeconds;

        /// <summary>
        /// How many times faster than normal the game can run, slowest first. Each one gets
        /// a button on the HUD.
        /// </summary>
        public IReadOnlyList<double> GameSpeeds => _gameSpeedArray;

        /// <summary>
        /// Checks the day length and the game speeds and describes every problem found, one
        /// sentence each. An empty list means the settings are valid. Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> problemList = new List<string>();
            ReportDayLength(problemList);
            if (_gameSpeedArray == null || _gameSpeedArray.Length == 0)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the list of game speeds is empty; it needs at least " +
                    $"{SimulationClock.NORMAL_SPEED}.");
                return problemList;
            }

            ReportInvalidSpeeds(problemList);
            ReportSpeedOrder(problemList);
            ReportMissingNormalSpeed(problemList);
            return problemList;
        }

        internal static SimulationSettings CreateForTests(
            double[] gameSpeedArray,
            double dayLengthSeconds = Simulation.DEFAULT_DAY_LENGTH_SECONDS)
        {
            SimulationSettings settings = CreateInstance<SimulationSettings>();
            settings.name = nameof(SimulationSettings);
            settings._dayLengthSeconds = dayLengthSeconds;
            settings._gameSpeedArray = gameSpeedArray;
            return settings;
        }

        private void ReportDayLength(List<string> problemList)
        {
            if (!Simulation.IsValidDayLength(_dayLengthSeconds))
            {
                problemList.Add(
                    $"{LABEL} '{name}': the day length is {_dayLengthSeconds} seconds; a day must last at " +
                    $"least one tick ({Simulation.DEFAULT_TICK_SECONDS} s).");
            }
        }

        private void ReportInvalidSpeeds(List<string> problemList)
        {
            for (int i = 0; i < _gameSpeedArray.Length; i++)
            {
                double speed = _gameSpeedArray[i];
                if (!SimulationClock.IsValidSpeed(speed))
                {
                    problemList.Add(
                        $"{LABEL} '{name}': game speed {i + 1} is {speed}; it must be a positive number. " +
                        "Pausing is a separate button.");
                }
            }
        }

        private void ReportSpeedOrder(List<string> problemList)
        {
            for (int i = 1; i < _gameSpeedArray.Length; i++)
            {
                double speed = _gameSpeedArray[i];
                double previousSpeed = _gameSpeedArray[i - 1];

                // A bad speed has its own problem already; comparing with it would add a second one.
                bool areBothValid = SimulationClock.IsValidSpeed(speed) && SimulationClock.IsValidSpeed(previousSpeed);
                if (areBothValid && speed <= previousSpeed)
                {
                    problemList.Add(
                        $"{LABEL} '{name}': game speed {i + 1} is {speed}, not faster than the one before " +
                        $"({previousSpeed}); list the speeds slowest first, each once.");
                }
            }
        }

        private void ReportMissingNormalSpeed(List<string> problemList)
        {
            for (int i = 0; i < _gameSpeedArray.Length; i++)
            {
                if (_gameSpeedArray[i] == SimulationClock.NORMAL_SPEED)
                {
                    return;
                }
            }

            problemList.Add(
                $"{LABEL} '{name}': the game speeds do not include normal speed " +
                $"{SimulationClock.NORMAL_SPEED}, which every game starts at.");
        }
    }
}
