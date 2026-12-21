using System;
using NUnit.Framework;
using reromanlee.MarchingSquares.Common;
using reromanlee.MarchingSquares.Contracts;
using reromanlee.MarchingSquares.Fields;

namespace reromanlee.MarchingSquares.Tests
{
    [TestFixture]
    internal sealed class ScalarFieldAndNoiseTests
    {
        [Test]
        public void DeterministicNoiseIsRepeatableAndNormalized()
        {
            ScalarField2D fieldA = new ScalarField2D(32, 24);
            ScalarField2D fieldB = new ScalarField2D(32, 24);

            fieldA.FillFbmNoise(seed: 2026, frequency: 3.0f, octaves: 4, domainWarpStrength: 0.4f);
            fieldB.FillFbmNoise(seed: 2026, frequency: 3.0f, octaves: 4, domainWarpStrength: 0.4f);

            ReadOnlySpan<float> valuesA = fieldA.Values;
            ReadOnlySpan<float> valuesB = fieldB.Values;
            for (int i = 0; i < valuesA.Length; i++)
            {
                Assert.AreEqual(valuesA[i], valuesB[i]);
                Assert.GreaterOrEqual(valuesA[i], 0.0f);
                Assert.LessOrEqual(valuesA[i], 1.0f);
            }

            ScalarField2D worley = new ScalarField2D(32, 24);
            worley.FillWorleyNoise(seed: 2026, frequency: 4.0f);
            for (int i = 0; i < worley.Values.Length; i++)
            {
                Assert.GreaterOrEqual(worley.Values[i], 0.0f);
                Assert.LessOrEqual(worley.Values[i], 1.0f);
            }
        }

        [Test]
        public void BinaryAndSmoothBrushesPaintAndEraseCorrectly()
        {
            ScalarField2D field = new ScalarField2D(17, 17, initialValue: 0.0f);

            bool painted = field.ApplyBrush(
                8.0f, 8.0f, 3.0f, 1.0f, BrushShape.Circle, BrushMode.BinaryVoxel, 1.0f,
                out int minX, out int minY, out int maxX, out int maxY);

            Assert.IsTrue(painted);
            Assert.AreEqual(5, minX);
            Assert.AreEqual(5, minY);
            Assert.AreEqual(11, maxX);
            Assert.AreEqual(11, maxY);
            Assert.AreEqual(1.0f, field.GetValue(8, 8));
            Assert.AreEqual(0.0f, field.GetValue(0, 0));

            bool erased = field.ApplyBrush(
                8.0f, 8.0f, 2.0f, 0.0f, BrushShape.Square, BrushMode.BinaryVoxel, 1.0f,
                out _, out _, out _, out _);

            Assert.IsTrue(erased);
            Assert.AreEqual(0.0f, field.GetValue(8, 8));
            Assert.AreEqual(1.0f, field.GetValue(5, 8));

            field.Clear(0.0f);
            field.ApplyBrush(8.0f, 8.0f, 4.0f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f, out _, out _, out _, out _);
            Assert.Greater(field.GetValue(8, 8), field.GetValue(10, 8));
            Assert.Greater(field.GetValue(10, 8), 0.0f);
            Assert.AreEqual(0.0f, field.GetValue(12, 8));
        }

        [Test]
        public void InvalidFieldDimensionsThrowArgumentOutOfRange()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScalarField2D(1, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ScalarField2D(4, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => DeterministicNoise2D.EvaluateFbm(0.0f, 0.0f, 1, octaves: 0));
        }
    }
}
