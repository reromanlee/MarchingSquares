using System;

namespace Reromanlee.MarchingSquares.Common
{
    /// <summary>
    /// Deterministic, allocation-free 2D procedural noise generators (gradient FBM and Worley cellular fields).
    /// </summary>
    public static class DeterministicNoise2D
    {
        private static readonly float[] GradientX =
        {
            1.0f, -1.0f, 0.0f, 0.0f,
            0.70710678f, -0.70710678f, 0.70710678f, -0.70710678f,
            0.92387953f, -0.92387953f, 0.38268343f, -0.38268343f,
            0.92387953f, -0.92387953f, 0.38268343f, -0.38268343f
        };

        private static readonly float[] GradientY =
        {
            0.0f, 0.0f, 1.0f, -1.0f,
            0.70710678f, 0.70710678f, -0.70710678f, -0.70710678f,
            0.38268343f, 0.38268343f, 0.92387953f, 0.92387953f,
            -0.38268343f, -0.38268343f, -0.92387953f, -0.92387953f
        };

        /// <summary>
        /// Evaluates smooth 2D gradient noise mapped to [0, 1].
        /// </summary>
        public static float EvaluateGradient(float coordinateX, float coordinateY, int seed)
        {
            int cellX = FastFloor(coordinateX);
            int cellY = FastFloor(coordinateY);

            float localX = coordinateX - cellX;
            float localY = coordinateY - cellY;

            float fadeX = Fade(localX);
            float fadeY = Fade(localY);

            float dotBottomLeft = GradientDot(cellX, cellY, seed, localX, localY);
            float dotBottomRight = GradientDot(cellX + 1, cellY, seed, localX - 1.0f, localY);
            float dotTopLeft = GradientDot(cellX, cellY + 1, seed, localX, localY - 1.0f);
            float dotTopRight = GradientDot(cellX + 1, cellY + 1, seed, localX - 1.0f, localY - 1.0f);

            float bottom = Lerp(dotBottomLeft, dotBottomRight, fadeX);
            float top = Lerp(dotTopLeft, dotTopRight, fadeX);
            float raw = Lerp(bottom, top, fadeY);

            // Gradient noise spans roughly [-0.707, 0.707]; scale into [0, 1].
            return Clamp01(raw * 0.70710678f + 0.5f);
        }

        /// <summary>
        /// Evaluates multi-octave fractal Brownian motion over 2D gradient noise normalized to [0, 1].
        /// </summary>
        public static float EvaluateFbm(
            float coordinateX,
            float coordinateY,
            int seed,
            int octaves = 4,
            float lacunarity = 2.0f,
            float gain = 0.5f)
        {
            if (octaves < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(octaves), "Octaves must be at least 1.");
            }

            float sum = 0.0f;
            float amplitude = 1.0f;
            float amplitudeSum = 0.0f;
            float frequency = 1.0f;

            for (int octave = 0; octave < octaves; octave++)
            {
                int octaveSeed = unchecked(seed + octave * 1013904223);
                float sample = EvaluateGradient(coordinateX * frequency, coordinateY * frequency, octaveSeed);
                sum += sample * amplitude;
                amplitudeSum += amplitude;
                amplitude *= gain;
                frequency *= lacunarity;
            }

            return amplitudeSum > 0.0f ? Clamp01(sum / amplitudeSum) : 0.0f;
        }

        /// <summary>
        /// Evaluates 2D Worley cellular F1 distance mapped to [0, 1].
        /// </summary>
        public static float EvaluateWorley(
            float coordinateX,
            float coordinateY,
            int seed,
            float jitter = 0.85f)
        {
            float clampedJitter = Clamp01(jitter);
            int baseCellX = FastFloor(coordinateX);
            int baseCellY = FastFloor(coordinateY);

            float minimumSquaredDistance = float.MaxValue;

            for (int offsetY = -1; offsetY <= 1; offsetY++)
            {
                int neighborY = baseCellY + offsetY;
                for (int offsetX = -1; offsetX <= 1; offsetX++)
                {
                    int neighborX = baseCellX + offsetX;
                    uint hash = Hash2D(neighborX, neighborY, seed);
                    float offsetPointX = ((hash & 0xFFFFu) / 65535.0f - 0.5f) * clampedJitter + 0.5f;
                    float offsetPointY = (((hash >> 16) & 0xFFFFu) / 65535.0f - 0.5f) * clampedJitter + 0.5f;

                    float deltaX = (neighborX + offsetPointX) - coordinateX;
                    float deltaY = (neighborY + offsetPointY) - coordinateY;
                    float squaredDistance = deltaX * deltaX + deltaY * deltaY;
                    if (squaredDistance < minimumSquaredDistance)
                    {
                        minimumSquaredDistance = squaredDistance;
                    }
                }
            }

            return Clamp01((float)Math.Sqrt(minimumSquaredDistance));
        }

