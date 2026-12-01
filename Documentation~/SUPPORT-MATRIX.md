# Support matrix

What is in `com.cuvara.dots` **as of the source on this branch (0.27.1 + `feat/matrix-events`)**,
classified by how far each feature actually goes. Written from the tree, cross-checked against the
consuming client (`IndieRPGMMOAdventure`, then on Unity 6000.3.9f1, manifest pin
`https://github.com/Cuvara/UnityDots.git#v0.27.1`) and the CI workflow. Since 0.34.0 the package
targets Unity **6000.6.7f1** (floor 6000.6) and the Entities 6.6 package line; §3 and §4 below
describe that line. Where an earlier README,
ROADMAP or CHANGELOG line says more than the source does, **the source wins and the line is
corrected here**.

Two things this file separates on purpose:

- **Source presence vs. runtime acceptance.** A type existing in `Runtime/` is not the same as a
  system that is installed, ticked and observed; a test compiling is not the same as a test running
  in a given configuration. Each row says which.
- **Network presence vs. visual presence.** A replicated entity being *present* (a mirror entity
  exists) and its view being *acquired* (a GameObject is linked) are different lifecycles with
  different events. See `NETWORK-LIFECYCLE.md`.

## 1. Classification key

| Class | Meaning |
|---|---|
| **implemented** | Code exists, is installed by a documented entry point, and has at least one test or integration example that exercises it at runtime |
| **integrated in client** | The client project has a live call site (`Assets/Scripts/DI/Dots/*`) — not merely the assembly compiled |
| **sample-only** | Exists only under `Samples~/`; copied into a consumer, never part of the installed package assemblies |
| **data-contract-only** | A struct/component/singleton type with **no producer or no consumer in the package** — safe to reference, does nothing on its own |
| **planned** | Named in a roadmap or changelog; no code in the tree |
| **in progress** | Being changed concurrently on a sibling branch; the description here is the 0.27.1 behaviour |

## 2. Feature matrix

