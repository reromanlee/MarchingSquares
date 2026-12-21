using System;
using System.Runtime.InteropServices;
using reromanlee.MarchingSquares.Contracts;
using reromanlee.MarchingSquares.Platform;
using UnityEngine;
using UnityEngine.Rendering;

namespace reromanlee.MarchingSquares.Samples.VoxelCanvas
{
    /// <summary>
    /// Renders chunk grid boundaries, fading dirty-chunk remesh flashes, and the active pointer brush cursor ring.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class VoxelCanvasChunkOverlay : MonoBehaviour
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct OverlayVertex
        {
            public Vector3 Position;
            public Color32 Color;
            public Vector2 Uv;
        }

        private static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };

        private const MeshUpdateFlags UploadFlags =
            MeshUpdateFlags.DontValidateIndices |
            MeshUpdateFlags.DontRecalculateBounds |
            MeshUpdateFlags.DontNotifyMeshUsers;

        private const float FlashDurationSeconds = 0.45f;
        private const int CursorSegments = 32;

        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _overlayMesh;
        private Material _overlayMaterial;

        private OverlayVertex[] _vertices = new OverlayVertex[1024];
        private int[] _indices = new int[2048];
        private int _vertexCount;
        private int _indexCount;

        private int _chunkCountX;
        private int _chunkCountY;
        private float _chunkWorldSize;
        private float _originX;
        private float _originY;
        private float[] _chunkFlashTimers = Array.Empty<float>();

        private bool _showChunkGrid = true;
        private bool _hasCursor;
        private Vector2 _cursorWorldPos;
        private float _cursorWorldRadius;
        private BrushShape _cursorShape;
        private bool _cursorIsErasing;
        private bool _isDirty = true;

        public bool ShowChunkGrid
        {
            get { return _showChunkGrid; }
            set
            {
                if (_showChunkGrid != value)
                {
                    _showChunkGrid = value;
                    _isDirty = true;
                }
            }
        }

        public void Initialize(int chunkCountX, int chunkCountY, float chunkWorldSize, float originX, float originY)
        {
            _chunkCountX = chunkCountX;
            _chunkCountY = chunkCountY;
            _chunkWorldSize = chunkWorldSize;
            _originX = originX;
            _originY = originY;
            _chunkFlashTimers = new float[chunkCountX * chunkCountY];

            EnsureComponents();
            _isDirty = true;
            RebuildOverlayMesh();
        }

        public void TriggerChunkFlash(ChunkCoordinate coordinate)
        {
            if ((uint)coordinate.ChunkX >= (uint)_chunkCountX || (uint)coordinate.ChunkY >= (uint)_chunkCountY)
            {
                return;
            }

            _chunkFlashTimers[coordinate.ChunkY * _chunkCountX + coordinate.ChunkX] = FlashDurationSeconds;
            _isDirty = true;
        }

        public void SetCursor(bool visible, Vector2 worldPosition, float worldRadius, BrushShape shape, bool isErasing)
        {
            _hasCursor = visible;
            _cursorWorldPos = worldPosition;
            _cursorWorldRadius = worldRadius;
            _cursorShape = shape;
            _cursorIsErasing = isErasing;
            _isDirty = true;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            bool anyActive = false;
            for (int i = 0; i < _chunkFlashTimers.Length; i++)
            {
                if (_chunkFlashTimers[i] > 0.0f)
                {
                    _chunkFlashTimers[i] = Mathf.Max(0.0f, _chunkFlashTimers[i] - deltaTime);
                    anyActive = true;
                }
            }

            if (anyActive || _isDirty)
            {
                RebuildOverlayMesh();
                _isDirty = false;
            }
        }

        public void RebuildOverlayMesh()
        {
            EnsureComponents();
            if (_overlayMesh == null)
            {
                return;
            }

            _vertexCount = 0;
            _indexCount = 0;

            float totalWidth = _chunkCountX * _chunkWorldSize;
            float totalHeight = _chunkCountY * _chunkWorldSize;
            float overlayZ = -0.08f;

            // Outer canvas border.
            Color32 borderColor = new Color32(150, 145, 175, 160);
            AddLine(_originX, _originY, _originX + totalWidth, _originY, 0.024f, overlayZ, borderColor);
            AddLine(_originX + totalWidth, _originY, _originX + totalWidth, _originY + totalHeight, 0.024f, overlayZ, borderColor);
            AddLine(_originX + totalWidth, _originY + totalHeight, _originX, _originY + totalHeight, 0.024f, overlayZ, borderColor);
            AddLine(_originX, _originY + totalHeight, _originX, _originY, 0.024f, overlayZ, borderColor);

            if (_showChunkGrid)
            {
                Color32 gridColor = new Color32(120, 125, 155, 70);
                for (int cx = 1; cx < _chunkCountX; cx++)
                {
                    float x = _originX + cx * _chunkWorldSize;
                    AddLine(x, _originY, x, _originY + totalHeight, 0.012f, overlayZ, gridColor);
                }

                for (int cy = 1; cy < _chunkCountY; cy++)
                {
                    float y = _originY + cy * _chunkWorldSize;
                    AddLine(_originX, y, _originX + totalWidth, y, 0.012f, overlayZ, gridColor);
                }

                // Highlight recently remeshed chunks with a warm pulsing border + soft fill.
                for (int cy = 0; cy < _chunkCountY; cy++)
                {
                    for (int cx = 0; cx < _chunkCountX; cx++)
                    {
                        float remaining = _chunkFlashTimers[cy * _chunkCountX + cx];
                        if (remaining <= 0.0f)
                        {
                            continue;
                        }

                        float ratio = remaining / FlashDurationSeconds;
                        byte fillAlpha = (byte)Mathf.RoundToInt(ratio * 48.0f);
                        byte edgeAlpha = (byte)Mathf.RoundToInt(ratio * 210.0f);
                        float x0 = _originX + cx * _chunkWorldSize;
                        float y0 = _originY + cy * _chunkWorldSize;
                        float x1 = x0 + _chunkWorldSize;
                        float y1 = y0 + _chunkWorldSize;

                        AddQuad(x0, y0, x1, y1, overlayZ + 0.01f, new Color32(250, 175, 85, fillAlpha));
                        Color32 flashBorder = new Color32(255, 196, 102, edgeAlpha);
                        AddLine(x0, y0, x1, y0, 0.02f, overlayZ - 0.005f, flashBorder);
                        AddLine(x1, y0, x1, y1, 0.02f, overlayZ - 0.005f, flashBorder);
                        AddLine(x1, y1, x0, y1, 0.02f, overlayZ - 0.005f, flashBorder);
                        AddLine(x0, y1, x0, y0, 0.02f, overlayZ - 0.005f, flashBorder);
                    }
                }
            }

            if (_hasCursor && _cursorWorldRadius > 0.01f)
            {
                Color32 cursorColor = _cursorIsErasing
                    ? new Color32(248, 114, 114, 220)
                    : new Color32(126, 232, 200, 220);

                float cursorZ = overlayZ - 0.015f;
                if (_cursorShape == BrushShape.Square)
                {
                    float r = _cursorWorldRadius;
                    float cx = _cursorWorldPos.x;
                    float cy = _cursorWorldPos.y;
                    AddLine(cx - r, cy - r, cx + r, cy - r, 0.022f, cursorZ, cursorColor);
                    AddLine(cx + r, cy - r, cx + r, cy + r, 0.022f, cursorZ, cursorColor);
                    AddLine(cx + r, cy + r, cx - r, cy + r, 0.022f, cursorZ, cursorColor);
                    AddLine(cx - r, cy + r, cx - r, cy - r, 0.022f, cursorZ, cursorColor);
                }
                else
                {
                    float step = (Mathf.PI * 2.0f) / CursorSegments;
                    for (int s = 0; s < CursorSegments; s++)
                    {
                        float a0 = s * step;
                        float a1 = (s + 1) * step;
                        float x0 = _cursorWorldPos.x + Mathf.Cos(a0) * _cursorWorldRadius;
                        float y0 = _cursorWorldPos.y + Mathf.Sin(a0) * _cursorWorldRadius;
                        float x1 = _cursorWorldPos.x + Mathf.Cos(a1) * _cursorWorldRadius;
                        float y1 = _cursorWorldPos.y + Mathf.Sin(a1) * _cursorWorldRadius;
                        AddLine(x0, y0, x1, y1, 0.022f, cursorZ, cursorColor);
                    }
                }
            }

            if (_indexCount == 0)
            {
                _overlayMesh.Clear(keepVertexLayout: false);
                return;
            }

            _overlayMesh.SetVertexBufferParams(_vertexCount, Layout);
            _overlayMesh.SetVertexBufferData(_vertices, 0, 0, _vertexCount, 0, UploadFlags);
            _overlayMesh.SetIndexBufferParams(_indexCount, IndexFormat.UInt32);
            _overlayMesh.SetIndexBufferData(_indices, 0, 0, _indexCount, UploadFlags);
            _overlayMesh.subMeshCount = 1;
            _overlayMesh.SetSubMesh(0, new SubMeshDescriptor(0, _indexCount, MeshTopology.Triangles), UploadFlags);
            _overlayMesh.bounds = new Bounds(
                new Vector3(_originX + totalWidth * 0.5f, _originY + totalHeight * 0.5f, overlayZ),
                new Vector3(totalWidth + 2.0f, totalHeight + 2.0f, 1.0f));
        }

        private void AddQuad(float x0, float y0, float x1, float y1, float z, Color32 color)
        {
            EnsureCapacity(_vertexCount + 4, _indexCount + 6);
            int baseIdx = _vertexCount;
            _vertices[_vertexCount++] = new OverlayVertex { Position = new Vector3(x0, y0, z), Color = color, Uv = Vector2.zero };
            _vertices[_vertexCount++] = new OverlayVertex { Position = new Vector3(x0, y1, z), Color = color, Uv = Vector2.up };
            _vertices[_vertexCount++] = new OverlayVertex { Position = new Vector3(x1, y1, z), Color = color, Uv = Vector2.one };
            _vertices[_vertexCount++] = new OverlayVertex { Position = new Vector3(x1, y0, z), Color = color, Uv = Vector2.right };

            _indices[_indexCount++] = baseIdx;
            _indices[_indexCount++] = baseIdx + 1;
            _indices[_indexCount++] = baseIdx + 2;
            _indices[_indexCount++] = baseIdx;
            _indices[_indexCount++] = baseIdx + 2;
            _indices[_indexCount++] = baseIdx + 3;
        }

        private void AddLine(float x0, float y0, float x1, float y1, float halfWidth, float z, Color32 color)
        {
            float dx = x1 - x0;
            float dy = y1 - y0;
            float lenSq = dx * dx + dy * dy;
            if (lenSq <= 1e-10f)
            {
                return;
            }

            float inv = halfWidth / Mathf.Sqrt(lenSq);
            float nx = -dy * inv;
            float ny = dx * inv;

            EnsureCapacity(_vertexCount + 4, _indexCount + 6);
            int baseIdx = _vertexCount;
            _vertices[_vertexCount++] = new OverlayVertex { Position = new Vector3(x0 + nx, y0 + ny, z), Color = color, Uv = Vector2.zero };
            _vertices[_vertexCount++] = new OverlayVertex { Position = new Vector3(x1 + nx, y1 + ny, z), Color = color, Uv = Vector2.right };
            _vertices[_vertexCount++] = new OverlayVertex { Position = new Vector3(x1 - nx, y1 - ny, z), Color = color, Uv = Vector2.one };
            _vertices[_vertexCount++] = new OverlayVertex { Position = new Vector3(x0 - nx, y0 - ny, z), Color = color, Uv = Vector2.up };

            _indices[_indexCount++] = baseIdx;
            _indices[_indexCount++] = baseIdx + 1;
            _indices[_indexCount++] = baseIdx + 2;
            _indices[_indexCount++] = baseIdx;
            _indices[_indexCount++] = baseIdx + 2;
            _indices[_indexCount++] = baseIdx + 3;
        }

        private void EnsureCapacity(int requiredVertices, int requiredIndices)
        {
            if (_vertices.Length < requiredVertices)
            {
                int next = _vertices.Length;
                while (next < requiredVertices)
                {
                    next *= 2;
                }
                Array.Resize(ref _vertices, next);
            }

            if (_indices.Length < requiredIndices)
            {
                int next = _indices.Length;
                while (next < requiredIndices)
                {
                    next *= 2;
                }
                Array.Resize(ref _indices, next);
            }
        }

        private void EnsureComponents()
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
            }

            if (_meshRenderer == null)
            {
                _meshRenderer = GetComponent<MeshRenderer>();
            }

            if (_overlayMesh == null)
            {
                _overlayMesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("VoxelCanvasOverlayMesh");
                _meshFilter.sharedMesh = _overlayMesh;
            }

            if (_overlayMaterial == null && !MarchingSquaresMaterialFactory.IsHeadless)
            {
                _overlayMaterial = MarchingSquaresMaterialFactory.CreateVertexColorMaterial("VoxelCanvasOverlayMaterial");
                _meshRenderer.sharedMaterial = _overlayMaterial;
            }
        }

        private void OnDestroy()
        {
            MarchingSquaresMaterialFactory.DestroyResource(_overlayMesh);
            MarchingSquaresMaterialFactory.DestroyResource(_overlayMaterial);
            _overlayMesh = null;
            _overlayMaterial = null;
        }
    }
}
