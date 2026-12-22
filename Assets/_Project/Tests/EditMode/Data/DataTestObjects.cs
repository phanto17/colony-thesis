using Colony.Data;
using UnityEngine;

namespace Colony.Tests.Data
{
    /// <summary>
    /// Creates data objects for one test and destroys them all afterwards, so each test class
    /// does not repeat the same creation and clean-up code.
    /// </summary>
    internal sealed class DataTestObjects
    {
        private readonly TestObjectTracker _tracker = new TestObjectTracker();

        public ResourceDefinition CreateResource(string id)
        {
            return _tracker.Track(ResourceDefinition.CreateForTests(id, ResourceCategory.Item));
        }

        public DepositDefinition CreateDeposit(string id, ResourceDefinition resource)
        {
            return _tracker.Track(DepositDefinition.CreateForTests(id, resource));
        }

        public DepositDefinition CreateDeposit(
            string id,
            ResourceDefinition resource,
            int amountPerCycle,
            float cycleSeconds)
        {
            return _tracker.Track(DepositDefinition.CreateForTests(id, resource, amountPerCycle, cycleSeconds));
        }

        public RecipeDefinition CreateRecipe(
            string id,
            ResourceAmount[] inputArray,
            ResourceAmount[] outputArray,
            float durationSeconds)
        {
            return _tracker.Track(RecipeDefinition.CreateForTests(id, inputArray, outputArray, durationSeconds));
        }

        public BuildingDefinition CreateBuilding(string id)
        {
            return _tracker.Track(BuildingDefinition.CreateForTests(id, footprintColumns: 1, footprintRows: 1));
        }

        public GameDatabase CreateDatabase(
            ResourceDefinition[] resourceArray,
            BuildingDefinition[] buildingArray,
            RecipeDefinition[] recipeArray = null,
            DepositDefinition[] depositArray = null)
        {
            return _tracker.Track(GameDatabase.CreateForTests(resourceArray, buildingArray, recipeArray, depositArray));
        }

        public BuildGridSettings CreateGridSettings(int columnCount, int rowCount)
        {
            return _tracker.Track(BuildGridSettings.CreateForTests(columnCount, rowCount));
        }

        public MapLayout CreateMapLayout(RectInt[] obstacleAreaArray, DepositPlacement[] depositPlacementArray)
        {
            return _tracker.Track(MapLayout.CreateForTests(obstacleAreaArray, depositPlacementArray));
        }

        public void DestroyAll()
        {
            _tracker.DestroyAll();
        }
    }
}
