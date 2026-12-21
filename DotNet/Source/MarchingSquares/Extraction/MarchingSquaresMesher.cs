using System;
using reromanlee.MarchingSquares.Common;
using reromanlee.MarchingSquares.Contracts;

namespace reromanlee.MarchingSquares.Extraction
{
    /// <summary>
    /// Zero-allocation 2D Marching Squares filled triangle mesh extractor supporting indexed, flat LowPoly, jittered, and layered outputs.
    /// </summary>
    public static class MarchingSquaresMesher
    {
        /// <summary>
        /// Extracts filled 2D triangles across the entire <paramref name="field"/> into <paramref name="buffer"/>.
        /// </summary>
        public static void ExtractMesh(
            IScalarField2D field,
            in MarchingSquaresOptions options,
            MarchingSquaresMeshBuffer buffer)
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
            int facetCounter = 1;
            AppendRegion(field, 0, 0, field.CellWidth, field.CellHeight, options, buffer, ref facetCounter);
        }

        /// <summary>
        /// Extracts filled 2D triangles for a sub-rectangle of cells (such as one chunk) into <paramref name="buffer"/>.
        /// </summary>
        public static void ExtractRegion(
            IScalarField2D field,
            int startCellX,
            int startCellY,
            int regionCellWidth,
            int regionCellHeight,
            in MarchingSquaresOptions options,
            MarchingSquaresMeshBuffer buffer)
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
            int facetCounter = 1;
            AppendRegion(field, startCellX, startCellY, regionCellWidth, regionCellHeight, options, buffer, ref facetCounter);
        }

        /// <summary>
        /// Extracts multiple stacked iso-band layers into a single unified mesh buffer for layered contour wallpapers.
        /// </summary>
        public static void ExtractLayeredBands(
            IScalarField2D field,
            ReadOnlySpan<IsoBandDefinition> bands,
            in MarchingSquaresOptions baseOptions,
            MarchingSquaresMeshBuffer buffer)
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
            int facetCounter = 1;

            for (int index = 0; index < bands.Length; index++)
            {
                IsoBandDefinition band = bands[index];
                MarchingSquaresOptions layerOptions = baseOptions.WithLayer(band.IsoLevel, band.PositionZ, band.LayerIndex);
                AppendRegion(field, 0, 0, field.CellWidth, field.CellHeight, layerOptions, buffer, ref facetCounter);
            }
        }

        private static void AppendRegion(
            IScalarField2D field,
            int startCellX,
            int startCellY,
            int regionCellWidth,
            int regionCellHeight,
            in MarchingSquaresOptions options,
            MarchingSquaresMeshBuffer buffer,
            ref int facetCounter)
        {
            if (regionCellWidth <= 0 || regionCellHeight <= 0)
            {
                return;
            }

            bool isIndexed = options.ShadingMode == MeshShadingMode.IndexedSharedVertices;
            int localSampleWidth = regionCellWidth + 1;
            int localSampleHeight = regionCellHeight + 1;
            int horizontalEdgeCount = regionCellWidth * localSampleHeight;

            if (isIndexed)
            {
                int cornerSlotCount = localSampleWidth * localSampleHeight;
                int edgeSlotCount = horizontalEdgeCount + localSampleWidth * regionCellHeight;
                buffer.BeginLayerDeduplication(cornerSlotCount, edgeSlotCount);
            }

            float cellSize = options.CellSize;
            float originX = options.OriginX;
            float originY = options.OriginY;
            float positionZ = options.PositionZ;
            float isoLevel = options.IsoLevel;
            bool interpolate = options.UseLinearInterpolation;
            SaddleDisambiguationMode saddleMode = options.SaddleMode;
            int layerIndex = options.LayerIndex;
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
                    if (configuration == 0)
                    {
                        continue;
                    }

                    int[] triangles;
                    if (!isIndexed && configuration == 15 && (((cellX ^ cellY) & 1) != 0))
                    {
                        triangles = MarchingSquaresTables.Case15AlternateTriangles;
                    }
                    else
                    {
                        triangles = MarchingSquaresTables.TriangleTable[configuration];
                    }

                    MarchingSquaresTables.EvaluateSamplePosition(
                        cellX, cellY, fieldSampleWidth, fieldSampleHeight,
                        originX, originY, cellSize, invFieldWidth, invFieldHeight, vertexJitter, jitterSeed,
                        out float blX, out float blY, out float blU, out float blV);
                    MarchingSquaresTables.EvaluateSamplePosition(
                        cellX + 1, cellY, fieldSampleWidth, fieldSampleHeight,
                        originX, originY, cellSize, invFieldWidth, invFieldHeight, vertexJitter, jitterSeed,
                        out float brX, out float brY, out float brU, out float brV);
                    MarchingSquaresTables.EvaluateSamplePosition(
                        cellX + 1, cellY + 1, fieldSampleWidth, fieldSampleHeight,
                        originX, originY, cellSize, invFieldWidth, invFieldHeight, vertexJitter, jitterSeed,
                        out float trX, out float trY, out float trU, out float trV);
                    MarchingSquaresTables.EvaluateSamplePosition(
                        cellX, cellY + 1, fieldSampleWidth, fieldSampleHeight,
                        originX, originY, cellSize, invFieldWidth, invFieldHeight, vertexJitter, jitterSeed,
                        out float tlX, out float tlY, out float tlU, out float tlV);

                    for (int triOffset = 0; triOffset < triangles.Length; triOffset += 3)
                    {
                        int pointA = triangles[triOffset];
                        int pointB = triangles[triOffset + 1];
                        int pointC = triangles[triOffset + 2];

                        if (isIndexed)
                        {
                            int indexA = ResolveIndexedVertex(
                                pointA, localX, localY, localSampleWidth, regionCellWidth, horizontalEdgeCount,
                                blX, blY, blU, blV, brX, brY, brU, brV, trX, trY, trU, trV, tlX, tlY, tlU, tlV,
                                bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, buffer);
                            int indexB = ResolveIndexedVertex(
                                pointB, localX, localY, localSampleWidth, regionCellWidth, horizontalEdgeCount,
                                blX, blY, blU, blV, brX, brY, brU, brV, trX, trY, trU, trV, tlX, tlY, tlU, tlV,
                                bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, buffer);
                            int indexC = ResolveIndexedVertex(
                                pointC, localX, localY, localSampleWidth, regionCellWidth, horizontalEdgeCount,
                                blX, blY, blU, blV, brX, brY, brU, brV, trX, trY, trU, trV, tlX, tlY, tlU, tlV,
                                bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, buffer);

                            if (indexA != indexB && indexB != indexC && indexC != indexA)
                            {
                                buffer.AddTriangle(indexA, indexB, indexC);
                            }
                        }
                        else
                        {
                            int facetId = facetCounter++;
                            MarchingSquaresVertex2D rawA = BuildVertex(
                                pointA, blX, blY, blU, blV, brX, brY, brU, brV, trX, trY, trU, trV, tlX, tlY, tlU, tlV,
                                bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, facetId);
                            MarchingSquaresVertex2D rawB = BuildVertex(
                                pointB, blX, blY, blU, blV, brX, brY, brU, brV, trX, trY, trU, trV, tlX, tlY, tlU, tlV,
                                bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, facetId);
                            MarchingSquaresVertex2D rawC = BuildVertex(
                                pointC, blX, blY, blU, blV, brX, brY, brU, brV, trX, trY, trU, trV, tlX, tlY, tlU, tlV,
                                bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, facetId);

                            // Assign triangle centroid UV to all 3 vertices for crisp uniform flat-shaded LowPoly facets.
                            float centroidU = (rawA.NormalizedU + rawB.NormalizedU + rawC.NormalizedU) * (1.0f / 3.0f);
                            float centroidV = (rawA.NormalizedV + rawB.NormalizedV + rawC.NormalizedV) * (1.0f / 3.0f);

                            MarchingSquaresVertex2D vertexA = new MarchingSquaresVertex2D(
                                rawA.PositionX, rawA.PositionY, rawA.PositionZ, centroidU, centroidV, layerIndex, facetId);
                            MarchingSquaresVertex2D vertexB = new MarchingSquaresVertex2D(
                                rawB.PositionX, rawB.PositionY, rawB.PositionZ, centroidU, centroidV, layerIndex, facetId);
                            MarchingSquaresVertex2D vertexC = new MarchingSquaresVertex2D(
                                rawC.PositionX, rawC.PositionY, rawC.PositionZ, centroidU, centroidV, layerIndex, facetId);

                            int indexA = buffer.AddVertex(vertexA);
                            int indexB = buffer.AddVertex(vertexB);
                            int indexC = buffer.AddVertex(vertexC);
                            buffer.AddTriangle(indexA, indexB, indexC);
                        }
                    }
                }
            }
        }

        private static int ResolveIndexedVertex(
            int pointId,
            int localX,
            int localY,
            int localSampleWidth,
            int regionCellWidth,
            int horizontalEdgeCount,
            float blX, float blY, float blU, float blV,
            float brX, float brY, float brU, float brV,
            float trX, float trY, float trU, float trV,
            float tlX, float tlY, float tlU, float tlV,
            float bl, float br, float tr, float tl,
            float isoLevel,
            bool interpolate,
            float positionZ,
            int layerIndex,
            MarchingSquaresMeshBuffer buffer)
        {
            MarchingSquaresVertex2D vertex = BuildVertex(
                pointId, blX, blY, blU, blV, brX, brY, brU, brV, trX, trY, trU, trV, tlX, tlY, tlU, tlV,
                bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, facetId: 0);

            switch (pointId)
            {
                case 0:
                    return buffer.GetOrAddCornerVertex(localY * localSampleWidth + localX, vertex);
                case 1:
                    return buffer.GetOrAddCornerVertex(localY * localSampleWidth + (localX + 1), vertex);
                case 2:
                    return buffer.GetOrAddCornerVertex((localY + 1) * localSampleWidth + (localX + 1), vertex);
                case 3:
                    return buffer.GetOrAddCornerVertex((localY + 1) * localSampleWidth + localX, vertex);
                case 4:
                    return buffer.GetOrAddEdgeVertex(localY * regionCellWidth + localX, vertex);
                case 5:
                    return buffer.GetOrAddEdgeVertex(horizontalEdgeCount + localY * localSampleWidth + (localX + 1), vertex);
                case 6:
                    return buffer.GetOrAddEdgeVertex((localY + 1) * regionCellWidth + localX, vertex);
                case 7:
                    return buffer.GetOrAddEdgeVertex(horizontalEdgeCount + localY * localSampleWidth + localX, vertex);
                default:
                    throw new ArgumentOutOfRangeException(nameof(pointId), "Invalid Marching Squares cell point identifier.");
            }
        }

        private static MarchingSquaresVertex2D BuildVertex(
            int pointId,
            float blX, float blY, float blU, float blV,
            float brX, float brY, float brU, float brV,
            float trX, float trY, float trU, float trV,
            float tlX, float tlY, float tlU, float tlV,
            float bl, float br, float tr, float tl,
            float isoLevel,
            bool interpolate,
            float positionZ,
            int layerIndex,
            int facetId)
        {
            switch (pointId)
            {
                case 0:
                    return new MarchingSquaresVertex2D(blX, blY, positionZ, blU, blV, layerIndex, facetId);
                case 1:
                    return new MarchingSquaresVertex2D(brX, brY, positionZ, brU, brV, layerIndex, facetId);
                case 2:
                    return new MarchingSquaresVertex2D(trX, trY, positionZ, trU, trV, layerIndex, facetId);
                case 3:
                    return new MarchingSquaresVertex2D(tlX, tlY, positionZ, tlU, tlV, layerIndex, facetId);
                case 4:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(bl, br, isoLevel, interpolate);
                    return new MarchingSquaresVertex2D(
                        blX + (brX - blX) * t, blY + (brY - blY) * t, positionZ,
                        blU + (brU - blU) * t, blV + (brV - blV) * t, layerIndex, facetId);
                }
                case 5:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(br, tr, isoLevel, interpolate);
                    return new MarchingSquaresVertex2D(
                        brX + (trX - brX) * t, brY + (trY - brY) * t, positionZ,
                        brU + (trU - brU) * t, brV + (trV - brV) * t, layerIndex, facetId);
                }
                case 6:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(tl, tr, isoLevel, interpolate);
                    return new MarchingSquaresVertex2D(
                        tlX + (trX - tlX) * t, tlY + (trY - tlY) * t, positionZ,
                        tlU + (trU - tlU) * t, tlV + (trV - tlV) * t, layerIndex, facetId);
                }
                case 7:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(bl, tl, isoLevel, interpolate);
                    return new MarchingSquaresVertex2D(
                        blX + (tlX - blX) * t, blY + (tlY - blY) * t, positionZ,
                        blU + (tlU - blU) * t, blV + (tlV - blV) * t, layerIndex, facetId);
                }
                default:
                    throw new ArgumentOutOfRangeException(nameof(pointId), "Invalid Marching Squares cell point identifier.");
            }
        }

        private static void ValidateRegion(IScalarField2D field, int startCellX, int startCellY, int regionCellWidth, int regionCellHeight)
        {
            if (startCellX < 0 || startCellY < 0 || regionCellWidth < 0 || regionCellHeight < 0 ||
                startCellX + regionCellWidth > field.CellWidth ||
                startCellY + regionCellHeight > field.CellHeight)
            {
                throw new ArgumentOutOfRangeException(nameof(startCellX), "Requested cell region lies outside scalar field bounds.");
            }
        }
    }
}
