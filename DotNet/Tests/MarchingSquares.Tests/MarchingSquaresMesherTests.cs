using System;
using NUnit.Framework;
using reromanlee.MarchingSquares.Contracts;
using reromanlee.MarchingSquares.Extraction;
using reromanlee.MarchingSquares.Fields;

namespace reromanlee.MarchingSquares.Tests
{
    [TestFixture]
    internal sealed class MarchingSquaresMesherTests
    {
        private static readonly int[] ExpectedSeparatedTriangleCounts =
        {
            0, 1, 1, 2, 1, 2, 2, 3,
            1, 2, 2, 3, 2, 3, 3, 2
        };

        private static readonly float[] ExpectedMidpointAreas =
        {
            0.000f, 0.125f, 0.125f, 0.500f,
            0.125f, 0.250f, 0.500f, 0.875f,
            0.125f, 0.500f, 0.250f, 0.875f,
            0.500f, 0.875f, 0.875f, 1.000f
        };

        [Test]
        public void AllSixteenCasesEmitExpectedClockwiseTrianglesAndArea()
        {
            ScalarField2D field = new ScalarField2D(2, 2);
            MarchingSquaresMeshBuffer buffer = new MarchingSquaresMeshBuffer();
            MarchingSquaresOptions options = new MarchingSquaresOptions(
                isoLevel: 0.5f,
                useLinearInterpolation: false,
                saddleMode: SaddleDisambiguationMode.SeparateInside,
                shadingMode: MeshShadingMode.IndexedSharedVertices);

            for (int mask = 0; mask < 16; mask++)
            {
                field.SetValue(0, 0, (mask & 1) != 0 ? 1.0f : 0.0f);
                field.SetValue(1, 0, (mask & 2) != 0 ? 1.0f : 0.0f);
                field.SetValue(1, 1, (mask & 4) != 0 ? 1.0f : 0.0f);
                field.SetValue(0, 1, (mask & 8) != 0 ? 1.0f : 0.0f);

                MarchingSquaresMesher.ExtractMesh(field, options, buffer);

                Assert.AreEqual(ExpectedSeparatedTriangleCounts[mask], buffer.TriangleCount, $"Case {mask} triangle count mismatch.");
                float totalArea = ComputeClockwiseAreaAndAssertWinding(buffer);
                Assert.That(totalArea, Is.EqualTo(ExpectedMidpointAreas[mask]).Within(1e-5f), $"Case {mask} area mismatch.");
            }
        }

        [TestCase(5)]
        [TestCase(10)]
        public void SaddleCasesDisambiguateCorrectlyUnderAllModes(int caseMask)
        {
            ScalarField2D field = new ScalarField2D(2, 2);
            MarchingSquaresMeshBuffer buffer = new MarchingSquaresMeshBuffer();

            // Inside corners at 0.9, outside corners at 0.3 -> center average = 0.6 >= 0.5 (connected).
            SetSaddleCorners(field, caseMask, insideValue: 0.9f, outsideValue: 0.3f);

            MarchingSquaresMesher.ExtractMesh(
                field,
                new MarchingSquaresOptions(isoLevel: 0.5f, useLinearInterpolation: false, saddleMode: SaddleDisambiguationMode.AsymptoticDecider),
                buffer);
            Assert.AreEqual(4, buffer.TriangleCount);
            Assert.That(ComputeClockwiseAreaAndAssertWinding(buffer), Is.EqualTo(0.75f).Within(1e-5f));

            // Inside corners at 0.6, outside corners at 0.1 -> center average = 0.35 < 0.5 (separated).
            SetSaddleCorners(field, caseMask, insideValue: 0.6f, outsideValue: 0.1f);
            MarchingSquaresMesher.ExtractMesh(
                field,
                new MarchingSquaresOptions(isoLevel: 0.5f, useLinearInterpolation: false, saddleMode: SaddleDisambiguationMode.AsymptoticDecider),
                buffer);
            Assert.AreEqual(2, buffer.TriangleCount);
            Assert.That(ComputeClockwiseAreaAndAssertWinding(buffer), Is.EqualTo(0.25f).Within(1e-5f));

            // Explicit ConnectInside overrides low center average.
            MarchingSquaresMesher.ExtractMesh(
                field,
                new MarchingSquaresOptions(isoLevel: 0.5f, useLinearInterpolation: false, saddleMode: SaddleDisambiguationMode.ConnectInside),
                buffer);
            Assert.AreEqual(4, buffer.TriangleCount);
            Assert.That(ComputeClockwiseAreaAndAssertWinding(buffer), Is.EqualTo(0.75f).Within(1e-5f));
        }

