using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// Describes one type of building: its identity, how many grid cells it covers, what it
    /// costs, the crew and energy it needs, the storage it adds, how many items it makes at
    /// once, whether it can be upgraded and where it may stand.
    /// </summary>
    [CreateAssetMenu(fileName = "BuildingDefinition", menuName = "Colony/Building Definition")]
    public sealed class BuildingDefinition : ScriptableObject
    {
        /// <summary>Smallest footprint side valid data may hold.</summary>
        public const int MIN_FOOTPRINT_CELLS = 1;

        /// <summary>Level every building has when placed.</summary>
        public const int MIN_LEVEL = 1;

        /// <summary>Highest level any building may reach (GDD section 5: level 2 only).</summary>
        public const int MAX_LEVEL = 2;

        /// <summary>Smallest crew valid data may hold: a building that runs itself.</summary>
        public const int MIN_CREW_REQUIRED = 0;

        /// <summary>Smallest energy use or energy production per second valid data may hold.</summary>
        public const int MIN_ENERGY_PER_SECOND = 0;

        /// <summary>Smallest item capacity bonus valid data may hold.</summary>
        public const int MIN_ITEM_CAPACITY_BONUS = 0;

        /// <summary>Smallest number of production slots valid data may hold.</summary>
        public const int MIN_PRODUCTION_SLOTS = 0;

        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField, Min(MIN_FOOTPRINT_CELLS)] private int _footprintColumns = MIN_FOOTPRINT_CELLS;
        [SerializeField, Min(MIN_FOOTPRINT_CELLS)] private int _footprintRows = MIN_FOOTPRINT_CELLS;
        [SerializeField] private ResourceAmount[] _buildCostArray = Array.Empty<ResourceAmount>();

        [Header("Crew and energy")]
        [SerializeField, Min(MIN_CREW_REQUIRED)] private int _crewRequired;
        [SerializeField, Min(MIN_ENERGY_PER_SECOND)] private int _energyUsePerSecond;
        [SerializeField, Min(MIN_ENERGY_PER_SECOND)] private int _energyProductionPerSecond;
        [SerializeField] private EnergySource _energySource = EnergySource.Steady;

        [Header("Storage")]
        [SerializeField, Min(MIN_ITEM_CAPACITY_BONUS)] private int _itemCapacityBonus;

        [Header("Production")]
        [SerializeField, Min(MIN_PRODUCTION_SLOTS)] private int _productionSlotsAtLevelOne;
        [SerializeField, Min(MIN_PRODUCTION_SLOTS)] private int _productionSlotsAtLevelTwo;

        [Header("Upgrade")]
        [SerializeField, Range(MIN_LEVEL, MAX_LEVEL)] private int _maxLevel = MIN_LEVEL;
        [SerializeField] private ResourceAmount[] _upgradeCostArray = Array.Empty<ResourceAmount>();

        [Header("Where it may stand")]
        [SerializeField] private DepositDefinition _requiredDeposit;
        [SerializeField] private bool _placeableOutsideDome;

        /// <summary>Stable identifier used by save files; never shown to the player.</summary>
        public string Id => _id;

        public string DisplayName => _displayName;

        /// <summary>Number of grid cells the building covers along the X axis.</summary>
        public int FootprintColumns => _footprintColumns;

        /// <summary>Number of grid cells the building covers along the Z axis.</summary>
        public int FootprintRows => _footprintRows;

        /// <summary>Resources taken from storage when the building is placed.</summary>
        public IReadOnlyList<ResourceAmount> BuildCost => _buildCostArray;

        /// <summary>Colonists that must be assigned for the building to work (GDD section 6).</summary>
        public int CrewRequired => _crewRequired;

        /// <summary>Whole energy units the working building takes from storage each game second.</summary>
        public int EnergyUsePerSecond => _energyUsePerSecond;

        /// <summary>
        /// Whole energy units the building adds to storage each game second at full output,
        /// for example a solar panel in full daylight.
        /// </summary>
        public int EnergyProductionPerSecond => _energyProductionPerSecond;

        /// <summary>
        /// What the energy production depends on: always on, daylight or wind. Ignored when the
        /// building produces no energy.
        /// </summary>
        public EnergySource EnergySource => _energySource;

        /// <summary>
        /// Whole units the standing building adds to the storage capacity of every item
        /// resource (category Item), for example a silo (GDD section 7). 0 for most buildings.
        /// </summary>
        public int ItemCapacityBonus => _itemCapacityBonus;

        /// <summary>
        /// Whether the building has a production queue, like the factory: true when it makes
        /// at least one item at a time at level 1.
        /// </summary>
        public bool HasProductionQueue => _productionSlotsAtLevelOne > 0;

        /// <summary>Items made at the same time at level 1, for example 1 for the factory.</summary>
        public int ProductionSlotsAtLevelOne => _productionSlotsAtLevelOne;

        /// <summary>Items made at the same time at level 2, for example 2 for the factory (GDD section 9).</summary>
        public int ProductionSlotsAtLevelTwo => _productionSlotsAtLevelTwo;

        /// <summary>1 when the building cannot be upgraded, 2 when it can.</summary>
        public int MaxLevel => _maxLevel;

        /// <summary>Resources taken from storage to upgrade to level 2. Empty at max level 1.</summary>
        public IReadOnlyList<ResourceAmount> UpgradeCost => _upgradeCostArray;

        /// <summary>The deposit the building must be placed on, or null for none (GDD section 3).</summary>
        public DepositDefinition RequiredDeposit => _requiredDeposit;

        /// <summary>Whether the building may stand outside the dome, for example a mining drill.</summary>
        public bool PlaceableOutsideDome => _placeableOutsideDome;

        /// <summary>Items made at the same time at the level: 0 when the building makes nothing.</summary>
        public int GetProductionSlots(int level)
        {
            switch (level)
            {
                case MIN_LEVEL:
                    return _productionSlotsAtLevelOne;
                case MAX_LEVEL:
                    return _productionSlotsAtLevelTwo;
                default:
                    throw new ArgumentOutOfRangeException(
                        nameof(level), level, $"A building level is {MIN_LEVEL} or {MAX_LEVEL}.");
            }
        }

        internal static BuildingDefinition CreateForTests(
            string id,
            int footprintColumns,
            int footprintRows,
            ResourceAmount[] buildCostArray = null)
        {
            BuildingDefinition definition = CreateInstance<BuildingDefinition>();
            definition._id = id;
            definition.name = id ?? string.Empty;
            definition._displayName = id;
            definition._footprintColumns = footprintColumns;
            definition._footprintRows = footprintRows;
            definition._buildCostArray = buildCostArray ?? Array.Empty<ResourceAmount>();
            return definition;
        }

        internal void SetCrewRequiredForTests(int crewRequired)
        {
            _crewRequired = crewRequired;
        }

        internal void SetEnergyForTests(int energyUsePerSecond, int energyProductionPerSecond)
        {
            _energyUsePerSecond = energyUsePerSecond;
            _energyProductionPerSecond = energyProductionPerSecond;
        }

        internal void SetEnergySourceForTests(EnergySource energySource)
        {
            _energySource = energySource;
        }

        internal void SetItemCapacityBonusForTests(int itemCapacityBonus)
        {
            _itemCapacityBonus = itemCapacityBonus;
        }

        internal void SetProductionSlotsForTests(int slotsAtLevelOne, int slotsAtLevelTwo)
        {
            _productionSlotsAtLevelOne = slotsAtLevelOne;
            _productionSlotsAtLevelTwo = slotsAtLevelTwo;
        }

        internal void SetUpgradeForTests(int maxLevel, ResourceAmount[] upgradeCostArray)
        {
            _maxLevel = maxLevel;
            _upgradeCostArray = upgradeCostArray ?? Array.Empty<ResourceAmount>();
        }

        internal void SetRequiredDepositForTests(DepositDefinition requiredDeposit)
        {
            _requiredDeposit = requiredDeposit;
        }
    }
}
