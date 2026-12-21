using System;
using NUnit.Framework;
using Reromanlee.MarchingSquares.Chunking;
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Fields;

namespace Reromanlee.MarchingSquares.Tests
{
    [TestFixture]
    internal sealed class ChunkedMarchingSquaresTests
    {
        [Test]
        public void SharedCornerMutationMarksAllFourAdjacentChunksDirty()
        {
            ChunkedScalarField2D field = new ChunkedScalarField2D(chunkCountX: 4, chunkCountY: 4, chunkCellSize: 8);
            field.ClearDirtyChunks();

            // Sample (16, 16) sits at the exact corner shared by chunks (1,1), (2,1), (1,2), and (2,2).
            Assert.IsTrue(field.SetValue(16, 16, 1.0f));
            Assert.AreEqual(4, field.DirtyChunkCount);
            Assert.IsTrue(field.IsChunkDirty(new ChunkCoordinate(1, 1)));
            Assert.IsTrue(field.IsChunkDirty(new ChunkCoordinate(2, 1)));
            Assert.IsTrue(field.IsChunkDirty(new ChunkCoordinate(1, 2)));
            Assert.IsTrue(field.IsChunkDirty(new ChunkCoordinate(2, 2)));
        }

        [Test]
        public void InteriorSampleMutationMarksExactlyOneChunkDirty()
        {
            ChunkedScalarField2D field = new ChunkedScalarField2D(chunkCountX: 4, chunkCountY: 4, chunkCellSize: 8);
            field.ClearDirtyChunks();

            Assert.IsTrue(field.SetValue(11, 12, 1.0f));
            Assert.AreEqual(1, field.DirtyChunkCount);
            Assert.IsTrue(field.IsChunkDirty(new ChunkCoordinate(1, 1)));
        }

        [Test]
        public void ChunkedExtractionMatchesFullFieldTotalAreaWithZeroSeams()
        {
            ChunkedScalarField2D field = new ChunkedScalarField2D(chunkCountX: 4, chunkCountY: 4, chunkCellSize: 8);
            field.BackingField.FillFbmNoise(seed: 777, frequency: 2.2f, octaves: 4);
            field.MarkAllChunksDirty();

            MarchingSquaresOptions options = new MarchingSquaresOptions(
                isoLevel: 0.48f,
                cellSize: 0.5f,
                originX: -4.0f,
                originY: -4.0f,
                useLinearInterpolation: true);

            MarchingSquaresMeshBuffer fullBuffer = new MarchingSquaresMeshBuffer();
            MarchingSquaresMesher.ExtractMesh(field, options, fullBuffer);
            float fullArea = ComputeTotalArea(fullBuffer);

            ChunkedMarchingSquares chunker = new ChunkedMarchingSquares();
            float summedChunkArea = 0.0f;
            int chunkCount = chunker.ProcessDirtyChunks(field, options, extractContours: true, (coord, mesh, contours) =>
            {
                summedChunkArea += ComputeTotalArea(mesh);
                Assert.IsNotNull(contours);
            });

            Assert.AreEqual(16, chunkCount);
            Assert.AreEqual(0, field.DirtyChunkCount);
            Assert.That(summedChunkArea, Is.EqualTo(fullArea).Within(1e-3f));
        }

        private static float ComputeTotalArea(MarchingSquaresMeshBuffer buffer)
        {
            ReadOnlySpan<MarchingSquaresVertex2D> vertices = buffer.Vertices;
            ReadOnlySpan<int> indices = buffer.Indices;
            float area = 0.0f;
            for (int i = 0; i < indices.Length; i += 3)
            {
                MarchingSquaresVertex2D a = vertices[indices[i]];
                MarchingSquaresVertex2D b = vertices[indices[i + 1]];
                MarchingSquaresVertex2D c = vertices[indices[i + 2]];
                float cross = (b.PositionX - a.PositionX) * (c.PositionY - a.PositionY)
                    - (b.PositionY - a.PositionY) * (c.PositionX - a.PositionX);
                area += -0.5f * cross;
            }
            return area;
        }
    }
}
