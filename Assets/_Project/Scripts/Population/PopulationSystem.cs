using System;
using Colony.Core;
using Colony.Data;
using Colony.Economy;

namespace Colony.Population
{
    /// <summary>
    /// The colony's colonists and their daily food and water (GDD sections 6 and 15). At the
    /// start of every day, stored food and water decide how many colonists can be fed (the food
    /// budget). Those colonists eat and drink their share; every colonist outside the budget
    /// dies that day. When starvation leaves the lost-at number of colonists or fewer, the colony
    /// is lost and upkeep stops (decided 2026-12-04).
    /// </summary>
    /// <remarks>
    /// Not an <see cref="ISimulationSystem"/>: nothing happens between days, so it listens to
    /// <see cref="GameCalendar.OnDayStarted"/> instead of running every tick. The first upkeep
    /// is at the start of day 1; the colony arrives fed on day 0.
    /// </remarks>
    public sealed class PopulationSystem
    {
        private readonly GlobalStorage _storage;
        private readonly PopulationSettings _settings;
        private readonly EventBus _eventBus;

        public PopulationSystem(
            GameCalendar calendar,
            GlobalStorage storage,
            PopulationSettings settings,
            EventBus eventBus)
        {
            if (calendar == null)
            {
                throw new ArgumentNullException(nameof(calendar));
            }

            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (settings.FoodResource == null || settings.WaterResource == null)
            {
                throw new ArgumentException("The population settings name no food or no water resource.", nameof(settings));
            }

            RequireValidNumbers(settings);
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            _settings = settings;

            if (!storage.Holds(settings.FoodResource) || !storage.Holds(settings.WaterResource))
            {
                throw new ArgumentException("Global storage does not hold the food or the water resource.", nameof(storage));
            }

            ColonistCount = settings.StartingColonistCount;
            calendar.OnDayStarted += RunDailyUpkeep;
        }

        /// <summary>Colonists alive in the colony now.</summary>
        public int ColonistCount { get; private set; }

        /// <summary>
        /// True once starvation has left the lost-at number of colonists or fewer. Nothing
        /// changes after that: no more upkeep, no more deaths.
        /// </summary>
        public bool IsLost { get; private set; }

        /// <summary>Copies the population now, for a saved game.</summary>
        public PopulationState CaptureState()
        {
            return new PopulationState(ColonistCount, IsLost);
        }

        /// <summary>
        /// Puts back a saved population. Throws, changing nothing, when the saved colonist count
        /// is negative. Announces the restored count on the event bus.
        /// </summary>
        public void Restore(PopulationState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            if (state.ColonistCount < 0)
            {
                throw new ArgumentException(
                    $"The saved colonist count is {state.ColonistCount}; it cannot be negative.",
                    nameof(state));
            }

            ColonistCount = state.ColonistCount;
            IsLost = state.IsLost;
            _eventBus.Publish(new ColonistCountChanged(ColonistCount));
        }

        // The same limits PopulationSettings.Validate reports. A negative share would turn the
        // food budget negative on the first day, after food had already been taken.
        private static void RequireValidNumbers(PopulationSettings settings)
        {
            bool areValid = settings.StartingColonistCount >= PopulationSettings.MIN_STARTING_COLONISTS
                && settings.FoodPerColonistPerDay >= PopulationSettings.MIN_UPKEEP_PER_COLONIST
                && settings.WaterPerColonistPerDay >= PopulationSettings.MIN_UPKEEP_PER_COLONIST
                && settings.LostAtColonistCount >= PopulationSettings.MIN_LOST_AT_COLONIST_COUNT;
            if (!areValid)
            {
                throw new ArgumentException(
                    $"The population settings hold a number below its minimum: {settings.StartingColonistCount} " +
                    $"starting colonists, {settings.FoodPerColonistPerDay} food and " +
                    $"{settings.WaterPerColonistPerDay} water per colonist per day, lost at " +
                    $"{settings.LostAtColonistCount} colonists.",
                    nameof(settings));
            }
        }

        private void RunDailyUpkeep(int dayIndex)
        {
            if (IsLost)
            {
                return;
            }

            int fedCount = CountColonistsFedToday();

            // Cannot overflow or overdraw: fedCount × amount is at most what storage holds.
            _storage.Remove(_settings.FoodResource, fedCount * _settings.FoodPerColonistPerDay);
            _storage.Remove(_settings.WaterResource, fedCount * _settings.WaterPerColonistPerDay);

            int starvedCount = ColonistCount - fedCount;
            ColonistCount = fedCount;
            _eventBus.Publish(new DailyUpkeepDone(dayIndex, fedCount, starvedCount));

            if (starvedCount > 0)
            {
                _eventBus.Publish(new ColonistCountChanged(ColonistCount));
            }

            LoseColonyIfTooFewAreLeft(dayIndex);
        }

        // The food budget: the smallest of the colonists alive, those the stored food feeds and
        // those the stored water feeds.
        private int CountColonistsFedToday()
        {
            int fedCount = Math.Min(
                ColonistCount,
                CountColonistsSupportedBy(_settings.FoodResource, _settings.FoodPerColonistPerDay));
            return Math.Min(
                fedCount,
                CountColonistsSupportedBy(_settings.WaterResource, _settings.WaterPerColonistPerDay));
        }

        private void LoseColonyIfTooFewAreLeft(int dayIndex)
        {
            if (ColonistCount > _settings.LostAtColonistCount)
            {
                return;
            }

            IsLost = true;
            _eventBus.Publish(new ColonyLost(dayIndex));
        }

        /// <summary>How many colonists the stored amount of one resource can feed today.</summary>
        private int CountColonistsSupportedBy(ResourceDefinition resource, int amountPerColonist)
        {
            if (amountPerColonist == 0)
            {
                // Colonists do not need this resource, so it limits nobody.
                return ColonistCount;
            }

            return _storage.GetAmount(resource) / amountPerColonist;
        }
    }
}
