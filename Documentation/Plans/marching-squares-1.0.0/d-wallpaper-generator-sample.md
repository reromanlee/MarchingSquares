### D. WallpaperGenerator Sample (Depends on: C3 | Est: 55m)

### Context and Approach

Implements Sample 1 (`Samples~/WallpaperGenerator/`), showcasing layered Marching Squares iso-band strata over deterministic 2D noise in two visual modes: LowPoly Faceted (coarse grid with flat per-triangle gradient and subtle per-facet shade contrast) and Smooth Topographic (fine interpolated bands with optional 1D contour outlines). Default palette `Crimson Dusk` matches the purple-to-crimson mood in `Assets/reference-crimson-dusk.jpg`.

![Crimson Dusk palette reference](Assets/reference-crimson-dusk.jpg)

- [x] D1. Build WallpaperGenerator controller, palettes, and PNG exporter (Depends on: C3 | Tier: Middle | Effort: High | Est: 30m)
  - Context: Connects `DotNet` `DeterministicNoise2D` and `MarchingSquaresMesher.ExtractLayeredBands` plus `MarchingSquaresContourExtractor` to an interactive wallpaper controller with multiple palette presets and deterministic high-resolution PNG export.
  - Scope & Entry: `Scope: UnityPackage/Samples~/WallpaperGenerator/`, `Entry: UnityPackage/Samples~/WallpaperGenerator/Reromanlee.MarchingSquares.Samples.WallpaperGenerator.asmdef` (new), `UnityPackage/Samples~/WallpaperGenerator/Scripts/WallpaperGeneratorController.cs` (new), `UnityPackage/Samples~/WallpaperGenerator/Scripts/WallpaperPalettePreset.cs` (new), `UnityPackage/Samples~/WallpaperGenerator/Scripts/WallpaperPngExporter.cs` (new)
  - Action: Implement `WallpaperPalettePreset` (`Crimson Dusk` default `#281434 -> #421a35 -> #5d2034 -> #782532 -> #962c2b`, `Ocean Depth`, `Topo Emerald`, `Slate Mono`), `WallpaperGeneratorController` (switching `LowPoly Faceted` vs `Smooth Topographic`, `FbmSimplex` vs `Worley`, seed, grid resolution, band count `4..16`, noise scale, facet shade contrast, optional 1D contour overlay, deterministic mesh/material disposal), and `WallpaperPngExporter` (offscreen `RenderTexture` capture at `1920x1080`, `2560x1440`, or `3840x2160` -> `Texture2D` -> PNG via `MarchingSquaresFileExporter`, releasing GPU resources in `finally`).
  - Verify: `unity_package.py fix . --write` and `unity_package.py check --require-package` exit `0` with `0` `.asmdef` or C# 9.0 errors.

- [x] D2. Build programmatic UI Toolkit HUD and WallpaperGenerator scene (Depends on: D1 | Tier: Middle | Effort: High | Est: 25m)
  - Context: Delivers a zero-dependency, HiDPI-clean, collapsible `UIDocument` control panel (`product-experience` verified: zero text overlap or cutoff, keyboard shortcut `H` to hide UI for clean preview, live export status banner) and serialized `WallpaperGenerator.unity` scene.
  - Scope & Entry: `Scope: UnityPackage/Samples~/WallpaperGenerator/`, `Entry: UnityPackage/Samples~/WallpaperGenerator/Scripts/WallpaperGeneratorHud.cs` (new), `UnityPackage/Samples~/WallpaperGenerator/Scenes/WallpaperGenerator.unity` (new), `UnityPackage/Samples~/WallpaperGenerator/UI/WallpaperPanelSettings.asset` (new)
  - Action: Implement `WallpaperGeneratorHud` building responsive `VisualElement` controls bound to `WallpaperGeneratorController` (mode, noise type, palette selector, seed/randomize, bands, resolution, scale, facet contrast, contour outlines, export resolution dropdown, Export PNG button, collapse toggle), and generate `WallpaperPanelSettings.asset` plus `WallpaperGenerator.unity` via a scratch Unity Editor builder script so GUIDs and serialized components match Unity `2022.3` and `Unity 6`.
  - Verify: `unity_package.py fix . --write` exits `0` and Unity `2022.3.62f3` opens `WallpaperGenerator.unity` with `0` missing scripts, `0` console errors, and `0` `CS` warnings.
