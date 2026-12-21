### F. Architecture Diagram and Captured Showcase Visuals (Depends on: E3 | Est: 40m)

### Context and Approach

Applies `blueprint-diagram`, `render-studio`, and `product-brand` to produce a `1280x720` Daylight Blueprint architecture `.svg` and real `2x`-supersampled Unity renders of `WallpaperGenerator` and `VoxelCanvas` assembled into the `16:9` README hero cover and horizontal showcase collage strip.

- [ ] F1. Author and validate 1280x720 Daylight Blueprint architecture diagram (Depends on: E3 | Tier: Middle | Effort: Medium | Est: 15m)
  - Context: Gives technical readers an instant visual overview of the downward `DotNet` core (`ScalarField2D`, `ChunkedScalarField2D`, `MarchingSquaresMesher`, `MarchingSquaresContourExtractor`) -> `UnityPackage/Runtime/` adapters -> `WallpaperGenerator` and `VoxelCanvas` samples.
  - Scope & Entry: `Scope: Documentation/Assets/`, `Entry: Documentation/Assets/architecture-blueprint.svg` (new)
  - Action: Follow `blueprint-diagram` to author a pure `16:9` (`1280x720`) Daylight Blueprint `.svg` at `Documentation/Assets/architecture-blueprint.svg`, validate with `blueprint_diagram.py check`, and visually inspect the rasterized preview for zero text clipping or overlap.
  - Verify: `blueprint_diagram.py check Documentation/Assets/architecture-blueprint.svg` exits `0` with `0` geometry, palette, or text-fit violations.

- [ ] F2. Capture 2x Unity sample stills and render README hero and collage (Depends on: E3 | Tier: Middle | Effort: High | Est: 25m)
  - Context: Produces authentic, high-contrast README visuals directly from the live Unity sample engines (`WallpaperGenerator` in Crimson Dusk LowPoly Faceted and Smooth Topographic modes, plus `VoxelCanvas` with painted voxels, 1D contour outlines, and chunk highlights) using `render-studio` `2x` Lanczos downsampling and `product-brand` legibility checks.
  - Scope & Entry: `Scope: Documentation/Assets/ and UnityProject/Assets/Editor/`, `Entry: Documentation/Assets/cover.png` (new), `Documentation/Assets/samples-collage.png` (new), `UnityProject/Assets/Editor/SampleCapture.cs` (new)
  - Action: Add deterministic Unity Editor capture callback `UnityProject/Assets/Editor/SampleCapture.cs` rendering `2x`-supersampled frames of `WallpaperGenerator` and `VoxelCanvas` to scratch storage, assemble `Documentation/Assets/cover.png` (`1280x720` `16:9` hero) and `Documentation/Assets/samples-collage.png` (`4:3` or horizontal multi-tile showcase strip) via `render-studio` / `product-brand` Lanczos pipelines, and verify visually via `read_file` plus byte/dimension budgets.
  - Verify: `product_brand.py check Documentation/Assets/cover.png Documentation/Assets/samples-collage.png` (or `render_studio.py check`) exits `0`, both images are opaque PNGs within byte budgets, and visual inspection confirms crisp legibility.
