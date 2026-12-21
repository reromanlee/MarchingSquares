using System;

namespace Reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Immutable extraction parameters controlling iso-threshold, world transform, interpolation, and shading.
    /// </summary>
    public readonly struct MarchingSquaresOptions
    {
        /// <summary>
        /// Default extraction configuration (iso-level 0.5, unit cells, linear interpolation, asymptotic decider).
        /// </summary>
        public static MarchingSquaresOptions Default
        {
            get
            {
                return new MarchingSquaresOptions(
                    isoLevel: 0.5f,
                    cellSize: 1.0f,
                    originX: 0.0f,
                    originY: 0.0f,
                    useLinearInterpolation: true,
                    saddleMode: SaddleDisambiguationMode.AsymptoticDecider,
                    shadingMode: MeshShadingMode.IndexedSharedVertices,
                    positionZ: 0.0f,
                    layerIndex: 0);
            }
        }

        /// <summary>
        /// Scalar threshold separating inside (&gt;= IsoLevel) from outside (&lt; IsoLevel).
        /// </summary>
        public float IsoLevel { get; }

        /// <summary>
        /// World-space width and height of one scalar cell in units. Must be strictly positive.
        /// </summary>
        public float CellSize { get; }

        /// <summary>
        /// World-space X coordinate of scalar sample (0, 0).
        /// </summary>
        public float OriginX { get; }

        /// <summary>
        /// World-space Y coordinate of scalar sample (0, 0).
        /// </summary>
        public float OriginY { get; }

        /// <summary>
        /// When true, interpolates edge crossings linearly by corner scalar weights; when false, uses edge midpoints.
        /// </summary>
        public bool UseLinearInterpolation { get; }

        /// <summary>
        /// Ambiguity resolver for saddle configurations (cases 5 and 10).
        /// </summary>
        public SaddleDisambiguationMode SaddleMode { get; }

        /// <summary>
        /// Vertex topology strategy (shared indexed vertices vs unshared flat-shaded triangles).
        /// </summary>
        public MeshShadingMode ShadingMode { get; }

        /// <summary>
        /// Constant Z coordinate assigned to emitted 2D mesh vertices (useful for layered strata stacking).
        /// </summary>
        public float PositionZ { get; }

        /// <summary>
        /// User-defined integer layer tag stamped onto emitted vertices and polylines.
        /// </summary>
        public int LayerIndex { get; }

        /// <summary>
        /// Creates a validated extraction options structure.
        /// </summary>
        public MarchingSquaresOptions(
            float isoLevel = 0.5f,
            float cellSize = 1.0f,
            float originX = 0.0f,
            float originY = 0.0f,
            bool useLinearInterpolation = true,
            SaddleDisambiguationMode saddleMode = SaddleDisambiguationMode.AsymptoticDecider,
            MeshShadingMode shadingMode = MeshShadingMode.IndexedSharedVertices,
            float positionZ = 0.0f,
            int layerIndex = 0)
        {
            if (float.IsNaN(isoLevel) || float.IsInfinity(isoLevel))
            {
                throw new ArgumentOutOfRangeException(nameof(isoLevel), "IsoLevel must be a finite value.");
            }

            if (float.IsNaN(cellSize) || float.IsInfinity(cellSize) || cellSize <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(cellSize), "CellSize must be finite and greater than zero.");
            }

            IsoLevel = isoLevel;
            CellSize = cellSize;
            OriginX = originX;
            OriginY = originY;
            UseLinearInterpolation = useLinearInterpolation;
            SaddleMode = saddleMode;
            ShadingMode = shadingMode;
            PositionZ = positionZ;
            LayerIndex = layerIndex;
        }

        /// <summary>
        /// Returns a copy of these options with updated iso-level, Z offset, and layer index.
        /// </summary>
        public MarchingSquaresOptions WithLayer(float isoLevel, float positionZ, int layerIndex)
        {
            return new MarchingSquaresOptions(
                isoLevel,
                CellSize,
                OriginX,
                OriginY,
                UseLinearInterpolation,
                SaddleMode,
                ShadingMode,
                positionZ,
                layerIndex);
        }
    }
}
