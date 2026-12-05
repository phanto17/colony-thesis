using System;
using UnityEngine;

namespace Colony.Persistence
{
    /// <summary>The power balance in a save file; see <c>PowerSystemState</c>.</summary>
    [Serializable]
    internal sealed class SavedPower
    {
        [SerializeField] private bool _isPowered;
        [SerializeField] private long _pendingEnergyPieces;

        public SavedPower(bool isPowered, long pendingEnergyPieces)
        {
            _isPowered = isPowered;
            _pendingEnergyPieces = pendingEnergyPieces;
        }

        public bool IsPowered => _isPowered;

        public long PendingEnergyPieces => _pendingEnergyPieces;
    }
}