| Feature | Class | Where | Tests | Client |
|---|---|---|---|---|
| Entity↔view link, spawn/despawn, transform sync (`EntityViewRequest` → `EntityViewLink`, registry, 3 systems) | implemented, integrated in client | `Runtime/Views` | PlayMode `EntityViewLifecycleTests`, `ViewConfigSpawnTests`; EditMode `SweepDestroyedTests`, `ViewSystemGroupLayoutTests` | `RegisterDotsViews` → `DotsViewBootstrap.Install` at root scope |
| View configuration as data (`ViewConfig`, `ViewArchetypeLibrary`, `ViewConfigCatalog`, `ViewConfigRef`, blob table) | implemented, integrated in client | `Runtime/Configuration` | `ViewConfigCatalogTests`, `ViewConfigSpawnTests` | catalog built in code in `DotsWorldBridge` |
| `ViewSortingKey` (2D sorting layer/order) | **data-contract-only, formally unsupported** until a 2D consumer exists (decision recorded in `MINIMAP-OVERLAY.md § 2D sorting`) | `Runtime/Configuration/ViewSortingKey.cs` | none | not used |
| Chunk-aware provisioning (`ChunkViewProvisioner`, refcounted keys, cascade release, `ChunkState`) | implemented; **in progress on `feat/pool-chunk` (D03)** | `Runtime/Provisioning` | `ChunkViewProvisionerTests`, `ChunkReleaseSafetyTests`, `ChunkStateTrackingTests`, PlayMode `EntityViewCascadeTests` | registered by `RegisterDotsViews`; **no client call site** for `PrewarmChunkAsync`/`ReleaseChunk` |
| `PooledViewAssetProvider` (SetActive pooling) | implemented; **in progress on `feat/pool-chunk` (D02)** | `Runtime/Provisioning/PooledViewAssetProvider.cs` | `PooledViewAssetProviderTests` (12) | not used — client ships its own `PrimitiveViewAssetProvider` |
| `IViewAssetProvider` seam | implemented, integrated in client | `Runtime/Provisioning/IViewAssetProvider.cs` | every view test via a fake | client implements it (`Assets/Scripts/DI/Dots/PrimitiveViewAssetProvider.cs`) |
| GameFoundation provider (`GameFoundationViewAssetProvider`, `RegisterGameFoundationViewProvisioning`) | implemented, **compile-checked only** | `Runtime.GameFoundation` | none — no test assembly references it | not used (client chose primitives; see its provider's remarks) |
| Simulation components/systems (`TimeToLive`, `Health`, `MoveToward`, `MoveData`+bounce, `SpinSpeed`) | implemented, integrated in client | `Runtime/Simulation` | PlayMode `SimulationSystemsTests`, `ParallelSchedulingBenchmark` | `DotsSimulationBootstrap.InstallSimulationSystems` in `DotsWorldBridge`; `Health`/`TimeToLive` referenced |
| `ISimulationModel` seam over `Shared.GameLogic` | implemented, integrated in client | `Runtime/Simulation/ISimulationModel.cs`, `Runtime.GameLogic` | `SimConstantsParityTests`, `SimulationSeamGoldenVectorTests` (41) | `RegisterSimulationModel` |
| `EntityArchetypePreset` + `ArchetypeFactory` | implemented; **in progress on `feat/bootstrap-config` (D05)** | `Runtime/Configuration` | `ArchetypeFactoryTests` (8) | not used |
| Messaging seam (`IDotsPublisher`/`IDotsSubscriber`, `ViewSpawned`, `ViewDespawned`, `ChunkWarmed`, `ChunkReleased`, `ChunkCascadeReleased`) | implemented | `Runtime/Messaging` | `RecordingViewAssetProvider`-based tests observe `ViewSpawned`/`ViewDespawned` | client registers MessagePipe brokers for all five |
| MessagePipe adapters (`RegisterDotsMessaging`) | implemented, **compile-checked only** | `Runtime.DI` | none (no test assembly references `Cuvara.DOTS.DI`) | `RegisterDotsMessaging` called |
| Netcode adapter (`DotsEntityView`, drain system, `NetworkEntity*` components, `TypeArchetypeResolver`) | implemented, integrated in client | `Runtime.Netcode` | `NetworkEntityViewTests` (24), `TypeArchetypeResolverTests`, `SnapshotSpaceMappingTests`, `NetcodeSystemLayoutTests` | `DotsNetcodeBootstrap.Install` + `WorldViewBinder` in `DotsWorldBridge` |
| ECS remote interpolation (`SetStateAtTick`, `SnapshotSample`, `RemoteInterpolationSystem`, clock) | implemented, integrated in client | `Runtime.Netcode` | `RemoteInterpolationTests` (8) | `SetStateAtTick` called from the snapshot handler |
| Client-side prediction driver (`LocalPredictionSystem`, `PredictedTransform`, `ReconciliationAnchor`) | implemented, integrated in client | `Runtime.Netcode.Prediction` | `LocalPredictionSystemTests`, `PredictionGroupLayoutTests` (19) | `DotsPredictionBootstrap.Install` |
| **Network lifecycle events** (`NetworkEntitySpawned`/`Despawned`, `NetworkEntityLifecycle`, `Uninstall(destroyMirrors)`) | **implemented on this branch** — was data-contract-only in 0.27.1 (declared, never published) | `Runtime.Netcode/EntityLifecycleEvents.cs`, `NetworkEntityLifecycle.cs`, drain | `NetworkLifecycleEventTests` (15), `NetworkEntityLifecycleTests` (9) | not yet — consumer is `Samples~/NetworkedPrediction/NetworkLifecycleLog.cs`; DI wiring `RegisterDotsNetworkLifecycle` |
| View overlay feed (`ViewOverlayAnchor`, `ViewOverlayBuffer`, `ViewOverlaySystem`, `ViewOverlayProjection`, `ViewOverlayReconciler<T>`, `IViewOverlayPresenter<T>`) | **implemented on this branch** — producer no longer goes stale on empty set, entries carry `Entity`, consumer contract (world→screen owner, behind-camera, distance, cadence, recycling) specified and helper-implemented; host owns camera + UI | `Runtime/Views` | `ViewOverlayConsumerTests` (13), `ViewOverlayAnchorTests` (5) | not used; sample consumer `HudOverlaysSample` |
| Minimap module (`MinimapMarker`, `MinimapEntry`, `MinimapBuffer`, `MinimapPlane`, `MinimapDataSystem`, `MinimapBootstrap`) + netcode marking (`IMinimapCategoryResolver`, `TypeMinimapCategoryResolver`) | **implemented on this branch** — was data-contract-only in 0.27.1; covers only marked entities (mirrors on the netcode path ⇒ only what the server replicated); buffer never stale; native list owned by the module | `Runtime/Views/Minimap*.cs`, `Runtime.Netcode/*MinimapCategoryResolver.cs` | `MinimapModuleTests` (19), `NetworkMinimapTests` (4) | not used; sample consumer `HudOverlaysSample` |
| Camera follow (`CameraFollowSystem`, `CameraFollowConfig`, `CameraFollowTarget`) | implemented system, **no installer** (`[DisableAutoCreation]`, not created by any bootstrap); `Camera.main` only; **in progress on `feat/bootstrap-config` (D04/D09)** | `Runtime/Views/CameraFollow*.cs` | none | not used |
| Physics helpers (`PhysicsBodyFactory`, `ColliderLibrary`, `PhysicsBodyValidation`, `SpatialQuery`) | implemented, tested in the **physics present** CI row | `Runtime.Physics` | `PhysicsBodyFactoryTests` (10), `ColliderLibraryTests` (6) | compiles in client (physics 6.6.0 on the 6000.6.7f1 line); no call site |
| `PhysicsMovementBridge` + `PhysicsMovementBootstrap` | implemented, installer, one-integrator rule (`PhysicsDrivenMovement`) | `Runtime.Physics` | `PhysicsMovementBootstrapTests` (6), `PhysicsBodyFactoryTests` | not used |
| Collision/trigger events (`EntityCollision`, `EntityTriggerEvent`, `PhysicsContactTracker`, `PhysicsEventCollectorSystem`, `PhysicsEventsBootstrap`) | implemented — enter/stay/exit per pair, identity `Entity` index **and** version | `Runtime.Physics` | `PhysicsContactTrackerTests` (11), `PhysicsEventsBootstrapTests` (8, real pipeline) | not used |
| Editor debug window (`EntityViewDebugWindow`) | implemented, untested | `Editor` | none | available |
| Hybrid Views sample (scene, `OrbitMotionSystem`, sample `PrimitiveViewAssetProvider`) | sample-only; **compiled in every CI row**, not run | `Samples~/HybridViews` | compile gate only | — |
| Networked Prediction sample (+ lifecycle log) | sample-only; compiled in the netcode CI row, runs only against a live backend | `Samples~/NetworkedPrediction` | compile gate only | — |
| Stress Benchmark sample | sample-only; **imported and compiled by CI since 0.34.0** (no `defineConstraints`; its physics path is gated by `DOTS_PHYSICS`), not run; the "100 → 100M entities" ramp is a *configured tier list*, not a measured result | `Samples~/StressBenchmark` | compile gate only | — |
| 2D tile data / LOS queries; `SpriteRenderer` sorting application | planned | — | — | — |
| Collision/trigger collector; culling/LOD; spawn budget; 2D sorting application | planned (D07, E01, E02, E07) | — | — | — |

## 3. Module matrix

For every assembly: what it needs, how it is installed, where it runs, which singletons it requires
or publishes, who owns what, and how it is torn down.

### `Cuvara.DOTS.Runtime` — core

| | |
|---|---|
| Dependencies | `com.unity.entities` 6.6.0, `com.unity.burst` 2.0.0, `com.unity.collections` 6.6.0, `com.unity.mathematics` 1.4.0 (+ `Unity.Transforms` from Entities). Nothing else, and CI's `no optional packages` row proves it. |
| Installation | `DotsViewBootstrap.Install(world, registry)` — publishes `EntityViewRegistryReference`, creates the whole group tree and the view systems. `DotsSimulationBootstrap.InstallSimulationSystems(world)` — simulation systems, independent of views. `ViewConfigCatalog.Build(library)` then `catalog.Install(world)` — publishes `ViewConfigTableReference`. All three are idempotent. |
| Update groups | `NetcodeSystemGroup` › `SnapshotApplyGroup`, `PredictionSystemGroup`; `ProvisioningSystemGroup` (empty) — in `InitializationSystemGroup`. `GameplaySystemGroup` › `MovementSystemGroup`, `LifecycleSystemGroup`, `DotsEndSimulationCommandBufferSystem` — in `SimulationSystemGroup`, before `TransformSystemGroup`. `ViewSystemGroup` › `ViewInterpolationGroup`, `ViewLifecycleGroup` (despawn → spawn), `ViewTransformSyncGroup` (sync → overlay) — in `PresentationSystemGroup`. Every group and system is `[DisableAutoCreation]`; the groups are the public ordering contract, the systems are `internal`. |
| Singletons | Requires: `EntityViewRegistryReference` (unmanaged, `UnityObjectRef<ManagedReferenceHolder>` to the registry; every view system `RequireForUpdate`s it). Optional: `ViewConfigTableReference` (bare-key path works without it). Published lazily: `ViewOverlayBufferReference` (unmanaged, points at the `ViewOverlayBuffer`; created by `ViewOverlaySystem` on first update; native list disposed in its `OnDestroy`; host code reads it with `DotsViewBootstrap.GetOverlayBuffer(world)`). `CameraFollowConfigReference` (to the `CameraFollowConfig`) is published by `CameraFollowBootstrap`; `MinimapBufferReference` (to the `MinimapBuffer`, read with `MinimapBootstrap.InstalledBuffer(world)`) by `MinimapBootstrap` (module `Minimap`, Session scope; native list released by `Uninstall` or by `MinimapDataSystem.OnDestroy`, idempotently). |
| Ownership | `EntityViewRegistry` is owned by whoever constructed it (the DI root scope in the client); it owns the handle → GameObject table, never the pool. `IViewAssetProvider` owns instances and prefabs. `ChunkViewProvisioner` owns per-chunk key refcounts and must be given an `IViewCascadeSink` (`EntityViewCascade`) or it will release assets under live views. Mirror/simulation entities belong to the world. |
| Teardown | `DotsViewBootstrap.Uninstall(world)` → `registry.Clear()` (recycles every live view, publishes `ViewDespawned` per view) and destroys the singleton; **systems stay in the world** and idle. `catalog.Dispose()` releases the blob. `world.Dispose()` runs `ViewOverlaySystem.OnDestroy`, which disposes the overlay list. There is no uninstall for the simulation systems; dispose the world. |

### `Cuvara.DOTS.Netcode` — snapshot adapter

| | |
|---|---|
| Dependencies | core + `com.cuvara.netcode` **≥ 0.31.0** (`versionDefines` → `CUVARA_NETCODE`; absent → assembly compiled out). Floor was 0.19.0 through 0.27.1; raised here because 0.31.0 is the release the client is adopting and the one CI pins. |
| Installation | `DotsNetcodeBootstrap.Install(world, view, interpolation = default)` after `DotsViewBootstrap.Install`. Publishes `NetworkEntityViewReference` (unmanaged, `UnityObjectRef<ManagedReferenceHolder>` to the view), `InterpolationSettings` + `InterpolationTimeline` (blittable, one entity); creates the drain in `SnapshotApplyGroup` and the two interpolation systems in `ViewInterpolationGroup`. Idempotent: a second call replaces the referenced view and re-seeds settings; the timeline is never reset. |
| Update groups | Drain: `SnapshotApplyGroup` (Initialization). Interpolation clock + evaluator: `ViewInterpolationGroup` (Presentation, before `ViewLifecycleGroup`). |
| Singletons | Requires `NetworkEntityViewReference` (drain), `InterpolationSettings`/`InterpolationTimeline` (interpolation). |
| Ownership | `DotsEntityView` is the consumer's (session-scoped in the client). The drain owns the id → entity map — the single source of truth for network presence — and the mirror entities it creates. `DotsEntityView.Lifecycle` (`NetworkEntityLifecycle`) is owned by the view; pass a container-owned one to the constructor when using DI. |
| Teardown | `DotsNetcodeBootstrap.Uninstall(world)` removes the three singletons and **leaves mirror entities and the drain's map in place** (0.27.1 behaviour). `Uninstall(world, destroyMirrors: true)` additionally publishes one `NetworkEntityDespawned(Teardown)` per present id, destroys every `NetworkEntity` entity, and empties the map. Contract: `NETWORK-LIFECYCLE.md`. |

### `Cuvara.DOTS.Netcode.Prediction` — prediction driver

| | |
|---|---|
| Dependencies | core + `Cuvara.DOTS.Netcode` + `com.cuvara.netcode` ≥ 0.31.0 + `com.rpgmmo.shared-gamelogic` (both defines required). |
| Installation | `DotsPredictionBootstrap.Install(world, predictor, worldState)` after the adapter. Publishes `LocalPredictionReference` (unmanaged, `UnityObjectRef<ManagedReferenceHolder>` to the predictor, world state and steering; `Install` is the only writer); creates `LocalPredictionSystem` in `PredictionSystemGroup`. |
| Update groups | `PredictionSystemGroup`, after `SnapshotApplyGroup`, inside `NetcodeSystemGroup`. |
| Singletons | Requires `LocalPredictionReference`. Finds the local entity by its `LocalNetworkEntity` tag (added at spawn) and claims exactly one local entity's `LocalTransform` by adding `PredictedTransform`. |
| Ownership | The `LocalMovePredictor` instance is the composition root's — the same object input calls `RecordInput` on. |
| Teardown | `DotsPredictionBootstrap.Uninstall(world)` removes `PredictedTransform` from every entity (hands the transform back to the adapter) and destroys the singleton. Call it **before** `DotsNetcodeBootstrap.Uninstall`. |

### `Cuvara.DOTS.GameLogic` — `ISimulationModel` over `Shared.GameLogic`

| | |
|---|---|
| Dependencies | core + `com.rpgmmo.shared-gamelogic` (`CUVARA_SHARED_GAMELOGIC`). |
| Installation | Construct `SharedGameLogicSimulation`, or `RegisterSimulationModel()` with DI. No systems, no singletons, no teardown. |

### `Cuvara.DOTS.DI` — VContainer registrations

| | |
|---|---|
| Dependencies | core + `jp.hadashikick.vcontainer` (`CUVARA_DOTS_VCONTAINER`). Optional, ignored when compiled out: `Cuvara.DOTS.GameLogic`, `Cuvara.DOTS.Netcode`, `MessagePipe`(+`.VContainer`, `CUVARA_DOTS_MESSAGEPIPE`), `UniTask`. |
| API | `RegisterDotsMessaging()` — publishers/subscribers for the five view/chunk messages (MessagePipe adapters or `NullDotsPublisher`). `RegisterDotsViews(viewRoot, world)` — registry, cascade sink, provisioner, and a build callback that runs `DotsViewBootstrap.Install`. `RegisterSimulationModel()`. **New:** `RegisterDotsNetworkLifecycle()` — singleton `NetworkEntityLifecycle`, forwarding into MessagePipe when present, itself registered as `IDotsSubscriber<>` when not; requires `CUVARA_NETCODE`. |
| Ownership / teardown | Root scope owns the registry and provisioner (they outlive scenes); the world defaults to `World.DefaultGameObjectInjectionWorld`. Nothing here disposes the world. Test coverage: **none** — compile-checked in the client only. |

### `Cuvara.DOTS.GameFoundation` — UniT-backed provider

| | |
|---|---|
| Dependencies | core + `com.frostbun.unit.pooling`, `com.frostbun.unit.resourcemanagement`, `com.cysharp.unitask`; the VContainer extension additionally needs `jp.hadashikick.vcontainer`. |
| API | `GameFoundationViewAssetProvider : IViewAssetProvider`; `RegisterGameFoundationViewProvisioning()` (call after `RegisterGameFoundation`). Does **not** register a provisioner — `RegisterDotsViews` owns that. |
| Status | Compile-checked only; no test assembly and no CI row installs UniT. The client deliberately uses primitives instead. |

### `Cuvara.DOTS.Physics` — optional Unity.Physics helpers

| | |
|---|---|
| Dependencies | core + `com.unity.physics` ≥ 1.0.0 (`CUVARA_DOTS_PHYSICS`); `autoReferenced: false`, so a consumer asmdef must reference it explicitly. |
| Present | `PhysicsBodyFactory` (dynamic/static/kinematic bodies from `ColliderShape`; collider blobs are created per call and **never disposed by the package**), `SpatialQuery` (overlap/raycast/closest over `CollisionWorld`), `PhysicsMovementBridge` (`MoveData.Velocity` → `PhysicsVelocity.Linear`, `[DisableAutoCreation]`, **no installer**). |
| Absent | Any collision/trigger collector. `EntityCollision`/`EntityTriggerEvent` are unproduced structs carrying `Entity.Index` without `Version`. The 0.26.0 changelog's "CollisionEventSystem" is corrected below. |
| Tests / CI | None. No CI row installs `com.unity.physics`. Runtime acceptance: **none recorded**. |

### `Cuvara.DOTS.Editor`

`EntityViewDebugWindow` (Window › Cuvara › DOTS View Debug). Reads the default world's registry.
Untested; the chunk-provisioner panel is a placeholder that tells you to expose the provisioner yourself.

## 4. Tested configurations

Source of truth: `.github/workflows/ci.yml`, `.github/scripts/assert_test_floors.py`,
`.github/scripts/inventory_assemblies.py`. Every row runs Unity **6000.6.7f1** on `ubuntu-latest`
via `game-ci/unity-test-runner`, `testMode: all` (EditMode + PlayMode), Mono scripting backend,
and:

- asserts a **test-count floor per test assembly** — a green run over zero tests fails; `==0`
  floors prove an assembly was compiled out by its `defineConstraints`;
- writes an **inventory of every package assembly** (present/absent vs. the row's expectation) to
  the log, the job's step summary and `artifacts/assemblies.md` — an absent assembly is a stated
  fact in every row, never a gap in the log;
- uploads the NUnit result XML and the inventory as the artifact named in the table.

| CI row (`checkName`) | Optional packages in the manifest | Must be present | Must be absent | Floors | Artifact |
|---|---|---|---|---|---|
| **no optional packages** | — (four Unity pins) | `Runtime`, `Editor` | `Netcode`, `.Prediction`, `GameLogic`, `Physics`, `DI`, `GameFoundation` | Editor ≥ 100, Runtime ≥ 29; GameLogic, Netcode, Prediction, Physics, DI == 0 | `results-core-only` |
| **netcode absent** | `com.rpgmmo.shared-gamelogic` `sgl-v0.7.0` | `GameLogic` | `Netcode`, `.Prediction`, `Physics`, `DI`, `GameFoundation` | + GameLogic ≥ 41; Netcode, Prediction, Physics, DI == 0 | `results-without-netcode` |
| **netcode present** | `com.cuvara.netcode` **`v0.52.0`**, `sgl-v0.7.0`, OpenUPM scope (netcode's own UniTask/VContainer/NuGet) | `Netcode`, `.Prediction`, `GameLogic` | `Physics`, `GameFoundation` | + Netcode ≥ 120, Prediction ≥ 37; Physics == 0. `DI` **observed only** (VContainer arrives through netcode; MessagePipe does not) | `results-with-netcode` |
| **physics present** | `com.unity.physics` **6.6.0** | `Physics`, `Tests.Physics` | `Netcode`, `.Prediction`, `GameLogic`, `DI`, `GameFoundation` | Editor ≥ 100, Runtime ≥ 29, **Physics ≥ 35**; others == 0 | `results-with-physics` |
| **full stack** | netcode `v0.52.0`, `sgl-v0.7.0`, VContainer 1.18.0, MessagePipe 1.8.2 (+ `.vcontainer`), UniTask 2.5.11 | `DI`, `Tests.DI`, `Netcode`, `.Prediction`, `GameLogic` | `Physics`, `GameFoundation` | Editor ≥ 100, Runtime ≥ 29, GameLogic ≥ 41, Netcode ≥ 120, Prediction ≥ 37, **DI ≥ 5**; Physics == 0 | `results-full-stack` |
| **GameFoundation present** | `com.frostbun.unit.pooling` 1.1.2, `.resourcemanagement` 1.1.1, UniTask 2.5.11, VContainer 1.18.0 (OpenUPM `com.frostbun`) | `GameFoundation` | `Netcode`, `.Prediction`, `GameLogic`, `Physics` | Editor ≥ 100, Runtime ≥ 29; GameLogic, Netcode, Prediction, Physics == 0. **No test assembly** — presence is the whole assertion | `results-with-gamefoundation` |

Pins mirror the client project's `packages-lock.json` and are part of the configuration under
test; bump them together with the client (see `RELEASE.md › Compatibility evidence`).

### Test assemblies — mode, gate, what they prove

| Assembly | Mode | Gate (`defineConstraints`) | Runs in rows | Covers |
|---|---|---|---|---|
| `Cuvara.DOTS.Tests.Editor` | EditMode | none | all six | modules/lifecycle, verifier, config validation + catalog versioning, camera, archetypes, provisioning, registry sweep, layout |
| `Cuvara.DOTS.Tests.Runtime` | **PlayMode** | none | all six | view lifecycle and cascade through real systems, simulation systems, config spawn, scheduling benchmark |
| `Cuvara.DOTS.Tests.GameLogic` | EditMode | `CUVARA_SHARED_GAMELOGIC` | netcode absent, netcode present, full stack | `ISimulationModel` parity and golden vectors against `Shared.GameLogic` |
| `Cuvara.DOTS.Tests.Netcode` | EditMode | `CUVARA_NETCODE` | netcode present, full stack | adapter, drain, interpolation, lifecycle events |
| `Cuvara.DOTS.Tests.Prediction` | EditMode | `CUVARA_NETCODE` + `CUVARA_SHARED_GAMELOGIC` | netcode present, full stack | prediction driver and group layout |
| `Cuvara.DOTS.Tests.Physics` | EditMode (Unity.Physics stepped manually in a test `World`) | `CUVARA_DOTS_PHYSICS` | physics present | contact tracker, collider library, body factory, one-integrator rule, events through the real pipeline |
| `Cuvara.DOTS.Tests.DI` | EditMode | `CUVARA_DOTS_VCONTAINER` | full stack (+ observed wherever VContainer resolves) | `RegisterDotsViews` resolution, root-scope ownership, scope disposal uninstalls views, messaging fallbacks |

Samples: `HybridViews` must compile in every row; `NetworkedPrediction` must compile in the two
netcode rows and must be **absent** in the other four (its `defineConstraints` are under test);
`StressBenchmark` is imported with the others since 0.34.0 and must compile (before 0.34.0 it was
excluded, and it did not compile: an outdated `IViewAssetProvider` implementation and no `Unity.Physics`
asmdef reference).

**Still not tested anywhere in CI:** `Cuvara.DOTS.GameFoundation` at runtime (compiled only — its
provider needs a live `IAssetsManager`), `Cuvara.DOTS.Editor` (compiled only), MessagePipe
*forwarding* (the full-stack row compiles the adapters and resolves them; no test publishes through
a real broker).

## 5. Platforms

| Platform | Evidence | Status |
|---|---|---|
| Editor (Linux, Mono) | the six CI rows above | tests pass at the floors listed |
| Editor (Windows, Mono) | the client project's Editor | runs; no recorded test artefact |
| Standalone Windows / Linux (Mono2x, no stripping) | client CI builds | compiles; exercises neither IL2CPP nor the stripper — see `ROADMAP.md › Measurement caveat` |
| Android (IL2CPP) | none | **not verified** |
| WebGL | none | **not verified**; blocked upstream on netcode's browser transport regardless |

**What an Android IL2CPP row would need** (not written, because nothing here can run it yet):
a `game-ci/unity-builder` job with `targetPlatform: Android`, `androidExportType: androidPackage`,
scripting backend IL2CPP and managed stripping at the level the client ships, building a player
that includes the package's PlayMode tests (`-runTests -testPlatform Android` needs a connected
device or emulator on the runner — GitHub-hosted runners have none, so this is a self-hosted or
device-farm job); the result XML from the device uploaded as an artifact and put through
`assert_test_floors.py` with a `Cuvara.DOTS.Tests.Runtime >= 29` floor; plus a Burst AOT compile
of the package's jobs (a Burst failure on Android is a build error, which the row would surface,
and a link.xml if the stripper removes a reflected type). Until such a row exists, no AOT, Burst
or performance statement about Android may cite this package's CI.

**What a WebGL row would need:** the same builder job with `targetPlatform: WebGL`; PlayMode tests
in a browser need a headless browser harness the Unity test runner does not ship, so the honest
minimum is a **build-only** row proving the package compiles and links under IL2CPP/Emscripten
with no threads (Burst jobs run single-threaded there). Blocked on the netcode transport in any
case.

## 6. Performance claims

There are **no measured performance figures in this package's documentation**, and the following
must not be read as such:

- `Samples~/StressBenchmark/README.md`'s "100 → 1K → 10K → 1M → 10M → 100M entities" is the
  benchmark's *tier configuration*. The `[STRESS-BENCH]` line under it is a format example. No result
  from any device is recorded in this repository.
- `ParallelSchedulingBenchmark` (PlayMode) is a per-system crossover measurement that tunes
  `ParallelScheduling` thresholds; it is not a frame budget.
- The "~100 ms behind" figure in `NETCODE-INTEGRATION.md` is netcode's default `TargetDelay`
  configuration, not a measurement.

Capacity and budget numbers will appear here only with device, OS, Unity/package commits, backend
image, workload and p50/p95/p99 attached — the record format in the improvement plan, §10.

## 7. Corrections to earlier statements

| Where | Said | Actually |
|---|---|---|
| `CHANGELOG.md` 0.26.0 | Runtime.Physics ships a `CollisionEventSystem` | No such type exists in the source at 0.26.0, 0.27.1 or on this branch. `EntityCollision`/`EntityTriggerEvent` have no producer. |
| `Runtime/Views/MinimapBuffer.cs` (≤ 0.27.1) | "Populated by `MinimapDataSystem`" | No such system exists. The comment now says so. |
| `CHANGELOG.md` 0.27.0 | "NetworkEntitySpawned/Despawned lifecycle events" (Added) | 0.27.0 added the two structs and nothing published them. Publishing arrives with this branch. |
| `README.md` (≤ 0.27.1) | install URL `com.cuvara.dots.git#v0.6.2`; "Not yet compiled against a Unity Editor" | The repository is `https://github.com/Cuvara/UnityDots.git`, the current tag is `v0.27.1`, and it has been compiled and tested in CI since 0.10.0. |
| `README.md` / `Documentation~` (≤ 0.27.1) | netcode ≥ 0.19.0 | ≥ 0.31.0 from this branch. |
| `ROADMAP.md` (≤ 0.27.1) | "In progress: nothing"; planned item 1 is the netcode adapter | The adapter shipped in 0.9–0.24; the roadmap had not been updated since 0.7.0. Rewritten. |
| `Documentation~/VIEW-PROVISIONING.md` | `PrimitiveViewAssetProvider` ships in `Runtime/` | It ships in `Samples~/HybridViews` (and a second copy, `PrimitiveViewProvider`, in `Samples~/NetworkedPrediction`). The package's runtime provider is `PooledViewAssetProvider`. |
| `Documentation~/VIEW-PROVISIONING.md` | "Sorting keys control draw order … stable across pool recycles" | `ViewSortingKey` is carried and **not applied** to any renderer; its own source comment says so. |
