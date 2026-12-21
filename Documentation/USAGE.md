### Usage guide

`MarchingSquares` exposes two layers: pure `.NET` extraction types (`Reromanlee.MarchingSquares.*`) usable with or without Unity, and Unity runtime components (`Reromanlee.MarchingSquares.UnityMesh`, `Components`, `Platform`).

### Single-field mesh and contour extraction

Reuse `MarchingSquaresMeshBuffer`, `MarchingSquaresContourBuffer`, and `MarchingSquaresMeshAdapter` across frames to keep steady-state managed heap allocations at `0 B`:

```csharp
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Fields;
using Reromanlee.MarchingSquares.Platform;
using Reromanlee.MarchingSquares.UnityMesh;
using UnityEngine;

public sealed class SimpleContourDemo : MonoBehaviour
{
    private ScalarField2D _field;
    private MarchingSquaresMeshBuffer _meshBuffer;
    private MarchingSquaresContourBuffer _contourBuffer;
    private MarchingSquaresMeshAdapter _adapter;
    private Mesh _mesh;

    private void Awake()
    {
        _field = new ScalarField2D(65, 65);
        _meshBuffer = new MarchingSquaresMeshBuffer(4096, 8192);
        _contourBuffer = new MarchingSquaresContourBuffer(2048, 64);
        _adapter = new MarchingSquaresMeshAdapter(4096, 8192);
        _mesh = MarchingSquaresMaterialFactory.CreateDynamicMesh("DemoMesh");

        GetComponent<MeshFilter>().sharedMesh = _mesh;
        GetComponent<MeshRenderer>().sharedMaterial = MarchingSquaresMaterialFactory.GetSharedVertexColorMaterial();

        _field.FillFbmNoise(seed: 100, frequency: 2.5f, octaves: 4);
        MarchingSquaresMesher.ExtractMesh(_field, MarchingSquaresOptions.Default, _meshBuffer);
        MarchingSquaresContourExtractor.ExtractContours(_field, MarchingSquaresOptions.Default, _contourBuffer);
        _adapter.UploadMesh(_meshBuffer, _mesh, new Color32(122, 37, 50, 255));
    }

    private void OnDestroy()
    {
        MarchingSquaresMaterialFactory.DestroyResource(_mesh);
    }
}
```

### Chunked incremental painting and 2D colliders

Use `ChunkedScalarField2D` with `ChunkedMarchingSquares`, `MarchingSquaresChunkView`, and `MarchingSquaresCollider2DSync` so brush strokes remesh only the `1..4` touched chunks:

```csharp
ChunkedScalarField2D field = new ChunkedScalarField2D(chunkCountX: 6, chunkCountY: 6, chunkCellSize: 16);
ChunkedMarchingSquares extractor = new ChunkedMarchingSquares();

chunkView.Initialize(6, 6);
field.ApplyStrokeSegment(12.0f, 12.0f, 44.0f, 36.0f, 4.5f, 1.0f, BrushShape.Circle, BrushMode.SmoothFalloff);

extractor.ProcessDirtyChunks(field, MarchingSquaresOptions.Default, extractContours: false, (coord, meshBuffer, _) =>
{
    chunkView.UpdateChunkMesh(coord, meshBuffer, new Color32(150, 44, 43, 255));
});
```

### Multi-band LowPoly wallpaper generation

Pass sorted `IsoBandDefinition` strata with `MeshShadingMode.FlatPerTriangle` to `MarchingSquaresMesher.ExtractLayeredBands`, coloring each triangle deterministically via `vertex.LayerIndex`, `vertex.NormalizedU`/`NormalizedV`, and `MarchingSquaresMeshAdapter.EvaluateFacetShadeSigned(vertex.TriangleFacetId)`.

### Importing the Unity samples

1. Open `Window > Package Manager` and select `Marching Squares`.
2. Expand `Samples` and click `Import` next to `Wallpaper Generator` or `Voxel Canvas 2D`.
3. Open `WallpaperGenerator.unity` or `VoxelCanvas.unity` and press Play.

### Rebuilding the DotNet core plugin from source

When modifying C# files under `DotNet/Source/MarchingSquares/`, rebuild in `Release` to sync `UnityPackage/Runtime/Plugins/Reromanlee.MarchingSquares.dll` and `.xml` with an updated LF-normalized SHA-256 `SourceFingerprint`:

```bash
dotnet build DotNet/MarchingSquares.sln --configuration Release
dotnet test DotNet/MarchingSquares.sln --configuration Release
```
