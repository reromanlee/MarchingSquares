### C. Unity Package Runtime, Manifests, and Tests (Depends on: B4 | Est: 1h 05m)

### Context and Approach

Wraps `Reromanlee.MarchingSquares.dll` in a zero-dependency, C# `9.0`-strict UPM package (`com.reromanlee.marchingsquares`) compatible from Unity `2022.3` LTS through `Unity 6+` across Desktop, Mobile, WebGL, and Headless Dedicated Servers, with deterministic `Mesh` / `Material` / `EdgeCollider2D` cleanup and `0 B` steady-state upload paths.

- [x] C1. Author package manifest, assembly definitions, and stripping guards (Depends on: B4 | Tier: Middle | Effort: Medium | Est: 15m)
  - Context: Establishes the canonical UPM manifest (`com.reromanlee.marchingsquares`, `"unity": "2022.3"`, `0` bloat dependencies), non-colliding `Reromanlee.MarchingSquares.Unity.asmdef`, `Editor` `.asmdef`, `AssemblyInfo.cs`, and IL2CPP stripping protection (`link.xml`).
  - Scope & Entry: `Scope: UnityPackage/ root, Runtime/, and Editor/`, `Entry: UnityPackage/package.json` (new), `UnityPackage/Runtime/Reromanlee.MarchingSquares.Unity.asmdef` (new), `UnityPackage/Runtime/AssemblyInfo.cs` (new), `UnityPackage/Runtime/link.xml` (new), `UnityPackage/Editor/Reromanlee.MarchingSquares.Editor.asmdef` (new)
  - Action: Write `UnityPackage/package.json` (MIT, `reromanlee/MarchingSquares` URLs, lowercase keywords, author `Roman Likhadievski`, empty initial `dependencies`), `Reromanlee.MarchingSquares.Unity.asmdef` (`rootNamespace: "Reromanlee.MarchingSquares"`), `AssemblyInfo.cs`, `link.xml`, and `Editor` `.asmdef` (`includePlatforms: ["Editor"]`).
  - Verify: `unity_package.py fix . --write` and `unity_package.py check --require-package` exit `0` with `0` manifest, `.asmdef`, or `.meta` violations.

- [x] C2. Implement zero-alloc Unity mesh, contour, chunk, collider, and WebGL bridges (Depends on: C1 | Tier: Top | Effort: Extra | Est: 30m)
  - Context: Bridges `DotNet` buffers into Unity `Mesh` objects (`XY` plane, clockwise front-face winding toward `-Z`), RP-agnostic `Sprites/Default` vertex-color materials, pooled `EdgeCollider2D` sync, headless `GraphicsDeviceType.Null` guards, disabled-Domain-Reload static resets, and cross-platform Desktop/WebGL PNG file export.
  - Scope & Entry: `Scope: UnityPackage/Runtime/`, `Entry: UnityPackage/Runtime/Mesh/MarchingSquaresMeshAdapter.cs` (new), `UnityPackage/Runtime/Components/` (new), `UnityPackage/Runtime/Platform/MarchingSquaresFileExporter.cs` (new), `UnityPackage/Runtime/Plugins/WebGL/MarchingSquaresFileDownload.jslib` (new)
  - Action: Implement `MarchingSquaresMeshAdapter` (reusable `NativeArray` / typed vertex upload with `MeshUpdateFlags.DontRecalculateBounds | DontValidateIndices`, `0 B` steady-state GC), `MarchingSquaresMaterialFactory` (`Sprites/Default` shared-lifecycle guard + headless null-device check + `SubsystemRegistration` reset), `MarchingSquaresChunkView`, `MarchingSquaresContourView` (expanded 2D quad-ribbon contour mesh), `MarchingSquaresCollider2DSync` (pooled `EdgeCollider2D` sync), `MarchingSquaresFileExporter` (atomic temp-and-replace Desktop save + `WebGL` `.jslib` browser download), and `MarchingSquaresFileDownload.jslib`.
  - Verify: `unity_package.py fix . --write` and `unity_package.py check --require-package` exit `0` with `0` C# 10+ syntax violations and `0` missing `.meta` files.

- [x] C3. Add Unity EditMode and PlayMode tests across 2022.3 and Unity 6 (Depends on: C2 | Tier: Middle | Effort: High | Est: 20m)
  - Context: Validates Unity mesh upload parity, deterministic `Destroy`/`DestroyImmediate` lifecycle, headless safety, chunk view updates, contour ribbon generation, `EdgeCollider2D` sync, and CI player build harness on both Unity `2022.3.62f3` and `6000.0.85f1`.
  - Scope & Entry: `Scope: UnityPackage/Tests/ and UnityProject/Assets/Editor/`, `Entry: UnityPackage/Tests/Editor/` (new), `UnityPackage/Tests/Runtime/` (new), `UnityProject/Assets/Editor/PlayerBuild.cs` (new)
  - Action: Wire `UnityProject/Packages/manifest.json` `"com.reromanlee.marchingsquares": "file:../../UnityPackage"` and `"testables"`, create `Tests/Editor/` and `Tests/Runtime/` `.asmdef` files (`overrideReferences: true`, `nunit.framework.dll`, `Reromanlee.MarchingSquares.dll`, `UNITY_INCLUDE_TESTS`) and NUnit tests, add `UnityProject/Assets/Editor/PlayerBuild.cs`, and run `unity_package.py fix . --write`.
  - Verify: `unity_package.py check --require-package` exits `0`, and `unity_package.py run --mode editmode` plus `--mode playmode` exit `0` on BOTH Unity `2022.3.62f3` and `6000.0.85f1` with `0` failed tests and `0` `CS` warnings/errors.
