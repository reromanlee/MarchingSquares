using System;
using reromanlee.MarchingSquares.Common;
using reromanlee.MarchingSquares.Contracts;

namespace reromanlee.MarchingSquares.Extraction
{
    /// <summary>
    /// Zero-allocation 1D iso-contour polyline extractor stitching closed loops and open chains in O(cells) time.
    /// </summary>
    public static class MarchingSquaresContourExtractor
    {
        /// <summary>
        /// Extracts stitched 1D iso-contour polylines across the entire <paramref name="field"/> into <paramref name="buffer"/>.
        /// </summary>
        public static void ExtractContours(
            IScalarField2D field,
            in MarchingSquaresOptions options,
            MarchingSquaresContourBuffer buffer)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            buffer.Clear();
            AppendRegionContours(field, 0, 0, field.CellWidth, field.CellHeight, options, buffer);
        }

        /// <summary>
        /// Extracts stitched 1D iso-contour polylines for a sub-rectangle of cells (such as one chunk).
        /// </summary>
        public static void ExtractRegionContours(
            IScalarField2D field,
            int startCellX,
            int startCellY,
            int regionCellWidth,
            int regionCellHeight,
            in MarchingSquaresOptions options,
            MarchingSquaresContourBuffer buffer)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            ValidateRegion(field, startCellX, startCellY, regionCellWidth, regionCellHeight);
            buffer.Clear();
            AppendRegionContours(field, startCellX, startCellY, regionCellWidth, regionCellHeight, options, buffer);
        }

        /// <summary>
        /// Extracts stitched 1D contour polylines for multiple iso-band levels into a single buffer.
        /// </summary>
        public static void ExtractLayeredContours(
            IScalarField2D field,
            ReadOnlySpan<IsoBandDefinition> bands,
            in MarchingSquaresOptions baseOptions,
            MarchingSquaresContourBuffer buffer)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (buffer == null)
            {
                throw new ArgumentNullException(nameof(buffer));
            }

            buffer.Clear();

            for (int index = 0; index < bands.Length; index++)
            {
                IsoBandDefinition band = bands[index];
                MarchingSquaresOptions layerOptions = baseOptions.WithLayer(band.IsoLevel, band.PositionZ, band.LayerIndex);
                AppendRegionContours(field, 0, 0, field.CellWidth, field.CellHeight, layerOptions, buffer);
            }
        }

        private static void AppendRegionContours(
            IScalarField2D field,
            int startCellX,
            int startCellY,
            int regionCellWidth,
            int regionCellHeight,
            in MarchingSquaresOptions options,
            MarchingSquaresContourBuffer buffer)
        {
            if (regionCellWidth <= 0 || regionCellHeight <= 0)
            {
                return;
            }

            int localSampleWidth = regionCellWidth + 1;
            int localSampleHeight = regionCellHeight + 1;
            int horizontalEdgeCount = regionCellWidth * localSampleHeight;
            int totalEdgeSlots = horizontalEdgeCount + localSampleWidth * regionCellHeight;

            buffer.BeginEdgeGraph(totalEdgeSlots);

            float cellSize = options.CellSize;
            float originX = options.OriginX;
            float originY = options.OriginY;
            float isoLevel = options.IsoLevel;
            bool interpolate = options.UseLinearInterpolation;
            SaddleDisambiguationMode saddleMode = options.SaddleMode;
            float vertexJitter = options.VertexJitter;
            int jitterSeed = options.JitterSeed;

            int fieldSampleWidth = field.SampleWidth;
            int fieldSampleHeight = field.SampleHeight;
            float invFieldWidth = 1.0f / field.CellWidth;
            float invFieldHeight = 1.0f / field.CellHeight;

            for (int localY = 0; localY < regionCellHeight; localY++)
            {
                int cellY = startCellY + localY;

                for (int localX = 0; localX < regionCellWidth; localX++)
                {
                    int cellX = startCellX + localX;
                    float bl = field.GetValue(cellX, cellY);
                    float br = field.GetValue(cellX + 1, cellY);
                    float tr = field.GetValue(cellX + 1, cellY + 1);
                    float tl = field.GetValue(cellX, cellY + 1);

                    int configuration = MarchingSquaresTables.ResolveConfiguration(bl, br, tr, tl, isoLevel, saddleMode);
                    int[] segments = MarchingSquaresTables.ContourSegmentTable[configuration];
                    if (segments.Length == 0)
                    {
                        continue;
                    }

                    MarchingSquaresTables.EvaluateSamplePosition(
                        cellX, cellY, fieldSampleWidth, fieldSampleHeight,
                        originX, originY, cellSize, invFieldWidth, invFieldHeight, vertexJitter, jitterSeed,
                        out float blX, out float blY, out _, out _);
                    MarchingSquaresTables.EvaluateSamplePosition(
                        cellX + 1, cellY, fieldSampleWidth, fieldSampleHeight,
                        originX, originY, cellSize, invFieldWidth, invFieldHeight, vertexJitter, jitterSeed,
                        out float brX, out float brY, out _, out _);
                    MarchingSquaresTables.EvaluateSamplePosition(
                        cellX + 1, cellY + 1, fieldSampleWidth, fieldSampleHeight,
                        originX, originY, cellSize, invFieldWidth, invFieldHeight, vertexJitter, jitterSeed,
                        out float trX, out float trY, out _, out _);
                    MarchingSquaresTables.EvaluateSamplePosition(
                        cellX, cellY + 1, fieldSampleWidth, fieldSampleHeight,
                        originX, originY, cellSize, invFieldWidth, invFieldHeight, vertexJitter, jitterSeed,
                        out float tlX, out float tlY, out _, out _);

                    for (int segmentOffset = 0; segmentOffset < segments.Length; segmentOffset += 2)
                    {
                        int startEdgeCode = segments[segmentOffset];
                        int endEdgeCode = segments[segmentOffset + 1];

                        int startEdgeId = ResolveEdgeId(startEdgeCode, localX, localY, localSampleWidth, regionCellWidth, horizontalEdgeCount);
                        int endEdgeId = ResolveEdgeId(endEdgeCode, localX, localY, localSampleWidth, regionCellWidth, horizontalEdgeCount);

                        ContourPoint2D startPoint = EvaluateEdgePoint(
                            startEdgeCode, blX, blY, brX, brY, trX, trY, tlX, tlY, bl, br, tr, tl, isoLevel, interpolate);
                        ContourPoint2D endPoint = EvaluateEdgePoint(
                            endEdgeCode, blX, blY, brX, brY, trX, trY, tlX, tlY, bl, br, tr, tl, isoLevel, interpolate);

                        buffer.RegisterDirectedSegment(startEdgeId, startPoint, endEdgeId, endPoint);
                    }
                }
            }

            buffer.StitchPolylines(options.LayerIndex);
        }

        private static int ResolveEdgeId(
            int edgeCode,
            int localX,
            int localY,
            int localSampleWidth,
            int regionCellWidth,
            int horizontalEdgeCount)
        {
            switch (edgeCode)
            {
                case 4:
                    return localY * regionCellWidth + localX;
                case 5:
                    return horizontalEdgeCount + localY * localSampleWidth + (localX + 1);
                case 6:
                    return (localY + 1) * regionCellWidth + localX;
                case 7:
                    return horizontalEdgeCount + localY * localSampleWidth + localX;
                default:
                    throw new ArgumentOutOfRangeException(nameof(edgeCode), "Contour edge code must be 4..7.");
            }
        }

        private static ContourPoint2D EvaluateEdgePoint(
            int edgeCode,
            float blX, float blY,
            float brX, float brY,
            float trX, float trY,
            float tlX, float tlY,
            float bl, float br, float tr, float tl,
            float isoLevel,
            bool interpolate)
        {
            switch (edgeCode)
            {
                case 4:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(bl, br, isoLevel, interpolate);
                    return new ContourPoint2D(blX + (brX - blX) * t, blY + (brY - blY) * t);
                }
                case 5:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(br, tr, isoLevel, interpolate);
                    return new ContourPoint2D(brX + (trX - brX) * t, brY + (trY - brY) * t);
                }
                case 6:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(tl, tr, isoLevel, interpolate);
                    return new ContourPoint2D(tlX + (trX - tlX) * t, tlY + (trY - tlY) * t);
                }
                case 7:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(bl, tl, isoLevel, interpolate);
                    return new ContourPoint2D(blX + (tlX - blX) * t, blY + (tlY - blY) * t);
                }
                default:
                    throw new ArgumentOutOfRangeException(nameof(edgeCode), "Contour edge code must be 4..7.");
            }
        }

        private static void ValidateRegion(IScalarField2D field, int startCellX, int startCellY, int regionCellWidth, int regionCellHeight)
        {
            if (startCellX < 0 || startCellY < 0 || regionCellWidth < 0 || regionCellHeight < 0 ||
                startCellX + regionCellWidth > field.CellWidth ||
                startCellY + regionCellHeight > field.CellHeight)
            {
                throw new ArgumentOutOfRangeException(nameof(startCellX), "Requested contour region lies outside scalar field bounds.");
            }
        }
    }
}
