### Continuous integration in detail

Four workflows in `.github/workflows` verify the standalone `.NET` core across operating systems, gate Unity `2022.3` LTS and `Unity 6` test and player build runs by git tree SHA, and sweep stale caches and artifacts nightly.

| Workflow | File | Automatic triggers | Manual trigger | Timeout | Storage per run |
| --- | --- | --- | --- | --- | --- |
| `DotNet` | `dotnet.yml` | Pull request, push to `main`, and nightly at `03:00 UTC` | `workflow_dispatch` | `20` min | `0 B` on pass (`.trx` logs on failure, `7` days) |
| `Continuous integration` | `continuous-integration.yml` | Pull request and push to `main` (ignoring `.md`, `.jpg`, `.png`, `.svg`) | `workflow_dispatch` | `5` min gate + Unity child | `41 B` `passed-files-<tree>` marker (`7` days) |
| `Unity` | `unity.yml` | Invoked by `continuous-integration.yml` via `workflow_call` when `UNITY_LICENSE` is configured | Indirect via `continuous-integration.yml` | `60` min tests / `90` min builds | Unity `Library` cache + test logs (`7` days) |
| `Cleanup` | `cleanup.yml` | Nightly at `04:00 UTC` | `workflow_dispatch` (`olderThanHours`) | `10` min | Reclaims stale caches and artifacts when idle |

### DotNet fast lane (`dotnet.yml`)

1. Runs on `ubuntu-latest`, `windows-latest`, and `macos-latest` on pull requests and manual dispatches, `ubuntu-latest` and `windows-latest` on `main` pushes, and `ubuntu-latest` on nightly schedules.
2. Builds `DotNet/MarchingSquares.sln` in `Release` with `TreatWarningsAsErrors=true` and `Deterministic=true`.
3. Re-runs `dotnet build -p:UpdateUnityPackage=true` followed by `git diff --exit-code --stat -- UnityPackage/Runtime/Plugins` so stale or mismatched plugin binaries fail CI immediately.
4. Executes the NUnit `3.14.0` suite (`MarchingSquares.Tests`), including `0 B` steady-state allocation checks and `UnityPluginTests` `SourceFingerprint` plus embedded PDB validation.

### Tree-SHA gated Unity verification (`continuous-integration.yml` and `unity.yml`)

1. Checks whether `secrets.UNITY_LICENSE` is configured; when absent, logs a `::notice::` and skips remote Unity Editor jobs without failing pull requests.
2. On pushes to `main`, looks up an unexpired `passed-files-<tree>` artifact for the exact commit tree SHA and skips redundant Unity reruns after a squash merge whose tree already passed on the pull request.
3. Executes EditMode and PlayMode tests on Unity `2022.3.62f3` and `6000.0.85f1`, fails on any `warning CS` inside `UnityPackage/`, and builds sample players for `WebGL` and `StandaloneLinux64` via `Reromanlee.MarchingSquares.ContinuousIntegration.PlayerBuild.Build`.

### Collision-safe storage cleanup (`cleanup.yml`)

1. Queries active workflow runs and exits cleanly without deleting caches or artifacts whenever any other run is queued or in progress.
2. Deletes caches and artifacts belonging to deleted branches or exceeding `olderThanHours` (`24` by default), preserving unexpired `passed-files-*` markers and `test-results-*` failure logs on active branches unless `olderThanHours` is set to `0`.
