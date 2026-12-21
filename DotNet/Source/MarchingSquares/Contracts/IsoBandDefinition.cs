using System;

namespace reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Threshold and Z-depth definition for one stratum in a multi-band Marching Squares extraction.
    /// </summary>
    public readonly struct IsoBandDefinition
    {
        /// <summary>
        /// Scalar threshold for this contour layer.
        /// </summary>
        public float IsoLevel { get; }

        /// <summary>
        /// World-space Z depth offset preventing z-fighting across stacked bands.
        /// </summary>
        public float PositionZ { get; }

        /// <summary>
        /// Zero-based band index stamped on vertices emitted for this layer.
        /// </summary>
        public int LayerIndex { get; }

        /// <summary>
        /// Creates a validated iso-band definition.
        /// </summary>
        public IsoBandDefinition(float isoLevel, float positionZ, int layerIndex)
        {
            if (float.IsNaN(isoLevel) || float.IsInfinity(isoLevel))
            {
                throw new ArgumentOutOfRangeException(nameof(isoLevel), "IsoLevel must be finite.");
            }

            IsoLevel = isoLevel;
            PositionZ = positionZ;
            LayerIndex = layerIndex;
        }
    }
}
