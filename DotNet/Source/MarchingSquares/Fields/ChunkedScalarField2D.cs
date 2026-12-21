using System;
using reromanlee.MarchingSquares.Contracts;

namespace reromanlee.MarchingSquares.Fields
{
    /// <summary>
    /// Chunk-partitioned 2D scalar field backed by a single contiguous sample buffer for seam-free incremental updates.
    /// </summary>
    public sealed class ChunkedScalarField2D : IScalarField2D
    {
        private readonly ScalarField2D _backingField;
        private readonly bool[] _dirtyFlags;
        private readonly ChunkCoordinate[] _dirtyQueue;
        private int _dirtyCount;

        /// <summary>
        /// Number of chunks along the X axis.
        /// </summary>
        public int ChunkCountX { get; }

        /// <summary>
        /// Number of chunks along the Y axis.
        /// </summary>
        public int ChunkCountY { get; }

        /// <summary>
        /// Number of Marching Squares cells per chunk edge.
        /// </summary>
        public int ChunkCellSize { get; }

        /// <summary>
        /// Total number of chunks (<see cref="ChunkCountX"/> * <see cref="ChunkCountY"/>).
        /// </summary>
        public int TotalChunkCount => ChunkCountX * ChunkCountY;

        /// <summary>
        /// Number of chunks currently marked dirty and awaiting remeshing.
        /// </summary>
        public int DirtyChunkCount => _dirtyCount;

        /// <summary>
        /// Direct read-only span of currently queued dirty chunk coordinates.
        /// </summary>
        public ReadOnlySpan<ChunkCoordinate> DirtyChunks => new ReadOnlySpan<ChunkCoordinate>(_dirtyQueue, 0, _dirtyCount);

        /// <summary>
        /// Underlying contiguous scalar field shared across all chunks.
        /// </summary>
        public ScalarField2D BackingField => _backingField;

        /// <inheritdoc />
        public int SampleWidth => _backingField.SampleWidth;

        /// <inheritdoc />
        public int SampleHeight => _backingField.SampleHeight;

        /// <inheritdoc />
        public int CellWidth => _backingField.CellWidth;

        /// <inheritdoc />
        public int CellHeight => _backingField.CellHeight;

        /// <summary>
        /// Initializes a chunked scalar field with exact shared-border vertices across adjacent chunks.
        /// </summary>
        public ChunkedScalarField2D(int chunkCountX, int chunkCountY, int chunkCellSize, float initialValue = 0.0f)
        {
            if (chunkCountX < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkCountX), "ChunkCountX must be at least 1.");
            }

