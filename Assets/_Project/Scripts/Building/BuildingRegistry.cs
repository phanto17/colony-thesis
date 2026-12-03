using System;
using System.Collections.Generic;
using Colony.Data;
using Colony.Economy;

namespace Colony.Building
{
    /// <summary>
    /// The list of buildings standing on the grid, and the only way to add or remove one.
    /// A building needs free cells without obstacles, and a mining drill also needs every
    /// cell on its deposit. Placing a building takes its build cost from global storage,
    /// exactly once. While a building stands, its item capacity bonus (a silo's) is added
    /// to storage, and its energy use and production count in the power balance.
    /// </summary>
    public sealed class BuildingRegistry
    {
        private readonly BuildGrid _grid;
        private readonly GlobalStorage _storage;
        private readonly PowerSystem _power;
        private readonly List<PlacedBuilding> _placedBuildingList = new List<PlacedBuilding>();

        public BuildingRegistry(BuildGrid grid, GlobalStorage storage, PowerSystem power)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _power = power ?? throw new ArgumentNullException(nameof(power));
        }

        /// <summary>Raised after a building has been added to the grid, also when a save is restored.</summary>
        public event Action<PlacedBuilding> OnBuildingPlaced;

        /// <summary>Raised after a building has left the grid, also when a save is restored.</summary>
        public event Action<PlacedBuilding> OnBuildingRemoved;

        public IReadOnlyList<PlacedBuilding> PlacedBuildings => _placedBuildingList;

        /// <summary>
        /// Answers whether the building may stand with its lowest corner on the origin cell.
        /// The cells are checked before the cost, so a blocked spot reports why it is blocked
        /// even when storage is short too. Changes nothing.
        /// </summary>
        public PlacementResult CheckPlacement(BuildingDefinition definition, GridCell origin)
        {
            PlacementResult cellResult = CheckCells(_grid, definition, GetFootprintArea(definition, origin));
            if (cellResult != PlacementResult.Allowed)
            {
                return cellResult;
            }

            return _storage.CanAfford(definition.BuildCost)
                ? PlacementResult.Allowed
                : PlacementResult.NotEnoughResources;
        }

        /// <summary>
        /// Places the building and takes its build cost from storage if
        /// <see cref="CheckPlacement"/> allows it. Returns false, changing nothing, otherwise.
        /// </summary>
        public bool TryPlace(BuildingDefinition definition, GridCell origin)
        {
            GridArea area = GetFootprintArea(definition, origin);
            if (CheckCells(_grid, definition, area) != PlacementResult.Allowed)
            {
                return false;
            }

            // All or nothing: when storage is short, nothing is taken and nothing is placed.
            if (!_storage.TryRemove(definition.BuildCost))
            {
                return false;
            }

            AddBuilding(new PlacedBuilding(definition, area));
            return true;
        }

        /// <summary>
        /// Finds the building covering the cell. Returns false when the cell is free or lies
        /// outside the grid.
        /// </summary>
        public bool TryGetBuildingAt(GridCell cell, out PlacedBuilding building)
        {
            return _grid.TryGetBuildingAt(cell, out building);
        }

        /// <summary>
        /// Takes the building off the grid and frees its cells. Nothing is given back to
        /// storage (decided 2026-12-01). Removing a building that is not standing here is a
        /// programming error.
        /// </summary>
        public void Remove(PlacedBuilding building)
        {
            if (building == null)
            {
                throw new ArgumentNullException(nameof(building));
            }

            int index = _placedBuildingList.IndexOf(building);
            if (index < 0)
            {
                throw new ArgumentException("The building is not standing on this grid.", nameof(building));
            }

            RemoveBuildingAt(index);
        }

        /// <summary>Copies the buildings standing now, for a saved game.</summary>
        public BuildingRegistryState CaptureState()
        {
            List<PlacedBuildingState> placedBuildingStateList =
                new List<PlacedBuildingState>(_placedBuildingList.Count);
            for (int i = 0; i < _placedBuildingList.Count; i++)
            {
                PlacedBuilding building = _placedBuildingList[i];
                placedBuildingStateList.Add(new PlacedBuildingState(building.Definition, building.Area.Origin));
            }

            return new BuildingRegistryState(placedBuildingStateList);
        }

