using Reromanlee.MarchingSquares.Contracts;

namespace Reromanlee.MarchingSquares.Common
{
    /// <summary>
    /// Static 16-case (plus 2 connected saddle configurations) Marching Squares lookup tables.
    /// Point indices: 0=BL, 1=BR, 2=TR, 3=TL, 4=BottomEdge, 5=RightEdge, 6=TopEdge, 7=LeftEdge.
    /// Triangles are wound clockwise in the XY plane for left-handed Unity front-facing (-Z) rendering.
    /// Contour segments are directed with the inside (&gt;= isoLevel) region strictly on the right-hand side.
    /// </summary>
    internal static class MarchingSquaresTables
    {
        /// <summary>
        /// Connected-saddle configuration index for case 5 (BL + TR bridged across center).
        /// </summary>
        public const int Case5Connected = 16;

        /// <summary>
        /// Connected-saddle configuration index for case 10 (BR + TL bridged across center).
        /// </summary>
        public const int Case10Connected = 17;

        /// <summary>
        /// Alternate diagonal triangulation for case 15 used on odd checkerboard cells in flat-shaded mode.
        /// </summary>
        public static readonly int[] Case15AlternateTriangles = { 0, 3, 1, 3, 2, 1 };

        /// <summary>
        /// Flat triangle index triplets (clockwise XY winding) for each of the 18 Marching Squares configurations.
        /// </summary>
        public static readonly int[][] TriangleTable =
        {
            // Case 0: empty
            new int[0],
            // Case 1: BL
            new[] { 0, 7, 4 },
            // Case 2: BR
            new[] { 4, 5, 1 },
            // Case 3: BL + BR
            new[] { 0, 7, 5, 0, 5, 1 },
            // Case 4: TR
            new[] { 6, 2, 5 },
            // Case 5 (separated): BL + TR
            new[] { 0, 7, 4, 6, 2, 5 },
            // Case 6: BR + TR
            new[] { 4, 6, 2, 4, 2, 1 },
            // Case 7: BL + BR + TR
            new[] { 0, 7, 6, 0, 6, 2, 0, 2, 1 },
            // Case 8: TL
            new[] { 7, 3, 6 },
            // Case 9: BL + TL
            new[] { 0, 3, 6, 0, 6, 4 },
            // Case 10 (separated): BR + TL
            new[] { 7, 3, 6, 4, 5, 1 },
            // Case 11: BL + BR + TL
            new[] { 0, 3, 6, 0, 6, 5, 0, 5, 1 },
            // Case 12: TR + TL
            new[] { 7, 3, 2, 7, 2, 5 },
            // Case 13: BL + TR + TL
            new[] { 0, 3, 2, 0, 2, 5, 0, 5, 4 },
            // Case 14: BR + TR + TL
            new[] { 7, 3, 2, 7, 2, 1, 7, 1, 4 },
            // Case 15: ALL
            new[] { 0, 3, 2, 0, 2, 1 },
            // Case 16 (Case 5 connected): BL + TR bridged
            new[] { 0, 7, 6, 0, 6, 2, 0, 2, 5, 0, 5, 4 },
            // Case 17 (Case 10 connected): BR + TL bridged
            new[] { 7, 3, 6, 7, 6, 5, 7, 5, 1, 7, 1, 4 }
        };

        /// <summary>
        /// Directed contour edge pairs (startEdge, endEdge in 4..7) keeping inside (&gt;= isoLevel) on the right.
        /// </summary>
        public static readonly int[][] ContourSegmentTable =
        {
            // Case 0: empty
            new int[0],
            // Case 1: BL
            new[] { 7, 4 },
            // Case 2: BR
            new[] { 4, 5 },
            // Case 3: BL + BR
            new[] { 7, 5 },
            // Case 4: TR
            new[] { 5, 6 },
            // Case 5 (separated): BL + TR
            new[] { 7, 4, 5, 6 },
            // Case 6: BR + TR
            new[] { 4, 6 },
            // Case 7: BL + BR + TR
            new[] { 7, 6 },
            // Case 8: TL
            new[] { 6, 7 },
            // Case 9: BL + TL
            new[] { 6, 4 },
            // Case 10 (separated): BR + TL
            new[] { 6, 7, 4, 5 },
            // Case 11: BL + BR + TL
            new[] { 6, 5 },
            // Case 12: TR + TL
            new[] { 5, 7 },
            // Case 13: BL + TR + TL
            new[] { 5, 4 },
            // Case 14: BR + TR + TL
            new[] { 4, 7 },
            // Case 15: ALL
            new int[0],
            // Case 16 (Case 5 connected): BL + TR bridged
            new[] { 7, 6, 5, 4 },
            // Case 17 (Case 10 connected): BR + TL bridged
            new[] { 6, 5, 4, 7 }
        };

        /// <summary>
        /// Resolves the final configuration index (0..17) accounting for saddle disambiguation on cases 5 and 10.
        /// </summary>
        public static int ResolveConfiguration(
            float bottomLeft,
            float bottomRight,
            float topRight,
            float topLeft,
            float isoLevel,
            SaddleDisambiguationMode saddleMode)
        {
            int configuration = 0;
            if (bottomLeft >= isoLevel)
            {
                configuration |= 1;
            }
            if (bottomRight >= isoLevel)
            {
                configuration |= 2;
            }
            if (topRight >= isoLevel)
            {
                configuration |= 4;
            }
            if (topLeft >= isoLevel)
            {
                configuration |= 8;
            }

            if (configuration == 5)
            {
                if (IsSaddleConnected(bottomLeft, bottomRight, topRight, topLeft, isoLevel, saddleMode))
                {
                    return Case5Connected;
                }
            }
            else if (configuration == 10)
            {
                if (IsSaddleConnected(bottomLeft, bottomRight, topRight, topLeft, isoLevel, saddleMode))
                {
                    return Case10Connected;
                }
            }

            return configuration;
        }

        /// <summary>
        /// Computes normalized edge crossing parameter t in [0, 1] along an edge from valueA to valueB.
        /// </summary>
        public static float ComputeEdgeParameter(float valueA, float valueB, float isoLevel, bool useLinearInterpolation)
        {
            if (!useLinearInterpolation)
            {
                return 0.5f;
            }

            float denominator = valueB - valueA;
            if (denominator > -1e-6f && denominator < 1e-6f)
            {
                return 0.5f;
            }

            float t = (isoLevel - valueA) / denominator;
            if (t < 0.0f)
            {
                return 0.0f;
            }

            if (t > 1.0f)
            {
                return 1.0f;
            }

            return t;
        }

        private static bool IsSaddleConnected(
            float bottomLeft,
            float bottomRight,
            float topRight,
            float topLeft,
            float isoLevel,
            SaddleDisambiguationMode saddleMode)
        {
            if (saddleMode == SaddleDisambiguationMode.ConnectInside)
            {
                return true;
            }

            if (saddleMode == SaddleDisambiguationMode.SeparateInside)
            {
                return false;
            }

            float centerValue = 0.25f * (bottomLeft + bottomRight + topRight + topLeft);
            return centerValue >= isoLevel;
        }
    }
}
