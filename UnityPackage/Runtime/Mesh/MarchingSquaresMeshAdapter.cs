using System;
using System.Runtime.InteropServices;
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using UnityEngine;
using UnityEngine.Rendering;

namespace Reromanlee.MarchingSquares.UnityMesh
{
    /// <summary>
    /// Delegate computing per-vertex RGBA color during zero-allocation Unity mesh upload.
    /// </summary>
    public delegate Color32 MarchingSquaresVertexColorEvaluator(in MarchingSquaresVertex2D vertex);

    /// <summary>
    /// Zero-allocation bridge uploading <see cref="MarchingSquaresMeshBuffer"/> and <see cref="MarchingSquaresContourBuffer"/>
    /// into Unity <see cref="Mesh"/> buffers across Built-in RP, URP, and HDRP.
    /// </summary>
    public sealed class MarchingSquaresMeshAdapter
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct PackedVertex
        {
            public Vector3 Position;
            public Color32 Color;
            public Vector2 Uv;
        }

        private static readonly VertexAttributeDescriptor[] VertexLayout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };

        private const MeshUpdateFlags FastUploadFlags =
            MeshUpdateFlags.DontValidateIndices |
            MeshUpdateFlags.DontRecalculateBounds |
            MeshUpdateFlags.DontNotifyMeshUsers;

        private PackedVertex[] _vertices;
        private int[] _indices;

        /// <summary>
        /// Creates a reusable mesh adapter with optional initial vertex and index capacities.
        /// </summary>
        public MarchingSquaresMeshAdapter(int initialVertexCapacity = 512, int initialIndexCapacity = 1024)
        {
            _vertices = initialVertexCapacity > 0 ? new PackedVertex[initialVertexCapacity] : Array.Empty<PackedVertex>();
            _indices = initialIndexCapacity > 0 ? new int[initialIndexCapacity] : Array.Empty<int>();
        }

        /// <summary>
        /// Computes a deterministic flat-facet shade delta in [-1, 1] from a triangle facet ID.
        /// </summary>
        public static float EvaluateFacetShadeSigned(int facetId)
        {
            unchecked
            {
                uint h = (uint)facetId * 0x85EBCA6Bu ^ 0x9E3779B9u;
                h ^= h >> 16;
                h *= 0xC2B2AE35u;
                h ^= h >> 13;
                return (h & 0xFFFFu) / 32767.5f - 1.0f;
            }
        }

        /// <summary>
        /// Uploads filled Marching Squares triangles into <paramref name="targetMesh"/> with a uniform vertex color.
        /// </summary>
        public void UploadMesh(MarchingSquaresMeshBuffer source, Mesh targetMesh, Color32 uniformColor)
        {
            UploadMeshInternal(source, targetMesh, uniformColor, null);
        }

        /// <summary>
        /// Uploads filled Marching Squares triangles into <paramref name="targetMesh"/> using a per-vertex color evaluator.
        /// </summary>
        public void UploadMesh(
            MarchingSquaresMeshBuffer source,
            Mesh targetMesh,
            MarchingSquaresVertexColorEvaluator colorEvaluator)
        {
            if (colorEvaluator == null)
            {
                throw new ArgumentNullException(nameof(colorEvaluator));
            }

            UploadMeshInternal(source, targetMesh, new Color32(255, 255, 255, 255), colorEvaluator);
        }

        /// <summary>
        /// Uploads stitched 1D contour polylines as an XY quad-ribbon mesh with configurable world-space half width.
        /// </summary>
        public void UploadContoursAsRibbon(
            MarchingSquaresContourBuffer source,
            Mesh targetMesh,
            float halfWidth,
            float positionZ,
            Color32 lineColor)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (targetMesh == null)
            {
                throw new ArgumentNullException(nameof(targetMesh));
            }

            if (halfWidth <= 0.0f)
            {
                throw new ArgumentOutOfRangeException(nameof(halfWidth), "HalfWidth must be greater than zero.");
            }

            int totalSegments = 0;
            ReadOnlySpan<ContourPolyline> polylines = source.Polylines;
            for (int p = 0; p < polylines.Length; p++)
            {
                ContourPolyline line = polylines[p];
                if (line.PointCount < 2)
                {
                    continue;
                }

                totalSegments += line.IsClosedLoop ? line.PointCount : line.PointCount - 1;
            }

            if (totalSegments == 0)
            {
                ClearMesh(targetMesh);
                return;
            }

            int vertexCount = totalSegments * 4;
            int indexCount = totalSegments * 6;
            EnsureCapacity(vertexCount, indexCount);

            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;

            int vWrite = 0;
            int iWrite = 0;

            for (int p = 0; p < polylines.Length; p++)
            {
                ContourPolyline line = polylines[p];
                if (line.PointCount < 2)
                {
                    continue;
                }

                ReadOnlySpan<ContourPoint2D> points = source.GetPolylinePoints(line);
                int segmentCount = line.IsClosedLoop ? points.Length : points.Length - 1;

                for (int s = 0; s < segmentCount; s++)
                {
                    ContourPoint2D start = points[s];
                    ContourPoint2D end = points[(s + 1) % points.Length];

                    float dx = end.PositionX - start.PositionX;
                    float dy = end.PositionY - start.PositionY;
                    float lengthSq = dx * dx + dy * dy;
                    if (lengthSq <= 1e-12f)
                    {
                        continue;
                    }

                    float invLength = 1.0f / Mathf.Sqrt(lengthSq);
                    float nx = -dy * invLength * halfWidth;
                    float ny = dx * invLength * halfWidth;

                    Vector3 v0 = new Vector3(start.PositionX + nx, start.PositionY + ny, positionZ);
                    Vector3 v1 = new Vector3(end.PositionX + nx, end.PositionY + ny, positionZ);
                    Vector3 v2 = new Vector3(end.PositionX - nx, end.PositionY - ny, positionZ);
                    Vector3 v3 = new Vector3(start.PositionX - nx, start.PositionY - ny, positionZ);

                    ExpandBounds(v0, ref minX, ref minY, ref maxX, ref maxY);
                    ExpandBounds(v1, ref minX, ref minY, ref maxX, ref maxY);
                    ExpandBounds(v2, ref minX, ref minY, ref maxX, ref maxY);
                    ExpandBounds(v3, ref minX, ref minY, ref maxX, ref maxY);

                    int baseVertex = vWrite;
                    _vertices[vWrite++] = new PackedVertex { Position = v0, Color = lineColor, Uv = new Vector2(0.0f, 1.0f) };
                    _vertices[vWrite++] = new PackedVertex { Position = v1, Color = lineColor, Uv = new Vector2(1.0f, 1.0f) };
                    _vertices[vWrite++] = new PackedVertex { Position = v2, Color = lineColor, Uv = new Vector2(1.0f, 0.0f) };
                    _vertices[vWrite++] = new PackedVertex { Position = v3, Color = lineColor, Uv = new Vector2(0.0f, 0.0f) };

                    // Clockwise winding in XY facing -Z camera.
                    _indices[iWrite++] = baseVertex;
                    _indices[iWrite++] = baseVertex + 1;
                    _indices[iWrite++] = baseVertex + 2;
                    _indices[iWrite++] = baseVertex;
                    _indices[iWrite++] = baseVertex + 2;
                    _indices[iWrite++] = baseVertex + 3;
                }
            }

            if (iWrite == 0)
            {
                ClearMesh(targetMesh);
                return;
            }

            CommitToUnityMesh(targetMesh, vWrite, iWrite, minX, minY, positionZ, maxX, maxY, positionZ);
        }

        private void UploadMeshInternal(
            MarchingSquaresMeshBuffer source,
            Mesh targetMesh,
            Color32 fallbackColor,
            MarchingSquaresVertexColorEvaluator colorEvaluator)
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (targetMesh == null)
            {
                throw new ArgumentNullException(nameof(targetMesh));
            }

            int vertexCount = source.VertexCount;
            int indexCount = source.IndexCount;
            if (vertexCount == 0 || indexCount == 0)
            {
                ClearMesh(targetMesh);
                return;
            }

            EnsureCapacity(vertexCount, indexCount);

            ReadOnlySpan<MarchingSquaresVertex2D> sourceVertices = source.Vertices;
            ReadOnlySpan<int> sourceIndices = source.Indices;

            float minX = float.MaxValue;
            float minY = float.MaxValue;
            float minZ = float.MaxValue;
            float maxX = float.MinValue;
            float maxY = float.MinValue;
            float maxZ = float.MinValue;

            for (int i = 0; i < vertexCount; i++)
            {
                MarchingSquaresVertex2D v = sourceVertices[i];
                Color32 color = colorEvaluator != null ? colorEvaluator(v) : fallbackColor;
                _vertices[i] = new PackedVertex
                {
                    Position = new Vector3(v.PositionX, v.PositionY, v.PositionZ),
                    Color = color,
                    Uv = new Vector2(v.NormalizedU, v.NormalizedV)
                };

                if (v.PositionX < minX) { minX = v.PositionX; }
                if (v.PositionX > maxX) { maxX = v.PositionX; }
                if (v.PositionY < minY) { minY = v.PositionY; }
                if (v.PositionY > maxY) { maxY = v.PositionY; }
                if (v.PositionZ < minZ) { minZ = v.PositionZ; }
                if (v.PositionZ > maxZ) { maxZ = v.PositionZ; }
            }

            sourceIndices.CopyTo(new Span<int>(_indices, 0, indexCount));
            CommitToUnityMesh(targetMesh, vertexCount, indexCount, minX, minY, minZ, maxX, maxY, maxZ);
        }

        private void CommitToUnityMesh(
            Mesh targetMesh,
            int vertexCount,
            int indexCount,
            float minX,
            float minY,
            float minZ,
            float maxX,
            float maxY,
            float maxZ)
        {
            targetMesh.SetVertexBufferParams(vertexCount, VertexLayout);
            targetMesh.SetVertexBufferData(_vertices, 0, 0, vertexCount, 0, FastUploadFlags);

            targetMesh.SetIndexBufferParams(indexCount, IndexFormat.UInt32);
            targetMesh.SetIndexBufferData(_indices, 0, 0, indexCount, FastUploadFlags);

            targetMesh.subMeshCount = 1;
            targetMesh.SetSubMesh(0, new SubMeshDescriptor(0, indexCount, MeshTopology.Triangles), FastUploadFlags);

            Vector3 center = new Vector3((minX + maxX) * 0.5f, (minY + maxY) * 0.5f, (minZ + maxZ) * 0.5f);
            Vector3 size = new Vector3(Mathf.Max(0.001f, maxX - minX), Mathf.Max(0.001f, maxY - minY), Mathf.Max(0.001f, maxZ - minZ));
            targetMesh.bounds = new Bounds(center, size);
        }

        private static void ClearMesh(Mesh targetMesh)
        {
            targetMesh.Clear(keepVertexLayout: false);
            targetMesh.bounds = new Bounds(Vector3.zero, Vector3.zero);
        }

        private void EnsureCapacity(int requiredVertices, int requiredIndices)
        {
            if (_vertices.Length < requiredVertices)
            {
                int nextCapacity = _vertices.Length == 0 ? 512 : _vertices.Length;
                while (nextCapacity < requiredVertices)
                {
                    nextCapacity *= 2;
                }

                _vertices = new PackedVertex[nextCapacity];
            }

            if (_indices.Length < requiredIndices)
            {
                int nextCapacity = _indices.Length == 0 ? 1024 : _indices.Length;
                while (nextCapacity < requiredIndices)
                {
                    nextCapacity *= 2;
                }

                _indices = new int[nextCapacity];
            }
        }

        private static void ExpandBounds(in Vector3 point, ref float minX, ref float minY, ref float maxX, ref float maxY)
        {
            if (point.x < minX) { minX = point.x; }
            if (point.x > maxX) { maxX = point.x; }
            if (point.y < minY) { minY = point.y; }
            if (point.y > maxY) { maxY = point.y; }
        }
    }
}
