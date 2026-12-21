### Marching Squares 1.0.0 Plan

- Status: Complete (19/19 tasks complete)
- Total Estimate: 6h 40m (Remaining: 0m)
- Execution Mode: Parallel waves via Coordinator (`A3` and `B1` write-disjoint after `A2`; `D` and `E` write-disjoint after `C3`; `F1` and `F2` write-disjoint after `E3`)
- Delivery: 3 PRs (`create: package core` -> `A, B, C`; `feature: unity samples` -> `D, E`; `polish: docs and visuals` -> `F, G`)
- Goal: Build and ship `com.reromanlee.marchingsquares` `1.0.0`, a public MIT 2D Marching Squares Unity Package (`2022.3` LTS through `Unity 6+`) backed by a zero-allocation `DotNet` `netstandard2.1` core (`Reromanlee.MarchingSquares.dll`) with two interactive samples (`WallpaperGenerator` and `VoxelCanvas`), cross-version Unity tests, architecture diagram, and captured README visuals.

### Stack

- Runtime and Language: `.NET` `netstandard2.1` (`LangVersion=9.0`, `TreatWarningsAsErrors=true`, `Deterministic=true`), NUnit `3.14.0` (`net8.0`), Unity `2022.3` LTS through `Unity 6+` (`2022.3.62f3` and `6000.0.85f1` verified locally)
- Libraries: Zero external UPM dependencies; Unity built-in `Sprites/Default` shader, `com.unity.modules.uielements`, `com.unity.modules.physics2d`, `com.unity.modules.imgui`, and `com.unity.test-framework`
- Verification: `dotnet test DotNet/MarchingSquares.sln --configuration Release`, `unity_package.py check --require-package`, `unity_package.py run --mode editmode`, `unity_package.py run --mode playmode`, `repository_workflow.py check`, `harden_rules.py check`, `blueprint_diagram.py check`, `product_brand.py check`, `clean_markdown.py check`, `clean_text.py check`, `encode_text.py check`, `line_endings.py check`, `agent_automation.py check`, `solve_together.py check`
- Active Skills: `solve-together`, `unity-package`, `implement-flawless`, `naming-things`, `composite-hierarchy`, `harden-rules`, `repository-workflow`, `clean-markdown`, `clean-text`, `dense-text`, `encode-text`, `line-endings`, `sanity-check`, `blueprint-diagram`, `render-studio`, `product-brand`, `product-demo`, `product-experience`, `agent-automation`

### Locked Decisions and Invariants

1. Package identity and layout: UPM package `com.reromanlee.marchingsquares`, assembly and root namespace `Reromanlee.MarchingSquares` (`DotNet/` compiles `Reromanlee.MarchingSquares.dll` + `.xml` to `UnityPackage/Runtime/Plugins/` with LF-normalized SHA-256 `SourceFingerprint` and embedded `/MarchingSquares/` PDBs; Unity wrapper `Reromanlee.MarchingSquares.Unity.asmdef`), MIT license (`Roman Likhadievski`) mirrored byte-for-byte between `LICENSE.md` and `UnityPackage/LICENSE.md`; rejected pure-source-only layout to preserve fast Unity-free `dotnet test` CI and standalone `.NET` reuse.
2. Core Marching Squares contract: float scalar fields (`ScalarField2D`, `ChunkedScalarField2D`) supporting binary (`0`/`1`) and smooth SDF inputs, configurable `isoLevel`, linear edge interpolation plus toggleable midpoint mode, asymptotic-decider saddle disambiguation on cases `5` and `10`, both filled 2D triangle meshes (shared indexed or flat per-triangle LowPoly shading) and stitched 1D contour polylines (closed loops and open chains), chunked dirty-region extraction with halo-shared edges (`0` seams), and `0 B` steady-state heap allocations; rejected binary-only midpoint engine to support smooth brushes and multi-band wallpapers cleanly.
3. Unity runtime and cross-version safety: standard Unity `XY` 2D plane (front-facing `-Z`), RP-agnostic `Sprites/Default` vertex-color materials (`0` URP/HDRP dependencies), programmatic runtime `UI Toolkit` (`UIDocument`) sample HUDs and pointer routing (`0` UGUI/TMP version split and `0` Legacy Input Manager vs New Input System exceptions), headless `GraphicsDeviceType.Null` guards, `SubsystemRegistration` static resets, `link.xml` IL2CPP preservation, and deterministic `Destroy`/`DestroyImmediate` cleanup.
4. Sample 1 (`WallpaperGenerator`): layered Marching Squares iso-band strata over deterministic 2D FBM Simplex and Worley noise with `LowPoly Faceted` (coarse grid + flat per-triangle gradient and facet shade contrast) and `Smooth Topographic` (fine interpolated strata + optional 1D contour outlines) modes, `Crimson Dusk` default palette matching `Assets/reference-crimson-dusk.jpg` plus extra presets, and `1080p`/`1440p`/`4K` PNG export (Desktop file save and WebGL `.jslib` browser download); rejected Delaunay/jittered-grid triangulation because a continuous full-plane crystal mesh bypasses Marching Squares' 16-case logic.
5. Sample 2 (`VoxelCanvas`): `96x96` (`6x6` chunks of `16x16`) interactive 2D painter with Circle/Square brushes, Binary Voxel vs Smooth SDF modes, paint/erase, radius and iso-level sliders, Smooth vs Midpoint toggle, 1D contour outline overlay, dirty-chunk flash highlight overlay, optional `EdgeCollider2D` sync with spawnable physics drop-ball test, and Clear/Fill/Randomize.
6. Empty-repo git bootstrap invariant: remote `origin` currently has `0` commits; on remote PR delivery (`Option 2` or `Option 3`), commit the single minimal initial bootstrap (`LICENSE.md`, `.editorconfig`, `.gitattributes`, `.gitignore`) directly to `main` per `repository-workflow` zero-commit rule, then deliver Slices `1..3` exclusively via feature branches and PRs (`0` further direct `main` commits).
7. Out of Scope: 3D Marching Cubes, Delaunay or Voronoi triangulation engines, Unity Burst/Jobs unsafe codegen, third-party UI/DI integrations (`TextMeshPro`, `UGUI`, `InputSystem`, `URP`-only shaders), and animated video trailers unless requested after `1.0.0`.

