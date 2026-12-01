using System;
using System.Collections.Generic;
using Colony.Data;

namespace Colony.Economy
{
    /// <summary>
    /// What global storage holds at one moment: the data a saved game needs to put it back.
    /// Resources that are not listed hold nothing.
    /// </summary>
    public sealed class GlobalStorageState
    {
        private readonly ResourceAmount[] _storedAmountArray;

        /// <param name="storedAmounts">Copied, so later changes to the caller's list do not reach the state.</param>
        public GlobalStorageState(IReadOnlyList<ResourceAmount> storedAmounts)
        {
            if (storedAmounts == null)
            {
                throw new ArgumentNullException(nameof(storedAmounts));
            }

            _storedAmountArray = new ResourceAmount[storedAmounts.Count];
            for (int i = 0; i < storedAmounts.Count; i++)
            {
                _storedAmountArray[i] = storedAmounts[i];
            }
        }

        public IReadOnlyList<ResourceAmount> StoredAmounts => _storedAmountArray;
    }
}
