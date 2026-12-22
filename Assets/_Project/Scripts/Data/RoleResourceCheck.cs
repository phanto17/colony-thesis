using System.Collections.Generic;

namespace Colony.Data
{
    /// <summary>
    /// The checks for a resource that settings pick for a role: the energy resource, the food
    /// resource, the water resource. It must be set, be in the game database and have the
    /// category of its role.
    /// </summary>
    internal static class RoleResourceCheck
    {
        /// <summary>Adds one sentence to the problem list for each problem with the resource.</summary>
        /// <param name="ownerLabel">Names the settings in the sentences, e.g. "Energy settings 'EnergySettings'".</param>
        /// <param name="role">What the resource is used as, e.g. "energy".</param>
        public static void ReportProblems(
            string ownerLabel,
            string role,
            ResourceDefinition resource,
            ResourceCategory requiredCategory,
            IReadOnlyList<ResourceDefinition> knownResourceList,
            List<string> problemList)
        {
            if (resource == null)
            {
                problemList.Add($"{ownerLabel}: no {role} resource is set.");
                return;
            }

            if (!DefinitionListCheck.Contains(knownResourceList, resource))
            {
                problemList.Add($"{ownerLabel}: the {role} resource '{resource.name}' is not in the game database.");
            }

            if (resource.Category != requiredCategory)
            {
                problemList.Add(
                    $"{ownerLabel}: the {role} resource '{resource.name}' has the category " +
                    $"{resource.Category}; it must be {requiredCategory}.");
            }
        }
    }
}
