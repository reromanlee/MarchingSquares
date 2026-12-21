### A. Repository Bootstrap and Environment Probes (Independent | Est: 40m)

### Context and Approach

Establishes ground-truth Unity `2022.3.62f3` and `6000.0.85f1` runtime assumptions before authoring package or sample code, then locks repository hygiene (`harden-rules`, `unity-package`, `repository-workflow`) and GitHub Actions CI.

- [x] A1. Probe Unity 2022.3 and Unity 6 shader and UI Toolkit support (Independent | Tier: Middle | Effort: Medium | Est: 15m)
  - Context: Verifies `Sprites/Default` vertex-color shader availability and runtime `UIDocument` plus `PanelSettings` compatibility across Unity `2022.3.62f3` and `6000.0.85f1` before committing to programmatic UI Toolkit HUDs and RP-agnostic materials.
  - Scope & Entry: `Scope: UnityProject/`, `Entry: UnityProject/Packages/manifest.json` (new), `UnityProject/.gitignore` (new)
  - Action: Scaffold minimal zero-bloat `UnityProject/Packages/manifest.json` (wiring `"com.reromanlee.marchingsquares": "file:../../UnityPackage"` once `C1` exists or minimal engine modules `com.unity.modules.uielements`, `com.unity.modules.physics2d`, `com.unity.modules.imgui`, `com.unity.test-framework` for the probe) and `UnityProject/.gitignore`, then run scratch-isolated batchmode probes on both `2022.3.62f3` and `6000.0.85f1` confirming `dotnet --version >= 8.0`, `Shader.Find("Sprites/Default") != null`, and runtime `UIDocument` / `PanelSettings` creation.
  - Verify: `dotnet --version` exits `0` (`>= 8.0`) and both Unity `2022.3.62f3` and `6000.0.85f1` batchmode probes exit `0` with `0` `CS` warnings/errors and logged pass tokens for `Sprites/Default` and `UIDocument`.

- [x] A2. Scaffold root hygiene configs and mirrored MIT licenses (Depends on: A1 | Tier: Low | Effort: Low | Est: 10m)
  - Context: Locks UTF-8, LF line endings, C# brace and strictness rules, Unity YAML attributes, `.gitignore`, `.npmignore`, and byte-identical MIT licenses across repository root and standalone `UnityPackage/`.
  - Scope & Entry: `Scope: repository root and UnityPackage/`, `Entry: LICENSE.md` (new), `UnityPackage/LICENSE.md` (new), `.editorconfig` (new), `.gitattributes` (new), `.gitignore` (new), `UnityPackage/.npmignore` (new)
  - Action: Author MIT `LICENSE.md` (copyright `Roman Likhadievski`) mirrored byte-for-byte to `UnityPackage/LICENSE.md`, plus `unity-package` and `harden-rules` `.editorconfig`, `.gitattributes`, `.gitignore`, and `UnityPackage/.npmignore`.
  - Verify: `harden_rules.py check`, `encode_text.py check`, and `line_endings.py check` exit `0`, and SHA-256 of `LICENSE.md` equals SHA-256 of `UnityPackage/LICENSE.md`.

- [x] A3. Configure GitHub Actions CI workflows and CI documentation (Depends on: A2 | Tier: Middle | Effort: Medium | Est: 15m)
  - Context: Adds fast-lane `< 2 min` `.NET` NUnit + plugin-parity CI, tree-SHA-gated Unity `2022.3` and `Unity 6` CI (gracefully skipping with `::notice::` when `UNITY_LICENSE` is unset), repository hygiene checks, artifact cleanup, and `Documentation/CI.md`.
  - Scope & Entry: `Scope: .github/workflows/ and Documentation/`, `Entry: .github/workflows/continuous-integration.yml` (new), `.github/workflows/dotnet.yml` (new), `.github/workflows/unity.yml` (new), `.github/workflows/cleanup.yml` (new), `Documentation/CI.md` (new)
  - Action: Author cross-OS (`ubuntu-latest`, `windows-latest`, `macos-latest`) `dotnet.yml`, `unity.yml`, `continuous-integration.yml`, `cleanup.yml` with pinned action refs, `concurrency`, `permissions`, `timeout-minutes`, and static job names, plus concise `Documentation/CI.md`.
  - Verify: `repository_workflow.py check .github/workflows Documentation/CI.md` and `clean_markdown.py check Documentation/CI.md` exit `0` with `0` errors.
