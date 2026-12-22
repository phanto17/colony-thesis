using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// How much of each resource global storage holds, and what it holds when a new game
    /// starts (GDD section 7). Every resource has its own capacity.
    /// </summary>
    [CreateAssetMenu(fileName = "StorageSettings", menuName = "Colony/Storage Settings")]
    public sealed class StorageSettings : ScriptableObject
    {
        private const string LABEL = "Storage settings";

        [SerializeField] private ResourceAmount[] _capacityArray = Array.Empty<ResourceAmount>();
        [SerializeField] private ResourceAmount[] _startingStockArray = Array.Empty<ResourceAmount>();

        /// <summary>Resources put into storage when a new game starts. Not used when loading.</summary>
        public IReadOnlyList<ResourceAmount> StartingStock => _startingStockArray;

        /// <summary>Whole units of the resource storage may hold.</summary>
        /// <exception cref="ArgumentException">The settings give the resource no capacity.</exception>
        public int GetCapacity(ResourceDefinition resource)
        {
            if (resource == null)
            {
                throw new ArgumentNullException(nameof(resource));
            }

            for (int i = 0; i < _capacityArray.Length; i++)
            {
                if (_capacityArray[i].Resource == resource)
                {
                    return _capacityArray[i].Amount;
                }
            }

            throw new ArgumentException(
                $"{LABEL} '{name}': '{resource.name}' has no capacity.", nameof(resource));
        }

        /// <summary>Answers whether the settings give the resource a capacity.</summary>
        public bool HasCapacity(ResourceDefinition resource)
        {
            if (resource == null)
            {
                throw new ArgumentNullException(nameof(resource));
            }

            for (int i = 0; i < _capacityArray.Length; i++)
            {
                if (_capacityArray[i].Resource == resource)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Checks the settings against the resources of the game database and describes every
        /// problem found, one sentence each. An empty list means the settings are valid.
        /// Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate(IReadOnlyList<ResourceDefinition> knownResourceList)
        {
            if (knownResourceList == null)
            {
                throw new ArgumentNullException(nameof(knownResourceList));
            }

            List<string> problemList = new List<string>();
            HashSet<ResourceDefinition> knownResourceSet = new HashSet<ResourceDefinition>(knownResourceList);
            ResourceAmountListCheck.ReportProblems(
                $"{LABEL} '{name}': capacity", _capacityArray, knownResourceSet, problemList);
            ReportResourcesWithoutCapacity(knownResourceList, problemList);
            ResourceAmountListCheck.ReportProblems(
                $"{LABEL} '{name}': starting stock", _startingStockArray, knownResourceSet, problemList);
            ReportStartingStockOverCapacity(problemList);
            return problemList;
        }

        internal static StorageSettings CreateForTests(
            ResourceAmount[] capacityArray,
            ResourceAmount[] startingStockArray = null)
        {
            StorageSettings settings = CreateInstance<StorageSettings>();
            settings.name = nameof(StorageSettings);
            settings._capacityArray = capacityArray ?? Array.Empty<ResourceAmount>();
            settings._startingStockArray = startingStockArray ?? Array.Empty<ResourceAmount>();
            return settings;
        }

        private void ReportResourcesWithoutCapacity(
            IReadOnlyList<ResourceDefinition> knownResourceList,
            List<string> problemList)
        {
            for (int i = 0; i < knownResourceList.Count; i++)
            {
                ResourceDefinition resource = knownResourceList[i];
                if (resource != null && !HasCapacity(resource))
                {
                    problemList.Add($"{LABEL} '{name}': '{resource.name}' has no capacity.");
                }
            }
        }

        private void ReportStartingStockOverCapacity(List<string> problemList)
        {
            for (int i = 0; i < _startingStockArray.Length; i++)
            {
                ResourceAmount entry = _startingStockArray[i];
                if (entry.Resource == null || !HasCapacity(entry.Resource))
                {
                    // Already reported by the list checks above.
                    continue;
                }

                int capacity = GetCapacity(entry.Resource);
                if (entry.Amount > capacity)
                {
                    problemList.Add(
                        $"{LABEL} '{name}': the starting stock holds {entry.Amount} " +
                        $"'{entry.Resource.name}', more than its capacity of {capacity}.");
                }
            }
        }
    }
}
