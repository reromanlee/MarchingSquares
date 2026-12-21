### What's new

1. Breaking: rename root namespace and assembly names from `Reromanlee.MarchingSquares` to lowercase owner prefix `reromanlee.MarchingSquares` (`reromanlee.MarchingSquares.dll`, `.Unity`, `.Editor`, `.Tests.*`, and `.Samples.*`) while preserving all Unity `.meta` GUIDs.
2. Add convex-safe disk-clamped 2D `VertexJitter` (`[0, 0.34]`, pinned along outer field edges) and `JitterSeed` to `MarchingSquaresOptions`, evaluated identically by both `MarchingSquaresMesher` and `MarchingSquaresContourExtractor` for bit-exact jittered low-poly meshes and aligned 1D contours with `0 B` steady-state heap allocations.
3. Assign triangle-centroid UVs across all three vertices in `MeshShadingMode.FlatPerTriangle` so flat-shaded LowPoly triangles render crisp uniform facet tones without intra-triangle Gouraud blur.
4. Update `WallpaperGenerator` with an interactive `Vertex Jitter` slider, `4..90` close-up grid range, Bold Crystal close-up default (`7` rows, `0.34` jitter), and refreshed `2x`-captured README cover and collage showcase visuals.
