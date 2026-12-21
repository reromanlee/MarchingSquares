### Performance and allocation profile

All hot paths in `Reromanlee.MarchingSquares` operate over flat arrays, generation-stamped integer edge tables, and caller-owned reusable buffers to hold steady-state managed heap allocations at `0 B` after warmup.

### Measured DotNet core benchmarks

Measured in `Release` mode on `.NET 8.0` (`Reromanlee.MarchingSquares.dll`, `netstandard2.1`, single thread, warmed buffers, `GC.GetAllocatedBytesForCurrentThread()` verified):

| Workload | Grid dimensions | Output geometry | Mean CPU time | Steady-state allocation |
| --- | --- | --- | --- | --- |
| Incremental chunk brush + mesh + contour | `16x16` chunk inside `96x96` (`6x6` chunks) | Touched chunk mesh + contours | `0.033 ms` | `0 B` |
| Full-field 1D contour stitching | `128x128` cells | `9` stitched polylines (`1,149` points) | `0.132 ms` | `0 B` |
| Full-field indexed filled mesh | `128x128` cells | `18,100` triangles (`9,757` shared vertices) | `1.044 ms` | `0 B` |
| Multi-band LowPoly wallpaper (`9` layers) | `96x54` cells x `9` bands (`FlatPerTriangle`) | `51,578` flat triangles | `1.895 ms` | `0 B` |

### Complexity and memory bounds

1. Filled mesh extraction (`MarchingSquaresMesher`): `O(cells)` time per layer; indexed mode deduplicates corner and edge vertices via `O(1)` generation-stamped arrays instead of hash tables (`0` bucket collisions, `0` GC pressure).
2. Contour stitching (`MarchingSquaresContourExtractor`): `O(cells)` time via integer edge-slot adjacency arrays (`_nextEdge`, `_prevEdge`), avoiding float coordinate dictionaries and quadratic chain scans.
3. Chunked incremental remeshing (`ChunkedScalarField2D` + `ChunkedMarchingSquares`): `O(brushArea)` dirty marking and `O(dirtyChunks * chunkCells)` extraction; localized brush strokes touch `1..4` chunks instead of rebuilding the entire canvas.
4. Unity mesh upload (`MarchingSquaresMeshAdapter`): packs each vertex into `24 B` (`Vector3` + `Color32` + `Vector2`) inside reusable managed arrays uploaded with `Mesh.SetVertexBufferData` and `MeshUpdateFlags.DontValidateIndices | DontRecalculateBounds | DontNotifyMeshUsers`, eliminating per-upload `List<T>` copies and redundant Unity bounds passes.

### Automated allocation regression gate

`DotNet/Tests/MarchingSquares.Tests/AllocationTests.cs` runs on every push and pull request across Linux, Windows, and macOS in `.github/workflows/dotnet.yml`, asserting `0 B` thread allocations across five consecutive iterations of FBM noise generation, indexed mesh extraction, multi-band flat extraction, contour stitching, brush stamping, and chunked dirty remeshing after warmup.