            if (chunkCountY < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkCountY), "ChunkCountY must be at least 1.");
            }

            if (chunkCellSize < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkCellSize), "ChunkCellSize must be at least 1.");
            }

            ChunkCountX = chunkCountX;
            ChunkCountY = chunkCountY;
            ChunkCellSize = chunkCellSize;

            int sampleWidth = chunkCountX * chunkCellSize + 1;
            int sampleHeight = chunkCountY * chunkCellSize + 1;
            _backingField = new ScalarField2D(sampleWidth, sampleHeight, initialValue);

            int totalChunks = chunkCountX * chunkCountY;
            _dirtyFlags = new bool[totalChunks];
            _dirtyQueue = new ChunkCoordinate[totalChunks];
            MarkAllChunksDirty();
        }

        /// <inheritdoc />
        public float GetValue(int sampleX, int sampleY)
        {
            return _backingField.GetValue(sampleX, sampleY);
        }

        /// <summary>
        /// Sets a single scalar sample and marks every chunk sharing that vertex dirty.
        /// </summary>
        public bool SetValue(int sampleX, int sampleY, float value)
        {
            if (!_backingField.SetValue(sampleX, sampleY, value))
            {
                return false;
            }

            MarkSampleRegionDirty(sampleX, sampleY, sampleX, sampleY);
            return true;
        }

        /// <summary>
        /// Clears all samples to <paramref name="fillValue"/> and marks every chunk dirty.
        /// </summary>
        public void Clear(float fillValue = 0.0f)
        {
            _backingField.Clear(fillValue);
            MarkAllChunksDirty();
        }

        /// <summary>
        /// Stamps a single brush dab and marks only affected chunks (including shared boundary neighbors) dirty.
        /// </summary>
        public bool ApplyBrush(
            float centerSampleX,
            float centerSampleY,
            float radiusSamples,
            float targetValue,
            BrushShape shape,
            BrushMode mode,
            float strength = 1.0f)
        {
            if (!_backingField.ApplyBrush(
                centerSampleX,
                centerSampleY,
                radiusSamples,
                targetValue,
                shape,
                mode,
                strength,
                out int minX,
                out int minY,
                out int maxX,
                out int maxY))
            {
                return false;
            }

            MarkSampleRegionDirty(minX, minY, maxX, maxY);
            return true;
        }

        /// <summary>
        /// Stamps a continuous brush stroke along the segment from start to end so fast drags leave zero gaps.
        /// </summary>
        public bool ApplyStrokeSegment(
            float startSampleX,
            float startSampleY,
            float endSampleX,
            float endSampleY,
            float radiusSamples,
            float targetValue,
            BrushShape shape,
            BrushMode mode,
            float strength = 1.0f)
        {
            float deltaX = endSampleX - startSampleX;
            float deltaY = endSampleY - startSampleY;
            float distance = (float)Math.Sqrt(deltaX * deltaX + deltaY * deltaY);
            float stepSize = Math.Max(0.35f, radiusSamples * 0.25f);
            int steps = Math.Max(1, (int)Math.Ceiling(distance / stepSize));

            bool anyChanged = false;
            for (int step = 0; step <= steps; step++)
            {
                float t = steps > 0 ? (float)step / steps : 1.0f;
                float sampleX = startSampleX + deltaX * t;
                float sampleY = startSampleY + deltaY * t;
                if (ApplyBrush(sampleX, sampleY, radiusSamples, targetValue, shape, mode, strength))
                {
                    anyChanged = true;
                }
            }

            return anyChanged;
        }

        /// <summary>
        /// Marks every chunk in the grid dirty so the next extraction pass rebuilds all chunks.
        /// </summary>
        public void MarkAllChunksDirty()
        {
            _dirtyCount = 0;
            for (int chunkY = 0; chunkY < ChunkCountY; chunkY++)
            {
                for (int chunkX = 0; chunkX < ChunkCountX; chunkX++)
                {
                    int flatIndex = chunkY * ChunkCountX + chunkX;
                    _dirtyFlags[flatIndex] = true;
                    _dirtyQueue[_dirtyCount++] = new ChunkCoordinate(chunkX, chunkY);
                }
            }
        }

        /// <summary>
        /// Marks all chunks overlapping sample region [<paramref name="minSampleX"/>..<paramref name="maxSampleX"/>] x
        /// [<paramref name="minSampleY"/>..<paramref name="maxSampleY"/>] dirty, including shared chunk-border halos.
        /// </summary>
        public void MarkSampleRegionDirty(int minSampleX, int minSampleY, int maxSampleX, int maxSampleY)
        {
            int clampedMinX = Math.Max(0, Math.Min(SampleWidth - 1, minSampleX));
            int clampedMaxX = Math.Max(0, Math.Min(SampleWidth - 1, maxSampleX));
            int clampedMinY = Math.Max(0, Math.Min(SampleHeight - 1, minSampleY));
            int clampedMaxY = Math.Max(0, Math.Min(SampleHeight - 1, maxSampleY));

            if (clampedMinX > clampedMaxX || clampedMinY > clampedMaxY)
            {
                return;
            }

            // A sample at index k * ChunkCellSize is shared by chunks (k - 1) and k.
            int firstChunkX = Math.Max(0, (clampedMinX - 1) / ChunkCellSize);
            if (clampedMinX == 0)
            {
                firstChunkX = 0;
            }
            int lastChunkX = Math.Min(ChunkCountX - 1, clampedMaxX / ChunkCellSize);

            int firstChunkY = Math.Max(0, (clampedMinY - 1) / ChunkCellSize);
            if (clampedMinY == 0)
            {
                firstChunkY = 0;
            }
            int lastChunkY = Math.Min(ChunkCountY - 1, clampedMaxY / ChunkCellSize);

            for (int chunkY = firstChunkY; chunkY <= lastChunkY; chunkY++)
            {
                for (int chunkX = firstChunkX; chunkX <= lastChunkX; chunkX++)
                {
                    MarkChunkDirty(chunkX, chunkY);
                }
            }
        }

        /// <summary>
        /// Returns true if <paramref name="chunk"/> is currently marked dirty.
        /// </summary>
        public bool IsChunkDirty(ChunkCoordinate chunk)
        {
            ValidateChunk(chunk);
            return _dirtyFlags[chunk.ChunkY * ChunkCountX + chunk.ChunkX];
        }

        /// <summary>
        /// Clears all dirty chunk markers after remeshing completes.
        /// </summary>
        public void ClearDirtyChunks()
        {
            for (int index = 0; index < _dirtyCount; index++)
            {
                ChunkCoordinate coordinate = _dirtyQueue[index];
                _dirtyFlags[coordinate.ChunkY * ChunkCountX + coordinate.ChunkX] = false;
            }

            _dirtyCount = 0;
        }

        /// <summary>
        /// Returns the cell coordinate rectangle owned by <paramref name="chunk"/>.
        /// </summary>
        public void GetChunkCellBounds(
            ChunkCoordinate chunk,
            out int startCellX,
            out int startCellY,
            out int cellWidth,
            out int cellHeight)
        {
            ValidateChunk(chunk);
            startCellX = chunk.ChunkX * ChunkCellSize;
            startCellY = chunk.ChunkY * ChunkCellSize;
            cellWidth = ChunkCellSize;
            cellHeight = ChunkCellSize;
        }

        private void MarkChunkDirty(int chunkX, int chunkY)
        {
            int flatIndex = chunkY * ChunkCountX + chunkX;
            if (_dirtyFlags[flatIndex])
            {
                return;
            }

            _dirtyFlags[flatIndex] = true;
            _dirtyQueue[_dirtyCount++] = new ChunkCoordinate(chunkX, chunkY);
        }

        private void ValidateChunk(ChunkCoordinate chunk)
        {
            if ((uint)chunk.ChunkX >= (uint)ChunkCountX || (uint)chunk.ChunkY >= (uint)ChunkCountY)
            {
                throw new ArgumentOutOfRangeException(nameof(chunk), "Chunk coordinate is outside chunk grid bounds.");
            }
        }
    }
}
