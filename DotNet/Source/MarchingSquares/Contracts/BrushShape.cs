namespace reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Brush footprint geometry for stamping values into a scalar field.
    /// </summary>
    public enum BrushShape
    {
        /// <summary>
        /// Euclidean circular footprint around the brush center.
        /// </summary>
        Circle = 0,

        /// <summary>
        /// Axis-aligned square footprint around the brush center.
        /// </summary>
        Square = 1
    }
}
