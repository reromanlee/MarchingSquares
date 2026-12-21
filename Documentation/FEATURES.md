### Architecture and feature overview

`MarchingSquares` separates pure `netstandard2.1` geometry extraction (`DotNet/Source/MarchingSquares/`) from Unity mesh, component, and platform adapters (`UnityPackage/Runtime/`). Every dependency flows strictly downward from sample scenes and Unity components into the deterministic `.NET` library.

![MarchingSquares 2D architecture](Assets/architecture-blueprint.svg)

### Core algorithm capabilities (`DotNet`)

1. Complete 16-case triangulator (`MarchingSquaresMesher`): emits clockwise `XY`-plane triangles front-facing toward Unity's `-Z` camera with configurable `IsoLevel`, `CellSize`, `OriginX`/`OriginY`, and `PositionZ`.
2. Saddle disambiguation (`SaddleDisambiguationMode`): supports `AsymptoticDecider` (bilinear cell-center average vs `IsoLevel`), `ConnectInside`, and `SeparateInside` on ambiguous cases `5` and `10`.
3. Edge interpolation, vertex jitter, and shading modes: toggles linear corner-weight interpolation vs `0.5` midpoints (`UseLinearInterpolation`), supports convex-safe disk-clamped 2D `VertexJitter` (`[0, 0.34]`, mathematically guaranteed strictly convex with boundary pinning and bit-exact contour alignment), and switches between `IndexedSharedVertices` (compact deduplicated vertices via generation-stamped edge slots) and `FlatPerTriangle` (unshared per-triangle vertices carrying centroid UVs, deterministic `TriangleFacetId` values, and alternating Case 15 diagonals for crisp flat LowPoly facets).
4. Multi-band strata extraction (`ExtractLayeredBands` and `ExtractLayeredContours`): extracts stacked iso-thresholds with per-layer `PositionZ` offsets and `LayerIndex` tags into a single unified mesh buffer (`1` draw call).
5. Topological 1D contour stitching (`MarchingSquaresContourExtractor`): stitches cell boundary segments in `O(cells)` linear time via integer edge-slot arrays (zero float hashing, zero epsilon cracks) into clockwise closed outer loops, counter-clockwise closed inner holes, and open border chains.
6. Seam-free chunking (`ChunkedScalarField2D` and `ChunkedMarchingSquares`): backs all chunks with one contiguous `ScalarField2D` so neighboring chunks read identical shared-border sample indices (`0` seams), marking shared boundary neighbors dirty in `O(1)` when edge or corner samples change.
7. Deterministic 2D noise (`DeterministicNoise2D`): allocation-free seeded FBM gradient noise (with optional domain warping and diagonal slope bias) and Worley cellular F1 fields.

### Unity package runtime (`UnityPackage/Runtime`)

1. Zero-allocation mesh upload (`MarchingSquaresMeshAdapter`): writes packed 24-byte vertices (`Position`, `Color32`, `TexCoord0`) via `Mesh.SetVertexBufferParams` / `SetVertexBufferData` and `IndexFormat.UInt32` (supporting `> 65,535` vertices for high-resolution flat-shaded wallpapers), plus `UploadContoursAsRibbon` for crisp RP-agnostic 2D contour lines.
2. Scene components: `MarchingSquaresChunkView` (pooled child chunk meshes), `MarchingSquaresContourView` (dynamic contour ribbon), and `MarchingSquaresCollider2DSync` (pooled `EdgeCollider2D` sync with closed-loop wrap).
3. Cross-platform and lifecycle safety: RP-agnostic `Sprites/Default` vertex-color materials (`MarchingSquaresMaterialFactory`), headless `GraphicsDeviceType.Null` guards, disabled-Domain-Reload `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]` static resets, `link.xml` IL2CPP preservation, atomic Desktop file export (`MarchingSquaresFileExporter`), and WebGL browser Blob download (`MarchingSquaresFileDownload.jslib`).

### Included samples (`UnityPackage/Samples~`)

1. `WallpaperGenerator`: interactive `16:9` layered Marching Squares wallpaper generator with `LowPoly Faceted` and `Smooth Topographic` modes, `FBM Gradient` and `Worley Cellular` fields, four palettes (`Crimson Dusk` default, `Ocean Depth`, `Topo Emerald`, `Slate Mono`), optional 1D contour lines, collapsible programmatic `UIDocument` HUD, and `1080p`/`1440p`/`4K` PNG export.
2. `VoxelCanvas`: interactive `96x96` (`6x6` chunks of `16x16`) 2D voxel and smooth SDF canvas with Circle/Square brushes, Binary (`0`/`1`) vs Smooth SDF falloff, paint/erase/wheel-radius controls routed purely through `UI Toolkit` pointer events (Legacy Input Manager and New Input System safe), 1D contour outline overlay, fading orange dirty-chunk remesh flashes, and live `EdgeCollider2D` sync with spawnable physics drop balls.
