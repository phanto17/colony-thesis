using System.Collections.Generic;

namespace Colony.Data
{
    /// <summary>
    /// The checks every list of resource amounts in the data must pass, for example a build
    /// cost or the starting stock. Kept in one place so each list is checked the same way.
    /// </summary>
    internal static class ResourceAmountListCheck
    {
        /// <summary>
        /// Adds one sentence to the problem list for each entry that has no resource, uses a
        /// resource missing from the game database, repeats a resource or has too small an amount.
        /// </summary>
        /// <param name="listLabel">Names the list in the sentences, e.g. "Building 'Silo': build cost".</param>
        public static void ReportProblems(
            string listLabel,
            IReadOnlyList<ResourceAmount> amountList,
            HashSet<ResourceDefinition> knownResourceSet,
            List<string> problemList)
        {
            HashSet<ResourceDefinition> listedResourceSet = new HashSet<ResourceDefinition>();
            for (int i = 0; i < amountList.Count; i++)
            {
                ResourceAmount entry = amountList[i];
                string entryLabel = $"{listLabel} entry {i + 1}";

                if (entry.Resource == null)
                {
                    problemList.Add($"{entryLabel} has no resource.");
                }
                else if (!knownResourceSet.Contains(entry.Resource))
                {
                    problemList.Add($"{entryLabel} uses '{entry.Resource.name}', which is not in the game database.");
                }
                else if (!listedResourceSet.Add(entry.Resource))
                {
                    problemList.Add($"{entryLabel} lists '{entry.Resource.name}' a second time.");
                }

                if (entry.Amount < ResourceAmount.MIN_AMOUNT)
                {
                    problemList.Add(
                        $"{entryLabel} has the amount {entry.Amount}; it must be at least " +
                        $"{ResourceAmount.MIN_AMOUNT}.");
                }
            }
        }
    }
}