### Scoped File Map

- Primary Scope: `DotNet/`, `UnityPackage/`, `UnityProject/`, `.github/workflows/`, `Documentation/`, and root config/doc files
- Entry Points: `DotNet/MarchingSquares.sln`, `DotNet/Source/MarchingSquares/MarchingSquares.csproj`, `UnityPackage/package.json`, `UnityPackage/Runtime/Reromanlee.MarchingSquares.Unity.asmdef`, `UnityPackage/Samples~/WallpaperGenerator/`, `UnityPackage/Samples~/VoxelCanvas/`, `UnityProject/Packages/manifest.json`, `README.md`

### Automation Tools

- Tools Used: `solve_together.py`, `agent_automation.py`, `unity_package.py`, `repository_workflow.py`, `harden_rules.py`, `blueprint_diagram.py`, `render_studio.py`, `product_brand.py`, `clean_markdown.py`, `clean_text.py`, `encode_text.py`, `line_endings.py`, scratch `build_sample_scenes.py`, scratch `verify_samples_and_tests.py`, scratch `capture_sample_visuals.py`
- Promotion Candidates: `verify_samples_and_tests.py` (multi-version Unity `Samples~` mount/verify/cleanup runner) and `build_sample_scenes.py` (Unity `2022.3` LTS serialized scene/PanelSettings generator)
- Bottlenecks and Permission Gaps: WindowsApps `python.exe` stub bypassed via `& "C:/Program Files/Python315/python.exe"`; Unity `6000.0` auto-injects template packages (`com.unity.ads`/`purchasing`) and `.slnx`/`.vsconfig` on fresh project open (guarded by `verify_samples_and_tests.py` cleanup + `.gitignore`); `resvg` and `magick` absent on PATH (resolved via Inkscape + Chrome + FFmpeg detected by `render_studio.py probe`); `gemini` delivery permissions active (`READY`).

### Priority Scopes

| Scope | File | Dependency | Status | Est | Notes |
| --- | --- | --- | --- | --- | --- |
| `A` | [a-repo-bootstrap-and-probes.md](a-repo-bootstrap-and-probes.md) | `Independent` | `Complete (3/3)` | `40m` | Unity `2022.3`/`6000.0` probes, root hygiene, MIT licenses, and CI workflows (`Slice 1`). |
| `B` | [b-dotnet-marching-squares-core.md](b-dotnet-marching-squares-core.md) | `Depends on: A2` | `Complete (4/4)` | `1h 35m` | Zero-alloc `netstandard2.1` core, scalar/chunk fields, mesher, contours, NUnit + plugin sync (`Slice 1`). |
| `C` | [c-unity-package-runtime-and-tests.md](c-unity-package-runtime-and-tests.md) | `Depends on: B4` | `Complete (3/3)` | `1h 05m` | UPM manifest, runtime mesh/contour/chunk/collider/WebGL adapters, Unity `2022.3` + `6000.0` tests (`Slice 1`). |
| `D` | [d-wallpaper-generator-sample.md](d-wallpaper-generator-sample.md) | `Depends on: C3` | `Complete (2/2)` | `55m` | Layered Marching Squares wallpaper generator, Crimson Dusk default, PNG export (`Slice 2`, parallel with `E`). |
| `E` | [e-voxel-canvas-sample.md](e-voxel-canvas-sample.md) | `Depends on: C3` | `Complete (3/3)` | `1h 10m` | Chunked 2D voxel painter, contours, dirty-chunk overlay, `EdgeCollider2D`, multi-version join (`Slice 2`). |
| `F` | [f-visuals-and-diagrams.md](f-visuals-and-diagrams.md) | `Depends on: E3` | `Complete (2/2)` | `40m` | `1280x720` architecture SVG blueprint and `2x`-captured README cover + collage (`Slice 3`). |
| `G` | [g-documentation-and-release-hygiene.md](g-documentation-and-release-hygiene.md) | `Depends on: A3, F1, F2` | `Complete (2/2)` | `35m` | Public `README.md`, `Documentation/`, `1.0.0` changelog, and full verification gate (`Slice 3`). |

### Notes

1. Planning reference image `Assets/reference-crimson-dusk.jpg` is isolated under this plan folder; offer `1`-line `Assets/` pruning before remote PR delivery once `Complete (19/19 tasks complete)` is reached.
2. Social preview `.github/social-preview.png` (`2:1`) will be offered once at wrap-up per `repository-workflow` rather than auto-created.
