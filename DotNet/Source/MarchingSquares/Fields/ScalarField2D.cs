using System;
using reromanlee.MarchingSquares.Common;
using reromanlee.MarchingSquares.Contracts;

namespace reromanlee.MarchingSquares.Fields
{
    /// <summary>
    /// Mutable contiguous 2D float scalar field supporting binary and smooth SDF brush stamping with zero allocations.
    /// </summary>
    public sealed class ScalarField2D : IScalarField2D
    {
        private readonly float[] _values;

        /// <inheritdoc />
        public int SampleWidth { get; }

        /// <inheritdoc />
        public int SampleHeight { get; }

        /// <inheritdoc />
        public int CellWidth => SampleWidth - 1;

        /// <inheritdoc />
        public int CellHeight => SampleHeight - 1;

        /// <summary>
        /// Read-only contiguous span of scalar samples in row-major order (<c>sampleY * SampleWidth + sampleX</c>).
        /// </summary>
        public ReadOnlySpan<float> Values => _values;

        /// <summary>
        /// Writable contiguous span of scalar samples in row-major order.
        /// </summary>
        public Span<float> MutableValues => _values;

        /// <summary>
        /// Creates a contiguous 2D scalar field with the requested vertex sample dimensions.
        /// </summary>
        /// <param name="sampleWidth">Number of sample columns along X (at least 2).</param>
        /// <param name="sampleHeight">Number of sample rows along Y (at least 2).</param>
        /// <param name="initialValue">Initial scalar value written to every sample.</param>
        public ScalarField2D(int sampleWidth, int sampleHeight, float initialValue = 0.0f)
        {
            if (sampleWidth < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleWidth), "SampleWidth must be at least 2.");
            }

