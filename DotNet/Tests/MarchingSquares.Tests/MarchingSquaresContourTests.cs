using System;
using NUnit.Framework;
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Fields;

namespace Reromanlee.MarchingSquares.Tests
{
    [TestFixture]
    internal sealed class MarchingSquaresContourTests
    {
        [Test]
        public void SingleInteriorPeakFormsSingleClosedClockwiseLoop()
        {
            ScalarField2D field = new ScalarField2D(3, 3, initialValue: 0.0f);
            field.SetValue(1, 1, 1.0f);

            MarchingSquaresContourBuffer buffer = new MarchingSquaresContourBuffer();
            MarchingSquaresContourExtractor.ExtractContours(field, MarchingSquaresOptions.Default, buffer);

            Assert.AreEqual(1, buffer.PolylineCount);
            ContourPolyline loop = buffer.Polylines[0];
            Assert.IsTrue(loop.IsClosedLoop);
            Assert.AreEqual(4, loop.PointCount);

            float signedArea = ComputeSignedPolygonArea(buffer.GetPolylinePoints(loop));
            Assert.That(signedArea, Is.EqualTo(-0.5f).Within(1e-5f));
        }

        [Test]
        public void SingleInteriorHoleFormsSingleClosedCounterClockwiseLoop()
        {
            ScalarField2D field = new ScalarField2D(3, 3, initialValue: 1.0f);
            field.SetValue(1, 1, 0.0f);

            MarchingSquaresContourBuffer buffer = new MarchingSquaresContourBuffer();
            MarchingSquaresContourExtractor.ExtractContours(field, MarchingSquaresOptions.Default, buffer);

            Assert.AreEqual(1, buffer.PolylineCount);
            ContourPolyline hole = buffer.Polylines[0];
            Assert.IsTrue(hole.IsClosedLoop);
            Assert.AreEqual(4, hole.PointCount);

            float signedArea = ComputeSignedPolygonArea(buffer.GetPolylinePoints(hole));
            Assert.That(signedArea, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void BorderCrossingProducesOpenChain()
        {
            ScalarField2D field = new ScalarField2D(4, 3, initialValue: 0.0f);
            for (int x = 0; x < 4; x++)
            {
                field.SetValue(x, 0, 1.0f);
            }

            MarchingSquaresContourBuffer buffer = new MarchingSquaresContourBuffer();
            MarchingSquaresContourExtractor.ExtractContours(field, MarchingSquaresOptions.Default, buffer);

            Assert.AreEqual(1, buffer.PolylineCount);
            ContourPolyline chain = buffer.Polylines[0];
            Assert.IsFalse(chain.IsClosedLoop);
            Assert.AreEqual(4, chain.PointCount);

            ReadOnlySpan<ContourPoint2D> points = buffer.GetPolylinePoints(chain);
            Assert.That(points[0].PositionX, Is.EqualTo(0.0f).Within(1e-5f));
            Assert.That(points[0].PositionY, Is.EqualTo(0.5f).Within(1e-5f));
            Assert.That(points[3].PositionX, Is.EqualTo(3.0f).Within(1e-5f));
            Assert.That(points[3].PositionY, Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void ExactCornerEqualityProducesCleanDeduplicatedLoop()
        {
            ScalarField2D field = new ScalarField2D(3, 3, initialValue: 0.0f);
            field.SetValue(1, 1, 0.5f);

            MarchingSquaresContourBuffer buffer = new MarchingSquaresContourBuffer();
            MarchingSquaresContourExtractor.ExtractContours(field, new MarchingSquaresOptions(isoLevel: 0.5f), buffer);

            // All 4 incident edges collapse to (1, 1), so no degenerate < 3-point loop is emitted.
            Assert.AreEqual(0, buffer.PolylineCount);
        }

        [Test]
        public void ExtractLayeredContoursTagsEachBandIndependently()
        {
            ScalarField2D field = new ScalarField2D(17, 17);
            field.FillFbmNoise(seed: 1337, frequency: 2.5f, octaves: 3);

            IsoBandDefinition[] bands =
            {
                new IsoBandDefinition(0.35f, 0.0f, 1),
                new IsoBandDefinition(0.65f, -0.01f, 2)
            };

            MarchingSquaresContourBuffer buffer = new MarchingSquaresContourBuffer();
            MarchingSquaresContourExtractor.ExtractLayeredContours(field, bands, MarchingSquaresOptions.Default, buffer);

            Assert.Greater(buffer.PolylineCount, 0);
            bool sawLayer1 = false;
            bool sawLayer2 = false;
            for (int i = 0; i < buffer.PolylineCount; i++)
            {
                if (buffer.Polylines[i].LayerIndex == 1)
                {
                    sawLayer1 = true;
                }
                if (buffer.Polylines[i].LayerIndex == 2)
                {
                    sawLayer2 = true;
                }
            }

            Assert.IsTrue(sawLayer1 && sawLayer2);
        }

        private static float ComputeSignedPolygonArea(ReadOnlySpan<ContourPoint2D> points)
        {
            float twiceArea = 0.0f;
            for (int i = 0; i < points.Length; i++)
            {
                ContourPoint2D current = points[i];
                ContourPoint2D next = points[(i + 1) % points.Length];
                twiceArea += current.PositionX * next.PositionY - next.PositionX * current.PositionY;
            }

            return 0.5f * twiceArea;
        }
    }
}
