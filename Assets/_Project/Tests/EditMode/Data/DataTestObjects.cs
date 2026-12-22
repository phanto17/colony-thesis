using System.Collections.Generic;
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
        private readonly List<Object> _createdObjectList = new List<Object>();

        public ResourceDefinition CreateResource(string id)
        {
            return Track(ResourceDefinition.CreateForTests(id, ResourceCategory.Item));
        }

        public DepositDefinition CreateDeposit(string id, ResourceDefinition resource)
        {
            return Track(DepositDefinition.CreateForTests(id, resource));
        }

        public DepositDefinition CreateDeposit(
            string id,
            ResourceDefinition resource,
            int amountPerCycle,
            float cycleSeconds)
        {
            return Track(DepositDefinition.CreateForTests(id, resource, amountPerCycle, cycleSeconds));
        }

        public RecipeDefinition CreateRecipe(
            string id,
            ResourceAmount[] inputArray,
            ResourceAmount[] outputArray,
            float durationSeconds)
        {
            return Track(RecipeDefinition.CreateForTests(id, inputArray, outputArray, durationSeconds));
        }

        public BuildingDefinition CreateBuilding(string id)
        {
            return Track(BuildingDefinition.CreateForTests(id, footprintColumns: 1, footprintRows: 1));
        }

        public GameDatabase CreateDatabase(
            ResourceDefinition[] resourceArray,
            BuildingDefinition[] buildingArray,
            RecipeDefinition[] recipeArray = null,
            DepositDefinition[] depositArray = null)
        {
            return Track(GameDatabase.CreateForTests(resourceArray, buildingArray, recipeArray, depositArray));
        }

        public BuildGridSettings CreateGridSettings(int columnCount, int rowCount)
        {
            return Track(BuildGridSettings.CreateForTests(columnCount, rowCount));
        }

        public MapLayout CreateMapLayout(RectInt[] obstacleAreaArray, DepositPlacement[] depositPlacementArray)
        {
            return Track(MapLayout.CreateForTests(obstacleAreaArray, depositPlacementArray));
        }

        public void DestroyAll()
        {
            for (int i = 0; i < _createdObjectList.Count; i++)
            {
                Object.DestroyImmediate(_createdObjectList[i]);
            }

            _createdObjectList.Clear();
        }

        private T Track<T>(T createdObject) where T : Object
        {
            _createdObjectList.Add(createdObject);
            return createdObject;
        }
    }
}
