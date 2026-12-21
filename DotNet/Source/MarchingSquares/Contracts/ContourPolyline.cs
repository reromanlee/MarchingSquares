namespace reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Descriptor slice referencing a stitched contour chain or closed loop inside a contour buffer.
    /// </summary>
    public readonly struct ContourPolyline
    {
        /// <summary>
        /// Zero-based start index within the owning contour point array.
        /// </summary>
        public int StartIndex { get; }

        /// <summary>
        /// Number of vertices belonging to this polyline (excludes duplicate closing point for closed loops).
        /// </summary>
        public int PointCount { get; }

        /// <summary>
        /// True when the final point connects back to the first point as a closed contour loop.
        /// </summary>
        public bool IsClosedLoop { get; }

        /// <summary>
        /// Layer index stamped from extraction options.
        /// </summary>
        public int LayerIndex { get; }

        /// <summary>
        /// Initializes a contour polyline descriptor.
        /// </summary>
        public ContourPolyline(int startIndex, int pointCount, bool isClosedLoop, int layerIndex)
        {
            StartIndex = startIndex;
            PointCount = pointCount;
            IsClosedLoop = isClosedLoop;
            LayerIndex = layerIndex;
        }
    }
}
