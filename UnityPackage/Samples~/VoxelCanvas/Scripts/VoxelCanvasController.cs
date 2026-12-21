using System;
using System.Collections.Generic;
using Reromanlee.MarchingSquares.Chunking;
using Reromanlee.MarchingSquares.Components;
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Fields;
using Reromanlee.MarchingSquares.Platform;
using UnityEngine;

namespace Reromanlee.MarchingSquares.Samples.VoxelCanvas
{
    /// <summary>
    /// Interactive 2D chunked voxel and scalar field painting showcase demonstrating incremental Marching Squares remeshing.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VoxelCanvasController : MonoBehaviour
    {
        public const int DefaultChunkCountX = 6;
        public const int DefaultChunkCountY = 6;
        public const int DefaultChunkCellSize = 16;
        public const float DefaultCellWorldSize = 0.125f;
        private const int MaxPhysicsBalls = 12;

        [SerializeField] private Camera _canvasCamera;
        [SerializeField] private BrushShape _brushShape = BrushShape.Circle;
        [SerializeField] private BrushMode _brushMode = BrushMode.SmoothFalloff;
        [SerializeField] private float _brushRadiusCells = 4.5f;
        [SerializeField] private float _isoLevel = 0.5f;
        [SerializeField] private bool _useLinearInterpolation = true;
        [SerializeField] private bool _showContours = true;
        [SerializeField] private bool _showChunkOverlay = true;
        [SerializeField] private bool _enableCollider2D = false;

        private ChunkedScalarField2D _chunkedField;
        private ChunkedMarchingSquares _chunkExtractor;
        private MarchingSquaresContourBuffer _fullContourBuffer;

        private MarchingSquaresChunkView _chunkView;
        private MarchingSquaresContourView _contourView;
        private MarchingSquaresCollider2DSync _colliderSync;
        private VoxelCanvasChunkOverlay _chunkOverlay;

        private readonly Queue<GameObject> _physicsBalls = new Queue<GameObject>(MaxPhysicsBalls);
        private Mesh _ballMesh;
        private Material _ballMaterial;

        private float _originX;
        private float _originY;
        private int _lastRemeshedChunkCount;
        private int _randomSeed = 1042;
        private bool _isInitialized;

        public event Action StateChanged;

        public Camera CanvasCamera
        {
            get { return _canvasCamera; }
            set { _canvasCamera = value; }
        }

        public BrushShape ActiveBrushShape
        {
            get { return _brushShape; }
            set
            {
                if (_brushShape != value)
                {
                    _brushShape = value;
                    NotifyStateChanged();
                }
            }
        }

        public BrushMode ActiveBrushMode
        {
            get { return _brushMode; }
            set
            {
                if (_brushMode != value)
                {
                    _brushMode = value;
                    NotifyStateChanged();
                }
            }
        }

        public float BrushRadiusCells
        {
            get { return _brushRadiusCells; }
            set
            {
                float clamped = Mathf.Clamp(value, 1.0f, 14.0f);
                if (Mathf.Abs(_brushRadiusCells - clamped) > 1e-4f)
                {
                    _brushRadiusCells = clamped;
                    NotifyStateChanged();
                }
            }
        }

        public float BrushRadiusWorld
        {
            get { return _brushRadiusCells * DefaultCellWorldSize; }
        }

        public float IsoLevel
        {
            get { return _isoLevel; }
            set
            {
                float clamped = Mathf.Clamp(value, 0.1f, 0.9f);
                if (Mathf.Abs(_isoLevel - clamped) > 1e-4f)
                {
                    _isoLevel = clamped;
                    RebuildAllChunks();
                }
            }
        }

        public bool UseLinearInterpolation
        {
            get { return _useLinearInterpolation; }
            set
            {
                if (_useLinearInterpolation != value)
                {
                    _useLinearInterpolation = value;
                    RebuildAllChunks();
                }
            }
        }

        public bool ShowContours
        {
            get { return _showContours; }
            set
            {
                if (_showContours != value)
                {
                    _showContours = value;
                    RefreshContoursAndColliders();
                    NotifyStateChanged();
                }
            }
        }

        public bool ShowChunkOverlay
        {
            get { return _showChunkOverlay; }
            set
            {
                if (_showChunkOverlay != value)
                {
                    _showChunkOverlay = value;
                    if (_chunkOverlay != null)
                    {
                        _chunkOverlay.ShowChunkGrid = value;
                    }
                    NotifyStateChanged();
                }
            }
        }

        public bool EnableCollider2D
        {
            get { return _enableCollider2D; }
            set
            {
                if (_enableCollider2D != value)
                {
                    _enableCollider2D = value;
                    RefreshContoursAndColliders();
                    NotifyStateChanged();
                }
            }
        }

        public int LastRemeshedChunkCount
        {
            get { return _lastRemeshedChunkCount; }
        }

        public int TotalChunkCount
        {
            get { return _chunkedField != null ? _chunkedField.TotalChunkCount : DefaultChunkCountX * DefaultChunkCountY; }
        }

        public int ActiveColliderCount
        {
            get { return _colliderSync != null ? _colliderSync.ActiveColliderCount : 0; }
        }

        public void EnsureInitialized()
        {
            if (_isInitialized)
            {
                return;
            }

            _chunkedField = new ChunkedScalarField2D(DefaultChunkCountX, DefaultChunkCountY, DefaultChunkCellSize, 0.0f);
            _chunkExtractor = new ChunkedMarchingSquares(1024, 2048, 512);
            _fullContourBuffer = new MarchingSquaresContourBuffer(4096, 128);

            float worldWidth = _chunkedField.CellWidth * DefaultCellWorldSize;
            float worldHeight = _chunkedField.CellHeight * DefaultCellWorldSize;
            _originX = -worldWidth * 0.5f + 1.3f;
            _originY = -worldHeight * 0.5f;

            EnsureCamera();

            GameObject chunksHost = GetOrCreateChild("Chunks");
            _chunkView = GetOrAdd<MarchingSquaresChunkView>(chunksHost);
            _chunkView.Initialize(DefaultChunkCountX, DefaultChunkCountY);

            GameObject contoursHost = GetOrCreateChild("Contours");
            _contourView = GetOrAdd<MarchingSquaresContourView>(contoursHost);
            _contourView.EnsureInitialized();

            GameObject collidersHost = GetOrCreateChild("Colliders2D");
            _colliderSync = GetOrAdd<MarchingSquaresCollider2DSync>(collidersHost);

            GameObject overlayHost = GetOrCreateChild("ChunkOverlay");
            _chunkOverlay = GetOrAdd<VoxelCanvasChunkOverlay>(overlayHost);
            _chunkOverlay.Initialize(
                DefaultChunkCountX,
                DefaultChunkCountY,
                DefaultChunkCellSize * DefaultCellWorldSize,
                _originX,
                _originY);
            _chunkOverlay.ShowChunkGrid = _showChunkOverlay;

            _isInitialized = true;
            SeedStarterArtwork();
        }

        public void PaintWorldPoint(Vector2 worldPosition, bool erase)
        {
            EnsureInitialized();
            float sampleX = (worldPosition.x - _originX) / DefaultCellWorldSize;
            float sampleY = (worldPosition.y - _originY) / DefaultCellWorldSize;
            float targetValue = erase ? 0.0f : 1.0f;

            if (_chunkedField.ApplyBrush(sampleX, sampleY, _brushRadiusCells, targetValue, _brushShape, _brushMode, 1.0f))
            {
                ProcessDirtyChunks(highlightFlash: true);
            }
        }

        public void PaintWorldStroke(Vector2 startWorld, Vector2 endWorld, bool erase)
        {
            EnsureInitialized();
            float startX = (startWorld.x - _originX) / DefaultCellWorldSize;
            float startY = (startWorld.y - _originY) / DefaultCellWorldSize;
            float endX = (endWorld.x - _originX) / DefaultCellWorldSize;
            float endY = (endWorld.y - _originY) / DefaultCellWorldSize;
            float targetValue = erase ? 0.0f : 1.0f;

            if (_chunkedField.ApplyStrokeSegment(startX, startY, endX, endY, _brushRadiusCells, targetValue, _brushShape, _brushMode, 1.0f))
            {
                ProcessDirtyChunks(highlightFlash: true);
            }
        }

        public void UpdateCursorOverlay(bool visible, Vector2 worldPosition, bool isErasing)
        {
            if (_chunkOverlay != null)
            {
                _chunkOverlay.SetCursor(visible, worldPosition, BrushRadiusWorld, _brushShape, isErasing);
            }
        }

        public void ClearCanvas()
        {
            EnsureInitialized();
            _chunkedField.Clear(0.0f);
            ProcessDirtyChunks(highlightFlash: false);
        }

        public void FillCanvas()
        {
            EnsureInitialized();
            _chunkedField.Clear(1.0f);
            ProcessDirtyChunks(highlightFlash: false);
        }

        public void RandomizeCanvas()
        {
            EnsureInitialized();
            _randomSeed = unchecked((_randomSeed * 1664525) + 1013904223) & 0x7FFFF;
            _chunkedField.BackingField.FillFbmNoise(_randomSeed, frequency: 2.6f, octaves: 4, domainWarpStrength: 0.25f);
            _chunkedField.MarkAllChunksDirty();
            ProcessDirtyChunks(highlightFlash: false);
        }

        public void SpawnPhysicsBall()
        {
            EnsureInitialized();
            if (!_enableCollider2D)
            {
                _enableCollider2D = true;
                RefreshContoursAndColliders();
            }

            while (_physicsBalls.Count >= MaxPhysicsBalls)
            {
                GameObject oldest = _physicsBalls.Dequeue();
                MarchingSquaresMaterialFactory.DestroyResource(oldest);
            }

            EnsureBallAssets();

            float worldWidth = _chunkedField.CellWidth * DefaultCellWorldSize;
            float worldHeight = _chunkedField.CellHeight * DefaultCellWorldSize;
            float spawnX = _originX + worldWidth * 0.5f + Mathf.Sin(Time.time * 3.1f) * 1.4f;
            float spawnY = _originY + worldHeight - 0.8f;

            GameObject ball = new GameObject("VoxelTestBall");
            ball.transform.SetParent(transform, worldPositionStays: true);
            ball.transform.position = new Vector3(spawnX, spawnY, -0.04f);

            MeshFilter filter = ball.AddComponent<MeshFilter>();
            MeshRenderer renderer = ball.AddComponent<MeshRenderer>();
            filter.sharedMesh = _ballMesh;
            if (_ballMaterial != null)
            {
                renderer.sharedMaterial = _ballMaterial;
            }

            CircleCollider2D collider = ball.AddComponent<CircleCollider2D>();
            collider.radius = 0.28f;

            Rigidbody2D body = ball.AddComponent<Rigidbody2D>();
            body.gravityScale = 1.35f;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            _physicsBalls.Enqueue(ball);
            NotifyStateChanged();
        }

        public void ClearPhysicsBalls()
        {
            while (_physicsBalls.Count > 0)
            {
                MarchingSquaresMaterialFactory.DestroyResource(_physicsBalls.Dequeue());
            }
        }

        private void SeedStarterArtwork()
        {
            _chunkedField.Clear(0.0f);

            // Paint a bowl-shaped smooth terrain arc plus a crisp voxel island so users immediately see Marching Squares.
            _chunkedField.ApplyStrokeSegment(16.0f, 34.0f, 38.0f, 22.0f, 6.5f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f);
            _chunkedField.ApplyStrokeSegment(38.0f, 22.0f, 64.0f, 22.0f, 6.5f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f);
            _chunkedField.ApplyStrokeSegment(64.0f, 22.0f, 82.0f, 36.0f, 6.5f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f);

            // Carve an organic cave window inside the lower-left mass.
            _chunkedField.ApplyBrush(26.0f, 29.0f, 3.0f, 0.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f);

            // Upper-center floating island + crisp binary square terrace on the right.
            _chunkedField.ApplyStrokeSegment(34.0f, 62.0f, 52.0f, 68.0f, 5.5f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f);
            _chunkedField.ApplyBrush(72.0f, 64.0f, 5.5f, 1.0f, BrushShape.Square, BrushMode.BinaryVoxel, 1.0f);
            _chunkedField.ApplyBrush(72.0f, 64.0f, 2.2f, 0.0f, BrushShape.Square, BrushMode.BinaryVoxel, 1.0f);

            _chunkedField.MarkAllChunksDirty();
            ProcessDirtyChunks(highlightFlash: false);
        }

        private void RebuildAllChunks()
        {
            EnsureInitialized();
            _chunkedField.MarkAllChunksDirty();
            ProcessDirtyChunks(highlightFlash: false);
        }

        private void ProcessDirtyChunks(bool highlightFlash)
        {
            MarchingSquaresOptions options = BuildOptions();
            _lastRemeshedChunkCount = _chunkExtractor.ProcessDirtyChunks(_chunkedField, options, extractContours: false, (coord, meshBuffer, _) =>
            {
                _chunkView.UpdateChunkMesh(coord, meshBuffer, EvaluateVoxelVertexColor);
                if (highlightFlash && _chunkOverlay != null)
                {
                    _chunkOverlay.TriggerChunkFlash(coord);
                }
            });

            RefreshContoursAndColliders();
            NotifyStateChanged();
        }

        private void RefreshContoursAndColliders()
        {
            if (!_showContours && !_enableCollider2D)
            {
                _contourView.ClearContours();
                _colliderSync.ClearColliders();
                return;
            }

            MarchingSquaresContourExtractor.ExtractContours(_chunkedField, BuildOptions(), _fullContourBuffer);

            if (_showContours)
            {
                _contourView.UpdateContours(_fullContourBuffer, halfWidth: 0.032f, positionZ: -0.025f, new Color32(246, 232, 224, 245));
            }
            else
            {
                _contourView.ClearContours();
            }

            if (_enableCollider2D)
            {
                _colliderSync.SyncFromContours(_fullContourBuffer);
            }
            else
            {
                _colliderSync.ClearColliders();
            }
        }

        private MarchingSquaresOptions BuildOptions()
        {
            return new MarchingSquaresOptions(
                isoLevel: _isoLevel,
                cellSize: DefaultCellWorldSize,
                originX: _originX,
                originY: _originY,
                useLinearInterpolation: _useLinearInterpolation,
                saddleMode: SaddleDisambiguationMode.AsymptoticDecider,
                shadingMode: MeshShadingMode.IndexedSharedVertices,
                positionZ: 0.0f,
                layerIndex: 0);
        }

        private static Color32 EvaluateVoxelVertexColor(in MarchingSquaresVertex2D vertex)
        {
            float t = Mathf.Clamp01(0.45f * vertex.NormalizedU + 0.55f * vertex.NormalizedV);
            Color low = new Color(0.24f, 0.14f, 0.34f, 1.0f);
            Color mid = new Color(0.50f, 0.20f, 0.35f, 1.0f);
            Color high = new Color(0.76f, 0.30f, 0.30f, 1.0f);
            return t < 0.5f ? Color.LerpUnclamped(low, mid, t * 2.0f) : Color.LerpUnclamped(mid, high, (t - 0.5f) * 2.0f);
        }

        private void EnsureCamera()
        {
            if (_canvasCamera == null)
            {
                _canvasCamera = Camera.main;
            }

            if (_canvasCamera != null)
            {
                _canvasCamera.orthographic = true;
                _canvasCamera.orthographicSize = 6.75f;
                _canvasCamera.transform.position = new Vector3(0.0f, 0.0f, -10.0f);
                _canvasCamera.transform.rotation = Quaternion.identity;
                _canvasCamera.clearFlags = CameraClearFlags.SolidColor;
                _canvasCamera.backgroundColor = new Color(0.07f, 0.06f, 0.10f, 1.0f);
            }
        }

        private void EnsureBallAssets()
        {
            if (_ballMesh == null)
            {
                _ballMesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("VoxelTestBallDisc");
                const int segments = 20;
                Vector3[] verts = new Vector3[segments + 1];
                Color32[] colors = new Color32[segments + 1];
                int[] tris = new int[segments * 3];

                verts[0] = Vector3.zero;
                colors[0] = new Color32(255, 224, 130, 255);
                for (int i = 0; i < segments; i++)
                {
                    float angle = (i / (float)segments) * Mathf.PI * 2.0f;
                    verts[i + 1] = new Vector3(Mathf.Cos(angle) * 0.28f, Mathf.Sin(angle) * 0.28f, 0.0f);
                    colors[i + 1] = new Color32(242, 165, 84, 255);
                    tris[i * 3] = 0;
                    tris[i * 3 + 1] = ((i + 1) % segments) + 1;
                    tris[i * 3 + 2] = i + 1;
                }

                _ballMesh.vertices = verts;
                _ballMesh.colors32 = colors;
                _ballMesh.triangles = tris;
                _ballMesh.RecalculateBounds();
            }

            if (_ballMaterial == null && !MarchingSquaresMaterialFactory.IsHeadless)
            {
                _ballMaterial = MarchingSquaresMaterialFactory.CreateVertexColorMaterial("VoxelTestBallMaterial");
            }
        }

        private GameObject GetOrCreateChild(string childName)
        {
            Transform existing = transform.Find(childName);
            if (existing != null)
            {
                return existing.gameObject;
            }

            GameObject created = new GameObject(childName);
            created.transform.SetParent(transform, worldPositionStays: false);
            return created;
        }

        private static T GetOrAdd<T>(GameObject target) where T : Component
        {
            T component = target.GetComponent<T>();
            return component != null ? component : target.AddComponent<T>();
        }

        private void NotifyStateChanged()
        {
            Action handler = StateChanged;
            if (handler != null)
            {
                handler();
            }
        }

        private void Start()
        {
            EnsureInitialized();
        }

        private void OnDestroy()
        {
            ClearPhysicsBalls();
            MarchingSquaresMaterialFactory.DestroyResource(_ballMesh);
            MarchingSquaresMaterialFactory.DestroyResource(_ballMaterial);
            _ballMesh = null;
            _ballMaterial = null;
        }
    }
}
