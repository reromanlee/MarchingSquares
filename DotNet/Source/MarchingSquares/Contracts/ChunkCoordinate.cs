using System;

namespace Reromanlee.MarchingSquares.Contracts
{
    /// <summary>
    /// Integer coordinate identifying one chunk inside a chunked scalar field.
    /// </summary>
    public readonly struct ChunkCoordinate : IEquatable<ChunkCoordinate>
    {
        /// <summary>
        /// Zero-based horizontal chunk index.
        /// </summary>
        public int ChunkX { get; }

        /// <summary>
        /// Zero-based vertical chunk index.
        /// </summary>
        public int ChunkY { get; }

        /// <summary>
        /// Initializes a chunk coordinate.
        /// </summary>
        public ChunkCoordinate(int chunkX, int chunkY)
        {
            ChunkX = chunkX;
            ChunkY = chunkY;
        }

        /// <inheritdoc />
        public bool Equals(ChunkCoordinate other)
        {
            return ChunkX == other.ChunkX && ChunkY == other.ChunkY;
        }

        /// <inheritdoc />
        public override bool Equals(object? obj)
        {
            return obj is ChunkCoordinate other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                return (ChunkX * 397) ^ ChunkY;
            }
        }

        /// <summary>
        /// Compares two chunk coordinates for equality.
        /// </summary>
        public static bool operator ==(ChunkCoordinate left, ChunkCoordinate right)
        {
            return left.Equals(right);
        }

        /// <summary>
        /// Compares two chunk coordinates for inequality.
        /// </summary>
        public static bool operator !=(ChunkCoordinate left, ChunkCoordinate right)
        {
            return !left.Equals(right);
        }

        /// <inheritdoc />
        public override string ToString()
        {
            return "(" + ChunkX + ", " + ChunkY + ")";
        }
    }
}
