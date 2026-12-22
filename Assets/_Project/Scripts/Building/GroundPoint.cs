namespace Colony.Building
{
    /// <summary>
    /// A position on the build level, in metres from the centre of the building grid.
    /// It has no height: every building stands at the same level.
    /// </summary>
    public readonly struct GroundPoint
    {
        public GroundPoint(float xMetres, float zMetres)
        {
            XMetres = xMetres;
            ZMetres = zMetres;
        }

        /// <summary>Metres along the X axis (the direction of grid columns).</summary>
        public float XMetres { get; }

        /// <summary>Metres along the Z axis (the direction of grid rows).</summary>
        public float ZMetres { get; }
    }
}
