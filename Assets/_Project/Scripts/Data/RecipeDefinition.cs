using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Describes one item the factory can make: what it takes from storage, what it puts
    /// back and how long one item takes (GDD section 9).
    /// </summary>
    [CreateAssetMenu(fileName = "RecipeDefinition", menuName = "Colony/Recipe Definition")]
    public sealed class RecipeDefinition : ScriptableObject
    {
        private const float DEFAULT_DURATION_SECONDS = 10f;

        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private ResourceAmount[] _inputArray = Array.Empty<ResourceAmount>();
        [SerializeField] private ResourceAmount[] _outputArray = Array.Empty<ResourceAmount>();
        [SerializeField] private float _durationSeconds = DEFAULT_DURATION_SECONDS;

        /// <summary>Stable identifier used by save files; never shown to the player.</summary>
        public string Id => _id;

        public string DisplayName => _displayName;

        /// <summary>Resources taken from storage to make one item.</summary>
        public IReadOnlyList<ResourceAmount> Inputs => _inputArray;

        /// <summary>Resources put into storage when one item is finished.</summary>
        public IReadOnlyList<ResourceAmount> Outputs => _outputArray;

        /// <summary>Game seconds one item takes. Valid data has a positive number.</summary>
        public float DurationSeconds => _durationSeconds;

        internal static RecipeDefinition CreateForTests(
            string id,
            ResourceAmount[] inputArray,
            ResourceAmount[] outputArray,
            float durationSeconds = DEFAULT_DURATION_SECONDS)
        {
            RecipeDefinition definition = CreateInstance<RecipeDefinition>();
            definition._id = id;
            definition.name = id ?? string.Empty;
            definition._displayName = id;
            definition._inputArray = inputArray ?? Array.Empty<ResourceAmount>();
            definition._outputArray = outputArray ?? Array.Empty<ResourceAmount>();
            definition._durationSeconds = durationSeconds;
            return definition;
        }
    }
}
