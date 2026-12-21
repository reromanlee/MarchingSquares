namespace Reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Read-only two-dimensional scalar field sampled at integer grid vertices.
    /// </summary>
    public interface IScalarField2D
    {
        /// <summary>
        /// Number of scalar sample columns along the X axis. Must be at least 2.
        /// </summary>
        int SampleWidth { get; }

        /// <summary>
        /// Number of scalar sample rows along the Y axis. Must be at least 2.
        /// </summary>
        int SampleHeight { get; }

        /// <summary>
        /// Number of Marching Squares cells along the X axis (<see cref="SampleWidth"/> - 1).
        /// </summary>
        int CellWidth { get; }

        /// <summary>
        /// Number of Marching Squares cells along the Y axis (<see cref="SampleHeight"/> - 1).
        /// </summary>
        int CellHeight { get; }

        /// <summary>
        /// Returns the scalar sample value at vertex (<paramref name="sampleX"/>, <paramref name="sampleY"/>).
        /// </summary>
        /// <param name="sampleX">Zero-based horizontal sample coordinate.</param>
        /// <param name="sampleY">Zero-based vertical sample coordinate.</param>
        /// <returns>Scalar density value at the specified sample point.</returns>
        float GetValue(int sampleX, int sampleY);
    }
}
