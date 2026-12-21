using System;
using reromanlee.MarchingSquares.Contracts;
using reromanlee.MarchingSquares.Extraction;
using reromanlee.MarchingSquares.Platform;
using reromanlee.MarchingSquares.UnityMesh;
using UnityEngine;

namespace reromanlee.MarchingSquares.Components
{
    /// <summary>
    /// Manages a fixed grid of child chunk meshes for incremental Marching Squares rendering with deterministic cleanup.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MarchingSquaresChunkView : MonoBehaviour
    {
        private readonly MarchingSquaresMeshAdapter _meshAdapter = new MarchingSquaresMeshAdapter(512, 1024);

        private int _chunkCountX;
        private int _chunkCountY;
        private Mesh[] _chunkMeshes = Array.Empty<Mesh>();
        private MeshRenderer[] _chunkRenderers = Array.Empty<MeshRenderer>();
        private GameObject[] _chunkObjects = Array.Empty<GameObject>();
        private Material _ownedMaterial;

        /// <summary>
        /// Number of managed chunks along X.
        /// </summary>
        public int ChunkCountX
        {
            get { return _chunkCountX; }
        }

        /// <summary>
        /// Number of managed chunks along Y.
        /// </summary>
        public int ChunkCountY
        {
            get { return _chunkCountY; }
        }

        /// <summary>
        /// Initializes or rebuilds the child chunk mesh hierarchy for a chunk grid.
        /// </summary>
        public void Initialize(int chunkCountX, int chunkCountY, Material customMaterial = null)
        {
            if (chunkCountX < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkCountX), "ChunkCountX must be at least 1.");
            }

            if (chunkCountY < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(chunkCountY), "ChunkCountY must be at least 1.");
            }

            ReleaseResources();

            _chunkCountX = chunkCountX;
            _chunkCountY = chunkCountY;

            Material activeMaterial = customMaterial;
            if (activeMaterial == null && !MarchingSquaresMaterialFactory.IsHeadless)
            {
                _ownedMaterial = MarchingSquaresMaterialFactory.CreateVertexColorMaterial("MarchingSquaresChunkMaterial");
                activeMaterial = _ownedMaterial;
            }

            int total = chunkCountX * chunkCountY;
            _chunkMeshes = new Mesh[total];
            _chunkRenderers = new MeshRenderer[total];
            _chunkObjects = new GameObject[total];

            for (int chunkY = 0; chunkY < chunkCountY; chunkY++)
            {
                for (int chunkX = 0; chunkX < chunkCountX; chunkX++)
                {
                    int flatIndex = chunkY * chunkCountX + chunkX;
                    GameObject child = new GameObject("Chunk_" + chunkX + "_" + chunkY);
                    child.transform.SetParent(transform, worldPositionStays: false);

                    MeshFilter filter = child.AddComponent<MeshFilter>();
                    MeshRenderer renderer = child.AddComponent<MeshRenderer>();
                    Mesh mesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("MarchingSquaresChunk_" + chunkX + "_" + chunkY);

                    filter.sharedMesh = mesh;
                    if (activeMaterial != null)
                    {
                        renderer.sharedMaterial = activeMaterial;
                    }

                    _chunkMeshes[flatIndex] = mesh;
                    _chunkRenderers[flatIndex] = renderer;
                    _chunkObjects[flatIndex] = child;
                }
            }
        }

        /// <summary>
        /// Uploads freshly extracted geometry for a single chunk coordinate using a uniform vertex color.
        /// </summary>
        public void UpdateChunkMesh(ChunkCoordinate coordinate, MarchingSquaresMeshBuffer buffer, Color32 uniformColor)
        {
            int flatIndex = ResolveFlatIndex(coordinate);
            _meshAdapter.UploadMesh(buffer, _chunkMeshes[flatIndex], uniformColor);
        }

        /// <summary>
        /// Uploads freshly extracted geometry for a single chunk coordinate using a per-vertex color evaluator.
        /// </summary>
        public void UpdateChunkMesh(
            ChunkCoordinate coordinate,
            MarchingSquaresMeshBuffer buffer,
            MarchingSquaresVertexColorEvaluator colorEvaluator)
        {
            int flatIndex = ResolveFlatIndex(coordinate);
            _meshAdapter.UploadMesh(buffer, _chunkMeshes[flatIndex], colorEvaluator);
        }

        /// <summary>
        /// Returns the owned Mesh instance for <paramref name="coordinate"/>.
        /// </summary>
        public Mesh GetChunkMesh(ChunkCoordinate coordinate)
        {
            return _chunkMeshes[ResolveFlatIndex(coordinate)];
        }

        /// <summary>
        /// Releases all owned child chunk meshes, child objects, and internally created materials idempotently.
        /// </summary>
        public void ReleaseResources()
        {
            for (int i = 0; i < _chunkMeshes.Length; i++)
            {
                MarchingSquaresMaterialFactory.DestroyResource(_chunkMeshes[i]);
            }

            for (int i = 0; i < _chunkObjects.Length; i++)
            {
                MarchingSquaresMaterialFactory.DestroyResource(_chunkObjects[i]);
            }

            MarchingSquaresMaterialFactory.DestroyResource(_ownedMaterial);

            _chunkMeshes = Array.Empty<Mesh>();
            _chunkRenderers = Array.Empty<MeshRenderer>();
            _chunkObjects = Array.Empty<GameObject>();
            _ownedMaterial = null;
            _chunkCountX = 0;
            _chunkCountY = 0;
        }

        private int ResolveFlatIndex(ChunkCoordinate coordinate)
        {
            if ((uint)coordinate.ChunkX >= (uint)_chunkCountX || (uint)coordinate.ChunkY >= (uint)_chunkCountY)
            {
                throw new ArgumentOutOfRangeException(nameof(coordinate), "Chunk coordinate is outside initialized grid bounds.");
            }

            return coordinate.ChunkY * _chunkCountX + coordinate.ChunkX;
        }

        private void OnDestroy()
        {
            ReleaseResources();
        }
    }
}
