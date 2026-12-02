using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Describes one type of resource deposit on the map, for example an iron deposit, and
    /// the resource a mining drill placed on it extracts (GDD section 8).
    /// </summary>
    [CreateAssetMenu(fileName = "DepositDefinition", menuName = "Colony/Deposit Definition")]
    public sealed class DepositDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private ResourceDefinition _resource;

        /// <summary>Stable identifier used by save files; never shown to the player.</summary>
        public string Id => _id;

        public string DisplayName => _displayName;

        /// <summary>The resource a drill on this deposit extracts.</summary>
        public ResourceDefinition Resource => _resource;

        internal static DepositDefinition CreateForTests(string id, ResourceDefinition resource)
        {
            DepositDefinition definition = CreateInstance<DepositDefinition>();
            definition._id = id;
            definition.name = id ?? string.Empty;
            definition._displayName = id;
            definition._resource = resource;
            return definition;
        }
    }
}
