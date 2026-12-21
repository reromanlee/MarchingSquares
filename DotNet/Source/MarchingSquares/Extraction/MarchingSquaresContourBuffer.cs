using System;
using Reromanlee.MarchingSquares.Contracts;

namespace Reromanlee.MarchingSquares.Extraction
{
    /// <summary>
    /// Caller-owned reusable 1D contour polyline output and topological stitching scratch buffer (0 B steady-state).
    /// </summary>
    public sealed class MarchingSquaresContourBuffer
    {
        private ContourPoint2D[] _points;
        private ContourPolyline[] _polylines;
        private int _pointCount;
        private int _polylineCount;

        // Topological edge graph scratch arrays indexed by deterministic edge slot IDs.
        private int[] _nextEdge;
        private int[] _prevEdge;
        private int[] _edgePresentStamp;
        private int[] _edgeVisitedStamp;
        private ContourPoint2D[] _edgePositions;
        private int[] _activeEdges;
        private int _activeEdgeCount;
        private int _currentStamp;

        /// <summary>
        /// Total number of contour points across all extracted polylines.
        /// </summary>
        public int PointCount => _pointCount;

        /// <summary>
        /// Total number of extracted contour polylines (closed loops and open chains).
        /// </summary>
        public int PolylineCount => _polylineCount;

        /// <summary>
        /// Read-only span of all emitted contour points.
        /// </summary>
        public ReadOnlySpan<ContourPoint2D> Points => new ReadOnlySpan<ContourPoint2D>(_points, 0, _pointCount);

        /// <summary>
        /// Read-only span of extracted polyline descriptors.
        /// </summary>
        public ReadOnlySpan<ContourPolyline> Polylines => new ReadOnlySpan<ContourPolyline>(_polylines, 0, _polylineCount);

        /// <summary>
        /// Creates a reusable contour buffer with optional initial capacities.
        /// </summary>
        public MarchingSquaresContourBuffer(int initialPointCapacity = 256, int initialPolylineCapacity = 32)
        {
            if (initialPointCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialPointCapacity), "Capacity cannot be negative.");
            }

