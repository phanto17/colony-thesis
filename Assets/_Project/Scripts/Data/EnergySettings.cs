using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// The numbers of the energy balance (GDD section 10): which resource is energy, when the
    /// sun shines, how strong the wind is, and how much stored energy brings power back after
    /// the colony ran out.
    /// </summary>
    [CreateAssetMenu(fileName = "EnergySettings", menuName = "Colony/Energy Settings")]
    public sealed class EnergySettings : ScriptableObject
    {
        /// <summary>Hours in one game day, as the HUD clock shows them.</summary>
        public const float HOURS_PER_DAY = 24f;

        /// <summary>No wind at all.</summary>
        public const int MIN_WIND_STRENGTH_PERCENT = 0;

        /// <summary>Wind turbines at full output.</summary>
        public const int MAX_WIND_STRENGTH_PERCENT = 100;

        /// <summary>
        /// Smallest restart amount valid data may hold. At 0 power would return the moment it
        /// went out, so the colony would switch on and off every few ticks.
        /// </summary>
        public const int MIN_RESTART_ENERGY_AMOUNT = 1;

        private const string LABEL = "Energy settings";
        private const float DEFAULT_SUNRISE_HOUR = 6f;
        private const float DEFAULT_SUNSET_HOUR = 18f;

        [SerializeField] private ResourceDefinition _energyResource;

        [Header("Daylight (game hours, 0 to 24)")]
        [SerializeField, Range(0f, HOURS_PER_DAY)] private float _sunriseHour = DEFAULT_SUNRISE_HOUR;
        [SerializeField, Range(0f, HOURS_PER_DAY)] private float _sunsetHour = DEFAULT_SUNSET_HOUR;

        [Header("Wind")]
        [SerializeField, Range(MIN_WIND_STRENGTH_PERCENT, MAX_WIND_STRENGTH_PERCENT)]
        private int _windStrengthPercent;

        [Header("Running out")]
        [SerializeField, Min(MIN_RESTART_ENERGY_AMOUNT)]
        private int _restartEnergyAmount = MIN_RESTART_ENERGY_AMOUNT;

        /// <summary>The resource that is energy (category Energy).</summary>
        public ResourceDefinition EnergyResource => _energyResource;

        /// <summary>Game hour at which solar panels start producing, e.g. 6 for 06:00.</summary>
        public float SunriseHour => _sunriseHour;

        /// <summary>Game hour at which solar panels stop producing, e.g. 18 for 18:00.</summary>
        public float SunsetHour => _sunsetHour;

        /// <summary>
        /// How hard the wind blows, in percent of a wind turbine's full output. A constant until
        /// the weather system (Phase 2) changes it.
        /// </summary>
        public int WindStrengthPercent => _windStrengthPercent;

        /// <summary>
        /// Whole energy units storage must hold before an unpowered colony is powered again
        /// (unless production alone already covers use).
        /// </summary>
        public int RestartEnergyAmount => _restartEnergyAmount;

        /// <summary>
        /// Checks the settings against the resources of the game database and the storage
        /// settings and describes every problem found, one sentence each. An empty list means
        /// the settings are valid. Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate(
            IReadOnlyList<ResourceDefinition> knownResources,
            StorageSettings storageSettings)
        {
            if (knownResources == null)
            {
                throw new ArgumentNullException(nameof(knownResources));
            }

            if (storageSettings == null)
            {
                throw new ArgumentNullException(nameof(storageSettings));
            }

            List<string> problemList = new List<string>();
            ReportEnergyResource(knownResources, problemList);
            ReportDaylight(problemList);
            ReportWindStrength(problemList);
            ReportRestartEnergyAmount(storageSettings, problemList);
            return problemList;
        }

        internal static EnergySettings CreateForTests(
            ResourceDefinition energyResource,
            float sunriseHour,
            float sunsetHour,
            int windStrengthPercent,
            int restartEnergyAmount)
        {
            EnergySettings settings = CreateInstance<EnergySettings>();
            settings.name = nameof(EnergySettings);
            settings._energyResource = energyResource;
            settings._sunriseHour = sunriseHour;
            settings._sunsetHour = sunsetHour;
            settings._windStrengthPercent = windStrengthPercent;
            settings._restartEnergyAmount = restartEnergyAmount;
            return settings;
        }

        private void ReportEnergyResource(IReadOnlyList<ResourceDefinition> knownResources, List<string> problemList)
        {
            if (_energyResource == null)
            {
                problemList.Add($"{LABEL} '{name}': no energy resource is set.");
                return;
            }

            if (!IsKnown(_energyResource, knownResources))
            {
                problemList.Add(
                    $"{LABEL} '{name}': the energy resource '{_energyResource.name}' is not in the game database.");
            }

            if (_energyResource.Category != ResourceCategory.Energy)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the energy resource '{_energyResource.name}' has the category " +
                    $"{_energyResource.Category}; it must be {ResourceCategory.Energy}.");
            }
        }

        private void ReportDaylight(List<string> problemList)
        {
            // Written so that a NaN hour fails every comparison and is reported too.
            bool isInsideDay = _sunriseHour >= 0f && _sunsetHour <= HOURS_PER_DAY;
            bool isSunriseFirst = _sunriseHour < _sunsetHour;
            if (!isInsideDay || !isSunriseFirst)
            {
                problemList.Add(
                    $"{LABEL} '{name}': sunrise is at hour {_sunriseHour} and sunset at hour {_sunsetHour}; " +
                    $"sunrise must come before sunset, both between 0 and {HOURS_PER_DAY}.");
            }
        }

        private void ReportWindStrength(List<string> problemList)
        {
            if (_windStrengthPercent < MIN_WIND_STRENGTH_PERCENT || _windStrengthPercent > MAX_WIND_STRENGTH_PERCENT)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the wind strength is {_windStrengthPercent}%; it must be between " +
                    $"{MIN_WIND_STRENGTH_PERCENT} and {MAX_WIND_STRENGTH_PERCENT}%.");
            }
        }

        private void ReportRestartEnergyAmount(StorageSettings storageSettings, List<string> problemList)
        {
            if (_restartEnergyAmount < MIN_RESTART_ENERGY_AMOUNT)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the restart energy amount is {_restartEnergyAmount}; it must be at " +
                    $"least {MIN_RESTART_ENERGY_AMOUNT}.");
                return;
            }

            if (_energyResource == null || !storageSettings.HasCapacity(_energyResource))
            {
                // A missing resource is reported above, a missing capacity by the storage settings.
                return;
            }

            int energyCapacity = storageSettings.GetCapacity(_energyResource);
            if (_restartEnergyAmount > energyCapacity)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the restart energy amount is {_restartEnergyAmount}, more than the " +
                    $"energy capacity of {energyCapacity}, so stored energy could never bring power back.");
            }
        }

        private static bool IsKnown(ResourceDefinition resource, IReadOnlyList<ResourceDefinition> knownResources)
        {
            for (int i = 0; i < knownResources.Count; i++)
            {
                if (knownResources[i] == resource)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
