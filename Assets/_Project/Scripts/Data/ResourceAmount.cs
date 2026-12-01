using System;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// A number of units of one resource, for example 10 iron in a build cost.
    /// </summary>
    /// <remarks>
    /// Not a readonly struct: Unity can only save and load fields it is allowed to write.
    /// The fields are private, so code outside can still only read the values.
    /// </remarks>
    [Serializable]
    public struct ResourceAmount
    {
        /// <summary>Smallest amount valid data may hold.</summary>
        public const int MIN_AMOUNT = 1;

        [SerializeField] private ResourceDefinition _resource;
        [SerializeField, Min(MIN_AMOUNT)] private int _amount;

        public ResourceAmount(ResourceDefinition resource, int amount)
        {
            _resource = resource;
            _amount = amount;
        }

        public ResourceDefinition Resource => _resource;

        /// <summary>Whole units of the resource. Valid data has at least 1.</summary>
        public int Amount => _amount;
    }
}