        /// <summary>
        /// Populates <paramref name="destination"/> (row-major <paramref name="sampleWidth"/> x <paramref name="sampleHeight"/>)
        /// with deterministic FBM gradient noise in-place.
        /// </summary>
        public static void FillFbm(
            Span<float> destination,
            int sampleWidth,
            int sampleHeight,
            int seed,
            float frequency,
            int octaves = 4,
            float lacunarity = 2.0f,
            float gain = 0.5f,
            float domainWarpStrength = 0.0f,
            float diagonalSlope = 0.0f)
        {
            if (sampleWidth < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleWidth), "SampleWidth must be at least 2.");
            }

            if (sampleHeight < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleHeight), "SampleHeight must be at least 2.");
            }

            if (destination.Length < sampleWidth * sampleHeight)
            {
                throw new ArgumentException("Destination span is smaller than SampleWidth * SampleHeight.", nameof(destination));
            }

            if (frequency <= 0.0f || float.IsNaN(frequency) || float.IsInfinity(frequency))
            {
                throw new ArgumentOutOfRangeException(nameof(frequency), "Frequency must be finite and greater than zero.");
            }

            int width = sampleWidth;
            int height = sampleHeight;
            float invWidth = 1.0f / (width - 1);
            float invHeight = 1.0f / (height - 1);
            float aspect = (float)(width - 1) / (height - 1);

            int warpSeedX = unchecked(seed ^ 0x517CC1B7);
            int warpSeedY = unchecked(seed ^ 0x2F6E2B1);

            for (int sampleY = 0; sampleY < height; sampleY++)
            {
                float normalizedY = sampleY * invHeight;
                int rowOffset = sampleY * width;
                for (int sampleX = 0; sampleX < width; sampleX++)
                {
                    float normalizedX = sampleX * invWidth;
                    float sampleCoordinateX = normalizedX * aspect * frequency;
                    float sampleCoordinateY = normalizedY * frequency;

                    if (domainWarpStrength > 0.0f)
                    {
                        float warpX = EvaluateGradient(sampleCoordinateX * 0.65f, sampleCoordinateY * 0.65f, warpSeedX) - 0.5f;
                        float warpY = EvaluateGradient(sampleCoordinateX * 0.65f, sampleCoordinateY * 0.65f, warpSeedY) - 0.5f;
                        sampleCoordinateX += warpX * domainWarpStrength;
                        sampleCoordinateY += warpY * domainWarpStrength;
                    }

                    float value = EvaluateFbm(sampleCoordinateX, sampleCoordinateY, seed, octaves, lacunarity, gain);
                    if (diagonalSlope != 0.0f)
                    {
                        float gradientBias = (normalizedX + normalizedY) * 0.5f;
                        value = Clamp01(Lerp(value, gradientBias, Clamp01(Math.Abs(diagonalSlope))));
                    }

                    destination[rowOffset + sampleX] = value;
                }
            }
        }

        /// <summary>
        /// Populates <paramref name="destination"/> (row-major <paramref name="sampleWidth"/> x <paramref name="sampleHeight"/>)
        /// with deterministic Worley cellular noise in-place.
        /// </summary>
        public static void FillWorley(
            Span<float> destination,
            int sampleWidth,
            int sampleHeight,
            int seed,
            float frequency,
            float jitter = 0.85f,
            bool invertDistance = true,
            float diagonalSlope = 0.0f)
        {
            if (sampleWidth < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleWidth), "SampleWidth must be at least 2.");
            }

            if (sampleHeight < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(sampleHeight), "SampleHeight must be at least 2.");
            }

            if (destination.Length < sampleWidth * sampleHeight)
            {
                throw new ArgumentException("Destination span is smaller than SampleWidth * SampleHeight.", nameof(destination));
            }

            if (frequency <= 0.0f || float.IsNaN(frequency) || float.IsInfinity(frequency))
            {
                throw new ArgumentOutOfRangeException(nameof(frequency), "Frequency must be finite and greater than zero.");
            }

            int width = sampleWidth;
            int height = sampleHeight;
            float invWidth = 1.0f / (width - 1);
            float invHeight = 1.0f / (height - 1);
            float aspect = (float)(width - 1) / (height - 1);

            for (int sampleY = 0; sampleY < height; sampleY++)
            {
                float normalizedY = sampleY * invHeight;
                int rowOffset = sampleY * width;
                for (int sampleX = 0; sampleX < width; sampleX++)
                {
                    float normalizedX = sampleX * invWidth;
                    float distance = EvaluateWorley(normalizedX * aspect * frequency, normalizedY * frequency, seed, jitter);
                    float value = invertDistance ? 1.0f - distance : distance;

                    if (diagonalSlope != 0.0f)
                    {
                        float gradientBias = (normalizedX + normalizedY) * 0.5f;
                        value = Clamp01(Lerp(value, gradientBias, Clamp01(Math.Abs(diagonalSlope))));
                    }

                    destination[rowOffset + sampleX] = value;
                }
            }
        }

        private static float GradientDot(int gridX, int gridY, int seed, float deltaX, float deltaY)
        {
            int index = (int)(Hash2D(gridX, gridY, seed) & 15u);
            return GradientX[index] * deltaX + GradientY[index] * deltaY;
        }

        private static uint Hash2D(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)seed ^ 0x9E3779B9u;
                h ^= (uint)x * 0x85EBCA6Bu;
                h = (h << 13) | (h >> 19);
                h = h * 5u + 0xE6546B64u;
                h ^= (uint)y * 0xC2B2AE35u;
                h ^= h >> 16;
                h *= 0x85EBCA6Bu;
                h ^= h >> 13;
                h *= 0xC2B2AE35u;
                h ^= h >> 16;
                return h;
            }
        }

        private static int FastFloor(float value)
        {
            int truncated = (int)value;
            return value < truncated ? truncated - 1 : truncated;
        }

        private static float Fade(float t)
        {
            return t * t * t * (t * (t * 6.0f - 15.0f) + 10.0f);
        }

        private static float Lerp(float a, float b, float t)
        {
            return a + (b - a) * t;
        }

        private static float Clamp01(float value)
        {
            if (value < 0.0f)
            {
                return 0.0f;
            }

            if (value > 1.0f)
            {
                return 1.0f;
            }

            return value;
        }
    }
}
