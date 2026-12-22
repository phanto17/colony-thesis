using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Describes one type of resource deposit on the map, for example an iron deposit: the
    /// resource a mining drill placed on it extracts (GDD section 8) and how fast.
    /// </summary>
    [CreateAssetMenu(fileName = "DepositDefinition", menuName = "Colony/Deposit Definition")]
    public sealed class DepositDefinition : ScriptableObject
    {
        /// <summary>Smallest amount per cycle valid data may hold.</summary>
        public const int MIN_AMOUNT_PER_CYCLE = 1;

        private const float TEST_CYCLE_SECONDS = 1f;

        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] private ResourceDefinition _resource;

        [Header("Extraction")]
        [SerializeField, Min(MIN_AMOUNT_PER_CYCLE)] private int _amountPerCycle = MIN_AMOUNT_PER_CYCLE;
        [SerializeField] private float _cycleSeconds;

        /// <summary>Stable identifier used by save files; never shown to the player.</summary>
        public string Id => _id;

        public string DisplayName => _displayName;

        /// <summary>The resource a drill on this deposit extracts.</summary>
        public ResourceDefinition Resource => _resource;

        /// <summary>Whole units one drill on this deposit adds to storage at the end of each cycle.</summary>
        public int AmountPerCycle => _amountPerCycle;

        /// <summary>
        /// Game seconds one extraction cycle lasts. With <see cref="AmountPerCycle"/> it gives
        /// the rate: 1 unit per 5 seconds for the iron deposit.
        /// </summary>
        public float CycleSeconds => _cycleSeconds;

        internal static DepositDefinition CreateForTests(
            string id,
            ResourceDefinition resource,
            int amountPerCycle = MIN_AMOUNT_PER_CYCLE,
            float cycleSeconds = TEST_CYCLE_SECONDS)
        {
            DepositDefinition definition = CreateInstance<DepositDefinition>();
            definition._id = id;
            definition.name = id ?? string.Empty;
            definition._displayName = id;
            definition._resource = resource;
            definition._amountPerCycle = amountPerCycle;
            definition._cycleSeconds = cycleSeconds;
            return definition;
        }
    }
}