            if (sampleHeight < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleHeight), "SampleHeight must be at least 2.");
            }

            long totalSamples = (long)sampleWidth * sampleHeight;
            if (totalSamples > int.MaxValue / 4)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleWidth), "Scalar field dimensions exceed safe array limits.");
            }

            SampleWidth = sampleWidth;
            SampleHeight = sampleHeight;
            _values = new float[(int)totalSamples];

            if (initialValue != 0.0f)
            {
                Clear(initialValue);
            }
        }

        /// <inheritdoc />
        public float GetValue(int sampleX, int sampleY)
        {
            ValidateCoordinates(sampleX, sampleY);
            return _values[sampleY * SampleWidth + sampleX];
        }

        /// <summary>
        /// Sets the scalar value at (<paramref name="sampleX"/>, <paramref name="sampleY"/>).
        /// </summary>
        public bool SetValue(int sampleX, int sampleY, float value)
        {
            ValidateCoordinates(sampleX, sampleY);
            int index = sampleY * SampleWidth + sampleX;
            if (_values[index] == value)
            {
                return false;
            }

            _values[index] = value;
            return true;
        }

        /// <summary>
        /// Fills every sample in the field with <paramref name="fillValue"/>.
        /// </summary>
        public void Clear(float fillValue = 0.0f)
        {
            Array.Fill(_values, fillValue);
        }

        /// <summary>
        /// Populates the field with deterministic 2D FBM gradient noise in-place.
        /// </summary>
        public void FillFbmNoise(
            int seed,
            float frequency,
            int octaves = 4,
            float lacunarity = 2.0f,
            float gain = 0.5f,
            float domainWarpStrength = 0.0f,
            float diagonalSlope = 0.0f)
        {
            DeterministicNoise2D.FillFbm(
                _values,
                SampleWidth,
                SampleHeight,
                seed,
                frequency,
                octaves,
                lacunarity,
                gain,
                domainWarpStrength,
                diagonalSlope);
        }

        /// <summary>
        /// Populates the field with deterministic 2D Worley cellular noise in-place.
        /// </summary>
        public void FillWorleyNoise(
            int seed,
            float frequency,
            float jitter = 0.85f,
            bool invertDistance = true,
            float diagonalSlope = 0.0f)
        {
            DeterministicNoise2D.FillWorley(
                _values,
                SampleWidth,
                SampleHeight,
                seed,
                frequency,
                jitter,
                invertDistance,
                diagonalSlope);
        }

        /// <summary>
        /// Stamps a binary or smooth SDF brush at (<paramref name="centerSampleX"/>, <paramref name="centerSampleY"/>).
        /// </summary>
        /// <returns>True when at least one scalar sample changed value.</returns>
        public bool ApplyBrush(
            float centerSampleX,
            float centerSampleY,
            float radiusSamples,
            float targetValue,
            BrushShape shape,
            BrushMode mode,
            float strength,
            out int modifiedMinX,
            out int modifiedMinY,
            out int modifiedMaxX,
            out int modifiedMaxY)
        {
            if (radiusSamples <= 0.0f || strength <= 0.0f)
            {
                modifiedMinX = 0;
                modifiedMinY = 0;
                modifiedMaxX = -1;
                modifiedMaxY = -1;
                return false;
            }

            float clampedStrength = strength > 1.0f ? 1.0f : strength;
            int minX = Math.Max(0, (int)Math.Floor(centerSampleX - radiusSamples));
            int maxX = Math.Min(SampleWidth - 1, (int)Math.Ceiling(centerSampleX + radiusSamples));
            int minY = Math.Max(0, (int)Math.Floor(centerSampleY - radiusSamples));
            int maxY = Math.Min(SampleHeight - 1, (int)Math.Ceiling(centerSampleY + radiusSamples));

            if (minX > maxX || minY > maxY)
            {
                modifiedMinX = 0;
                modifiedMinY = 0;
                modifiedMaxX = -1;
                modifiedMaxY = -1;
                return false;
            }

            int actualMinX = SampleWidth;
            int actualMinY = SampleHeight;
            int actualMaxX = -1;
            int actualMaxY = -1;
            bool changed = false;

            float invRadius = 1.0f / radiusSamples;
            float radiusSquared = radiusSamples * radiusSamples;

            for (int sampleY = minY; sampleY <= maxY; sampleY++)
            {
                float deltaY = sampleY - centerSampleY;
                float absDeltaY = Math.Abs(deltaY);
                int rowOffset = sampleY * SampleWidth;

                for (int sampleX = minX; sampleX <= maxX; sampleX++)
                {
                    float deltaX = sampleX - centerSampleX;
                    float normalizedDistance;

                    if (shape == BrushShape.Circle)
                    {
                        float distSq = deltaX * deltaX + deltaY * deltaY;
                        if (distSq > radiusSquared)
                        {
                            continue;
                        }

                        normalizedDistance = (float)Math.Sqrt(distSq) * invRadius;
                    }
                    else
                    {
                        float absDeltaX = Math.Abs(deltaX);
                        float maxAxis = absDeltaX > absDeltaY ? absDeltaX : absDeltaY;
                        if (maxAxis > radiusSamples)
                        {
                            continue;
                        }

                        normalizedDistance = maxAxis * invRadius;
                    }

                    int index = rowOffset + sampleX;
                    float current = _values[index];
                    float updated;

                    if (mode == BrushMode.BinaryVoxel)
                    {
                        updated = targetValue;
                    }
                    else
                    {
                        float t = 1.0f - normalizedDistance;
                        float smoothWeight = t * t * (3.0f - 2.0f * t);
                        float effectiveWeight = smoothWeight * clampedStrength;

                        if (targetValue >= 0.5f)
                        {
                            float candidate = targetValue * smoothWeight;
                            float blended = current + (targetValue - current) * effectiveWeight;
                            updated = candidate > blended ? candidate : blended;
                            if (updated < current)
                            {
                                updated = current;
                            }
                        }
                        else
                        {
                            float ceiling = 1.0f - (1.0f - targetValue) * smoothWeight;
                            float blended = current + (targetValue - current) * effectiveWeight;
                            updated = ceiling < blended ? ceiling : blended;
                            if (updated > current)
                            {
                                updated = current;
                            }
                        }
                    }

                    if (Math.Abs(updated - current) > 1e-6f)
                    {
                        _values[index] = updated;
                        changed = true;
                        if (sampleX < actualMinX)
                        {
                            actualMinX = sampleX;
                        }
                        if (sampleX > actualMaxX)
                        {
                            actualMaxX = sampleX;
                        }
                        if (sampleY < actualMinY)
                        {
                            actualMinY = sampleY;
                        }
                        if (sampleY > actualMaxY)
                        {
                            actualMaxY = sampleY;
                        }
                    }
                }
            }

            if (changed)
            {
                modifiedMinX = actualMinX;
                modifiedMinY = actualMinY;
                modifiedMaxX = actualMaxX;
                modifiedMaxY = actualMaxY;
            }
            else
            {
                modifiedMinX = 0;
                modifiedMinY = 0;
                modifiedMaxX = -1;
                modifiedMaxY = -1;
            }

            return changed;
        }

        internal float GetValueUnchecked(int sampleX, int sampleY)
        {
            return _values[sampleY * SampleWidth + sampleX];
        }

        private void ValidateCoordinates(int sampleX, int sampleY)
        {
            if ((uint)sampleX >= (uint)SampleWidth)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleX), "SampleX is outside field bounds.");
            }

            if ((uint)sampleY >= (uint)SampleHeight)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleY), "SampleY is outside field bounds.");
            }
        }
    }
}
