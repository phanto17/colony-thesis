using System;
using Colony.Data;
using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// How far from the map centre the camera may look, depending on how far away it is.
    /// A close camera may look anywhere on the build grid. A camera farther away shows more
    /// ground, so its reach shrinks evenly, down to a small area around the map centre at
    /// the farthest zoom. This keeps the empty space past the mountains out of the picture.
    /// </summary>
    public readonly struct CameraPanRange
    {
        private const float HALF = 0.5f;

        private readonly Vector2 _fullLimitMetres;
        private readonly Vector2 _limitAtMaxDistanceMetres;
        private readonly float _fullPanMaxDistanceMetres;
        private readonly float _maxDistanceMetres;

        /// <param name="fullLimitMetres">
        /// How far from the map centre a close camera may look, along X and Z.
        /// </param>
        /// <param name="fullPanMaxDistanceMetres">
        /// The largest camera distance at which the whole of that reach is allowed.
        /// </param>
        /// <param name="maxDistanceMetres">The farthest zoom.</param>
        /// <param name="panLimitAtMaxDistanceMetres">
        /// How far from the map centre the camera may still look at the farthest zoom, along
        /// both X and Z. Never more than the full reach along that axis.
        /// </param>
        public CameraPanRange(
            Vector2 fullLimitMetres,
            float fullPanMaxDistanceMetres,
            float maxDistanceMetres,
            float panLimitAtMaxDistanceMetres)
        {
            // Written so that not-a-number fails too: every comparison with NaN is false.
            bool areLimitsValid = fullLimitMetres.x >= 0f && fullLimitMetres.y >= 0f && panLimitAtMaxDistanceMetres >= 0f;
            if (!areLimitsValid)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(fullLimitMetres),
                    fullLimitMetres,
                    $"A pan limit cannot be negative; the limit at the farthest zoom is {panLimitAtMaxDistanceMetres} m.");
            }

            bool areDistancesValid = fullPanMaxDistanceMetres >= 0f && fullPanMaxDistanceMetres <= maxDistanceMetres;
            if (!areDistancesValid)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(fullPanMaxDistanceMetres),
                    fullPanMaxDistanceMetres,
                    $"The full reach must end at a distance from 0 to the farthest zoom ({maxDistanceMetres} m).");
            }

            _fullLimitMetres = fullLimitMetres;
            _limitAtMaxDistanceMetres = new Vector2(
                Mathf.Min(fullLimitMetres.x, panLimitAtMaxDistanceMetres),
                Mathf.Min(fullLimitMetres.y, panLimitAtMaxDistanceMetres));
            _fullPanMaxDistanceMetres = fullPanMaxDistanceMetres;
            _maxDistanceMetres = maxDistanceMetres;
        }

        /// <summary>
        /// The reach of a close camera on a grid of this size: half the grid along X and Z,
        /// so the looked-at point can go to the grid's edge and no further.
        /// </summary>
        public static Vector2 GetFullLimitMetres(BuildGridSettings gridSettings)
        {
            if (gridSettings == null)
            {
                throw new ArgumentNullException(nameof(gridSettings));
            }

            float halfCellSizeMetres = gridSettings.CellSizeMetres * HALF;
            return new Vector2(
                gridSettings.ColumnCount * halfCellSizeMetres,
                gridSettings.RowCount * halfCellSizeMetres);
        }

        /// <returns>
        /// How far from the map centre the looked-at point may be, along X and Z, when the
        /// camera is this far from it.
        /// </returns>
        public Vector2 GetLimitMetres(float cameraDistanceMetres)
        {
            if (cameraDistanceMetres <= _fullPanMaxDistanceMetres)
            {
                return _fullLimitMetres;
            }

            if (cameraDistanceMetres >= _maxDistanceMetres)
            {
                return _limitAtMaxDistanceMetres;
            }

            float shrinkingSpanMetres = _maxDistanceMetres - _fullPanMaxDistanceMetres;
            float remainingReachFraction = (_maxDistanceMetres - cameraDistanceMetres) / shrinkingSpanMetres;
            return Vector2.Lerp(_limitAtMaxDistanceMetres, _fullLimitMetres, remainingReachFraction);
        }
    }
}