        [Test]
        public void LinearInterpolationPositionsEdgeCrossingAccurately()
        {
            ScalarField2D field = new ScalarField2D(2, 2);
            field.SetValue(0, 0, 1.0f);
            field.SetValue(1, 0, 0.0f);
            field.SetValue(1, 1, 0.0f);
            field.SetValue(0, 1, 0.0f);

            MarchingSquaresMeshBuffer buffer = new MarchingSquaresMeshBuffer();
            MarchingSquaresMesher.ExtractMesh(
                field,
                new MarchingSquaresOptions(isoLevel: 0.25f, useLinearInterpolation: true),
                buffer);

            // Crossing occurs at t = (0.25 - 1.0) / (0.0 - 1.0) = 0.75 along both edges -> right triangle area = 0.5 * 0.75 * 0.75.
            Assert.AreEqual(1, buffer.TriangleCount);
            float area = ComputeClockwiseAreaAndAssertWinding(buffer);
            Assert.That(area, Is.EqualTo(0.5f * 0.75f * 0.75f).Within(1e-5f));
        }

        [Test]
        public void FlatPerTriangleEmitsUniqueFacetVerticesWhileIndexedSharesVertices()
        {
            ScalarField2D field = new ScalarField2D(5, 5, initialValue: 1.0f);
            MarchingSquaresMeshBuffer indexedBuffer = new MarchingSquaresMeshBuffer();
            MarchingSquaresMeshBuffer flatBuffer = new MarchingSquaresMeshBuffer();

            MarchingSquaresMesher.ExtractMesh(
                field,
                new MarchingSquaresOptions(shadingMode: MeshShadingMode.IndexedSharedVertices),
                indexedBuffer);
            MarchingSquaresMesher.ExtractMesh(
                field,
                new MarchingSquaresOptions(shadingMode: MeshShadingMode.FlatPerTriangle),
                flatBuffer);

            Assert.AreEqual(32, indexedBuffer.TriangleCount);
            Assert.AreEqual(32, flatBuffer.TriangleCount);
            Assert.AreEqual(25, indexedBuffer.VertexCount);
            Assert.AreEqual(96, flatBuffer.VertexCount);
            Assert.AreEqual(1, flatBuffer.Vertices[0].TriangleFacetId);
            Assert.AreEqual(32, flatBuffer.Vertices[95].TriangleFacetId);
            Assert.That(ComputeClockwiseAreaAndAssertWinding(flatBuffer), Is.EqualTo(16.0f).Within(1e-4f));
        }

        [Test]
        public void ExtractLayeredBandsStacksLayersWithDistinctDepthAndLayerTags()
        {
            ScalarField2D field = new ScalarField2D(16, 16);
            field.FillFbmNoise(seed: 42, frequency: 2.0f, octaves: 3);

            IsoBandDefinition[] bands =
            {
                new IsoBandDefinition(isoLevel: 0.0f, positionZ: 0.0f, layerIndex: 0),
                new IsoBandDefinition(isoLevel: 0.35f, positionZ: -0.02f, layerIndex: 1),
                new IsoBandDefinition(isoLevel: 0.65f, positionZ: -0.04f, layerIndex: 2)
            };

            MarchingSquaresMeshBuffer buffer = new MarchingSquaresMeshBuffer();
            MarchingSquaresMesher.ExtractLayeredBands(
                field,
                bands,
                new MarchingSquaresOptions(shadingMode: MeshShadingMode.FlatPerTriangle),
                buffer);

            bool sawLayer0 = false;
            bool sawLayer1 = false;
            bool sawLayer2 = false;
            ReadOnlySpan<MarchingSquaresVertex2D> vertices = buffer.Vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                if (vertices[i].LayerIndex == 0)
                {
                    sawLayer0 = true;
                    Assert.That(vertices[i].PositionZ, Is.EqualTo(0.0f).Within(1e-6f));
                }
                else if (vertices[i].LayerIndex == 1)
                {
                    sawLayer1 = true;
                    Assert.That(vertices[i].PositionZ, Is.EqualTo(-0.02f).Within(1e-6f));
                }
                else if (vertices[i].LayerIndex == 2)
                {
                    sawLayer2 = true;
                    Assert.That(vertices[i].PositionZ, Is.EqualTo(-0.04f).Within(1e-6f));
                }
            }

