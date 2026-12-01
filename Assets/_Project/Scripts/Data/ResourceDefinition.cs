using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Describes one type of resource, for example iron or water.
    /// </summary>
    [CreateAssetMenu(fileName = "ResourceDefinition", menuName = "Colony/Resource Definition")]
    public sealed class ResourceDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private ResourceCategory _category;
        [SerializeField] private Sprite _icon;

        /// <summary>Stable identifier used by save files; never shown to the player.</summary>
        public string Id => _id;

        public string DisplayName => _displayName;

        public ResourceCategory Category => _category;

        /// <summary>Picture shown in the interface. Empty until the art exists.</summary>
        public Sprite Icon => _icon;

        internal static ResourceDefinition CreateForTests(string id, ResourceCategory category)
        {
            ResourceDefinition definition = CreateInstance<ResourceDefinition>();
            definition._id = id;
            definition.name = id ?? string.Empty;
            definition._displayName = id;
            definition._category = category;
            return definition;
        }
    }
}
