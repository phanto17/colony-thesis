using System;
using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// The list of every resource, deposit, recipe and building in the game, and the check
    /// that this data is complete and consistent before the game starts.
    /// </summary>
    [CreateAssetMenu(fileName = "GameDatabase", menuName = "Colony/Game Database")]
    public sealed class GameDatabase : ScriptableObject
    {
        private const string RESOURCE_LABEL = "Resource";
        private const string DEPOSIT_LABEL = "Deposit";
        private const string RECIPE_LABEL = "Recipe";
        private const string BUILDING_LABEL = "Building";

        [SerializeField] private ResourceDefinition[] _resourceArray = Array.Empty<ResourceDefinition>();
        [SerializeField] private DepositDefinition[] _depositArray = Array.Empty<DepositDefinition>();
        [SerializeField] private RecipeDefinition[] _recipeArray = Array.Empty<RecipeDefinition>();
        [SerializeField] private BuildingDefinition[] _buildingArray = Array.Empty<BuildingDefinition>();

        public IReadOnlyList<ResourceDefinition> Resources => _resourceArray;

        /// <summary>Every type of deposit that can appear on the map.</summary>
        public IReadOnlyList<DepositDefinition> Deposits => _depositArray;

        /// <summary>Every item the factory can make.</summary>
        public IReadOnlyList<RecipeDefinition> Recipes => _recipeArray;

        /// <summary>Every building the player can place, in the order the keys pick them.</summary>
        public IReadOnlyList<BuildingDefinition> Buildings => _buildingArray;

        /// <summary>
        /// Checks the data and describes every problem found, one sentence each. An empty
        /// list means the data is valid. Changes nothing.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> problemList = new List<string>();
            HashSet<ResourceDefinition> knownResourceSet = new HashSet<ResourceDefinition>(_resourceArray);
            ValidateResources(problemList);
            ValidateDeposits(knownResourceSet, problemList);
            ValidateRecipes(knownResourceSet, problemList);
            ValidateBuildings(knownResourceSet, problemList);
            return problemList;
        }

        internal static GameDatabase CreateForTests(
            ResourceDefinition[] resourceArray,
            BuildingDefinition[] buildingArray,
            RecipeDefinition[] recipeArray = null,
            DepositDefinition[] depositArray = null)
        {
            GameDatabase database = CreateInstance<GameDatabase>();
            database._resourceArray = resourceArray;
            database._buildingArray = buildingArray;
            database._recipeArray = recipeArray ?? Array.Empty<RecipeDefinition>();
            database._depositArray = depositArray ?? Array.Empty<DepositDefinition>();
            return database;
        }

        private static void ValidateIdentity(
            string label,
            string assetName,
            string id,
            string displayName,
            HashSet<string> seenIdSet,
            List<string> problemList)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                problemList.Add($"{label} '{assetName}': the id is empty.");
            }
            else if (!seenIdSet.Add(id))
            {
                problemList.Add($"{label} '{assetName}': the id '{id}' is used more than once.");
            }

            if (string.IsNullOrWhiteSpace(displayName))
            {
                problemList.Add($"{label} '{assetName}': the display name is empty.");
            }
        }

        private static void ValidateFootprint(BuildingDefinition building, List<string> problemList)
        {
            if (building.FootprintColumns < BuildingDefinition.MIN_FOOTPRINT_CELLS
                || building.FootprintRows < BuildingDefinition.MIN_FOOTPRINT_CELLS)
            {
                problemList.Add(
                    $"{BUILDING_LABEL} '{building.name}': the footprint is " +
                    $"{building.FootprintColumns} x {building.FootprintRows} cells; each side must " +
                    $"be at least {BuildingDefinition.MIN_FOOTPRINT_CELLS}.");
            }
        }

        private static void ValidateDepositResource(
            DepositDefinition deposit,
            HashSet<ResourceDefinition> knownResourceSet,
            List<string> problemList)
        {
            if (deposit.Resource == null)
            {
                problemList.Add($"{DEPOSIT_LABEL} '{deposit.name}': it has no resource.");
            }
            else if (!knownResourceSet.Contains(deposit.Resource))
            {
                problemList.Add(
                    $"{DEPOSIT_LABEL} '{deposit.name}': it gives '{deposit.Resource.name}', " +
                    "which is not in the game database.");
            }
        }

        private static void ValidateRecipeContent(
            RecipeDefinition recipe,
            HashSet<ResourceDefinition> knownResourceSet,
            List<string> problemList)
        {
            string recipeLabel = $"{RECIPE_LABEL} '{recipe.name}'";

            bool isDurationValid = float.IsFinite(recipe.DurationSeconds) && recipe.DurationSeconds > 0f;
            if (!isDurationValid)
            {
                problemList.Add(
                    $"{recipeLabel}: the duration is {recipe.DurationSeconds} seconds; it must be " +
                    "a number above 0.");
            }

            ReportEmptyList(recipeLabel, "inputs", recipe.Inputs.Count, problemList);
            ReportEmptyList(recipeLabel, "outputs", recipe.Outputs.Count, problemList);
            ResourceAmountListCheck.ReportProblems(
                $"{recipeLabel}: inputs", recipe.Inputs, knownResourceSet, problemList);
            ResourceAmountListCheck.ReportProblems(
                $"{recipeLabel}: outputs", recipe.Outputs, knownResourceSet, problemList);
        }

        private static void ReportEmptyList(
            string ownerLabel,
            string listName,
            int entryCount,
            List<string> problemList)
        {
            if (entryCount == 0)
            {
                problemList.Add($"{ownerLabel}: there are no {listName}; at least one is needed.");
            }
        }

        private static string DescribeEmptySlot(string label, int index)
        {
            return $"{label} list: entry {index + 1} is empty.";
        }

        private void ValidateResources(List<string> problemList)
        {
            HashSet<string> seenIdSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _resourceArray.Length; i++)
            {
                ResourceDefinition resource = _resourceArray[i];
                if (resource == null)
                {
                    problemList.Add(DescribeEmptySlot(RESOURCE_LABEL, i));
                    continue;
                }

                ValidateIdentity(
                    RESOURCE_LABEL, resource.name, resource.Id, resource.DisplayName, seenIdSet, problemList);
            }
        }

        private void ValidateDeposits(HashSet<ResourceDefinition> knownResourceSet, List<string> problemList)
        {
            HashSet<string> seenIdSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _depositArray.Length; i++)
            {
                DepositDefinition deposit = _depositArray[i];
                if (deposit == null)
                {
                    problemList.Add(DescribeEmptySlot(DEPOSIT_LABEL, i));
                    continue;
                }

                ValidateIdentity(
                    DEPOSIT_LABEL, deposit.name, deposit.Id, deposit.DisplayName, seenIdSet, problemList);
                ValidateDepositResource(deposit, knownResourceSet, problemList);
            }
        }

        private void ValidateRecipes(HashSet<ResourceDefinition> knownResourceSet, List<string> problemList)
        {
            HashSet<string> seenIdSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _recipeArray.Length; i++)
            {
                RecipeDefinition recipe = _recipeArray[i];
                if (recipe == null)
                {
                    problemList.Add(DescribeEmptySlot(RECIPE_LABEL, i));
                    continue;
                }

                ValidateIdentity(
                    RECIPE_LABEL, recipe.name, recipe.Id, recipe.DisplayName, seenIdSet, problemList);
                ValidateRecipeContent(recipe, knownResourceSet, problemList);
            }
        }

        private void ValidateBuildings(HashSet<ResourceDefinition> knownResourceSet, List<string> problemList)
        {
            HashSet<string> seenIdSet = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < _buildingArray.Length; i++)
            {
                BuildingDefinition building = _buildingArray[i];
                if (building == null)
                {
                    problemList.Add(DescribeEmptySlot(BUILDING_LABEL, i));
                    continue;
                }

                ValidateIdentity(
                    BUILDING_LABEL, building.name, building.Id, building.DisplayName, seenIdSet, problemList);
                ValidateFootprint(building, problemList);
                ResourceAmountListCheck.ReportProblems(
                    $"{BUILDING_LABEL} '{building.name}': build cost",
                    building.BuildCost,
                    knownResourceSet,
                    problemList);
            }
        }
    }
}
