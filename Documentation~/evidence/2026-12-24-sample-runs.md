# Sample runs: StressBenchmark and PhaseBShowcase (Play mode, 2026-12-24)

One recorded local run of the two `com.cuvara.dots` samples that ship under `Samples~/`. The numbers are a
single run on one developer machine, in the Unity **Editor** Play mode, with other processes on the machine.
**They are not a capacity claim**, not a regression baseline, and not comparable with a player build.

## Run identity

| Item | Value |
|---|---|
| Package under test | `com.cuvara.dots` 0.35.0, branch `feat/packages/s14-packages-mvp-dots-samples-run`, base commit `e4326b5` plus the uncommitted sample changes listed under "Sample changes" |
| Run date (UTC) | 2026-12-24, 17:03Z to 17:57Z |
| Unity | 6000.6.7f1 |
| Entities / Physics / Burst / Collections / Mathematics | 6.6.0 / 6.6.0 / 2.0.0 / 6.6.0 / 1.4.0 (resolved in `packages-lock.json`) |
| Netcode | `com.cuvara.netcode` v0.52.0 (git `9394114f`) |
| Shared.GameLogic | `com.rpgmmo.shared-gamelogic` sgl-v0.7.0 (git `86a654f7`) |
| Other pins | VContainer 1.18.0, UniTask 2.5.11, MessagePipe + VContainer bridge 1.8.2 |
| Machine class | Intel Core i5-14600KF (14 cores, 20 threads), 32 GB RAM, Windows 11. 9 to 12 GB RAM was free at each launch |
| Mode | Editor Play mode, `-batchmode` (no `-nographics`), domain reload on, Editor `Debug` configuration. A player build has less overhead |

## Scratch project

A new project `%TEMP%/dots-samples-run-scratch`, outside every repository. Its `Packages/manifest.json` is the
"full stack" row of `.github/workflows/ci.yml` (netcode, SGL, VContainer, MessagePipe, UniTask, OpenUPM scoped
registry) plus `com.unity.physics` 6.6.0 (the "physics present" row), with `com.cuvara.dots` as
`file:<worktree>`. The built-in modules physics, ui, uielements, imgui, jsonserialize, animation, audio,
particlesystem and unitywebrequest are listed explicitly, because the CI manifest relies on defaults.
`Samples~/StressBenchmark` and `Samples~/PhaseBShowcase` were copied to `Assets/Samples/` (byte-identical to
the worktree, checked with `diff -r`, `.meta` files excluded).

An Editor script in the scratch project only (`Assets/Editor/SamplesRunDriver.cs`, not part of the package) opens
each scene or an empty scene, enters Play mode, records every log line with a timestamp and the
`GC Allocated In Frame` profiler counter once per sampled frame, leaves Play mode when the sample reports
completion, and exits the Editor.

### Compile result

0 lines match `error CS` in each of the three Editor logs. The optional assemblies
`Cuvara.DOTS.Samples.PhaseBShowcase.Netcode` (`CUVARA_NETCODE`) and `Cuvara.DOTS.Samples.PhaseBShowcase.Physics`
(`CUVARA_DOTS_PHYSICS`) both compiled and ran: both have a `defineConstraint` on their define, so they exist only
when `com.cuvara.netcode` (>= 0.40.0) and `com.unity.physics` are present. The Lifecycle and Physics scenes ran
their scripted steps, which proves it.

## StressBenchmark

Command line per run (after `-batchmode -executeMethod SamplesRunDriver.Run`): `-stress-pure` or `-stress-hybrid`,
`-stress-warmup 3`, `-stress-max-entities 10000000`. Tiers are `BenchmarkTier.DefaultTiers` (100, 1K, 10K, 1M, 10M,
100M). Each tier spawns 70% simulation entities and 30% Unity.Physics bodies. Frame times are the sample's own
`[STRESS-BENCH]` lines, measured over the 10 s (100 to 10K) or 15 s (1M and up) window after a 3 s warm-up. Entity
counts come from the same lines.

