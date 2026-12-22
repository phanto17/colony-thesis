using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Colony.Data;

namespace Colony.UI
{
    /// <summary>
    /// Turns a building into the text of its button on the picker bar. Kept apart from
    /// <see cref="BuildingPickerView"/> so the wording can be checked by Edit Mode tests
    /// without a scene.
    /// </summary>
    public static class BuildingPickerText
    {
        public const string FREE_COST_TEXT = "free";

        private const string BUTTON_FORMAT = "{0}. {1}\n{2}";
        private const string AMOUNT_FORMAT = "{0} {1}";
        private const string COST_SEPARATOR = " \u00b7 ";

        /// <summary>
        /// The two lines of a button: the number key with the building's name, then its build
        /// cost, for example "3. Factory" over "30 Iron · 10 Steel".
        /// </summary>
        /// <param name="keyNumber">The number key that picks the building; 1 for the first.</param>
        public static string FormatButton(int keyNumber, string buildingName, IReadOnlyList<ResourceAmount> buildCostList)
        {
            if (buildingName == null)
            {
                throw new ArgumentNullException(nameof(buildingName));
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                BUTTON_FORMAT,
                keyNumber,
                buildingName,
                FormatCost(buildCostList));
        }

        /// <summary>The build cost on one line, for example "30 Iron · 10 Steel", or "free".</summary>
        public static string FormatCost(IReadOnlyList<ResourceAmount> buildCostList)
        {
            if (buildCostList == null)
            {
                throw new ArgumentNullException(nameof(buildCostList));
            }

            if (buildCostList.Count == 0)
            {
                return FREE_COST_TEXT;
            }

            StringBuilder costText = new StringBuilder();
            for (int i = 0; i < buildCostList.Count; i++)
            {
                if (i > 0)
                {
                    costText.Append(COST_SEPARATOR);
                }

                costText.AppendFormat(
                    CultureInfo.InvariantCulture,
                    AMOUNT_FORMAT,
                    buildCostList[i].Amount,
                    buildCostList[i].Resource.DisplayName);
            }

            return costText.ToString();
        }
    }
}
