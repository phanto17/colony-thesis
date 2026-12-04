using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// The numbers of colonist upkeep (GDD sections 6 and 15): which resources are food and
    /// water, how many colonists the colony starts with, how much each one eats and drinks per
    /// day, and at how many colonists the colony is lost.
    /// </summary>
    [CreateAssetMenu(fileName = "PopulationSettings", menuName = "Colony/Population Settings")]
    public sealed class PopulationSettings : ScriptableObject
    {
        /// <summary>A colony with no colonists at the start would be lost before it began.</summary>
        public const int MIN_STARTING_COLONISTS = 1;

        /// <summary>0 means colonists do not need this resource at all.</summary>
        public const int MIN_UPKEEP_PER_COLONIST = 0;

        /// <summary>0 means the colony is lost only when no colonist is left.</summary>
        public const int MIN_LOST_AT_COLONIST_COUNT = 0;

        private const string LABEL = "Population settings";

        [SerializeField] private ResourceDefinition _foodResource;
        [SerializeField] private ResourceDefinition _waterResource;

        [Header("Colonists")]
        [SerializeField, Min(MIN_STARTING_COLONISTS)] private int _startingColonistCount = MIN_STARTING_COLONISTS;

        [Header("Daily upkeep (whole units per colonist)")]
        [SerializeField, Min(MIN_UPKEEP_PER_COLONIST)] private int _foodPerColonistPerDay;
        [SerializeField, Min(MIN_UPKEEP_PER_COLONIST)] private int _waterPerColonistPerDay;

        [Header("Loss")]
        [SerializeField, Min(MIN_LOST_AT_COLONIST_COUNT)] private int _lostAtColonistCount;

        /// <summary>The resource colonists eat (category Food).</summary>
        public ResourceDefinition FoodResource => _foodResource;

        /// <summary>The resource colonists drink (category Water).</summary>
        public ResourceDefinition WaterResource => _waterResource;

        /// <summary>Colonists living in the colony when a new game starts.</summary>
        public int StartingColonistCount => _startingColonistCount;

        /// <summary>Whole units of food one colonist eats at the start of each day.</summary>
        public int FoodPerColonistPerDay => _foodPerColonistPerDay;

        /// <summary>Whole units of water one colonist drinks at the start of each day.</summary>
        public int WaterPerColonistPerDay => _waterPerColonistPerDay;

        /// <summary>
        /// The colony is lost when starvation leaves this many colonists or fewer (GDD section 15).
        /// 0 means it is lost only when none are left.
        /// </summary>
        public int LostAtColonistCount => _lostAtColonistCount;

        /// <summary>
        /// Checks the settings against the resources of the game database and describes every
        /// problem found, one sentence each. An empty list means the settings are valid.
        /// Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate(IReadOnlyList<ResourceDefinition> knownResources)
        {
            if (knownResources == null)
            {
                throw new ArgumentNullException(nameof(knownResources));
            }

            List<string> problemList = new List<string>();
            ReportUpkeepResource(_foodResource, "food", ResourceCategory.Food, knownResources, problemList);
            ReportUpkeepResource(_waterResource, "water", ResourceCategory.Water, knownResources, problemList);
            ReportColonistCounts(problemList);
            ReportUpkeepAmount(_foodPerColonistPerDay, "food", problemList);
            ReportUpkeepAmount(_waterPerColonistPerDay, "water", problemList);
            return problemList;
        }

        internal static PopulationSettings CreateForTests(
            ResourceDefinition foodResource,
            ResourceDefinition waterResource,
            int startingColonistCount,
            int foodPerColonistPerDay,
            int waterPerColonistPerDay,
            int lostAtColonistCount)
        {
            PopulationSettings settings = CreateInstance<PopulationSettings>();
            settings.name = nameof(PopulationSettings);
            settings._foodResource = foodResource;
            settings._waterResource = waterResource;
            settings._startingColonistCount = startingColonistCount;
            settings._foodPerColonistPerDay = foodPerColonistPerDay;
            settings._waterPerColonistPerDay = waterPerColonistPerDay;
            settings._lostAtColonistCount = lostAtColonistCount;
            return settings;
        }

        private void ReportUpkeepResource(
            ResourceDefinition resource,
            string role,
            ResourceCategory requiredCategory,
            IReadOnlyList<ResourceDefinition> knownResources,
            List<string> problemList)
        {
            if (resource == null)
            {
                problemList.Add($"{LABEL} '{name}': no {role} resource is set.");
                return;
            }

            if (!IsKnown(resource, knownResources))
            {
                problemList.Add($"{LABEL} '{name}': the {role} resource '{resource.name}' is not in the game database.");
            }

            if (resource.Category != requiredCategory)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the {role} resource '{resource.name}' has the category " +
                    $"{resource.Category}; it must be {requiredCategory}.");
            }
        }

        private void ReportColonistCounts(List<string> problemList)
        {
            bool isStartingCountValid = _startingColonistCount >= MIN_STARTING_COLONISTS;
            if (!isStartingCountValid)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the starting colonist count is {_startingColonistCount}; it must be at " +
                    $"least {MIN_STARTING_COLONISTS}.");
            }

            bool isLostAtCountValid = _lostAtColonistCount >= MIN_LOST_AT_COLONIST_COUNT;
            if (!isLostAtCountValid)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the lost-at colonist count is {_lostAtColonistCount}; it must be at " +
                    $"least {MIN_LOST_AT_COLONIST_COUNT}.");
            }

            // Compared only when both counts are valid, so one bad number gives one problem.
            if (isStartingCountValid && isLostAtCountValid && _lostAtColonistCount >= _startingColonistCount)
            {
                problemList.Add(
                    $"{LABEL} '{name}': the colony is lost at {_lostAtColonistCount} colonists but starts with " +
                    $"{_startingColonistCount}, so it would be lost from the start.");
            }
        }

        private void ReportUpkeepAmount(int amountPerColonistPerDay, string role, List<string> problemList)
        {
            if (amountPerColonistPerDay < MIN_UPKEEP_PER_COLONIST)
            {
                problemList.Add(
                    $"{LABEL} '{name}': {role} per colonist per day is {amountPerColonistPerDay}; it must be at " +
                    $"least {MIN_UPKEEP_PER_COLONIST}.");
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
