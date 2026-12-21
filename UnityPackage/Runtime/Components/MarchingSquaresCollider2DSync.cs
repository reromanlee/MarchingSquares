using System;
using System.Collections.Generic;
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Platform;
using UnityEngine;

namespace Reromanlee.MarchingSquares.Components
{
    /// <summary>
    /// Synchronizes a pooled set of Unity <see cref="EdgeCollider2D"/> components from stitched Marching Squares contours.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MarchingSquaresCollider2DSync : MonoBehaviour
    {
        private readonly List<EdgeCollider2D> _colliderPool = new List<EdgeCollider2D>(16);
        private readonly List<Vector2> _pointScratch = new List<Vector2>(128);
        private int _activeColliderCount;

        /// <summary>
        /// Number of currently enabled <see cref="EdgeCollider2D"/> components reflecting live contours.
        /// </summary>
        public int ActiveColliderCount
        {
            get { return _activeColliderCount; }
        }

        /// <summary>
        /// Updates pooled <see cref="EdgeCollider2D"/> paths from <paramref name="contourBuffer"/>.
        /// </summary>
        public void SyncFromContours(MarchingSquaresContourBuffer contourBuffer)
        {
            if (contourBuffer == null)
            {
                throw new ArgumentNullException(nameof(contourBuffer));
            }

            ReadOnlySpan<ContourPolyline> polylines = contourBuffer.Polylines;
            int requiredCount = 0;

            for (int index = 0; index < polylines.Length; index++)
            {
                ContourPolyline line = polylines[index];
                if (line.PointCount < 2)
                {
                    continue;
                }

                EdgeCollider2D collider = GetOrCreateCollider(requiredCount);
                ReadOnlySpan<ContourPoint2D> sourcePoints = contourBuffer.GetPolylinePoints(line);

                _pointScratch.Clear();
                for (int p = 0; p < sourcePoints.Length; p++)
                {
                    _pointScratch.Add(new Vector2(sourcePoints[p].PositionX, sourcePoints[p].PositionY));
                }

                if (line.IsClosedLoop && sourcePoints.Length > 0)
                {
                    _pointScratch.Add(new Vector2(sourcePoints[0].PositionX, sourcePoints[0].PositionY));
                }

                collider.SetPoints(_pointScratch);
                if (!collider.enabled)
                {
                    collider.enabled = true;
                }

                requiredCount++;
            }

            for (int index = requiredCount; index < _colliderPool.Count; index++)
            {
                EdgeCollider2D unused = _colliderPool[index];
                if (unused != null && unused.enabled)
                {
                    unused.enabled = false;
                }
            }

            _activeColliderCount = requiredCount;
        }

        /// <summary>
        /// Disables all pooled <see cref="EdgeCollider2D"/> components without destroying them.
        /// </summary>
        public void ClearColliders()
        {
            for (int index = 0; index < _colliderPool.Count; index++)
            {
                EdgeCollider2D collider = _colliderPool[index];
                if (collider != null && collider.enabled)
                {
                    collider.enabled = false;
                }
            }

            _activeColliderCount = 0;
        }

        /// <summary>
        /// Destroys all pooled collider components owned by this synchronizer idempotently.
        /// </summary>
        public void ReleaseResources()
        {
            for (int index = 0; index < _colliderPool.Count; index++)
            {
                MarchingSquaresMaterialFactory.DestroyResource(_colliderPool[index]);
            }

            _colliderPool.Clear();
            _pointScratch.Clear();
            _activeColliderCount = 0;
        }

        private EdgeCollider2D GetOrCreateCollider(int index)
        {
            while (_colliderPool.Count <= index)
            {
                EdgeCollider2D created = gameObject.AddComponent<EdgeCollider2D>();
                created.enabled = false;
                _colliderPool.Add(created);
            }

            EdgeCollider2D existing = _colliderPool[index];
            if (existing == null)
            {
                existing = gameObject.AddComponent<EdgeCollider2D>();
                _colliderPool[index] = existing;
            }

            return existing;
        }

        private void OnDestroy()
        {
            ReleaseResources();
        }
    }
}
