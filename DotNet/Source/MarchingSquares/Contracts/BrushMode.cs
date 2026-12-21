namespace reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Value transition curve applied when stamping a brush into a scalar field.
    /// </summary>
    public enum BrushMode
    {
        /// <summary>
        /// Writes hard binary occupancy values (0 or 1) inside the brush footprint.
        /// </summary>
        BinaryVoxel = 0,

        /// <summary>
        /// Blends smooth radial or square distance falloff values for organic contoured strokes.
        /// </summary>
        SmoothFalloff = 1
    }
}