### Pure DOTS (`PureDotsBenchmark`)

| Tier | Entities (sim + phys) | Spawn ms | Frames | Frame mean ms | p50 ms | p95 ms | p99 ms | max ms | GC alloc window (sampled frames / total bytes / mean B per frame / max B in a frame) | Result |
|---|---|---|---|---|---|---|---|---|---|---|
| 100 | 100 (70 + 30) | 8 | 16626 | 0.602 | 0.453 | 1.304 | 1.982 | 421.581 | 11408 / 1,768 / 0.2 / 52 | PASS |
| 1K | 1,000 (700 + 300) | 9 | 10942 | 0.914 | 0.720 | 1.993 | 3.018 | 36.352 | 10903 / 2,600 / 0.2 / 52 | PASS |
| 10K | 10,000 (7,000 + 3,000) | 105 | 11735 | 0.852 | 0.681 | 1.838 | 2.632 | 9.337 | 11645 / 2,776 / 0.2 / 176 | PASS |
| 1M | 1,000,000 (700,000 + 300,000) | 10302 | 894 | 16.781 | 15.574 | 29.872 | 34.361 | 44.960 | 703 / 2,964 / 4.2 / 52 | PASS |
| 10M | 10,000,000 (7,000,000 + 3,000,000) | 111679 | 96 | 157.676 | 156.816 | 200.487 | 225.124 | 225.124 | 78 / 2,080 / 26.7 / 52 | PASS |
| 100M | 100,000,000 | - | - | - | - | - | - | - | - | SKIPPED (see below) |

### Hybrid (`HybridBenchmark`, views capped at 50,000)

| Tier | Entities (sim + phys) | Spawn ms | Frames | Frame mean ms | p50 ms | p95 ms | p99 ms | max ms | GC alloc window (sampled frames / total bytes / mean B per frame / max B in a frame) | Result |
|---|---|---|---|---|---|---|---|---|---|---|
| 100 | 100 (70 + 30) | 9 | 12820 | 0.780 | 0.646 | 1.493 | 1.908 | 67.137 | 9896 / 1,924 / 0.2 / 52 | PASS |
| 1K | 1,000 (700 + 300) | 6 | 6175 | 1.620 | 1.398 | 2.817 | 3.391 | 26.971 | 6166 / 2,600 / 0.4 / 52 | PASS |
| 10K | 10,000 (7,000 + 3,000) | 79 | 766 | 13.071 | 13.962 | 17.671 | 20.455 | 25.185 | 762 / 3,491 / 4.6 / 819 | PASS |
| 1M | 1,000,000 (700,000 + 300,000) | 7689 | 165 | 91.187 | 89.796 | 103.772 | 111.047 | 114.982 | 145 / 4,386 / 30.2 / 1786 | PASS |
| 10M | 10,000,000 (7,000,000 + 3,000,000) | 82784 | 66 | 228.007 | 227.454 | 241.802 | 251.244 | 251.244 | 61 / 4,958 / 81.3 / 1838 | PASS |
| 100M | 100,000,000 | - | - | - | - | - | - | - | - | SKIPPED (see below) |

