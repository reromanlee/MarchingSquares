using System;
using Reromanlee.MarchingSquares.Contracts;

namespace Reromanlee.MarchingSquares.Extraction
{
    /// <summary>
    /// Caller-owned reusable mesh output and deduplication scratch buffer achieving 0 B steady-state allocations.
    /// </summary>
    public sealed class MarchingSquaresMeshBuffer
    {
        private MarchingSquaresVertex2D[] _vertices;
        private int[] _indices;
        private int _vertexCount;
        private int _indexCount;

        // Generation-stamped vertex lookup arrays for O(1) per-layer reset in indexed mode.
        private int[] _cornerVertexIndices;
        private int[] _cornerStamps;
        private int[] _edgeVertexIndices;
        private int[] _edgeStamps;
        private int _currentStamp;

        /// <summary>
        /// Number of emitted vertices currently stored in the buffer.
        /// </summary>
        public int VertexCount => _vertexCount;

        /// <summary>
        /// Number of emitted triangle indices currently stored in the buffer.
        /// </summary>
        public int IndexCount => _indexCount;

        /// <summary>
        /// Number of emitted triangles (<see cref="IndexCount"/> / 3).
        /// </summary>
        public int TriangleCount => _indexCount / 3;

        /// <summary>
        /// Read-only contiguous span of emitted vertices.
        /// </summary>
        public ReadOnlySpan<MarchingSquaresVertex2D> Vertices => new ReadOnlySpan<MarchingSquaresVertex2D>(_vertices, 0, _vertexCount);

        /// <summary>
        /// Read-only contiguous span of emitted triangle indices.
        /// </summary>
        public ReadOnlySpan<int> Indices => new ReadOnlySpan<int>(_indices, 0, _indexCount);

        /// <summary>
        /// Creates a reusable mesh buffer with optional initial capacities.
        /// </summary>
        public MarchingSquaresMeshBuffer(int initialVertexCapacity = 256, int initialIndexCapacity = 512)
        {
            if (initialVertexCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialVertexCapacity), "Capacity cannot be negative.");
            }

            if (initialIndexCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialIndexCapacity), "Capacity cannot be negative.");
            }

            _vertices = initialVertexCapacity > 0 ? new MarchingSquaresVertex2D[initialVertexCapacity] : Array.Empty<MarchingSquaresVertex2D>();
            _indices = initialIndexCapacity > 0 ? new int[initialIndexCapacity] : Array.Empty<int>();
            _cornerVertexIndices = Array.Empty<int>();
            _cornerStamps = Array.Empty<int>();
            _edgeVertexIndices = Array.Empty<int>();
            _edgeStamps = Array.Empty<int>();
            _currentStamp = 0;
        }

        /// <summary>
        /// Resets vertex and index counts to zero while retaining allocated backing arrays for reuse.
        /// </summary>
        public void Clear()
        {
            _vertexCount = 0;
            _indexCount = 0;
        }

        internal void BeginLayerDeduplication(int cornerSlotCount, int edgeSlotCount)
        {
            if (_cornerVertexIndices.Length < cornerSlotCount)
            {
                int nextSize = NextPowerOfTwo(cornerSlotCount);
                _cornerVertexIndices = new int[nextSize];
                _cornerStamps = new int[nextSize];
            }

            if (_edgeVertexIndices.Length < edgeSlotCount)
            {
                int nextSize = NextPowerOfTwo(edgeSlotCount);
                _edgeVertexIndices = new int[nextSize];
                _edgeStamps = new int[nextSize];
            }

            if (_currentStamp == int.MaxValue)
            {
                Array.Clear(_cornerStamps, 0, _cornerStamps.Length);
                Array.Clear(_edgeStamps, 0, _edgeStamps.Length);
                _currentStamp = 1;
            }
            else
            {
                _currentStamp++;
            }
        }

        internal int GetOrAddCornerVertex(int cornerSlot, in MarchingSquaresVertex2D vertex)
        {
            if (_cornerStamps[cornerSlot] == _currentStamp)
            {
                return _cornerVertexIndices[cornerSlot];
            }

            int vertexIndex = AddVertex(vertex);
            _cornerStamps[cornerSlot] = _currentStamp;
            _cornerVertexIndices[cornerSlot] = vertexIndex;
            return vertexIndex;
        }

        internal int GetOrAddEdgeVertex(int edgeSlot, in MarchingSquaresVertex2D vertex)
        {
            if (_edgeStamps[edgeSlot] == _currentStamp)
            {
                return _edgeVertexIndices[edgeSlot];
            }

            int vertexIndex = AddVertex(vertex);
            _edgeStamps[edgeSlot] = _currentStamp;
            _edgeVertexIndices[edgeSlot] = vertexIndex;
            return vertexIndex;
        }

        internal int AddVertex(in MarchingSquaresVertex2D vertex)
        {
            if (_vertexCount == _vertices.Length)
            {
                int nextCapacity = _vertices.Length == 0 ? 256 : _vertices.Length * 2;
                Array.Resize(ref _vertices, nextCapacity);
            }

            int index = _vertexCount++;
            _vertices[index] = vertex;
            return index;
        }

        internal void AddTriangle(int indexA, int indexB, int indexC)
        {
            if (_indexCount + 3 > _indices.Length)
            {
                int nextCapacity = _indices.Length == 0 ? 512 : _indices.Length * 2;
                while (nextCapacity < _indexCount + 3)
                {
                    nextCapacity *= 2;
                }

                Array.Resize(ref _indices, nextCapacity);
            }

            _indices[_indexCount++] = indexA;
            _indices[_indexCount++] = indexB;
            _indices[_indexCount++] = indexC;
        }

        private static int NextPowerOfTwo(int required)
        {
            int size = 64;
            while (size < required)
            {
                size *= 2;
            }

            return size;
        }
    }
}
