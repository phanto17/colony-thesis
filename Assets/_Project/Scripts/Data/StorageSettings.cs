using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// How much global storage holds in each category, and what it holds when a new game
    /// starts (GDD section 7). Every resource of a category shares that category's capacity.
    /// </summary>
    [CreateAssetMenu(fileName = "StorageSettings", menuName = "Colony/Storage Settings")]
    public sealed class StorageSettings : ScriptableObject
    {
        private const int MIN_CAPACITY = 0;
        private const string LABEL = "Storage settings";

        [SerializeField, Min(MIN_CAPACITY)] private int _itemCapacity;
        [SerializeField, Min(MIN_CAPACITY)] private int _foodCapacity;
        [SerializeField, Min(MIN_CAPACITY)] private int _waterCapacity;
        [SerializeField, Min(MIN_CAPACITY)] private int _energyCapacity;
        [SerializeField] private ResourceAmount[] _startingStockArray = Array.Empty<ResourceAmount>();

        /// <summary>Resources put into storage when a new game starts. Not used when loading.</summary>
        public IReadOnlyList<ResourceAmount> StartingStock => _startingStockArray;

        /// <summary>Whole units all resources of the category may hold together.</summary>
        public int GetCapacity(ResourceCategory category)
        {
            switch (category)
            {
                case ResourceCategory.Item:
                    return _itemCapacity;
                case ResourceCategory.Food:
                    return _foodCapacity;
                case ResourceCategory.Water:
                    return _waterCapacity;
                case ResourceCategory.Energy:
                    return _energyCapacity;
                default:
                    throw new ArgumentOutOfRangeException(nameof(category), category, "Unknown resource category.");
            }
        }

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
            ValidateCapacities(problemList);
            ResourceAmountListCheck.ReportProblems(
                $"{LABEL} '{name}': starting stock",
                _startingStockArray,
                new HashSet<ResourceDefinition>(knownResources),
                problemList);
            ValidateStartingStockFits(problemList);
            return problemList;
        }

        internal static StorageSettings CreateForTests(
            int itemCapacity,
            int foodCapacity,
            int waterCapacity,
            int energyCapacity,
            ResourceAmount[] startingStockArray = null)
        {
            StorageSettings settings = CreateInstance<StorageSettings>();
            settings.name = nameof(StorageSettings);
            settings._itemCapacity = itemCapacity;
            settings._foodCapacity = foodCapacity;
            settings._waterCapacity = waterCapacity;
            settings._energyCapacity = energyCapacity;
            settings._startingStockArray = startingStockArray ?? Array.Empty<ResourceAmount>();
            return settings;
        }

        private static ResourceCategory[] GetAllCategories()
        {
            return (ResourceCategory[])Enum.GetValues(typeof(ResourceCategory));
        }

        private void ValidateCapacities(List<string> problemList)
        {
            foreach (ResourceCategory category in GetAllCategories())
            {
                int capacity = GetCapacity(category);
                if (capacity < MIN_CAPACITY)
                {
                    problemList.Add(
                        $"{LABEL} '{name}': the {category} capacity is {capacity}; it must be at " +
                        $"least {MIN_CAPACITY}.");
                }
            }
        }

        private void ValidateStartingStockFits(List<string> problemList)
        {
            foreach (ResourceCategory category in GetAllCategories())
            {
                int capacity = GetCapacity(category);
                if (capacity < MIN_CAPACITY)
                {
                    // Already reported as an invalid capacity; comparing with it says nothing new.
                    continue;
                }

                int startingTotal = GetStartingTotal(category);
                if (startingTotal > capacity)
                {
                    problemList.Add(
                        $"{LABEL} '{name}': the starting stock holds {startingTotal} {category} " +
                        $"units, more than the capacity of {capacity}.");
                }
            }
        }

        private int GetStartingTotal(ResourceCategory category)
        {
            int total = 0;
            for (int i = 0; i < _startingStockArray.Length; i++)
            {
                ResourceAmount entry = _startingStockArray[i];
                if (entry.Resource != null && entry.Resource.Category == category)
                {
                    total += entry.Amount;
                }
            }

            return total;
        }
    }
}
