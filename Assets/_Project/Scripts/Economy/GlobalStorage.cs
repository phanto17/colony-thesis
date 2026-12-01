using System;
using System.Collections.Generic;
using Colony.Core;
using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// The colony's one pool of resources (GDD section 7). Every resource of a category
    /// shares that category's capacity. Each change is announced on the event bus as a
    /// <see cref="StoredAmountChanged"/> message.
    /// </summary>
    public sealed class GlobalStorage
    {
        private readonly List<ResourceDefinition> _resourceList = new List<ResourceDefinition>();
        private readonly Dictionary<ResourceDefinition, int> _amountByResource =
            new Dictionary<ResourceDefinition, int>();

        private readonly StorageSettings _settings;
        private readonly EventBus _eventBus;

        /// <param name="resources">Every resource storage can hold, normally the game database's list.</param>
        public GlobalStorage(
            IReadOnlyList<ResourceDefinition> resources,
            StorageSettings settings,
            EventBus eventBus)
        {
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            _settings = settings;
            _eventBus = eventBus ?? throw new ArgumentNullException(nameof(eventBus));
            AddKnownResources(resources);
        }

        /// <summary>Whole units of the resource in storage.</summary>
        public int GetAmount(ResourceDefinition resource)
        {
            RequireKnownResource(resource);
            return _amountByResource[resource];
        }

        /// <summary>Whole units all resources of the category may hold together.</summary>
        public int GetCapacity(ResourceCategory category)
        {
            return _settings.GetCapacity(category);
        }

        /// <summary>Whole units held by all resources of the category together.</summary>
        public int GetStoredTotal(ResourceCategory category)
        {
            int storedTotal = 0;
            for (int i = 0; i < _resourceList.Count; i++)
            {
                ResourceDefinition resource = _resourceList[i];
                if (resource.Category == category)
                {
                    storedTotal += _amountByResource[resource];
                }
            }

            return storedTotal;
        }

        /// <summary>
        /// Whole units the category can still take. Zero when it is full, and also when a
        /// loaded game holds more than the capacity.
        /// </summary>
        public int GetFreeSpace(ResourceCategory category)
        {
            return Math.Max(0, GetCapacity(category) - GetStoredTotal(category));
        }

        /// <summary>Answers whether storage holds every amount in the list. Changes nothing.</summary>
        public bool CanAfford(IReadOnlyList<ResourceAmount> cost)
        {
            RequireValidAmountList(cost, nameof(cost));
            return HoldsAll(cost);
        }

        /// <summary>
        /// Removes every amount in the list, or nothing at all: returns false, changing
        /// nothing, when any resource is short.
        /// </summary>
        public bool TryRemove(IReadOnlyList<ResourceAmount> cost)
        {
            RequireValidAmountList(cost, nameof(cost));
            if (!HoldsAll(cost))
            {
                return false;
            }

            for (int i = 0; i < cost.Count; i++)
            {
                ResourceAmount entry = cost[i];
                if (entry.Amount > 0)
                {
                    SetAmount(entry.Resource, _amountByResource[entry.Resource] - entry.Amount);
                }
            }

            return true;
        }

        /// <summary>
        /// Stores as much of the amount as the category has free space for.
        /// Returns the overflow: the units that did not fit and were not stored.
        /// </summary>
        public int Add(ResourceDefinition resource, int amount)
        {
            RequireKnownResource(resource);
            if (amount < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), amount, "Cannot add a negative amount.");
            }

            int storedAmount = Math.Min(amount, GetFreeSpace(resource.Category));
            if (storedAmount > 0)
            {
                SetAmount(resource, _amountByResource[resource] + storedAmount);
            }

            return amount - storedAmount;
        }

        /// <summary>
        /// Puts in the starting stock from the settings. For a new game only; a loaded game
        /// uses <see cref="Restore"/>. Check the settings with <see cref="StorageSettings.Validate"/> first.
        /// </summary>
        public void AddStartingStock()
        {
            IReadOnlyList<ResourceAmount> startingStock = _settings.StartingStock;
            for (int i = 0; i < startingStock.Count; i++)
            {
                ResourceAmount entry = startingStock[i];
                int overflow = Add(entry.Resource, entry.Amount);
                if (overflow > 0)
                {
                    throw new InvalidOperationException(
                        $"The starting stock of '{entry.Resource.name}' does not fit: {overflow} units " +
                        "were left over. Check the storage settings with Validate before starting.");
                }
            }
        }

        /// <summary>Copies what storage holds now, for a saved game.</summary>
        public GlobalStorageState CaptureState()
        {
            List<ResourceAmount> storedAmountList = new List<ResourceAmount>();
            for (int i = 0; i < _resourceList.Count; i++)
            {
                ResourceDefinition resource = _resourceList[i];
                int amount = _amountByResource[resource];
                if (amount > 0)
                {
                    storedAmountList.Add(new ResourceAmount(resource, amount));
                }
            }

            return new GlobalStorageState(storedAmountList);
        }

        /// <summary>
        /// Replaces everything in storage with a saved state. Checks the whole state first and
        /// changes nothing if it is invalid. Amounts above capacity are kept, not cut: nothing
        /// a player saved is lost, and <see cref="Add"/> stores nothing more in that category
        /// until it drops below capacity.
        /// </summary>
        public void Restore(GlobalStorageState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            RequireValidAmountList(state.StoredAmounts, nameof(state));
            for (int i = 0; i < _resourceList.Count; i++)
            {
                ResourceDefinition resource = _resourceList[i];
                int restoredAmount = FindAmount(state.StoredAmounts, resource);
                if (restoredAmount != _amountByResource[resource])
                {
                    SetAmount(resource, restoredAmount);
                }
            }
        }

        private static int FindAmount(IReadOnlyList<ResourceAmount> amountList, ResourceDefinition resource)
        {
            for (int i = 0; i < amountList.Count; i++)
            {
                if (amountList[i].Resource == resource)
                {
                    return amountList[i].Amount;
                }
            }

            return 0;
        }

        private static bool IsListedBefore(IReadOnlyList<ResourceAmount> amountList, int index)
        {
            ResourceDefinition resource = amountList[index].Resource;
            for (int i = 0; i < index; i++)
            {
                if (amountList[i].Resource == resource)
                {
                    return true;
                }
            }

            return false;
        }

        private void AddKnownResources(IReadOnlyList<ResourceDefinition> resources)
        {
            if (resources == null)
            {
                throw new ArgumentNullException(nameof(resources));
            }

            for (int i = 0; i < resources.Count; i++)
            {
                ResourceDefinition resource = resources[i];
                if (resource == null)
                {
                    throw new ArgumentException($"Resource list entry {i + 1} is empty.", nameof(resources));
                }

                if (_amountByResource.ContainsKey(resource))
                {
                    throw new ArgumentException($"'{resource.name}' is listed more than once.", nameof(resources));
                }

                _resourceList.Add(resource);
                _amountByResource.Add(resource, 0);
            }
        }

        private void RequireKnownResource(ResourceDefinition resource)
        {
            if (resource == null)
            {
                throw new ArgumentNullException(nameof(resource));
            }

            if (!_amountByResource.ContainsKey(resource))
            {
                throw new ArgumentException(
                    $"'{resource.name}' is not held in global storage; it is missing from the game database.",
                    nameof(resource));
            }
        }

        // A list with the same resource twice would be checked entry by entry and could pass
        // while the total is short, so duplicates are refused. The loops allocate nothing,
        // because CanAfford may be asked every frame.
        private void RequireValidAmountList(IReadOnlyList<ResourceAmount> amountList, string parameterName)
        {
            if (amountList == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            for (int i = 0; i < amountList.Count; i++)
            {
                ResourceAmount entry = amountList[i];
                RequireKnownResource(entry.Resource);
                if (entry.Amount < 0)
                {
                    throw new ArgumentOutOfRangeException(
                        parameterName, entry.Amount, $"Entry {i + 1} has a negative amount.");
                }

                if (IsListedBefore(amountList, i))
                {
                    throw new ArgumentException(
                        $"Entry {i + 1} lists '{entry.Resource.name}' a second time.", parameterName);
                }
            }
        }

        private bool HoldsAll(IReadOnlyList<ResourceAmount> amountList)
        {
            for (int i = 0; i < amountList.Count; i++)
            {
                ResourceAmount entry = amountList[i];
                if (_amountByResource[entry.Resource] < entry.Amount)
                {
                    return false;
                }
            }

            return true;
        }

        private void SetAmount(ResourceDefinition resource, int amount)
        {
            _amountByResource[resource] = amount;
            _eventBus.Publish(new StoredAmountChanged(resource, amount));
        }
    }
}
