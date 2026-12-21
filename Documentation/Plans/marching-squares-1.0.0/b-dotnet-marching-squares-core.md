### B. DotNet Marching Squares Core and Tests (Depends on: A2 | Est: 1h 35m)

### Context and Approach

Implements a zero-dependency, deterministic `netstandard2.1` C# `9.0` Marching Squares engine in `DotNet/Source/MarchingSquares/` structured strictly downward (`Contracts -> Common -> Fields -> Extraction -> Chunking`). Compiles to `UnityPackage/Runtime/Plugins/Reromanlee.MarchingSquares.dll` with embedded `/MarchingSquares/` PDBs and LF-normalized SHA-256 `SourceFingerprint` verification.

- [x] B1. Scaffold DotNet solution, deterministic props, and core contracts (Depends on: A2 | Tier: Middle | Effort: Medium | Est: 20m)
  - Context: Locks `netstandard2.1`, `LangVersion=9.0`, `TreatWarningsAsErrors=true`, `Deterministic=true`, `SourceFingerprint` MSBuild target, and public zero-dependency value-type contracts before implementing field and extraction engines.
  - Scope & Entry: `Scope: DotNet/ and DotNet/Source/MarchingSquares/Contracts/`, `Entry: DotNet/MarchingSquares.sln` (new), `DotNet/Directory.Build.props` (new), `DotNet/Source/MarchingSquares/MarchingSquares.csproj` (new), `DotNet/Source/MarchingSquares/Contracts/` (new)
  - Action: Create solution, `Directory.Build.props`, `MarchingSquares.csproj` (emitting `Reromanlee.MarchingSquares.dll` + `.xml` to `UnityPackage/Runtime/Plugins/` on local `Release` builds when stale), and behavior-free contracts: `IScalarField2D`, `MarchingSquaresOptions`, `SaddleDisambiguationMode`, `MeshShadingMode`, `MarchingSquaresVertex2D`, `ContourPolyline`, `ChunkCoordinate`, and `IsoBandDefinition`.
  - Verify: `dotnet build DotNet/Source/MarchingSquares/MarchingSquares.csproj --configuration Release` exits `0` with `0` warnings.

- [x] B2. Implement scalar fields, chunked dirty tracking, and 2D noise (Depends on: B1 | Tier: Middle | Effort: High | Est: 25m)
  - Context: Supplies flat float scalar grids supporting both binary (`0`/`1`) and smooth SDF brush stamping, halo-consistent `chunkSize x chunkSize` chunk grids with zero seam cracks, and deterministic 2D procedural noise for wallpaper and procedural samples.
  - Scope & Entry: `Scope: DotNet/Source/MarchingSquares/Common/ and Fields/`, `Entry: DotNet/Source/MarchingSquares/Common/DeterministicNoise2D.cs` (new), `DotNet/Source/MarchingSquares/Fields/ScalarField2D.cs` (new), `DotNet/Source/MarchingSquares/Fields/ChunkedScalarField2D.cs` (new)
  - Action: Implement allocation-free deterministic 2D Simplex FBM and Worley cellular noise in `DeterministicNoise2D`, contiguous `ScalarField2D` with circle/square binary and smooth SDF brush ops and dirty bounds, and `ChunkedScalarField2D` tracking dirty `ChunkCoordinate` indices with exact shared-border corner reads so adjacent chunks never crack.
  - Verify: `dotnet build DotNet/Source/MarchingSquares/MarchingSquares.csproj --configuration Release` exits `0` with `0` warnings.

- [x] B3. Implement zero-alloc Marching Squares mesher, contours, and chunking (Depends on: B2 | Tier: Top | Effort: Extra | Est: 30m)
  - Context: Delivers the core 16-case Marching Squares triangulator (supporting linear edge interpolation, midpoint mode, asymptotic-decider saddle disambiguation on cases 5 and 10, shared-vertex indexed output, flat per-triangle LowPoly faceted output, and multi-band strata), 1D contour polyline stitcher, and chunked incremental extractor with `0 B` steady-state heap allocations.
  - Scope & Entry: `Scope: DotNet/Source/MarchingSquares/Extraction/ and Chunking/`, `Entry: DotNet/Source/MarchingSquares/Common/MarchingSquaresTables.cs` (new), `DotNet/Source/MarchingSquares/Extraction/` (new), `DotNet/Source/MarchingSquares/Chunking/ChunkedMarchingSquares.cs` (new)
  - Action: Implement `MarchingSquaresTables`, caller-owned reusable `MarchingSquaresMeshBuffer` and `MarchingSquaresContourBuffer`, `MarchingSquaresMesher` (`ExtractMesh` and `ExtractLayeredBands`), `MarchingSquaresContourExtractor` (stitching closed loops and open chains in consistent winding via reusable scratch arrays), and `ChunkedMarchingSquares` remeshing only dirty chunks.
  - Verify: `dotnet build DotNet/Source/MarchingSquares/MarchingSquares.csproj --configuration Release` exits `0` with `0` warnings.

- [x] B4. Author NUnit core tests, allocation guards, and plugin binary sync (Depends on: B3 | Tier: Middle | Effort: High | Est: 20m)
  - Context: Verifies mathematical correctness across all 16 cases, saddle cases 5 and 10, linear vs midpoint edges, flat vs indexed topology, closed/open contour stitching, chunk boundary seam continuity, `0 B` steady-state thread allocations, and deterministic plugin binary `SourceFingerprint` parity.
  - Scope & Entry: `Scope: DotNet/Tests/MarchingSquares.Tests/ and UnityPackage/Runtime/Plugins/`, `Entry: DotNet/Tests/MarchingSquares.Tests/` (new), `UnityPackage/Runtime/Plugins/Reromanlee.MarchingSquares.dll` (new), `UnityPackage/Runtime/Plugins/Reromanlee.MarchingSquares.xml` (new)
  - Action: Create `MarchingSquares.Tests.csproj` (`net8.0`, `NUnit 3.14.0`) with unit suites (`MarchingSquaresMesherTests`, `MarchingSquaresContourTests`, `ScalarFieldAndNoiseTests`, `ChunkedMarchingSquaresTests`, `AllocationTests`, and `UnityPluginTests` checking `PEReader`/`MetadataReader` `SourceFingerprint`, zero SourceLink records, and `/MarchingSquares/` PDB paths), then run `Release` build and test to populate `UnityPackage/Runtime/Plugins/`.
  - Verify: `dotnet test DotNet/MarchingSquares.sln --configuration Release` exits `0` with `100%` test pass rate, `0` warnings, `0 B` steady-state extraction allocations, and verified `SourceFingerprint` parity on `UnityPackage/Runtime/Plugins/Reromanlee.MarchingSquares.dll`.
