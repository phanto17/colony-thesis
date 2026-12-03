using System;
using UnityEngine;

namespace Colony.Data
{
    /// <summary>
    /// One deposit on the map: which kind of deposit it is and the rectangle of grid cells it
    /// covers, for example an iron deposit on 3 × 3 cells.
    /// </summary>
    /// <remarks>
    /// Not a readonly struct: Unity can only save and load fields it is allowed to write.
    /// The fields are private, so code outside can still only read the values.
    /// </remarks>
    [Serializable]
    public struct DepositPlacement
    {
        [SerializeField] private DepositDefinition _deposit;
        [SerializeField] private RectInt _cells;

        public DepositPlacement(DepositDefinition deposit, RectInt cells)
        {
            _deposit = deposit;
            _cells = cells;
        }

        public DepositDefinition Deposit => _deposit;

        /// <summary>
        /// The covered cells: x is the first column, y the first row, then the width in
        /// columns and the height in rows.
        /// </summary>
        public RectInt Cells => _cells;
    }
}
