### E. VoxelCanvas Sample and Multi-Version Verification (Depends on: C3 | Est: 1h 10m)

### Context and Approach

Implements Sample 2 (`Samples~/VoxelCanvas/`), a chunked 2D voxel and scalar field painter (`96x96` cells across `6x6` chunks of `16x16`) exercising incremental chunk remeshing, binary vs smooth SDF brushes, 1D contour overlays, dirty-chunk flash highlights, and optional live `EdgeCollider2D` sync. Joins Scopes `D` and `E` into `UnityPackage/package.json` and runs cross-version Unity verification.

- [ ] E1. Build chunked VoxelCanvas painter controller and brush overlays (Depends on: C3 | Tier: Middle | Effort: High | Est: 30m)
  - Context: Showcases `ChunkedScalarField2D`, `ChunkedMarchingSquares`, `MarchingSquaresChunkView`, `MarchingSquaresContourView`, and `MarchingSquaresCollider2DSync` under continuous pointer brush strokes with `0 B` steady-state remeshing GC.
  - Scope & Entry: `Scope: UnityPackage/Samples~/VoxelCanvas/`, `Entry: UnityPackage/Samples~/VoxelCanvas/Reromanlee.MarchingSquares.Samples.VoxelCanvas.asmdef` (new), `UnityPackage/Samples~/VoxelCanvas/Scripts/VoxelCanvasController.cs` (new), `UnityPackage/Samples~/VoxelCanvas/Scripts/VoxelCanvasChunkOverlay.cs` (new)
  - Action: Implement `VoxelCanvasController` managing a `96x96` (`16x16` chunks) `ChunkedScalarField2D` with Circle and Square brushes, Binary Voxel (`0`/`1`) vs Smooth SDF falloff stamping, paint (`+`) and erase (`-`), brush radius, iso-level, Smooth vs Midpoint interpolation, 1D contour toggle, optional `EdgeCollider2D` sync with spawnable physics drop-ball test, and Clear/Fill/Randomize; implement `VoxelCanvasChunkOverlay` rendering chunk boundaries and short-lived dirty-chunk remesh flashes plus subtle cursor brush ring.
  - Verify: `unity_package.py fix . --write` and `unity_package.py check --require-package` exit `0` with `0` `.asmdef` or C# 9.0 violations.

- [ ] E2. Build programmatic UI Toolkit HUD, pointer router, and VoxelCanvas scene (Depends on: E1 | Tier: Middle | Effort: High | Est: 25m)
  - Context: Routes canvas pointer paint/erase/wheel events purely through a full-screen `UI Toolkit` `VisualElement` canvas overlay so the sample runs identically under Legacy Input Manager or New Input System with zero `UnityEngine.Input` exceptions, paired with a compact collapsible side toolbar.
  - Scope & Entry: `Scope: UnityPackage/Samples~/VoxelCanvas/`, `Entry: UnityPackage/Samples~/VoxelCanvas/Scripts/VoxelCanvasHud.cs` (new), `UnityPackage/Samples~/VoxelCanvas/Scenes/VoxelCanvas.unity` (new), `UnityPackage/Samples~/VoxelCanvas/UI/VoxelCanvasPanelSettings.asset` (new)
  - Action: Implement `VoxelCanvasHud` (pointer capture layer converting panel coordinates to `Camera.ScreenToWorldPoint`, left-button paint, right-button erase, scroll-wheel brush radius, compact toolbar with Circle/Square, Binary/Smooth, Radius, Iso-Level, Smooth/Midpoint, Contours, Chunk Overlay, Collider + Drop Ball, Clear/Fill/Randomize, live remeshed-chunk counter), and generate `VoxelCanvasPanelSettings.asset` plus `VoxelCanvas.unity` via scratch Unity Editor script.
  - Verify: `unity_package.py fix . --write` exits `0` and Unity `2022.3.62f3` opens `VoxelCanvas.unity` with `0` missing scripts, `0` console errors, and `0` `CS` warnings.

- [ ] E3. Register samples in manifest and verify both scenes across Unity versions (Depends on: D2, E2 | Tier: Middle | Effort: Medium | Est: 15m)
  - Context: Joins Scopes `D` and `E` into `UnityPackage/package.json` `"samples"`, ensures `100%` `.meta` GUID hygiene across `Samples~/`, and proves both samples run cleanly with zero errors across Unity `2022.3.62f3` and `6000.0.85f1`.
  - Scope & Entry: `Scope: UnityPackage/ and UnityPackage/Tests/Runtime/`, `Entry: UnityPackage/package.json` (modify), `UnityPackage/Tests/Runtime/SamplesSmokeTests.cs` (new)
  - Action: Register `WallpaperGenerator` and `VoxelCanvas` in `UnityPackage/package.json` `"samples"`, add `SamplesSmokeTests.cs` exercising wallpaper band generation, PNG byte encoding, and chunked voxel brush painting plus collider sync in PlayMode, run `unity_package.py fix . --write`, and audit both sample layouts against `product-experience` readability and safe-area rules.
  - Verify: `unity_package.py check --require-package` exits `0`, and `unity_package.py run --mode editmode` plus `--mode playmode` exit `0` on BOTH Unity `2022.3.62f3` and `6000.0.85f1` with `0` failures and `0` `CS` warnings/errors.
