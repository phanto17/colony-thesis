using System;
using System.Collections.Generic;
using Colony.Building;
using Colony.Data;
using Colony.Economy;
using Colony.Population;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>
    /// Turns a colony snapshot into save file text and back. Inside the game a building points
    /// to its definition asset; in the file it is named by the definition's id, and the id is
    /// looked up in the game database when the file is read.
    /// </summary>
    public sealed class SaveFileConverter
    {
        private const string RESOURCE_LABEL = "resource";
        private const string BUILDING_LABEL = "building";
        private const string RECIPE_LABEL = "recipe";

        private readonly Dictionary<string, ResourceDefinition> _resourceById;
        private readonly Dictionary<string, BuildingDefinition> _buildingById;
        private readonly Dictionary<string, RecipeDefinition> _recipeById;

        /// <param name="database">
        /// Checked with <see cref="GameDatabase.Validate"/> first: no empty entries, every id unique.
        /// </param>
        public SaveFileConverter(GameDatabase database)
        {
            if (database == null)
            {
                throw new ArgumentNullException(nameof(database));
            }

            _resourceById = CreateLookup(database.Resources, resource => resource.Id, RESOURCE_LABEL);
            _buildingById = CreateLookup(database.Buildings, building => building.Id, BUILDING_LABEL);
            _recipeById = CreateLookup(database.Recipes, recipe => recipe.Id, RECIPE_LABEL);
        }

        public string ToJson(ColonySnapshot snapshot)
        {
            return SaveFileJson.ToJson(ToSaveFile(snapshot));
        }

        /// <exception cref="SaveFileException">
        /// The text is not a save file of this version, a part is missing, or it names a resource,
        /// building or recipe that is not in the game database.
        /// </exception>
        public ColonySnapshot FromJson(string json)
        {
            return ToSnapshot(SaveFileJson.FromJson(json));
        }

        internal SaveFile ToSaveFile(ColonySnapshot snapshot)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            return new SaveFile(
                SaveFile.CURRENT_FORMAT_VERSION,
                snapshot.TickCount,
                ToSavedAmounts(snapshot.Storage.StoredAmounts),
                ToSavedBuildings(snapshot.Buildings.PlacedBuildings),
                new SavedPower(snapshot.Power.IsPowered, snapshot.Power.PendingEnergyPieces),
                new SavedPopulation(snapshot.Population.ColonistCount, snapshot.Population.IsLost));
        }

        /// <summary>
        /// Checks only what the file alone can tell: every part is there and every id is known.
        /// Whether the colony can exist (buildings that overlap, a negative amount) is checked by
        /// each module's Restore.
        /// </summary>
        internal ColonySnapshot ToSnapshot(SaveFile file)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            if (file.TickCount < 0)
            {
                throw new SaveFileException($"The saved tick count is {file.TickCount}; it cannot be negative.");
            }

            RequirePresent(file.StoredAmounts, "the stored amounts");
            RequirePresent(file.Buildings, "the buildings");
            RequirePresent(file.Power, "the power state");
            RequirePresent(file.Population, "the colonists");
            return new ColonySnapshot(
                file.TickCount,
                ToStorageState(file.StoredAmounts),
                ToRegistryState(file.Buildings),
                new PowerSystemState(file.Power.IsPowered, file.Power.PendingEnergyPieces),
                new PopulationState(file.Population.ColonistCount, file.Population.IsLost));
        }

        private static Dictionary<string, T> CreateLookup<T>(
            IReadOnlyList<T> definitionList,
            Func<T, string> getId,
            string label)
            where T : ScriptableObject
        {
            Dictionary<string, T> definitionById = new Dictionary<string, T>(definitionList.Count);
            for (int i = 0; i < definitionList.Count; i++)
            {
                T definition = definitionList[i];
                string id = definition == null ? null : getId(definition);
                if (string.IsNullOrEmpty(id) || definitionById.ContainsKey(id))
                {
                    throw new ArgumentException(
                        $"The game database's {label} {i + 1} is empty, has no id or repeats an id; " +
                        $"check the database with {nameof(GameDatabase.Validate)}.",
                        "database");
                }

                definitionById.Add(id, definition);
            }

            return definitionById;
        }

        private static SavedResourceAmount[] ToSavedAmounts(IReadOnlyList<ResourceAmount> amountList)
        {
            SavedResourceAmount[] savedAmountArray = new SavedResourceAmount[amountList.Count];
            for (int i = 0; i < amountList.Count; i++)
            {
                ResourceAmount amount = amountList[i];
                RequireDefinition(amount.Resource, $"stored amount {i + 1}");
                savedAmountArray[i] = new SavedResourceAmount(amount.Resource.Id, amount.Amount);
            }

            return savedAmountArray;
        }

        private static SavedBuilding[] ToSavedBuildings(IReadOnlyList<PlacedBuildingState> buildingList)
        {
            SavedBuilding[] savedBuildingArray = new SavedBuilding[buildingList.Count];
            for (int i = 0; i < buildingList.Count; i++)
            {
                PlacedBuildingState building = buildingList[i];
                RequireDefinition(building.Definition, $"building {i + 1}");
                SavedProductionQueue savedQueue = building.ProductionQueue == null
                    ? null
                    : ToSavedQueue(building.ProductionQueue, $"building {i + 1}");
                SavedMiningCycle savedCycle = building.MiningCycle == null
                    ? null
                    : new SavedMiningCycle(building.MiningCycle.TicksDone, building.MiningCycle.TicksNeeded);
                savedBuildingArray[i] = new SavedBuilding(
                    building.Definition.Id,
                    building.Origin.Column,
                    building.Origin.Row,
                    building.Level,
                    savedQueue,
                    savedCycle);
            }

            return savedBuildingArray;
        }

        private static SavedProductionQueue ToSavedQueue(ProductionQueueState queue, string buildingDescription)
        {
            SavedProductionOrder[] savedOrderArray = new SavedProductionOrder[queue.Orders.Count];
            for (int i = 0; i < queue.Orders.Count; i++)
            {
                ProductionOrderState order = queue.Orders[i];
                RequireDefinition(order.Recipe, $"{buildingDescription}, order {i + 1}");
                savedOrderArray[i] = new SavedProductionOrder(order.Recipe.Id, order.ItemsLeftToStart);
            }

            SavedProductionSlot[] savedSlotArray = new SavedProductionSlot[queue.Slots.Count];
            for (int i = 0; i < queue.Slots.Count; i++)
            {
                ProductionSlotState slot = queue.Slots[i];
                savedSlotArray[i] = new SavedProductionSlot(slot.Recipe?.Id, slot.TicksDone, slot.TicksNeeded);
            }

            return new SavedProductionQueue(savedOrderArray, savedSlotArray);
        }

        // A snapshot comes from the game's own modules, so a missing definition is a bug, not
        // a damaged file.
        private static void RequireDefinition(ScriptableObject definition, string description)
        {
            if (definition == null)
            {
                throw new ArgumentException($"The colony snapshot's {description} has no definition.", "snapshot");
            }
        }

        private static void RequirePresent(object part, string description)
        {
            if (part == null)
            {
                throw new SaveFileException($"The save file is missing {description}.");
            }
        }

        private static T FindDefinition<T>(Dictionary<string, T> definitionById, string id, string label, string place)
        {
            if (id != null && definitionById.TryGetValue(id, out T definition))
            {
                return definition;
            }

            throw new SaveFileException($"{place}: unknown {label} '{id}'.");
        }

        private GlobalStorageState ToStorageState(IReadOnlyList<SavedResourceAmount> savedAmountList)
        {
            ResourceAmount[] amountArray = new ResourceAmount[savedAmountList.Count];
            for (int i = 0; i < savedAmountList.Count; i++)
            {
                SavedResourceAmount savedAmount = savedAmountList[i];
                RequirePresent(savedAmount, $"stored amount {i + 1}");
                ResourceDefinition resource = FindDefinition(
                    _resourceById,
                    savedAmount.ResourceId,
                    RESOURCE_LABEL,
                    $"Saved stored amount {i + 1}");
                amountArray[i] = new ResourceAmount(resource, savedAmount.Amount);
            }

            return new GlobalStorageState(amountArray);
        }

        private BuildingRegistryState ToRegistryState(IReadOnlyList<SavedBuilding> savedBuildingList)
        {
            PlacedBuildingState[] buildingArray = new PlacedBuildingState[savedBuildingList.Count];
            for (int i = 0; i < savedBuildingList.Count; i++)
            {
                SavedBuilding savedBuilding = savedBuildingList[i];
                RequirePresent(savedBuilding, $"building {i + 1}");
                BuildingDefinition definition = FindDefinition(
                    _buildingById,
                    savedBuilding.BuildingId,
                    BUILDING_LABEL,
                    $"Saved building {i + 1}");
                ProductionQueueState queue = savedBuilding.Production == null
                    ? null
                    : ToQueueState(savedBuilding.Production, $"building {i + 1} ('{definition.Id}')");
                SavedMiningCycle savedCycle = savedBuilding.Mining;
                MiningCycleState cycle = savedCycle == null
                    ? null
                    : new MiningCycleState(savedCycle.TicksDone, savedCycle.TicksNeeded);
                buildingArray[i] = new PlacedBuildingState(
                    definition,
                    new GridCell(savedBuilding.Column, savedBuilding.Row),
                    savedBuilding.Level,
                    queue,
                    cycle);
            }

            return new BuildingRegistryState(buildingArray);
        }

        private ProductionQueueState ToQueueState(SavedProductionQueue savedQueue, string buildingDescription)
        {
            RequirePresent(savedQueue.Orders, $"the orders of {buildingDescription}");
            RequirePresent(savedQueue.Slots, $"the slots of {buildingDescription}");

            ProductionOrderState[] orderArray = new ProductionOrderState[savedQueue.Orders.Count];
            for (int i = 0; i < savedQueue.Orders.Count; i++)
            {
                SavedProductionOrder savedOrder = savedQueue.Orders[i];
                string entryDescription = $"{buildingDescription}, order {i + 1}";
                RequirePresent(savedOrder, entryDescription);
                RecipeDefinition recipe = FindDefinition(
                    _recipeById,
                    savedOrder.RecipeId,
                    RECIPE_LABEL,
                    $"Saved {entryDescription}");
                orderArray[i] = new ProductionOrderState(recipe, savedOrder.ItemsLeftToStart);
            }

            ProductionSlotState[] slotArray = new ProductionSlotState[savedQueue.Slots.Count];
            for (int i = 0; i < savedQueue.Slots.Count; i++)
            {
                SavedProductionSlot savedSlot = savedQueue.Slots[i];
                string entryDescription = $"{buildingDescription}, slot {i + 1}";
                RequirePresent(savedSlot, entryDescription);
                RecipeDefinition recipe = savedSlot.IsIdle
                    ? null
                    : FindDefinition(_recipeById, savedSlot.RecipeId, RECIPE_LABEL, $"Saved {entryDescription}");
                slotArray[i] = new ProductionSlotState(recipe, savedSlot.TicksDone, savedSlot.TicksNeeded);
            }

            return new ProductionQueueState(orderArray, slotArray);
        }
    }
}
