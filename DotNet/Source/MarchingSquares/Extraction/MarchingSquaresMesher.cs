using System;
using Reromanlee.MarchingSquares.Common;
using Reromanlee.MarchingSquares.Contracts;

namespace Reromanlee.MarchingSquares.Extraction
{
    /// <summary>
    /// Zero-allocation 2D Marching Squares filled triangle mesh extractor supporting indexed, flat LowPoly, and layered band outputs.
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

            float invFieldWidth = 1.0f / field.CellWidth;
            float invFieldHeight = 1.0f / field.CellHeight;

            for (int localY = 0; localY < regionCellHeight; localY++)
            {
                int cellY = startCellY + localY;
                float y0 = originY + cellY * cellSize;
                float y1 = y0 + cellSize;
                float v0 = cellY * invFieldHeight;
                float v1 = (cellY + 1) * invFieldHeight;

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

                    float x0 = originX + cellX * cellSize;
                    float x1 = x0 + cellSize;
                    float u0 = cellX * invFieldWidth;
                    float u1 = (cellX + 1) * invFieldWidth;

                    for (int triOffset = 0; triOffset < triangles.Length; triOffset += 3)
                    {
                        int pointA = triangles[triOffset];
                        int pointB = triangles[triOffset + 1];
                        int pointC = triangles[triOffset + 2];

                        if (isIndexed)
                        {
                            int indexA = ResolveIndexedVertex(
                                pointA, localX, localY, localSampleWidth, regionCellWidth, horizontalEdgeCount,
                                x0, x1, y0, y1, u0, u1, v0, v1, bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, buffer);
                            int indexB = ResolveIndexedVertex(
                                pointB, localX, localY, localSampleWidth, regionCellWidth, horizontalEdgeCount,
                                x0, x1, y0, y1, u0, u1, v0, v1, bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, buffer);
                            int indexC = ResolveIndexedVertex(
                                pointC, localX, localY, localSampleWidth, regionCellWidth, horizontalEdgeCount,
                                x0, x1, y0, y1, u0, u1, v0, v1, bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, buffer);

                            if (indexA != indexB && indexB != indexC && indexC != indexA)
                            {
                                buffer.AddTriangle(indexA, indexB, indexC);
                            }
                        }
                        else
                        {
                            int facetId = facetCounter++;
                            MarchingSquaresVertex2D vertexA = BuildVertex(pointA, x0, x1, y0, y1, u0, u1, v0, v1, bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, facetId);
                            MarchingSquaresVertex2D vertexB = BuildVertex(pointB, x0, x1, y0, y1, u0, u1, v0, v1, bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, facetId);
                            MarchingSquaresVertex2D vertexC = BuildVertex(pointC, x0, x1, y0, y1, u0, u1, v0, v1, bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, facetId);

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
            float x0,
            float x1,
            float y0,
            float y1,
            float u0,
            float u1,
            float v0,
            float v1,
            float bl,
            float br,
            float tr,
            float tl,
            float isoLevel,
            bool interpolate,
            float positionZ,
            int layerIndex,
            MarchingSquaresMeshBuffer buffer)
        {
            MarchingSquaresVertex2D vertex = BuildVertex(
                pointId, x0, x1, y0, y1, u0, u1, v0, v1, bl, br, tr, tl, isoLevel, interpolate, positionZ, layerIndex, facetId: 0);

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
            float x0,
            float x1,
            float y0,
            float y1,
            float u0,
            float u1,
            float v0,
            float v1,
            float bl,
            float br,
            float tr,
            float tl,
            float isoLevel,
            bool interpolate,
            float positionZ,
            int layerIndex,
            int facetId)
        {
            switch (pointId)
            {
                case 0:
                    return new MarchingSquaresVertex2D(x0, y0, positionZ, u0, v0, layerIndex, facetId);
                case 1:
                    return new MarchingSquaresVertex2D(x1, y0, positionZ, u1, v0, layerIndex, facetId);
                case 2:
                    return new MarchingSquaresVertex2D(x1, y1, positionZ, u1, v1, layerIndex, facetId);
                case 3:
                    return new MarchingSquaresVertex2D(x0, y1, positionZ, u0, v1, layerIndex, facetId);
                case 4:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(bl, br, isoLevel, interpolate);
                    return new MarchingSquaresVertex2D(x0 + (x1 - x0) * t, y0, positionZ, u0 + (u1 - u0) * t, v0, layerIndex, facetId);
                }
                case 5:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(br, tr, isoLevel, interpolate);
                    return new MarchingSquaresVertex2D(x1, y0 + (y1 - y0) * t, positionZ, u1, v0 + (v1 - v0) * t, layerIndex, facetId);
                }
                case 6:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(tl, tr, isoLevel, interpolate);
                    return new MarchingSquaresVertex2D(x0 + (x1 - x0) * t, y1, positionZ, u0 + (u1 - u0) * t, v1, layerIndex, facetId);
                }
                case 7:
                {
                    float t = MarchingSquaresTables.ComputeEdgeParameter(bl, tl, isoLevel, interpolate);
                    return new MarchingSquaresVertex2D(x0, y0 + (y1 - y0) * t, positionZ, u0, v0 + (v1 - v0) * t, layerIndex, facetId);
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