            if (initialPolylineCapacity < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(initialPolylineCapacity), "Capacity cannot be negative.");
            }

            _points = initialPointCapacity > 0 ? new ContourPoint2D[initialPointCapacity] : Array.Empty<ContourPoint2D>();
            _polylines = initialPolylineCapacity > 0 ? new ContourPolyline[initialPolylineCapacity] : Array.Empty<ContourPolyline>();
            _nextEdge = Array.Empty<int>();
            _prevEdge = Array.Empty<int>();
            _edgePresentStamp = Array.Empty<int>();
            _edgeVisitedStamp = Array.Empty<int>();
            _edgePositions = Array.Empty<ContourPoint2D>();
            _activeEdges = Array.Empty<int>();
            _activeEdgeCount = 0;
            _currentStamp = 0;
        }

        /// <summary>
        /// Resets polyline and point counts to zero while retaining backing arrays for reuse.
        /// </summary>
        public void Clear()
        {
            _pointCount = 0;
            _polylineCount = 0;
        }

        /// <summary>
        /// Returns the point span belonging to <paramref name="polyline"/>.
        /// </summary>
        public ReadOnlySpan<ContourPoint2D> GetPolylinePoints(in ContourPolyline polyline)
        {
            return new ReadOnlySpan<ContourPoint2D>(_points, polyline.StartIndex, polyline.PointCount);
        }

        internal void BeginEdgeGraph(int edgeSlotCount)
        {
            if (_nextEdge.Length < edgeSlotCount)
            {
                int size = NextPowerOfTwo(edgeSlotCount);
                _nextEdge = new int[size];
                _prevEdge = new int[size];
                _edgePresentStamp = new int[size];
                _edgeVisitedStamp = new int[size];
                _edgePositions = new ContourPoint2D[size];
            }

            if (_currentStamp == int.MaxValue)
            {
                Array.Clear(_edgePresentStamp, 0, _edgePresentStamp.Length);
                Array.Clear(_edgeVisitedStamp, 0, _edgeVisitedStamp.Length);
                _currentStamp = 1;
            }
            else
            {
                _currentStamp++;
            }

            _activeEdgeCount = 0;
        }

        internal void RegisterDirectedSegment(int startEdgeId, in ContourPoint2D startPoint, int endEdgeId, in ContourPoint2D endPoint)
        {
            EnsureEdgeSlotInitialized(startEdgeId, startPoint);
            EnsureEdgeSlotInitialized(endEdgeId, endPoint);
            _nextEdge[startEdgeId] = endEdgeId;
            _prevEdge[endEdgeId] = startEdgeId;
        }

        internal void StitchPolylines(int layerIndex)
        {
            // Pass 1: Trace open chains starting at boundary edges with no predecessor.
            for (int index = 0; index < _activeEdgeCount; index++)
            {
                int startEdge = _activeEdges[index];
                if (_edgeVisitedStamp[startEdge] == _currentStamp)
                {
                    continue;
                }

                if (_prevEdge[startEdge] >= 0 || _nextEdge[startEdge] < 0)
                {
                    continue;
                }

                TraceChain(startEdge, isClosedLoop: false, layerIndex);
            }

            // Pass 2: Trace remaining cycles as closed contour loops.
            for (int index = 0; index < _activeEdgeCount; index++)
            {
                int startEdge = _activeEdges[index];
                if (_edgeVisitedStamp[startEdge] == _currentStamp)
                {
                    continue;
                }

                if (_nextEdge[startEdge] < 0)
                {
                    continue;
                }

                TraceChain(startEdge, isClosedLoop: true, layerIndex);
            }
        }

        private void TraceChain(int startEdge, bool isClosedLoop, int layerIndex)
        {
            int polylineStart = _pointCount;
            int current = startEdge;
            bool closedObserved = false;

            while (current >= 0)
            {
                if (_edgeVisitedStamp[current] == _currentStamp)
                {
                    if (current == startEdge)
                    {
                        closedObserved = true;
                    }
                    break;
                }

                _edgeVisitedStamp[current] = _currentStamp;
                AppendPointDeduplicated(polylineStart, _edgePositions[current]);
                current = _nextEdge[current];
            }

            bool finalClosed = isClosedLoop || closedObserved;
            int emittedCount = _pointCount - polylineStart;

            if (finalClosed && emittedCount > 2)
            {
                ContourPoint2D first = _points[polylineStart];
                ContourPoint2D last = _points[_pointCount - 1];
                if (AreNear(first, last))
                {
                    _pointCount--;
                    emittedCount--;
                }
            }

            int minimumPoints = finalClosed ? 3 : 2;
            if (emittedCount < minimumPoints)
            {
                _pointCount = polylineStart;
                return;
            }

            AddPolyline(new ContourPolyline(polylineStart, emittedCount, finalClosed, layerIndex));
        }

        private void EnsureEdgeSlotInitialized(int edgeId, in ContourPoint2D position)
        {
            if (_edgePresentStamp[edgeId] == _currentStamp)
            {
                return;
            }

            _edgePresentStamp[edgeId] = _currentStamp;
            _nextEdge[edgeId] = -1;
            _prevEdge[edgeId] = -1;
            _edgePositions[edgeId] = position;

            if (_activeEdgeCount == _activeEdges.Length)
            {
                int nextCapacity = _activeEdges.Length == 0 ? 256 : _activeEdges.Length * 2;
                Array.Resize(ref _activeEdges, nextCapacity);
            }

            _activeEdges[_activeEdgeCount++] = edgeId;
        }

        private void AppendPointDeduplicated(int polylineStart, in ContourPoint2D point)
        {
            if (_pointCount > polylineStart && AreNear(_points[_pointCount - 1], point))
            {
                return;
            }

            if (_pointCount == _points.Length)
            {
                int nextCapacity = _points.Length == 0 ? 256 : _points.Length * 2;
                Array.Resize(ref _points, nextCapacity);
            }

            _points[_pointCount++] = point;
        }

        private void AddPolyline(in ContourPolyline polyline)
        {
            if (_polylineCount == _polylines.Length)
            {
                int nextCapacity = _polylines.Length == 0 ? 32 : _polylines.Length * 2;
                Array.Resize(ref _polylines, nextCapacity);
            }

            _polylines[_polylineCount++] = polyline;
        }

        private static bool AreNear(in ContourPoint2D a, in ContourPoint2D b)
        {
            float dx = a.PositionX - b.PositionX;
            float dy = a.PositionY - b.PositionY;
            return (dx * dx + dy * dy) <= 1e-10f;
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
