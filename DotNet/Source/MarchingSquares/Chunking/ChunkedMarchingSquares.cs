using System;
using reromanlee.MarchingSquares.Contracts;
using reromanlee.MarchingSquares.Extraction;
using reromanlee.MarchingSquares.Fields;

namespace reromanlee.MarchingSquares.Chunking
{
    /// <summary>
    /// Callback invoked once per dirty chunk after incremental mesh and optional contour extraction completes.
    /// </summary>
    public delegate void ChunkExtractedHandler(
        ChunkCoordinate coordinate,
        MarchingSquaresMeshBuffer meshBuffer,
        MarchingSquaresContourBuffer? contourBuffer);

    /// <summary>
    /// Orchestrates zero-allocation incremental remeshing of dirty chunks inside a <see cref="ChunkedScalarField2D"/>.
    /// </summary>
    public sealed class ChunkedMarchingSquares
    {
        private readonly MarchingSquaresMeshBuffer _meshBuffer;
        private readonly MarchingSquaresContourBuffer _contourBuffer;

        /// <summary>
        /// Creates a chunked extractor owning reusable mesh and contour scratch buffers.
        /// </summary>
        public ChunkedMarchingSquares(int initialVertexCapacity = 512, int initialIndexCapacity = 1024, int initialContourPoints = 256)
        {
            _meshBuffer = new MarchingSquaresMeshBuffer(initialVertexCapacity, initialIndexCapacity);
            _contourBuffer = new MarchingSquaresContourBuffer(initialContourPoints, 32);
        }

        /// <summary>
        /// Extracts filled mesh (and optional 1D contour polylines) for a single chunk into caller-supplied buffers.
        /// </summary>
        public static void ExtractChunk(
            ChunkedScalarField2D field,
            ChunkCoordinate chunk,
            in MarchingSquaresOptions options,
            MarchingSquaresMeshBuffer meshBuffer,
            MarchingSquaresContourBuffer? contourBuffer = null)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (meshBuffer == null)
            {
                throw new ArgumentNullException(nameof(meshBuffer));
            }

            field.GetChunkCellBounds(chunk, out int startCellX, out int startCellY, out int cellWidth, out int cellHeight);
            MarchingSquaresMesher.ExtractRegion(field, startCellX, startCellY, cellWidth, cellHeight, options, meshBuffer);

            if (contourBuffer != null)
            {
                MarchingSquaresContourExtractor.ExtractRegionContours(
                    field, startCellX, startCellY, cellWidth, cellHeight, options, contourBuffer);
            }
        }

        /// <summary>
        /// Remeshes every currently dirty chunk in <paramref name="field"/>, invoking <paramref name="onChunkExtracted"/>
        /// per chunk, and clears the dirty queue afterward.
        /// </summary>
        /// <returns>Number of dirty chunks processed during this call.</returns>
        public int ProcessDirtyChunks(
            ChunkedScalarField2D field,
            in MarchingSquaresOptions options,
            bool extractContours,
            ChunkExtractedHandler onChunkExtracted)
        {
            if (field == null)
            {
                throw new ArgumentNullException(nameof(field));
            }

            if (onChunkExtracted == null)
            {
                throw new ArgumentNullException(nameof(onChunkExtracted));
            }

            ReadOnlySpan<ChunkCoordinate> dirtyChunks = field.DirtyChunks;
            int processedCount = dirtyChunks.Length;
            if (processedCount == 0)
            {
                return 0;
            }

            MarchingSquaresContourBuffer? activeContourBuffer = extractContours ? _contourBuffer : null;

            for (int index = 0; index < processedCount; index++)
            {
                ChunkCoordinate coordinate = dirtyChunks[index];
                ExtractChunk(field, coordinate, options, _meshBuffer, activeContourBuffer);
                onChunkExtracted(coordinate, _meshBuffer, activeContourBuffer);
            }

            field.ClearDirtyChunks();
            return processedCount;
        }
    }
}
