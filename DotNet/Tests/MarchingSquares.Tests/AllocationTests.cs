using System;
using NUnit.Framework;
using reromanlee.MarchingSquares.Chunking;
using reromanlee.MarchingSquares.Contracts;
using reromanlee.MarchingSquares.Extraction;
using reromanlee.MarchingSquares.Fields;

namespace reromanlee.MarchingSquares.Tests
{
    [TestFixture]
    internal sealed class AllocationTests
    {
        [Test]
        public void SteadyStateMeshContourNoiseAndChunkRemeshAllocateZeroBytes()
        {
            ChunkedScalarField2D chunkedField = new ChunkedScalarField2D(chunkCountX: 4, chunkCountY: 4, chunkCellSize: 16);
            MarchingSquaresMeshBuffer meshBuffer = new MarchingSquaresMeshBuffer(8192, 16384);
            MarchingSquaresContourBuffer contourBuffer = new MarchingSquaresContourBuffer(4096, 256);
            ChunkedMarchingSquares chunker = new ChunkedMarchingSquares(4096, 8192, 2048);

            IsoBandDefinition[] bands =
            {
                new IsoBandDefinition(0.25f, 0.0f, 0),
                new IsoBandDefinition(0.50f, -0.01f, 1),
                new IsoBandDefinition(0.75f, -0.02f, 2)
            };

            MarchingSquaresOptions indexedOptions = MarchingSquaresOptions.Default;
            MarchingSquaresOptions flatOptions = new MarchingSquaresOptions(
                shadingMode: MeshShadingMode.FlatPerTriangle,
                vertexJitter: MarchingSquaresOptions.MaxSafeVertexJitter,
                jitterSeed: 2026);

            int observedTriangles = 0;
            ChunkExtractedHandler handler = (coord, mesh, contours) =>
            {
                observedTriangles += mesh.TriangleCount;
            };

            // Warmup pass so backing arrays reach steady-state capacity and JIT compiles all paths.
            chunkedField.BackingField.FillFbmNoise(seed: 10, frequency: 2.0f, octaves: 4);
            MarchingSquaresMesher.ExtractMesh(chunkedField, indexedOptions, meshBuffer);
            MarchingSquaresMesher.ExtractLayeredBands(chunkedField, bands, flatOptions, meshBuffer);
            MarchingSquaresContourExtractor.ExtractContours(chunkedField, indexedOptions, contourBuffer);
            chunkedField.MarkAllChunksDirty();
            chunker.ProcessDirtyChunks(chunkedField, indexedOptions, extractContours: true, handler);

            long beforeBytes = GC.GetAllocatedBytesForCurrentThread();

            for (int iteration = 0; iteration < 5; iteration++)
            {
                chunkedField.BackingField.FillFbmNoise(seed: 10 + iteration, frequency: 2.0f, octaves: 4);
                MarchingSquaresMesher.ExtractMesh(chunkedField, indexedOptions, meshBuffer);
                MarchingSquaresMesher.ExtractLayeredBands(chunkedField, bands, flatOptions, meshBuffer);
                MarchingSquaresContourExtractor.ExtractContours(chunkedField, indexedOptions, contourBuffer);
                chunkedField.ApplyBrush(20.0f, 20.0f, 6.0f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f);
                chunker.ProcessDirtyChunks(chunkedField, indexedOptions, extractContours: true, handler);
            }

            long afterBytes = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(0L, afterBytes - beforeBytes, "Steady-state hot paths must allocate 0 B after warmup.");
            Assert.Greater(observedTriangles, 0);
        }
    }
}
