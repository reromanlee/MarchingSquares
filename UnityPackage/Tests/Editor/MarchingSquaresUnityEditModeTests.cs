using System.IO;
using NUnit.Framework;
using Reromanlee.MarchingSquares.Chunking;
using Reromanlee.MarchingSquares.Components;
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Fields;
using Reromanlee.MarchingSquares.Platform;
using Reromanlee.MarchingSquares.UnityMesh;
using UnityEngine;

namespace Reromanlee.MarchingSquares.Tests
{
    public sealed class MarchingSquaresUnityEditModeTests
    {
        [Test]
        public void MeshAdapterUploadsFilledMeshAndContoursDeterministically()
        {
            ScalarField2D field = new ScalarField2D(9, 9, initialValue: 0.0f);
            field.ApplyBrush(4.0f, 4.0f, 2.5f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f, out _, out _, out _, out _);

            MarchingSquaresMeshBuffer meshBuffer = new MarchingSquaresMeshBuffer();
            MarchingSquaresContourBuffer contourBuffer = new MarchingSquaresContourBuffer();
            MarchingSquaresMesher.ExtractMesh(field, MarchingSquaresOptions.Default, meshBuffer);
            MarchingSquaresContourExtractor.ExtractContours(field, MarchingSquaresOptions.Default, contourBuffer);

            MarchingSquaresMeshAdapter adapter = new MarchingSquaresMeshAdapter();
            Mesh filledMesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("TestFilled");
            Mesh contourMesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("TestContour");

            try
            {
                adapter.UploadMesh(meshBuffer, filledMesh, new Color32(180, 60, 80, 255));
                Assert.AreEqual(meshBuffer.VertexCount, filledMesh.vertexCount);
                Assert.AreEqual(meshBuffer.IndexCount, filledMesh.triangles.Length);
                Assert.Greater(filledMesh.bounds.size.x, 0.0f);

                adapter.UploadContoursAsRibbon(contourBuffer, contourMesh, halfWidth: 0.05f, positionZ: -0.02f, new Color32(255, 255, 255, 255));
                Assert.Greater(contourMesh.vertexCount, 0);
                Assert.Greater(contourMesh.triangles.Length, 0);
            }
            finally
            {
                MarchingSquaresMaterialFactory.DestroyResource(filledMesh);
                MarchingSquaresMaterialFactory.DestroyResource(contourMesh);
            }
        }

        [Test]
        public void ChunkViewAndColliderSyncUpdateAndReleaseCleanly()
        {
            GameObject host = new GameObject("ChunkViewEditModeTest");
            try
            {
                MarchingSquaresChunkView chunkView = host.AddComponent<MarchingSquaresChunkView>();
                MarchingSquaresContourView contourView = host.AddComponent<MarchingSquaresContourView>();
                MarchingSquaresCollider2DSync colliderSync = host.AddComponent<MarchingSquaresCollider2DSync>();

                ChunkedScalarField2D field = new ChunkedScalarField2D(chunkCountX: 2, chunkCountY: 2, chunkCellSize: 8);
                field.ApplyBrush(8.0f, 8.0f, 4.0f, 1.0f, BrushShape.Circle, BrushMode.BinaryVoxel, 1.0f);

                chunkView.Initialize(2, 2);
                ChunkedMarchingSquares extractor = new ChunkedMarchingSquares();
                int updated = extractor.ProcessDirtyChunks(field, MarchingSquaresOptions.Default, extractContours: false, (coord, meshBuffer, _) =>
                {
                    chunkView.UpdateChunkMesh(coord, meshBuffer, new Color32(255, 255, 255, 255));
                });

                Assert.AreEqual(4, updated);
                Assert.Greater(chunkView.GetChunkMesh(new ChunkCoordinate(0, 0)).vertexCount, 0);

                MarchingSquaresContourBuffer fullContours = new MarchingSquaresContourBuffer();
                MarchingSquaresContourExtractor.ExtractContours(field, MarchingSquaresOptions.Default, fullContours);
                contourView.UpdateContours(fullContours, halfWidth: 0.04f, positionZ: -0.05f, new Color32(240, 220, 220, 255));
                colliderSync.SyncFromContours(fullContours);

                Assert.Greater(contourView.ContourMesh.vertexCount, 0);
                Assert.AreEqual(fullContours.PolylineCount, colliderSync.ActiveColliderCount);

                // Verify idempotent release calls.
                chunkView.ReleaseResources();
                chunkView.ReleaseResources();
                contourView.ReleaseResources();
                contourView.ReleaseResources();
                colliderSync.ReleaseResources();
                colliderSync.ReleaseResources();
            }
            finally
            {
                MarchingSquaresMaterialFactory.DestroyResource(host);
            }
        }

        [Test]
        public void FileExporterWritesAtomicBytesOnDisk()
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "MarchingSquaresExporterTest_" + System.Guid.NewGuid().ToString("N"));
            try
            {
                byte[] payload = { 137, 80, 78, 71, 13, 10, 26, 10 };
                string written = MarchingSquaresFileExporter.ExportBytes(payload, "probe.png", "image/png", tempDir);
                Assert.IsTrue(File.Exists(written));
                Assert.AreEqual(payload, File.ReadAllBytes(written));
                Assert.IsFalse(File.Exists(written + ".tmp"));
            }
            finally
            {
                if (Directory.Exists(tempDir))
                {
                    Directory.Delete(tempDir, recursive: true);
                }
            }
        }
    }
}
