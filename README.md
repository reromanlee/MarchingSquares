### About MarchingSquares

Zero-allocation 2D iso-contour and filled-mesh extraction package for Unity with chunked remeshing, 1D polyline stitching, layered low-poly wallpaper generation, and 2D voxel canvas painting.

![MarchingSquares LowPoly Crimson Dusk wallpaper](Documentation/Assets/cover.png)

![MarchingSquares topographic contours, Worley facets, and VoxelCanvas 2D painter](Documentation/Assets/samples-collage.png)

Built around a standalone `netstandard2.1` C# `9.0` core (`Reromanlee.MarchingSquares.dll`) paired with thin, render-pipeline-agnostic Unity runtime adapters. Runs identically from Unity `2022.3` LTS through `Unity 6+` across Desktop, Mobile, WebGL, and headless dedicated servers with zero external UPM dependencies.

Ships two complete interactive samples in `UnityPackage/Samples~/`: a layered Marching Squares wallpaper generator (`LowPoly Faceted` and `Smooth Topographic` modes with `1080p`/`1440p`/`4K` PNG export) and a `96x96` chunked 2D voxel and smooth SDF canvas painter with live `EdgeCollider2D` sync.

### Features

1. Zero-allocation `netstandard2.1` core.
2. All 16 cases plus saddle disambiguation.
3. Shared indexed and flat LowPoly meshes.
4. O(N) stitched 1D contour polylines.
5. Seam-free chunked incremental remeshing.
6. Multi-band layered wallpaper generator.
7. Interactive 2D voxel and SDF painter.
8. RP-agnostic `Sprites/Default` rendering.
9. Live `EdgeCollider2D` contour sync.
10. Cross-platform Desktop and WebGL export.

Detailed about features - see [FEATURES.md](Documentation/FEATURES.md).

### Performance

Steady-state extraction allocates `0 B` on the managed heap after buffer warmup. On `.NET 8` desktop hardware, a `16x16` chunk smooth brush stroke plus mesh and contour remesh completes in `0.033 ms`, full `128x128` indexed meshing (`18,100` triangles) takes `1.044 ms`, `128x128` contour stitching takes `0.132 ms`, and a `9`-band `96x54` flat-shaded wallpaper (`51,578` triangles) extracts in `1.895 ms`.

Detailed about performance - see [PERFORMANCE.md](Documentation/PERFORMANCE.md).

### Requirements

1. Unity `2022.3` LTS or newer (verified on `2022.3.62f3` and `6000.0.85f1`).
2. Built-in RP, URP, or HDRP (uses built-in `Sprites/Default` vertex-color shading).
3. `.NET 8.0` SDK only when rebuilding `DotNet/MarchingSquares.sln` from source.

### Limitations

1. Strictly two-dimensional scalar fields (`XY` plane); 3D Marching Cubes is out of scope.
2. Continuous full-plane crystal triangulation (Delaunay/Voronoi) is out of scope; wallpapers use genuine layered Marching Squares iso-bands.
3. Managed single-threaded extraction; Burst/Jobs codegen is intentionally omitted to avoid extra package dependencies.

### How to install

1. Open Unity Package Manager (`Window > Package Manager`), click `+` -> `Add package from git URL...`, and enter:

```text
https://github.com/reromanlee/MarchingSquares.git?path=/UnityPackage#1.0.0
```

2. Or import the two interactive scenes (`Wallpaper Generator` and `Voxel Canvas 2D`) directly from the package's `Samples` tab in Unity Package Manager.

### How to use

Populate a `ScalarField2D` (from procedural noise or brush strokes), extract into reusable `MarchingSquaresMeshBuffer` and `MarchingSquaresContourBuffer` instances, and upload to a Unity `Mesh` via `MarchingSquaresMeshAdapter`:

```csharp
using Reromanlee.MarchingSquares.Contracts;
using Reromanlee.MarchingSquares.Extraction;
using Reromanlee.MarchingSquares.Fields;
using Reromanlee.MarchingSquares.UnityMesh;
using UnityEngine;

ScalarField2D field = new ScalarField2D(65, 65);
field.FillFbmNoise(seed: 2026, frequency: 2.2f, octaves: 4);

MarchingSquaresMeshBuffer meshBuffer = new MarchingSquaresMeshBuffer();
MarchingSquaresMesher.ExtractMesh(field, MarchingSquaresOptions.Default, meshBuffer);

MarchingSquaresMeshAdapter adapter = new MarchingSquaresMeshAdapter();
adapter.UploadMesh(meshBuffer, targetMesh, new Color32(156, 47, 44, 255));
```

Detailed about usage - see [USAGE.md](Documentation/USAGE.md).

Detailed about continuous integration - see [CI.md](Documentation/CI.md).

### License

Made by Roman Likhadievski.

Licensed under MIT - see [LICENSE.md](LICENSE.md).