For tiers up to 50K every entity also has a pooled primitive GameObject view. At 1M and 10M, 50,000 entities have
views and the rest are simulation-only (the sample's view cap). The view layer is why the hybrid mean frame time
is 1.3x to 1.8x the pure value at 100 and 1K entities, about 15x at 10K and about 5x at 1M.

### Managed allocations

The sample does not report them. The driver reads the profiler counter `GC Allocated In Frame`
(`ProfilerCategory.Memory`) from `EditorApplication.update`, once per distinct `Time.frameCount`, and sums the
samples that fall inside each tier's measured window (spawn log line plus 3 s, up to the tier summary line).
Reading the table: **managed allocation in the measured window is close to zero in the pure mode (about 2 to 3 KB
over 10 to 15 s, at most 176 bytes in any one sampled frame) and small in the hybrid mode (up to 5 KB per window,
at most 1.8 KB in one sampled frame).** Limit: the Editor update tick runs for only part of the player frames when
frames are very short (for example 11,408 sampled of 16,626 frames in the pure 100 tier), so these are lower bounds
over the sampled frames. They also include whatever the Editor allocates in Play mode. They are not a
whole-process figure and do not include native or ECS (unmanaged) memory.

### Skipped tier

| Mode | Tier | Result | Reason |
|---|---|---|---|
| Pure, Hybrid | 100M | SKIPPED | 100,000,000 entities, about 12.2 GB by the sample's own 128 B per entity estimate and more by the real archetype size (a 10M tier costs 80 to 110 s to spawn). At launch 9 to 12 GB of RAM was free; the rule is to keep at least 2 GB headroom and never swap. The run used `-stress-max-entities 10000000`, and the sample logged `Skipping tier 100M (100,000,000 entities) — above the 10,000,000 entity limit.` The sample's own 60% RAM guard (about 19.6 GB on this machine) would not have skipped it. |

Process peak memory was not measured (the `ws=` field the driver logs read 0 on this machine and is ignored).

## PhaseBShowcase

Run with `-showcaseAutorun` (default 1 s step delay). The autorun leaves Play mode when a scene finishes (the Editor
branch of `ShowcaseAutorun.Finish`), which the driver detects from the `[PhaseB] <Scene>: N passed, M failed` line.
Expected before the run (from the sample README and each step's own `expected=` label): every step PASS, 0 failed,
with 27, 22, 16 and 17 steps respectively.

| Scene | Expected | Observed | Result | Run time |
|---|---|---|---|---|
| ModulesAndConfig | 27 passed, 0 failed | `[PhaseB] ModulesAndConfig: 27 passed, 0 failed` | PASS | about 37 s |
| PoolAndChunks | 22 passed, 0 failed | `[PhaseB] PoolAndChunks: 22 passed, 0 failed` | PASS | about 21 s |
| PhysicsEvents | 17 passed, 0 failed | `[PhaseB] PhysicsEvents: 17 passed, 0 failed` | PASS | about 14 s |
| LifecycleEventsAndMinimap | 16 passed, 0 failed | `[PhaseB] LifecycleEventsAndMinimap: 16 passed, 0 failed` | PASS | about 16 s |

82 of 82 step lines PASS, 0 FAIL. Key observations per scene (the step `expected=` label is the expected value):

- **ModulesAndConfig**: idempotent install (`InstallCount(A,PhaseBDemo)` 1 then 2, module list stays 3), per-world
  isolation (`modules(B)` stays 2 after `uninstall-a`), scope change refused, `SystemOrderVerifier` 0 violations,
  broken library gives 5 errors with all five codes (`DuplicateName`, `EmptyName`, `MissingConfig`, `EmptyViewKey`,
  `MissingPrefab`), catalog version 1 then 2, held ref stale after rebuild, unstamped ref has version 0.
- **PoolAndChunks**: duplicate release counted once, foreign release counted, external destroy found by sweep,
  admission cap gives 4 granted and 2 rejected, Destroy policy kills the leased instance and Detach keeps it,
  shared `sphere` key survives chunk A's release (`refs(sphere)` 2 then 1 then 0), release while warming leaves the
  chunk untracked, five cycles return to `chunks=0 trackedKeys=0`. The expected dispose warnings appeared:
  `PooledViewAssetProvider disposed with N instance(s) still acquired; policy Destroy|Detach.`
- **PhysicsEvents**: `Enter` phase seen, destroy mid-contact gives an `Exit` with `AnyEntityDestroyed`, collider
  leases and blobs return to 0 after clearing and after the install/uninstall cycles, both movers have exactly one
  integrator, the guard refuses a double integrator and the tag is restored.
- **LifecycleEventsAndMinimap**: 4 spawned ids and 4 mirror entities, a delta raises no new lifecycle events, AOI
  re-entry makes a new entity, reconnect gives 4 `SessionReset` despawns, external destruction gives one
  `ExternalDestruction` despawn, teardown despawns the 3 live ids, and the minimap has 4 entries. The step
  `camera-two-targets` logs one `Debug.LogError`: `[Cuvara.DOTS] CameraFollowSystem found 2 entities tagged
  CameraFollowTarget; exactly one is expected ...`. That is the documented `HoldAndReport` refusal, which the step
  provokes on purpose. It is not a failure, and the autorun does not count it.

## Findings

Sample defect, fixed in this change (see "Sample changes"):

1. `HybridBenchmark.Start` called `DotsViewBootstrap.Install(world, ...)` before `world` was assigned (the base
   class assigns it in its own `Start`, which `HybridBenchmark.Start` calls last). The first hybrid run threw
   `ArgumentNullException: Value cannot be null. Parameter name: world` at `HybridBenchmark.cs:40` and the benchmark
   then sat idle: no tier ran, no `[STRESS-BENCH]` result, and the Editor kept looping until the driver's 30 minute
   no-output limit stopped it. `-stress-hybrid` could never have run before this fix.

Observations, not changed here (outside the owned sample folders or not a sample defect):

2. Every Play-mode entry logs an `ArgumentOutOfRangeException` from `UnityEditor.Search.SearchDatabase` /
   `SearchInit.IndexationOnStartup`. This is Editor noise from the batchmode project, not from the samples or the
   package.
3. Entities warns `Ignoring invalid [Unity.Entities.UpdateAfterAttribute] ...` for these pairs, because the two
   systems are not in the same group: `ViewTransformSyncGroup` after `ViewLifecycleGroup`, `MinimapDataSystem`
   after `EntityViewTransformSyncSystem`, `TimeToLiveSystem` after `HealthDeathSystem`, `SpinSystem` after
   `MoveBounceSystem`, `MoveBounceSystem` after `MoveTowardSystem`. These attributes live in `Runtime/`, so this is a
   follow-up for the package, not a sample fix. It does not fail any scene.
4. Each showcase scene logs `No Theme Style Sheet set to PanelSettings PhaseBPanelSettings, UI will not render
   properly`. The theme GUID in `PhaseBPanelSettings.asset` did not resolve in this scratch project (cause not investigated; the project has no
   `com.unity.ugui`). The autorun asserts state, not pixels, so all steps still passed. UI rendering was not
   checked in this run.

## Sample changes made for this run

- `Samples~/StressBenchmark/HybridBenchmark.cs`: assign `world` at the start of `Start` and stop with an error when
  there is no default world (finding 1).
- `Samples~/StressBenchmark/StressBenchmarkBase.cs`, `StressBenchmarkBootstrap.cs`, `README.md`: new
  `-stress-max-entities N` flag. Tiers above N are skipped and logged. It exists so a tier that does not fit in the
  machine's free RAM can be skipped and recorded instead of risking a swap. The default is no limit, so existing
  behaviour is unchanged.
- Default-path fix made after the runs: the first version of the `-stress-max-entities` parse cast a clamped float to
  `int` and overflowed to a negative limit when the flag was absent, which would have skipped every tier. It now
  parses with a `0 or absent = no limit` sentinel. All four runs above passed `-stress-max-entities 10000000`
  explicitly, so the recorded numbers are unaffected. The default path was not re-run (no Unity run in this fix).

## Runs and machine lock

| Run | Unity process | Lock held (UTC) | Outcome |
|---|---|---|---|
| Showcase, 4 scenes (includes first import and compile) | one | 17:03:03 to 17:07:11 | 82/82 PASS |
| StressBenchmark pure | one | 17:16:34 to 17:21:31 | 5 tiers measured, 100M skipped |
| StressBenchmark hybrid, first attempt | one | 17:21:42 to 17:52:54 | sample defect, no tier ran (finding 1) |
| StressBenchmark hybrid, after fix | one | 17:53:05 to 17:57:38 | 5 tiers measured, 100M skipped |

Method limits: single run per mode, no repeat, no control arm, other applications were running, and the Editor adds
overhead. The 1M and 10M frame times are dominated by Unity.Physics on 30% of the entities.
