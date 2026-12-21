using System.Collections;
using NUnit.Framework;
using reromanlee.MarchingSquares.Chunking;
using reromanlee.MarchingSquares.Components;
using reromanlee.MarchingSquares.Contracts;
using reromanlee.MarchingSquares.Extraction;
using reromanlee.MarchingSquares.Fields;
using reromanlee.MarchingSquares.Platform;
using reromanlee.MarchingSquares.UnityMesh;
using UnityEngine;
using UnityEngine.TestTools;

namespace reromanlee.MarchingSquares.Tests
{
    public sealed class MarchingSquaresUnityPlayModeTests
    {
        [UnityTest]
        public IEnumerator LayeredBandsAndIncrementalChunkUpdatesRunCleanlyInPlayMode()
        {
            GameObject host = new GameObject("PlayModeMarchingSquaresHost");
            try
            {
                MarchingSquaresChunkView chunkView = host.AddComponent<MarchingSquaresChunkView>();
                MarchingSquaresCollider2DSync colliderSync = host.AddComponent<MarchingSquaresCollider2DSync>();

                ChunkedScalarField2D chunkedField = new ChunkedScalarField2D(chunkCountX: 3, chunkCountY: 3, chunkCellSize: 8);
                chunkView.Initialize(3, 3);
                ChunkedMarchingSquares extractor = new ChunkedMarchingSquares();

                chunkedField.ApplyStrokeSegment(4.0f, 4.0f, 18.0f, 18.0f, 3.0f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff, 1.0f);
                int processed = extractor.ProcessDirtyChunks(chunkedField, MarchingSquaresOptions.Default, extractContours: false, (coord, meshBuffer, _) =>
                {
                    chunkView.UpdateChunkMesh(coord, meshBuffer, new Color32(150, 44, 43, 255));
                });

                Assert.Greater(processed, 0);

                MarchingSquaresContourBuffer contours = new MarchingSquaresContourBuffer();
                MarchingSquaresContourExtractor.ExtractContours(chunkedField, MarchingSquaresOptions.Default, contours);
                colliderSync.SyncFromContours(contours);
                Assert.Greater(colliderSync.ActiveColliderCount, 0);

                yield return null;

                // Validate multi-band extraction upload in Play Mode.
                ScalarField2D noiseField = new ScalarField2D(24, 16);
                noiseField.FillFbmNoise(seed: 101, frequency: 2.0f, octaves: 3);
                IsoBandDefinition[] bands =
                {
                    new IsoBandDefinition(0.0f, 0.0f, 0),
                    new IsoBandDefinition(0.4f, -0.02f, 1),
                    new IsoBandDefinition(0.7f, -0.04f, 2)
                };

                MarchingSquaresMeshBuffer bandBuffer = new MarchingSquaresMeshBuffer();
                MarchingSquaresMesher.ExtractLayeredBands(
                    noiseField,
                    bands,
                    new MarchingSquaresOptions(shadingMode: MeshShadingMode.FlatPerTriangle),
                    bandBuffer);

                Mesh bandMesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("PlayModeBands");
                try
                {
                    MarchingSquaresMeshAdapter adapter = new MarchingSquaresMeshAdapter();
                    adapter.UploadMesh(bandBuffer, bandMesh, (in MarchingSquaresVertex2D vertex) =>
                    {
                        byte red = (byte)(60 + vertex.LayerIndex * 40);
                        return new Color32(red, 30, 60, 255);
                    });

                    Assert.AreEqual(bandBuffer.VertexCount, bandMesh.vertexCount);
                }
                finally
                {
                    MarchingSquaresMaterialFactory.DestroyResource(bandMesh);
                }
            }
            finally
            {
                MarchingSquaresMaterialFactory.DestroyResource(host);
            }
        }
    }
}
