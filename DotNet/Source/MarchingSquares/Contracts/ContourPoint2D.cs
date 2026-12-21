using System.Runtime.InteropServices;

namespace reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Two-dimensional point along an extracted iso-contour polyline.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public readonly struct ContourPoint2D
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
        /// Initializes a 2D contour point.
        /// </summary>
        public ContourPoint2D(float positionX, float positionY)
        {
            PositionX = positionX;
            PositionY = positionY;
        }
    }
}
