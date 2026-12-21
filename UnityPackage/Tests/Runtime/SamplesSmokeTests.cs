using System.Collections;
using NUnit.Framework;
using Reromanlee.MarchingSquares.Chunking;
using Reromanlee.MarchingSquares.Components;
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Fields;
using Reromanlee.MarchingSquares.Platform;
using Reromanlee.MarchingSquares.UnityMesh;
using UnityEngine;
using UnityEngine.TestTools;

namespace Reromanlee.MarchingSquares.Tests
{
    public sealed class SamplesSmokeTests
    {
        [UnityTest]
        public IEnumerator WallpaperLayeredStrataAndWorleyNoiseUploadCleanly()
        {
            ScalarField2D field = new ScalarField2D(29, 17);
            field.FillFbmNoise(seed: 2026, frequency: 2.1f, octaves: 4, domainWarpStrength: 0.35f, diagonalSlope: 0.45f);

            IsoBandDefinition[] bands = new IsoBandDefinition[8];
            for (int i = 0; i < bands.Length; i++)
            {
                float iso = i == 0 ? 0.0f : Mathf.Lerp(0.18f, 0.84f, (float)(i - 1) / (bands.Length - 2));
                bands[i] = new IsoBandDefinition(iso, -i * 0.015f, i);
            }

            MarchingSquaresMeshBuffer meshBuffer = new MarchingSquaresMeshBuffer(8192, 16384);
            MarchingSquaresContourBuffer contourBuffer = new MarchingSquaresContourBuffer(2048, 128);
            MarchingSquaresOptions options = new MarchingSquaresOptions(
                isoLevel: 0.5f,
                cellSize: 9.0f / 16.0f,
                originX: -8.0f,
                originY: -4.5f,
                useLinearInterpolation: true,
                saddleMode: SaddleDisambiguationMode.AsymptoticDecider,
                shadingMode: MeshShadingMode.FlatPerTriangle);

            MarchingSquaresMesher.ExtractLayeredBands(field, bands, options, meshBuffer);
            MarchingSquaresContourExtractor.ExtractLayeredContours(field, bands, options, contourBuffer);

            Assert.Greater(meshBuffer.TriangleCount, 100);
            Assert.Greater(contourBuffer.PolylineCount, 0);

            Mesh wallpaperMesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("SmokeWallpaperMesh");
            try
            {
                MarchingSquaresMeshAdapter adapter = new MarchingSquaresMeshAdapter(8192, 16384);
                adapter.UploadMesh(meshBuffer, wallpaperMesh, (in MarchingSquaresVertex2D vertex) =>
                {
                    float shade = MarchingSquaresMeshAdapter.EvaluateFacetShadeSigned(vertex.TriangleFacetId) * 0.08f;
                    byte r = (byte)Mathf.Clamp(Mathf.RoundToInt((0.35f + vertex.LayerIndex * 0.07f + shade) * 255.0f), 0, 255);
                    return new Color32(r, 32, 54, 255);
                });
                Assert.AreEqual(meshBuffer.VertexCount, wallpaperMesh.vertexCount);

                yield return null;

                // Switch to Worley cellular field and re-upload into same mesh without errors.
                field.FillWorleyNoise(seed: 2027, frequency: 3.2f, jitter: 0.9f, invertDistance: true, diagonalSlope: 0.4f);
                MarchingSquaresMesher.ExtractLayeredBands(field, bands, options, meshBuffer);
                adapter.UploadMesh(meshBuffer, wallpaperMesh, new Color32(120, 40, 60, 255));
                Assert.AreEqual(meshBuffer.VertexCount, wallpaperMesh.vertexCount);
            }
            finally
            {
                MarchingSquaresMaterialFactory.DestroyResource(wallpaperMesh);
            }
        }

        [UnityTest]
        public IEnumerator VoxelCanvasSixBySixChunkPaintingUpdatesOnlyTouchedChunks()
        {
            GameObject host = new GameObject("VoxelCanvasSmokeHost");
            try
            {
                MarchingSquaresChunkView chunkView = host.AddComponent<MarchingSquaresChunkView>();
                MarchingSquaresContourView contourView = host.AddComponent<MarchingSquaresContourView>();
                MarchingSquaresCollider2DSync colliderSync = host.AddComponent<MarchingSquaresCollider2DSync>();

                ChunkedScalarField2D field = new ChunkedScalarField2D(chunkCountX: 6, chunkCountY: 6, chunkCellSize: 16);
                chunkView.Initialize(6, 6);
                ChunkedMarchingSquares extractor = new ChunkedMarchingSquares();

                int initialCount = extractor.ProcessDirtyChunks(field, MarchingSquaresOptions.Default, false, (c, m, _) =>
                {
                    chunkView.UpdateChunkMesh(c, m, new Color32(140, 44, 52, 255));
                });
                Assert.AreEqual(36, initialCount);

                // Stamp a localized brush strictly inside chunk (2, 2): sample center (40, 40), radius 3.
                bool changed = field.ApplyBrush(40.0f, 40.0f, 3.0f, 1.0f, BrushShape.Circle, BrushMode.BinaryVoxel, 1.0f);
                Assert.IsTrue(changed);

                int remeshedCount = extractor.ProcessDirtyChunks(field, MarchingSquaresOptions.Default, false, (c, m, _) =>
                {
                    chunkView.UpdateChunkMesh(c, m, new Color32(140, 44, 52, 255));
                });
                Assert.AreEqual(1, remeshedCount);

                MarchingSquaresContourBuffer contours = new MarchingSquaresContourBuffer();
                MarchingSquaresContourExtractor.ExtractContours(field, MarchingSquaresOptions.Default, contours);
                contourView.UpdateContours(contours, 0.03f, -0.02f, new Color32(255, 255, 255, 255));
                colliderSync.SyncFromContours(contours);

                Assert.Greater(contourView.ContourMesh.vertexCount, 0);
                Assert.Greater(colliderSync.ActiveColliderCount, 0);

                yield return null;
            }
            finally
            {
                MarchingSquaresMaterialFactory.DestroyResource(host);
            }
        }
    }
}
