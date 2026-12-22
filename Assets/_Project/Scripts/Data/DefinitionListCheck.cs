using System.Collections.Generic;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// The one place that answers "is this definition on that list". The settings assets ask it
    /// when they check that a resource or deposit they name is in the game database.
    /// </summary>
    internal static class DefinitionListCheck
    {
        public static bool Contains<TDefinition>(IReadOnlyList<TDefinition> definitionList, TDefinition definition)
            where TDefinition : Object
        {
            for (int i = 0; i < definitionList.Count; i++)
            {
                if (definitionList[i] == definition)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
