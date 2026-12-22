using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Colony.Data;
using Colony.Economy;

namespace Colony.UI
{
    /// <summary>
    /// Turns what the factory panel shows into text. Kept apart from <see cref="FactoryPanelView"/>
    /// so the wording can be checked by Edit Mode tests without a scene.
    /// </summary>
    public static class FactoryPanelText
    {
        public const string PAUSED_TEXT = "No power: production paused";
        public const string WAITING_FOR_MATERIALS_TEXT = "Waiting for materials";
        public const string NO_ORDERS_TEXT = "No orders";

        private const string IDLE_TEXT = "Idle";
        private const int PERCENT = 100;
        private const string TITLE_FORMAT = "{0} · level {1}";
        private const string AMOUNT_FORMAT = "{0} {1}";
        private const string AMOUNT_SEPARATOR = " + ";
        private const string RECIPE_FORMAT = "{0} → {1} · {2:0.#} s";
        private const string WORKING_FORMAT = "{0} {1}%";
        private const string WAITING_FOR_SPACE_FORMAT = "{0}: storage full";
        private const string ORDER_FORMAT = "{0} × {1}";

        /// <summary>The panel's heading, for example "Factory · level 1".</summary>
        public static string FormatTitle(string buildingName, int level)
        {
            if (buildingName == null)
            {
                throw new ArgumentNullException(nameof(buildingName));
            }

            return string.Format(CultureInfo.InvariantCulture, TITLE_FORMAT, buildingName, level);
        }

        /// <summary>What a recipe takes, gives and how long it lasts, for example "2 Iron → 1 Steel · 10 s".</summary>
        public static string FormatRecipe(RecipeDefinition recipe)
        {
            if (recipe == null)
            {
                throw new ArgumentNullException(nameof(recipe));
            }

            return string.Format(
                CultureInfo.InvariantCulture,
                RECIPE_FORMAT,
                FormatAmounts(recipe.Inputs),
                FormatAmounts(recipe.Outputs),
                recipe.DurationSeconds);
        }

        /// <summary>
        /// What one slot is doing: "Idle", "Steel 40%" while it works, or "Steel: storage full"
        /// when the finished item waits for room.
        /// </summary>
        /// <param name="recipeName">The item in the slot; empty for an idle slot, which shows no name.</param>
        public static string FormatSlot(ProductionSlotStatus status, string recipeName, int percentDone)
        {
            if (recipeName == null)
            {
                throw new ArgumentNullException(nameof(recipeName));
            }

            switch (status)
            {
                case ProductionSlotStatus.Idle:
                    return IDLE_TEXT;
                case ProductionSlotStatus.Working:
                    return string.Format(CultureInfo.InvariantCulture, WORKING_FORMAT, recipeName, percentDone);
                case ProductionSlotStatus.WaitingForSpace:
                    return string.Format(CultureInfo.InvariantCulture, WAITING_FOR_SPACE_FORMAT, recipeName);
                default:
                    throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown slot status.");
            }
        }

        /// <summary>Whole percent of an item done, rounded down: 0 to 100. 0 for an idle slot.</summary>
        public static int GetPercentDone(int ticksDone, int ticksNeeded)
        {
            if (ticksNeeded <= 0)
            {
                return 0;
            }

            return (int)((long)ticksDone * PERCENT / ticksNeeded);
        }

        /// <summary>One order in the list, for example "Steel × 3": the items not started yet.</summary>
        public static string FormatOrder(string recipeName, int itemsLeftToStart)
        {
            if (recipeName == null)
            {
                throw new ArgumentNullException(nameof(recipeName));
            }

            return string.Format(CultureInfo.InvariantCulture, ORDER_FORMAT, recipeName, itemsLeftToStart);
        }

        /// <summary>
        /// The warning line: no power first, because it stops everything; then missing
        /// materials. Empty when production runs normally.
        /// </summary>
        public static string FormatWarning(bool isPaused, bool isWaitingForMaterials)
        {
            if (isPaused)
            {
                return PAUSED_TEXT;
            }

            return isWaitingForMaterials ? WAITING_FOR_MATERIALS_TEXT : string.Empty;
        }

        private static string FormatAmounts(IReadOnlyList<ResourceAmount> amountList)
        {
            StringBuilder amountText = new StringBuilder();
            for (int i = 0; i < amountList.Count; i++)
            {
                if (i > 0)
                {
                    amountText.Append(AMOUNT_SEPARATOR);
                }

                amountText.AppendFormat(
                    CultureInfo.InvariantCulture,
                    AMOUNT_FORMAT,
                    amountList[i].Amount,
                    amountList[i].Resource.DisplayName);
            }

            return amountText.ToString();
        }
    }
}
