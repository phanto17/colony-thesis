using System;
using System.Collections.Generic;

namespace Colony.Economy
{
    /// <summary>
    /// One factory's queue in a saved game: its orders, in order, and what each slot is making.
    /// </summary>
    public sealed class ProductionQueueState
    {
        private readonly ProductionOrderState[] _orderArray;
        private readonly ProductionSlotState[] _slotArray;

        /// <param name="orders">Copied, so later changes to the caller's list do not reach the state.</param>
        /// <param name="slots">Copied, like <paramref name="orders"/>.</param>
        public ProductionQueueState(
            IReadOnlyList<ProductionOrderState> orders,
            IReadOnlyList<ProductionSlotState> slots)
        {
            _orderArray = CopyToArray(orders, nameof(orders));
            _slotArray = CopyToArray(slots, nameof(slots));
        }

        public IReadOnlyList<ProductionOrderState> Orders => _orderArray;

        public IReadOnlyList<ProductionSlotState> Slots => _slotArray;

        private static T[] CopyToArray<T>(IReadOnlyList<T> source, string parameterName)
        {
            if (source == null)
            {
                throw new ArgumentNullException(parameterName);
            }

            T[] copyArray = new T[source.Count];
            for (int i = 0; i < source.Count; i++)
            {
                copyArray[i] = source[i];
            }

            return copyArray;
        }
    }
}
