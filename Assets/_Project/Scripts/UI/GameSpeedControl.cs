using System;
using System.Collections.Generic;
using Colony.Core;
using Colony.Population;

namespace Colony.UI
{
    /// <summary>
    /// What the pause and speed buttons and the Space key do to the simulation clock. Kept
    /// apart from <see cref="TimeControlsView"/> so the rules can be checked by Edit Mode tests
    /// without a scene. Once the colony is lost the controls are locked: time stays stopped
    /// over the "Colony lost" message.
    /// </summary>
    public sealed class GameSpeedControl
    {
        /// <summary>Returned by <see cref="ChosenSpeedIndex"/> when the clock runs at a speed not on the list.</summary>
        public const int NO_SPEED_CHOSEN = -1;

        private readonly SimulationClock _clock;
        private readonly IReadOnlyList<double> _speedList;
        private readonly PopulationSystem _population;

        /// <param name="speeds">The speeds the player can choose, slowest first; normally from the simulation settings.</param>
        public GameSpeedControl(SimulationClock clock, IReadOnlyList<double> speeds, PopulationSystem population)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _speedList = speeds ?? throw new ArgumentNullException(nameof(speeds));
            _population = population ?? throw new ArgumentNullException(nameof(population));
        }

        /// <summary>The speeds the player can choose, slowest first.</summary>
        public IReadOnlyList<double> Speeds => _speedList;

        public bool IsPaused => _clock.IsPaused;

        /// <summary>
        /// True while the colony is lost. Read from the population every time, because loading
        /// a save can bring a lost colony back.
        /// </summary>
        public bool IsLocked => _population.IsLost;

        /// <summary>
        /// Position in <see cref="Speeds"/> of the speed the clock runs at, or
        /// <see cref="NO_SPEED_CHOSEN"/>. Stays the same while paused.
        /// </summary>
        public int ChosenSpeedIndex
        {
            get
            {
                for (int i = 0; i < _speedList.Count; i++)
                {
                    if (_speedList[i] == _clock.Speed)
                    {
                        return i;
                    }
                }

                return NO_SPEED_CHOSEN;
            }
        }

        /// <summary>Stops time if it runs and starts it again if it is stopped. Does nothing while locked.</summary>
        public void TogglePause()
        {
            if (IsLocked)
            {
                return;
            }

            if (_clock.IsPaused)
            {
                _clock.Resume();
            }
            else
            {
                _clock.Pause();
            }
        }

        /// <summary>
        /// Runs time at the speed in position <paramref name="speedIndex"/> of <see cref="Speeds"/>,
        /// starting it again if it was stopped. Does nothing while locked.
        /// </summary>
        public void ChooseSpeed(int speedIndex)
        {
            if (speedIndex < 0 || speedIndex >= _speedList.Count)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(speedIndex),
                    speedIndex,
                    $"There are {_speedList.Count} speeds to choose from.");
            }

            if (IsLocked)
            {
                return;
            }

            _clock.SetSpeed(_speedList[speedIndex]);
            _clock.Resume();
        }
    }
}