            Assert.IsTrue(sawLayer0 && sawLayer1 && sawLayer2);
            ComputeClockwiseAreaAndAssertWinding(buffer);
        }

        [Test]
        public void MaxSafeDiskJitterPreservesStrictClockwiseWindingAndBoundaryPinning()
        {
            ScalarField2D field = new ScalarField2D(33, 33);
            field.FillFbmNoise(seed: 2026, frequency: 3.1f, octaves: 4);

            MarchingSquaresMeshBuffer buffer = new MarchingSquaresMeshBuffer();
            MarchingSquaresOptions options = new MarchingSquaresOptions(
                isoLevel: 0.45f,
                cellSize: 1.0f,
                originX: 0.0f,
                originY: 0.0f,
                useLinearInterpolation: true,
                saddleMode: SaddleDisambiguationMode.AsymptoticDecider,
                shadingMode: MeshShadingMode.FlatPerTriangle,
                vertexJitter: MarchingSquaresOptions.MaxSafeVertexJitter,
                jitterSeed: 777);

            MarchingSquaresMesher.ExtractMesh(field, options, buffer);
            Assert.Greater(buffer.TriangleCount, 500);
            ComputeClockwiseAreaAndAssertWinding(buffer);

            // Verify outer viewport boundary stays strictly inside [0, 32] x [0, 32] (pinned edges).
            ReadOnlySpan<MarchingSquaresVertex2D> vertices = buffer.Vertices;
            for (int i = 0; i < vertices.Length; i++)
            {
                Assert.GreaterOrEqual(vertices[i].PositionX, -1e-5f);
                Assert.LessOrEqual(vertices[i].PositionX, 32.0f + 1e-5f);
                Assert.GreaterOrEqual(vertices[i].PositionY, -1e-5f);
                Assert.LessOrEqual(vertices[i].PositionY, 32.0f + 1e-5f);
            }

            // Full-field jittered area (isoLevel 0.0) must match exact rectangle area 32 * 32 = 1024 with 0 overlaps or holes.
            MarchingSquaresOptions fullOptions = new MarchingSquaresOptions(
                isoLevel: 0.0f,
                shadingMode: MeshShadingMode.FlatPerTriangle,
                vertexJitter: MarchingSquaresOptions.MaxSafeVertexJitter,
                jitterSeed: 999);
            MarchingSquaresMesher.ExtractMesh(field, fullOptions, buffer);
            float fullArea = ComputeClockwiseAreaAndAssertWinding(buffer);
            Assert.That(fullArea, Is.EqualTo(1024.0f).Within(1e-2f));

            Assert.Throws<ArgumentOutOfRangeException>(() => new MarchingSquaresOptions(vertexJitter: 0.40f));
        }

        private static void SetSaddleCorners(ScalarField2D field, int caseMask, float insideValue, float outsideValue)
        {
            field.SetValue(0, 0, (caseMask & 1) != 0 ? insideValue : outsideValue);
            field.SetValue(1, 0, (caseMask & 2) != 0 ? insideValue : outsideValue);
            field.SetValue(1, 1, (caseMask & 4) != 0 ? insideValue : outsideValue);
            field.SetValue(0, 1, (caseMask & 8) != 0 ? insideValue : outsideValue);
        }

        private static float ComputeClockwiseAreaAndAssertWinding(MarchingSquaresMeshBuffer buffer)
        {
            ReadOnlySpan<MarchingSquaresVertex2D> vertices = buffer.Vertices;
            ReadOnlySpan<int> indices = buffer.Indices;
            float totalArea = 0.0f;

            for (int i = 0; i < indices.Length; i += 3)
            {
                MarchingSquaresVertex2D a = vertices[indices[i]];
                MarchingSquaresVertex2D b = vertices[indices[i + 1]];
                MarchingSquaresVertex2D c = vertices[indices[i + 2]];

                float cross = (b.PositionX - a.PositionX) * (c.PositionY - a.PositionY)
                    - (b.PositionY - a.PositionY) * (c.PositionX - a.PositionX);

                Assert.LessOrEqual(cross, 1e-6f, "Triangle must be wound clockwise in XY for Unity -Z front face.");
                totalArea += -0.5f * cross;
            }

            return totalArea;
        }
    }
}
