using System.Runtime.InteropServices;

namespace reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Compact 2D Marching Squares mesh vertex carrying world position, normalized UV coordinates, layer, and facet ID.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct MarchingSquaresVertex2D
    {
        /// <summary>
        /// World-space X coordinate.
        /// </summary>
        public float PositionX { get; }

        /// <summary>
        /// World-space Y coordinate.
        /// </summary>
        public float PositionY { get; }

        /// <summary>
        /// World-space Z coordinate.
        /// </summary>
        public float PositionZ { get; }

        /// <summary>
        /// Normalized horizontal field coordinate in [0, 1].
        /// </summary>
        public float NormalizedU { get; }

        /// <summary>
        /// Normalized vertical field coordinate in [0, 1].
        /// </summary>
        public float NormalizedV { get; }

        /// <summary>
        /// Layer or iso-band index associated with this vertex.
        /// </summary>
        public int LayerIndex { get; }

        /// <summary>
        /// Deterministic triangle facet identifier (nonzero only when extracted in flat-per-triangle mode).
        /// </summary>
        public int TriangleFacetId { get; }

        /// <summary>
        /// Initializes a mesh vertex value.
        /// </summary>
        public MarchingSquaresVertex2D(
            float positionX,
            float positionY,
            float positionZ,
            float normalizedU,
            float normalizedV,
            int layerIndex,
            int triangleFacetId)
        {
            PositionX = positionX;
            PositionY = positionY;
            PositionZ = positionZ;
            NormalizedU = normalizedU;
            NormalizedV = normalizedV;
            LayerIndex = layerIndex;
            TriangleFacetId = triangleFacetId;
        }
    }
}