        /// <summary>
        /// Replaces every building with the ones in a saved state. Checks the whole state
        /// first and changes nothing if it is invalid: an empty entry, a building outside the
        /// grid, on an obstacle or on the same cell as another, or a mining drill off its
        /// deposit. Build costs are not taken again; they were
        /// paid before the game was saved. Item capacity bonuses follow the buildings: the old
        /// buildings take theirs away and the restored ones add theirs.
        /// </summary>
        public void Restore(BuildingRegistryState state)
        {
            if (state == null)
            {
                throw new ArgumentNullException(nameof(state));
            }

            List<PlacedBuilding> restoredBuildingList = CreateCheckedBuildings(state);
            RemoveAllBuildings();
            for (int i = 0; i < restoredBuildingList.Count; i++)
            {
                AddBuilding(restoredBuildingList[i]);
            }
        }

        private static GridArea GetFootprintArea(BuildingDefinition definition, GridCell origin)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            return new GridArea(origin, definition.FootprintColumns, definition.FootprintRows);
        }

        // The cell rules, in one place for placing and restoring: inside the grid, no
        // obstacle, no other building, and for a mining drill every cell on its deposit.
        private static PlacementResult CheckCells(BuildGrid grid, BuildingDefinition definition, GridArea area)
        {
            PlacementResult gridResult = grid.CheckPlacement(area);
            if (gridResult != PlacementResult.Allowed)
            {
                return gridResult;
            }

            DepositDefinition requiredDeposit = definition.RequiredDeposit;
            if (requiredDeposit != null && !grid.Ground.IsCoveredByDeposit(area, requiredDeposit))
            {
                return PlacementResult.NotOnRequiredDeposit;
            }

            return PlacementResult.Allowed;
        }

        // Placing the saved buildings on an empty grid over the same ground finds every
        // problem the real grid would find, without touching the real grid.
        private List<PlacedBuilding> CreateCheckedBuildings(BuildingRegistryState state)
        {
            BuildGrid checkGrid = new BuildGrid(_grid.Ground);
            List<PlacedBuilding> checkedBuildingList = new List<PlacedBuilding>(state.PlacedBuildings.Count);
            for (int i = 0; i < state.PlacedBuildings.Count; i++)
            {
                PlacedBuildingState entry = state.PlacedBuildings[i];
                if (entry.Definition == null)
                {
                    throw new ArgumentException($"Saved building {i + 1} has no definition.", nameof(state));
                }

                PlacedBuilding building = new PlacedBuilding(
                    entry.Definition,
                    GetFootprintArea(entry.Definition, entry.Origin));
                PlacementResult result = CheckCells(checkGrid, entry.Definition, building.Area);
                if (result != PlacementResult.Allowed)
                {
                    throw new ArgumentException(
                        $"Saved building {i + 1} ('{entry.Definition.name}', {building.Area}) " +
                        $"cannot stand there: {result}.",
                        nameof(state));
                }

                checkGrid.Occupy(building);
                checkedBuildingList.Add(building);
            }

            return checkedBuildingList;
        }

        // Every placement, removal and restore passes through these two methods, so the item
        // capacity bonus in storage and the totals of the power balance always match the
        // buildings standing. Bonus and totals are changed first: if one throws, the grid and
        // the list are still unchanged.
        private void AddBuilding(PlacedBuilding building)
        {
            _storage.AddItemCapacityBonus(building.Definition.ItemCapacityBonus);
            _power.AddBuilding(building.Definition);
            _grid.Occupy(building);
            _placedBuildingList.Add(building);
            OnBuildingPlaced?.Invoke(building);
        }

        private void RemoveAllBuildings()
        {
            for (int i = _placedBuildingList.Count - 1; i >= 0; i--)
            {
                RemoveBuildingAt(i);
            }
        }

        private void RemoveBuildingAt(int index)
        {
            PlacedBuilding building = _placedBuildingList[index];
            _storage.RemoveItemCapacityBonus(building.Definition.ItemCapacityBonus);
            _power.RemoveBuilding(building.Definition);
            _grid.Vacate(building);
            _placedBuildingList.RemoveAt(index);
            OnBuildingRemoved?.Invoke(building);
        }
    }
}
