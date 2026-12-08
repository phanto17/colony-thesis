using UnityEngine;

namespace Colony.Game
{
    /// <summary>
    /// How far from the map centre the camera may look, depending on how far away it is.
    /// A close camera may look anywhere on the build grid. A camera farther away shows more
    /// ground, so its reach shrinks evenly, and at the farthest zoom only the map centre is
    /// left. This keeps the empty space past the mountains out of the picture.
    /// </summary>
    public readonly struct CameraPanRange
    {
        private readonly Vector2 _fullLimitMetres;
        private readonly float _fullPanMaxDistanceMetres;
        private readonly float _maxDistanceMetres;

        /// <param name="fullLimitMetres">
        /// How far from the map centre a close camera may look, along X and Z.
        /// </param>
        /// <param name="fullPanMaxDistanceMetres">
        /// The largest camera distance at which the whole of that reach is allowed.
        /// </param>
        /// <param name="maxDistanceMetres">
        /// The farthest zoom, at which only the map centre is left.
        /// </param>
        public CameraPanRange(Vector2 fullLimitMetres, float fullPanMaxDistanceMetres, float maxDistanceMetres)
        {
            _fullLimitMetres = fullLimitMetres;
            _fullPanMaxDistanceMetres = fullPanMaxDistanceMetres;
            _maxDistanceMetres = maxDistanceMetres;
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
                return Vector2.zero;
            }

            float shrinkingSpanMetres = _maxDistanceMetres - _fullPanMaxDistanceMetres;
            float remainingReachFraction = (_maxDistanceMetres - cameraDistanceMetres) / shrinkingSpanMetres;
            return _fullLimitMetres * remainingReachFraction;
        }
    }
}
