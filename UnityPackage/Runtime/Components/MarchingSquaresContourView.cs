using System;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Platform;
using Reromanlee.MarchingSquares.UnityMesh;
using UnityEngine;

namespace Reromanlee.MarchingSquares.Components
{
    /// <summary>
    /// Renders stitched 1D Marching Squares contour polylines as a crisp RP-agnostic XY quad-ribbon mesh.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class MarchingSquaresContourView : MonoBehaviour
    {
        private readonly MarchingSquaresMeshAdapter _meshAdapter = new MarchingSquaresMeshAdapter(512, 1024);

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _ownedMesh;
        private Material _ownedMaterial;

        /// <summary>
        /// Returns the owned dynamic ribbon mesh managed by this component.
        /// </summary>
        public Mesh ContourMesh
        {
            get { return _ownedMesh; }
        }

        /// <summary>
        /// Ensures required MeshFilter, MeshRenderer, dynamic Mesh, and default vertex-color Material are initialized.
        /// </summary>
        public void EnsureInitialized(Material customMaterial = null)
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
            }

            if (_meshRenderer == null)
            {
                _meshRenderer = GetComponent<MeshRenderer>();
            }

            if (_ownedMesh == null)
            {
                _ownedMesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("MarchingSquaresContourRibbon");
                _meshFilter.sharedMesh = _ownedMesh;
            }

            if (customMaterial != null)
            {
                _meshRenderer.sharedMaterial = customMaterial;
            }
            else if (_meshRenderer.sharedMaterial == null && !MarchingSquaresMaterialFactory.IsHeadless)
            {
                if (_ownedMaterial == null)
                {
                    _ownedMaterial = MarchingSquaresMaterialFactory.CreateVertexColorMaterial("MarchingSquaresContourMaterial");
                }

                _meshRenderer.sharedMaterial = _ownedMaterial;
            }
        }

        /// <summary>
        /// Updates the contour ribbon mesh from an extracted contour buffer.
        /// </summary>
        public void UpdateContours(MarchingSquaresContourBuffer buffer, float halfWidth, float positionZ, Color32 color)
        {
            EnsureInitialized();
            _meshAdapter.UploadContoursAsRibbon(buffer, _ownedMesh, halfWidth, positionZ, color);
        }

        /// <summary>
        /// Clears visible contour geometry without releasing the underlying mesh container.
        /// </summary>
        public void ClearContours()
        {
            if (_ownedMesh != null)
            {
                _ownedMesh.Clear(keepVertexLayout: false);
            }
        }

        /// <summary>
        /// Releases owned mesh and material resources idempotently.
        /// </summary>
        public void ReleaseResources()
        {
            if (_meshFilter != null)
            {
                _meshFilter.sharedMesh = null;
            }

            MarchingSquaresMaterialFactory.DestroyResource(_ownedMesh);
            MarchingSquaresMaterialFactory.DestroyResource(_ownedMaterial);
            _ownedMesh = null;
            _ownedMaterial = null;
        }

        private void OnDestroy()
        {
            ReleaseResources();
        }
    }
}
