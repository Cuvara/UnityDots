# Support matrix

What is in `com.cuvara.dots` **as of release 0.36.0 (tag `v0.36.0` pending, READY_TO_TAG;
last tagged release 0.35.1 = tag `v0.35.1` = `1f87b69`)**, classified by how far each feature actually goes.
The G9 migration consumes Netcode's shared animation contract and raises the netcode
asmdef gates and CI pin to 0.58.0. Runtime, tests and samples have changed since that tag;
the client integration observations below retain their recorded revisions.

Written from the tree and cross-checked against:

- the consuming client, `IndieRPGMMOAdventure` at `origin/develop` (`4e802cf`), on Unity
  **6000.6.7f1**, whose manifest pins `https://github.com/Cuvara/UnityDots.git#v0.35.1` (with
  `com.cuvara.netcode` `#v0.57.0`, `com.cuvara.uitoolkit` `#v0.12.0` and `sgl-v0.14.0` in that same manifest).
  The per-row client integration claims in section 2 were read at client `b9b9720` and not re-read at `4e802cf`;
- the CI workflow `.github/workflows/ci.yml`, whose rows pin `com.cuvara.netcode` **`v0.58.0`** and
  `com.rpgmmo.shared-gamelogic` **`sgl-v0.14.0`**. Netcode is one minor ahead of the recorded
  client manifest; SGL is equal (see `SUPPORT-POLICY.md`).

The package targets Unity **6000.6.7f1** (`package.json` `unity` `6000.6`) and the Entities 6.6
package line; §3 and §4 below describe that line. Where an earlier README, ROADMAP or CHANGELOG line
says more than the source does, **the source wins and the line is corrected here** (§7).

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
| **integrated in client** | The client project has a live call site (`Assets/Scripts/DI/Dots/*` and neighbours) — not merely the assembly compiled. A call site behind a flag that the shipped scene leaves off is **not** counted; the row says so |
| **sample-only** | Exists only under `Samples~/`; copied into a consumer, never part of the installed package assemblies |
| **data-contract-only** | A struct/component/singleton type with **no producer or no consumer in the package** — safe to reference, does nothing on its own |
| **planned** | Named in a roadmap or changelog; no code in the tree |

## 2. Feature matrix

Test counts are `[Test]` / `[UnityTest]` / `[TestCase]` methods counted in the source (not a run
result); the `movement.json` vector count is read from the `sgl-v0.14.0` tag. Client call sites are
read from `origin/develop` at `b9b9720`. All paths below `Assets/` are in the client.

| Feature | Class | Where | Tests | Client |
|---|---|---|---|---|
| Entity↔view link, spawn/despawn, transform sync (`EntityViewRequest` → `EntityViewLink`, registry, 3 systems) | implemented, integrated in client | `Runtime/Views` | PlayMode `EntityViewLifecycleTests` (6); EditMode `SweepDestroyedTests` (7), `ViewSystemGroupLayoutTests` (10), `DotsViewBootstrapLifecycleTests` (8) | `RegisterDotsViews` (`Assets/Scripts/DI/DotsRegistration.cs`) → `DotsViewBootstrap.Install` at root scope |
| View configuration as data (`ViewConfig`, `ViewArchetypeLibrary`, `ViewConfigCatalog`, `ViewConfigRef`, blob table) | implemented, integrated in client | `Runtime/Configuration` | `ViewConfigCatalogTests` (5); PlayMode `ViewConfigSpawnTests` (5) | catalog built and installed in `Assets/Scripts/DI/Dots/EcsSessionInstallation.cs`, archetypes in `DotsViewArchetypes.cs` |
| View configuration validation and catalog versioning (`ViewConfigValidator`, `ViewConfigValidationReport`, `ViewConfigIssue`, versioned `ViewConfigRef`) | implemented, integrated in client | `Runtime/Configuration` | `ViewConfigValidatorTests` (13), `ViewConfigCatalogVersionTests` (11); `CONFIG-VALIDATION.md` | `ViewConfigValidator.ValidateLibrary` / `ValidateMappings` in `DotsViewLibraryValidation.cs`; `ValidateMappings` in `EcsSessionInstallation.cs` |
| `ViewSortingKey` (2D sorting layer/order) | **data-contract-only, formally unsupported** until a 2D consumer exists (decision recorded in `MINIMAP-OVERLAY.md § 2D sorting`) | `Runtime/Configuration/ViewSortingKey.cs` | `ViewConfigSpawnTests` only assert the component is attached from a config; nothing applies it to a renderer | not used |
| Chunk-aware provisioning (`ChunkViewProvisioner`, refcounted keys, cascade release, `ChunkState`, epochs) | implemented | `Runtime/Provisioning` | `ChunkViewProvisionerTests` (8), `ChunkReleaseSafetyTests` (8), `ChunkStateTrackingTests` (6), `ChunkProvisioningEpochTests` (17), PlayMode `EntityViewCascadeTests` (4) | registered by `RegisterDotsViews`; **no client call site** for `PrewarmChunkAsync`/`ReleaseChunk` |
| `PooledViewAssetProvider` (SetActive pooling, `OutstandingLeasePolicy`, `IPooledViewLifecycle`) | implemented, integrated in client | `Runtime/Provisioning/PooledViewAssetProvider.cs` | `PooledViewAssetProviderTests` (12), `PooledViewAssetProviderOwnershipTests` (22) | `new PooledViewAssetProvider(viewRoot, …)` wrapped by `LeasedViewAssetProvider` in `DotsRegistration.cs` (Production mode); the primitive provider is the fallback |
| `IViewAssetProvider` seam | implemented, integrated in client | `Runtime/Provisioning/IViewAssetProvider.cs` | every view test via a fake | client implements it (`Assets/Scripts/DI/Dots/LeasedViewAssetProvider.cs`, `PrimitiveViewAssetProvider.cs`) |
| GameFoundation provider (`GameFoundationViewAssetProvider`, `RegisterGameFoundationViewProvisioning`) | implemented, **compile-checked only** | `Runtime.GameFoundation` | none — no test assembly references it | not used (client chose primitives and its own leased provider; see the remarks in `PrimitiveViewAssetProvider.cs`) |
| Simulation components/systems (`TimeToLive`, `Health`, `MoveToward`, `MoveData`+bounce, `SpinSpeed`; `DotsSimulationBootstrap` install and uninstall) | implemented, integrated in client | `Runtime/Simulation` | PlayMode `SimulationSystemsTests` (8), `ParallelSchedulingBenchmark` (6); EditMode `DotsSimulationBootstrapTests` (5) | `DotsSimulationBootstrap.InstallSimulationSystems` in `EcsSessionInstallation.cs`; the benchmark scene (`Assets/Scripts/Benchmark/Dots`) uses the components |
| `ISimulationModel` seam over `Shared.GameLogic` | implemented, integrated in client | `Runtime/Simulation/ISimulationModel.cs`, `Runtime.GameLogic` | `SimConstantsParityTests` (6), `SimulationSeamGoldenVectorTests` (1 + 34 `movement.json` vectors at `sgl-v0.14.0`), `GoldenVectorPinTests` (3) = 44 | `RegisterSimulationModel` in `DotsRegistration.cs` |
| `EntityArchetypePreset` + `ArchetypeFactory` | implemented | `Runtime/Configuration` | `ArchetypeFactoryTests` (15) | not used |
| Module lifecycle (`DotsModules`, `DotsModuleScope`, `DotsModuleRecord`, `SystemOrderVerifier`) — see `MODULE-LIFECYCLE.md` | implemented, integrated in client | `Runtime/Modules` | `DotsModulesTests` (11), `SystemOrderVerifierTests` (7) | `DotsModules.UninstallScope(world, Session)` in `EcsSessionInstallation.cs`; `SystemOrderVerifier` has no client call site |
| Managed state behind `UnityObjectRef` (`ManagedReferenceHolder`, `DotsManagedReferences`, internal `ManagedReferenceTrackingSystem`, the `*Reference` singletons) | implemented | `Runtime/Interop` | no dedicated fixture; exercised by every install/uninstall test | indirect: every bootstrap the client calls publishes its singleton through it |
| Messaging seam (`IDotsPublisher`/`IDotsSubscriber`, `ViewSpawned`, `ViewDespawned`, `ChunkWarmed`, `ChunkReleased`, `ChunkCascadeReleased`) | implemented, integrated in client | `Runtime/Messaging` | `RecordingViewAssetProvider`-based tests observe `ViewSpawned`/`ViewDespawned`; `ChunkProvisioningEpochTests`, `ChunkReleaseSafetyTests` | client registers MessagePipe brokers for all five (`DotsRegistration.cs`) |
| MessagePipe adapters (`RegisterDotsMessaging`) | implemented; **resolution-tested, forwarding not tested** | `Runtime.DI` | `DotsViewsVContainerTests` (7, assembly `Cuvara.DOTS.Tests.DI`, full-stack row) resolve the publishers and the null fallback; no test publishes through a real broker | `RegisterDotsMessaging` reached through `RegisterDotsViews` |
| Netcode adapter (`DotsEntityView`, drain system, `NetworkEntity*` components, `TypeArchetypeResolver`) | implemented, integrated in client | `Runtime.Netcode` | `NetworkEntityViewTests` (24), `TypeArchetypeResolverTests` (14), `SnapshotSpaceMappingTests` (5), `NetcodeSystemLayoutTests` (7) | `new DotsEntityView(…)`, `DotsNetcodeBootstrap.Install` and `WorldViewBinder` in `EcsSessionInstallation.cs` |
| Ingestion queue and metrics (`NetworkViewCommand`, `NetworkViewCommandSystem`, `NetworkIngestionMetrics` on `DotsEntityView.Metrics`, single-producer rule, stale-command drop on reset) | implemented | `Runtime.Netcode` | `SnapshotIngestionTests` (13) | runs inside the client's `DotsEntityView`; **no client read of `Metrics`** |
| ECS remote interpolation (`SetStateAtTick`, `SnapshotSample`, `RemoteInterpolationSystem`, clock) | implemented; **timed path not used by the client** | `Runtime.Netcode` | `RemoteInterpolationTests` (9) | `DotsNetcodeBootstrap.Install` creates the interpolation systems, but the client has **no call site of `SetStateAtTick`**: states reach the adapter untimed (`DotsEntityView.SetState` enqueues tick 0), which `NETCODE-INTEGRATION.md` says writes the transform directly with no interpolation |
| Entity pose, animation seam and game events in ECS (`EntityPose`, `EntityPoseViewSystem`, `IEntityAnimationReceiver`, `NetworkGameEvent` buffer) | implemented | `Runtime.Netcode`; animation interface from `Cuvara.Netcode.Presentation.Animation` in `Cuvara.Netcode.Runtime` | `EntityPoseAndEventTests` (20) | `DotsEntityView` implements netcode's `IEntityPoseView`, which `WorldViewBinder` detects; **no client consumer** of `EntityPose`, `NetworkGameEvent` or `IEntityAnimationReceiver`; sample consumer `Samples~/AnimationAndEvents` |
| Client-side prediction driver (`LocalPredictionSystem`, `PredictedTransform`, `ReconciliationAnchor`, `LocalNetworkEntity`, clock steering) | implemented, integrated in client | `Runtime.Netcode.Prediction` | `LocalPredictionSystemTests` (19 + 3 `[TestCase]`), `PredictionGroupLayoutTests` (4), `PredictionOwnershipTests` (6), `LocalPredictionClockAndOffsetTests` (5) = 37 | `DotsPredictionBootstrap.Install` (when the session has a predictor), `NoteInputSent`, `TryGetClockSteering` in `EcsSessionInstallation.cs` and `InstallationInputPort.cs` |
| Network lifecycle events (`NetworkEntitySpawned`/`Despawned`, `NetworkEntityLifecycle`, `Uninstall(destroyMirrors)`, `RegisterDotsNetworkLifecycle`) | implemented, integrated in client (published since 0.28.0; declared but never published in 0.27.x) | `Runtime.Netcode/EntityLifecycleEvents.cs`, `NetworkEntityLifecycle.cs`, drain; `Runtime.DI/NetworkLifecycleVContainer.cs` | `NetworkLifecycleEventTests` (15), `NetworkEntityLifecycleTests` (9); `RegisterDotsNetworkLifecycle` has no test | `EcsSessionInstallation.cs:537` subscribes `view.Lifecycle.Subscribe((NetworkEntitySpawned spawned) => …)` to tag the local mirror `CameraFollowTarget`, under `EnableCameraFollow` (`enableCameraFollow` is 1 in `MainScene.unity`; subscription disposed at `:317`); `DotsNetcodeBootstrap.Uninstall(world, destroyMirrors: true)` at `:340`. **No `NetworkEntityDespawned` subscriber and no `RegisterDotsNetworkLifecycle`**; sample consumers `Samples~/NetworkedPrediction/NetworkLifecycleLog.cs` and `PhaseBShowcase` |
| View overlay feed (`ViewOverlayAnchor`, `ViewOverlayBuffer`, `ViewOverlaySystem`, `ViewOverlayProjection`, `ViewOverlayReconciler<T>`, `IViewOverlayPresenter<T>`) | implemented — producer never stale on an empty set, entries carry `Entity`; the consumer contract (world→screen owner, behind-camera, distance, cadence, recycling) is specified and helper-implemented; the host owns camera and UI | `Runtime/Views` | `ViewOverlayConsumerTests` (13), `ViewOverlayAnchorTests` (5) | not used; sample consumers `HybridViews/HudOverlaysSample` and `PhaseBShowcase` |
| Minimap module (`MinimapMarker`, `MinimapEntry`, `MinimapBuffer`, `MinimapPlane`, `MinimapDataSystem`, `MinimapBootstrap`) + netcode marking (`IMinimapCategoryResolver`, `TypeMinimapCategoryResolver`) | implemented — covers only marked entities (mirrors on the netcode path ⇒ only what the server replicated); buffer never stale; native list owned by the module | `Runtime/Views/Minimap*.cs`, `Runtime.Netcode/*MinimapCategoryResolver.cs` | `MinimapModuleTests` (19), `NetworkMinimapTests` (4) | `MinimapBootstrap.Install` and a category resolver exist in `EcsSessionInstallation.cs` behind `enableMinimap`, which is **0 in `Assets/Scenes/MainScene.unity`**; nothing reads the buffer; sample consumer `HudOverlaysSample` |
| Camera follow (`CameraFollowSystem`, `CameraFollowConfig`, `CameraFollowTarget`, `CameraFollowBootstrap`, `CameraFollowMath`) | implemented, integrated in client — `CameraFollowBootstrap.Install/Uninstall/Validate/ResetSmoothing`; the system stays `[DisableAutoCreation]`; a null camera means `Camera.main`; several targets are refused by default (`HoldAndReport`) | `Runtime/Views/CameraFollow*.cs`; `CAMERA-FOLLOW.md` | `CameraFollowBootstrapTests` (23), `CameraFollowMathTests` (10) | `CameraFollowBootstrap.Install` and `ResetSmoothing` in `EcsSessionInstallation.cs`; the local mirror is tagged `CameraFollowTarget` from a `NetworkEntitySpawned` subscription (`:537`, see the lifecycle-events row); `enableCameraFollow` is 1 in `MainScene.unity` |
| Physics bodies and colliders (`PhysicsBodyFactory`, `ColliderLibrary`, `PhysicsBodyValidation`) | implemented, tested in the **physics present** CI row | `Runtime.Physics` | `PhysicsBodyFactoryTests` (10), `ColliderLibraryTests` (6) | no client assembly references `Cuvara.DOTS.Physics`; it compiles in the client only through the imported `PhaseBShowcase` copy; the client manifest has `com.unity.physics` 6.6.0 |
| `SpatialQuery` (overlap / raycast / closest over `CollisionWorld`) | implemented, **untested** (no test or sample references it) | `Runtime.Physics/SpatialQuery.cs` | none | not used |
| `PhysicsMovementBridge` + `PhysicsMovementBootstrap` | implemented, installer, one-integrator rule (`PhysicsDrivenMovement`) | `Runtime.Physics` | `PhysicsMovementBootstrapTests` (6), `PhysicsBodyFactoryTests` | not used |
| Collision/trigger events (`EntityCollision`, `EntityTriggerEvent`, `PhysicsContactTracker`, `PhysicsEventCollectorSystem`, `PhysicsEventsBootstrap`, `PhysicsEventBuffer`) | implemented — enter/stay/exit per pair, identity `Entity` index **and** version | `Runtime.Physics` | `PhysicsContactTrackerTests` (11), `PhysicsEventsBootstrapTests` (8, real pipeline) | not used |
| Editor debug window (`EntityViewDebugWindow`) | implemented, untested | `Editor` | none | available |
| Hybrid Views sample (scene, `OrbitMotionSystem`, sample `PrimitiveViewAssetProvider`, `HudOverlaysSample`) | sample-only; **compiled in every CI row** (asserted), not run in CI | `Samples~/HybridViews` | compile gate only | — |
| Networked Prediction sample (+ lifecycle log) | sample-only; compiled in the two netcode rows and asserted **absent** in the other four; runs only against a live backend | `Samples~/NetworkedPrediction` | compile gate only | — |
| Animation and Events sample | sample-only; offline; needs netcode (`CUVARA_NETCODE`); imported by CI in the netcode rows, **no per-assembly assertion**; no run record | `Samples~/AnimationAndEvents` | compile by import only | — |
| Phase B Showcase sample (four offline scenes: pool and chunks, modules and config, lifecycle events and minimap, physics events) | sample-only; imported by CI (core part in every row, `.Netcode` part with netcode, `.Physics` part with `com.unity.physics`), **no per-assembly assertion**; one Editor Play-mode run recorded: [2026-12-24 sample runs](evidence/2026-12-24-sample-runs.md) — 82 of 82 step assertions PASS across the four scenes, state assertions only, UI rendering not checked | `Samples~/PhaseBShowcase` | compile by import; the recorded run | the client holds an imported copy at `Assets/Samples/Cuvara DOTS/0.35.0/Phase B Showcase` |
| Stress Benchmark sample | sample-only; imported by CI since 0.34.0 (no `defineConstraints`; its physics path is gated by `DOTS_PHYSICS`), **no per-assembly assertion**; one Editor Play-mode run recorded: [2026-12-24 sample runs](evidence/2026-12-24-sample-runs.md) — tiers 100 to 10M entities in pure and hybrid mode, 100M skipped for RAM. The tier list is a *configuration*, the recorded run is **not a capacity claim** (§6) | `Samples~/StressBenchmark` | compile by import; the recorded run | the client has its own benchmark scene (`Assets/Scripts/Benchmark/Dots`), not this sample |
| 2D tile data / LOS queries; `SpriteRenderer` sorting application | planned | — | — | — |
| Culling/LOD; spawn budget; further conditional expansion items (`ROADMAP.md`, E01–E07) | planned | — | — | — |

## 3. Module matrix

For every assembly: what it needs, how it is installed, where it runs, which singletons it requires
or publishes, who owns what, and how it is torn down.

### `Cuvara.DOTS.Runtime` — core

| | |
|---|---|
| Dependencies | `com.unity.entities` 6.6.0, `com.unity.burst` 2.0.0, `com.unity.collections` 6.6.0, `com.unity.mathematics` 1.4.0 (+ `Unity.Transforms` from Entities). Nothing else, and CI's `no optional packages` row proves it. |
| Installation | `DotsViewBootstrap.Install(world, registry, scope = Root)` — publishes `EntityViewRegistryReference`, creates the whole group tree and the view systems. `DotsSimulationBootstrap.InstallSimulationSystems(world, scope = Root)` — simulation systems, independent of views. `ViewConfigCatalog.Build(library)` then `catalog.Install(world)` — publishes `ViewConfigTableReference`. All three are idempotent and record themselves in `DotsModules` (`MODULE-LIFECYCLE.md`). |
| Update groups | `NetcodeSystemGroup` › `SnapshotApplyGroup`, `PredictionSystemGroup`; `ProvisioningSystemGroup` (empty) — in `InitializationSystemGroup`. `GameplaySystemGroup` › `MovementSystemGroup`, `LifecycleSystemGroup`, `DotsEndSimulationCommandBufferSystem` — in `SimulationSystemGroup`, before `TransformSystemGroup`. `ViewSystemGroup` › `ViewInterpolationGroup`, `ViewLifecycleGroup` (despawn → spawn), `ViewTransformSyncGroup` (sync → overlay) — in `PresentationSystemGroup`. Every group and system is `[DisableAutoCreation]`; the groups are the public ordering contract, the systems are `internal`. `SystemOrderVerifier.Verify(world)` checks the resulting order. |
| Singletons | Requires: `EntityViewRegistryReference` (unmanaged, `UnityObjectRef<ManagedReferenceHolder>` to the registry; every view system `RequireForUpdate`s it). Optional: `ViewConfigTableReference` (bare-key path works without it). Published lazily: `ViewOverlayBufferReference` (unmanaged, points at the `ViewOverlayBuffer`; created by `ViewOverlaySystem` on first update; native list disposed in its `OnDestroy`; host code reads it with `DotsViewBootstrap.GetOverlayBuffer(world)`). `CameraFollowConfigReference` (to the `CameraFollowConfig`) is published by `CameraFollowBootstrap`; `MinimapBufferReference` (to the `MinimapBuffer`, read with `MinimapBootstrap.InstalledBuffer(world)`) by `MinimapBootstrap` (module `Minimap`, Session scope; native list released by `Uninstall` or by `MinimapDataSystem.OnDestroy`, idempotently). `DotsModuleRecordReference` records the installed modules. |
| Ownership | `EntityViewRegistry` is owned by whoever constructed it (the DI root scope in the client); it owns the handle → GameObject table, never the pool. `IViewAssetProvider` owns instances and prefabs. `ChunkViewProvisioner` owns per-chunk key refcounts and must be given an `IViewCascadeSink` (`EntityViewCascade`) or it will release assets under live views. Mirror/simulation entities belong to the world. Each managed singleton target lives in a hidden `ManagedReferenceHolder` that its bootstrap's `Uninstall`, or the world's `ManagedReferenceTrackingSystem`, destroys. |
| Teardown | `DotsViewBootstrap.Uninstall(world)` → `registry.Clear()` (recycles every live view, publishes `ViewDespawned` per view) and destroys the singleton; **systems stay in the world** and idle. `DotsSimulationBootstrap.Uninstall(world)` removes and destroys the five simulation systems (the groups stay). `DotsModules.UninstallScope(world, scope)` / `UninstallAll(world)` run the recorded uninstalls. `catalog.Dispose()` releases the blob. `world.Dispose()` runs `ViewOverlaySystem.OnDestroy`, which disposes the overlay list. |

### `Cuvara.DOTS.Netcode` — snapshot adapter

| | |
|---|---|
| Dependencies | core + `com.cuvara.netcode` **≥ 0.58.0** (`versionDefines` in `Cuvara.DOTS.Netcode.asmdef` → `CUVARA_NETCODE`; absent or below the floor → assembly compiled out). The floor was 0.19.0 through 0.27.1, 0.31.0 in 0.28.0, 0.40.0 since 0.30.0 (`IEntityPoseView.SetPose`'s fourth parameter), and is 0.58.0 in Unreleased (the shared `IEntityAnimationReceiver` now comes from netcode). The assembly also references `Shared.GameLogic`, a netcode dependency that the CI rows pin by hand. The netcode CI rows pin the floor, `v0.58.0`. |
| Installation | `DotsNetcodeBootstrap.Install(world, view, interpolation = default)` after `DotsViewBootstrap.Install`. Publishes `NetworkEntityViewReference` (unmanaged, `UnityObjectRef<ManagedReferenceHolder>` to the view), `InterpolationSettings` + `InterpolationTimeline` (blittable, one entity); creates the drain (`NetworkViewCommandSystem`) in `SnapshotApplyGroup`, the two interpolation systems in `ViewInterpolationGroup` and `EntityPoseViewSystem` in `ViewTransformSyncGroup`. Idempotent: a second call replaces the referenced view and re-seeds settings; the timeline is never reset. |
| Update groups | Drain: `SnapshotApplyGroup` (Initialization). Interpolation clock + evaluator: `ViewInterpolationGroup` (Presentation, before `ViewLifecycleGroup`). Pose to receivers: `ViewTransformSyncGroup`. |
| Singletons | Requires `NetworkEntityViewReference` (drain), `InterpolationSettings`/`InterpolationTimeline` (interpolation). |
| Ownership | `DotsEntityView` is the consumer's (session-scoped in the client). The drain owns the id → entity map — the single source of truth for network presence — and the mirror entities it creates. `DotsEntityView.Lifecycle` (`NetworkEntityLifecycle`) is owned by the view; pass a container-owned one to the constructor when using DI. `DotsEntityView.Metrics` (`NetworkIngestionMetrics`) is the view's. |
| Teardown | `DotsNetcodeBootstrap.Uninstall(world)` removes the singletons and **leaves mirror entities and the drain's map in place**. `Uninstall(world, destroyMirrors: true)` additionally publishes one `NetworkEntityDespawned(Teardown)` per present id, destroys every `NetworkEntity` entity, and empties the map. Contract: `NETWORK-LIFECYCLE.md`. |

**Shared-contract ownership (G9).** UnityDots consumes
`Cuvara.Netcode.Presentation.Animation.IEntityAnimationReceiver` from `Cuvara.Netcode.Runtime`;
its former `Cuvara.DOTS.Netcode` copy is removed. ECS still stores retrigger memory per entity
in `EntityPoseView`. Its rule matches the managed `ActionRetriggerTracker`; G13 guards parity
between the adapters.

UnityDots has no copies of `Cuvara.Netcode.GameObjects.Pooling.IViewPrefabResolver` or
`ViewPrefabKey`. The DOTS path maps network descriptors through `INetworkArchetypeResolver`
to archetypes, then resolves `ViewConfigCatalog` string view keys through `IViewAssetProvider`.
That is a different layer, so this migration adds no GameObject dependency or adapter.
The session-core types `SessionResetGate`, `SessionBoundary`, `InputEgress`, `IInputEgressPort`
and `WorldPresenter` also have no copies here. Removing client copies belongs to a later client
task, as specified by
[Netcode ADR 0001](https://github.com/Cuvara/Netcode/blob/v0.58.0/Documentation~/decisions/0001-presentation-contract.md).
See [CHANGELOG migration notes](../CHANGELOG.md#migration) for the namespace and version change.

### `Cuvara.DOTS.Netcode.Prediction` — prediction driver

| | |
|---|---|
| Dependencies | core + `Cuvara.DOTS.Netcode` + `com.cuvara.netcode` **≥ 0.58.0** (its own `versionDefines`, equal to the adapter's) + `com.rpgmmo.shared-gamelogic` (both defines required). |
| Installation | `DotsPredictionBootstrap.Install(world, predictor, worldState)` after the adapter. Publishes `LocalPredictionReference` (unmanaged, `UnityObjectRef<ManagedReferenceHolder>` to the predictor, world state and steering; `Install` is the only writer); creates `LocalPredictionSystem` in `PredictionSystemGroup`. `NoteInputSent` and `TryGetClockSteering` are the host's two hooks. |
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
| Dependencies | core + `jp.hadashikick.vcontainer` (`CUVARA_DOTS_VCONTAINER`). Optional, ignored when compiled out: `Cuvara.DOTS.GameLogic`, `Cuvara.DOTS.Netcode` (`CUVARA_NETCODE`, ≥ 0.58.0), `MessagePipe`(+`.VContainer`, `CUVARA_DOTS_MESSAGEPIPE`), `UniTask`. |
| API | `RegisterDotsMessaging()` — publishers/subscribers for the five view/chunk messages (MessagePipe adapters or `NullDotsPublisher`). `RegisterDotsViews(viewRoot, world)` — registry, cascade sink, provisioner, and a build callback that runs `DotsViewBootstrap.Install`. `RegisterSimulationModel()`. `RegisterDotsNetworkLifecycle()` — singleton `NetworkEntityLifecycle`, forwarding into MessagePipe when present, itself registered as `IDotsSubscriber<>` when not; requires `CUVARA_NETCODE`. |
| Ownership / teardown | Root scope owns the registry and provisioner (they outlive scenes); the world defaults to `World.DefaultGameObjectInjectionWorld`. Nothing here disposes the world. Test coverage: `Cuvara.DOTS.Tests.DI` (7 tests, full-stack row) covers `RegisterDotsViews` resolution, root-scope ownership, scope disposal uninstalling the views and the messaging fallbacks. **Not covered:** `RegisterDotsNetworkLifecycle`, `RegisterSimulationModel`, and forwarding through a real MessagePipe broker. |

### `Cuvara.DOTS.GameFoundation` — UniT-backed provider

| | |
|---|---|
| Dependencies | core + `com.frostbun.unit.pooling`, `com.frostbun.unit.resourcemanagement`, `com.cysharp.unitask`; the VContainer extension additionally needs `jp.hadashikick.vcontainer`. |
| API | `GameFoundationViewAssetProvider : IViewAssetProvider`; `RegisterGameFoundationViewProvisioning()` (call after `RegisterGameFoundation`). Does **not** register a provisioner — `RegisterDotsViews` owns that. |
| Status | Compile-checked only (the GameFoundation CI row asserts the assembly is present); no test assembly and no CI row exercises it. The client deliberately uses its own provider instead. |

### `Cuvara.DOTS.Physics` — optional Unity.Physics helpers

| | |
|---|---|
| Dependencies | core + `com.unity.physics` ≥ 1.0.0 (`CUVARA_DOTS_PHYSICS`); `autoReferenced: false`, so a consumer asmdef must reference it explicitly. |
| Present | `PhysicsBodyFactory` (dynamic/static/kinematic bodies from `ColliderShape`; library-owned colliders through `ColliderLibrary`, or caller-owned blobs), `PhysicsBodyValidation`, `SpatialQuery` (overlap/raycast/closest over `CollisionWorld`; untested), `PhysicsMovementBridge` (`MoveData.Velocity` → `PhysicsVelocity.Linear`, `[DisableAutoCreation]`, installed by `PhysicsMovementBootstrap`), and the event pipeline: `PhysicsEventCollectorSystem`, `PhysicsContactTracker`, `PhysicsEventBuffer` (+ `PhysicsEventBufferReference`), installed by `PhysicsEventsBootstrap`. `EntityCollision`/`EntityTriggerEvent` carry `Entity` index and version. Contract: `PHYSICS.md`. |
| Absent | Nothing advertised. Any 2D collision is out of scope (`ROADMAP.md`). |
| Tests / CI | `Cuvara.DOTS.Tests.Physics`, 41 tests, run in the **physics present** CI row (floor ≥ 35). Runtime acceptance of the event pipeline in a player or against a live server: **none recorded**; the Play-mode `PhysicsEvents` scene of the Phase B Showcase passed 17 of 17 steps in the recorded Editor run. |

### `Cuvara.DOTS.Editor`

`EntityViewDebugWindow` (Window › Cuvara › DOTS View Debug). Reads the default world's registry.
Untested; the chunk-provisioner panel is a placeholder that tells you to expose the provisioner yourself.

## 4. Tested configurations

Source of truth: `.github/workflows/ci.yml`, `.github/scripts/assert_test_floors.py`,
`.github/scripts/inventory_assemblies.py`. Every row runs Unity **6000.6.7f1** on `ubuntu-latest`
via `game-ci/unity-test-runner`, `testMode: all` (EditMode + PlayMode), Mono scripting backend,
and:

- asserts a **test-count floor per test assembly** — a green run over zero tests fails; `==0`
  floors prove an assembly was compiled out by its `defineConstraints`. The script counts every
  `test-case` element in the result XML, whatever its result, so an ignored case still counts;
- writes an **inventory of every package assembly** (present/absent vs. the row's expectation) to
  the log, the job's step summary and `artifacts/assemblies.md` — an absent assembly is a stated
  fact in every row, never a gap in the log;
- uploads the NUnit result XML and the inventory as the artifact named in the table.

| CI row (`checkName`) | Optional packages in the manifest | Must be present | Must be absent | Floors | Artifact |
|---|---|---|---|---|---|
| **no optional packages** | — (four Unity pins) | `Runtime`, `Editor` | `Netcode`, `.Prediction`, `GameLogic`, `Physics`, `DI`, `GameFoundation` | Editor ≥ 100, Runtime ≥ 29; GameLogic, Netcode, Prediction, Physics, DI == 0 | `results-core-only` |
| **netcode absent** | `com.rpgmmo.shared-gamelogic` `sgl-v0.14.0` | `GameLogic` | `Netcode`, `.Prediction`, `Physics`, `DI`, `GameFoundation` | + GameLogic ≥ 44; Netcode, Prediction, Physics, DI == 0 | `results-without-netcode` |
| **netcode present** | `com.cuvara.netcode` **`v0.58.0`**, `sgl-v0.14.0`, OpenUPM scope (netcode's own UniTask/VContainer/NuGet) | `Netcode`, `.Prediction`, `GameLogic` | `Physics`, `GameFoundation` | + Netcode ≥ 120, Prediction ≥ 37; Physics == 0. `DI` **observed only** (VContainer arrives through netcode; MessagePipe does not) | `results-with-netcode` |
| **physics present** | `com.unity.physics` **6.6.0** | `Physics`, `Tests.Physics` | `Netcode`, `.Prediction`, `GameLogic`, `DI`, `GameFoundation` | Editor ≥ 100, Runtime ≥ 29, **Physics ≥ 35**; others == 0 | `results-with-physics` |
| **full stack** | netcode `v0.58.0`, `sgl-v0.14.0`, VContainer 1.18.0, MessagePipe 1.8.2 (+ `.vcontainer`), UniTask 2.5.11 | `DI`, `Tests.DI`, `Netcode`, `.Prediction`, `GameLogic` | `Physics`, `GameFoundation` | Editor ≥ 100, Runtime ≥ 29, GameLogic ≥ 44, Netcode ≥ 120, Prediction ≥ 37, **DI ≥ 5**; Physics == 0 | `results-full-stack` |
| **GameFoundation present** | `com.frostbun.unit.pooling` 1.1.2, `.resourcemanagement` 1.1.1, UniTask 2.5.11, VContainer 1.18.0 (OpenUPM `com.frostbun`) | `GameFoundation` | `Netcode`, `.Prediction`, `GameLogic`, `Physics` | Editor ≥ 100, Runtime ≥ 29; GameLogic, Netcode, Prediction, Physics == 0. **No test assembly** — presence is the whole assertion | `results-with-gamefoundation` |

The CI netcode pin (`v0.58.0`) is one minor ahead of the client project's recorded `v0.57.0`
manifest pin at client `4e802cf`; the CI SGL pin (`sgl-v0.14.0`) equals that manifest's. The pins are
part of the configuration under test; bump them with the client (see `RELEASE.md › Compatibility
evidence`) and read the CI pin table in `SUPPORT-POLICY.md`.

**CI result status.** The last completed CI runs listed by `gh run list` (checked 2026-12-25) are
green on `main` at `e4326b5`, which carries the pins `v0.52.0` / `sgl-v0.7.0`. The S14 topic
branch moved the pins to `v0.56.0` / `sgl-v0.12.0`; the S16 follow-up moved netcode to `v0.57.0`;
S24 moved SGL to `sgl-v0.14.0`. No CI run on `v0.57.0` was listed at that time.
G9 now pins `v0.58.0` with `sgl-v0.14.0`; verification of that configuration is pending.
The table states the configuration, not a green result.

### Test assemblies — mode, gate, what they prove

The count column is the number of test methods and cases in the source, against the floor the row
asserts.

| Assembly | Mode | Gate (`defineConstraints`) | Runs in rows | Count / floor | Covers |
|---|---|---|---|---|---|
| `Cuvara.DOTS.Tests.Editor` | EditMode | none | all six | 235 / ≥ 100 | modules/lifecycle, verifier, config validation + catalog versioning, camera, minimap, overlays, archetypes, provisioning and pool ownership, registry sweep, layout |
| `Cuvara.DOTS.Tests.Runtime` | **PlayMode** | none | all six | 29 / ≥ 29 | view lifecycle and cascade through real systems, simulation systems, config spawn, scheduling benchmark (it `Assert.Ignore`s when Burst is off) |
| `Cuvara.DOTS.Tests.GameLogic` | EditMode | `CUVARA_SHARED_GAMELOGIC` | netcode absent, netcode present, full stack | 44 / ≥ 44 (6 + 1 + 34 vectors + 3 pin) | `ISimulationModel` parity, golden vectors and the `sgl-v0.14.0` pin guard against `Shared.GameLogic` |
| `Cuvara.DOTS.Tests.Netcode` | EditMode | `CUVARA_NETCODE` | netcode present, full stack | 120 / ≥ 120 | adapter, drain, ingestion, interpolation, pose and events, lifecycle events, minimap marking |
| `Cuvara.DOTS.Tests.Prediction` | EditMode | `CUVARA_NETCODE` + `CUVARA_SHARED_GAMELOGIC` | netcode present, full stack | 37 / ≥ 37 | prediction driver, ownership, clock steering and group layout |
| `Cuvara.DOTS.Tests.Physics` | EditMode (Unity.Physics stepped manually in a test `World`) | `CUVARA_DOTS_PHYSICS` | physics present | 41 / ≥ 35 | contact tracker, collider library, body factory, one-integrator rule, events through the real pipeline |
| `Cuvara.DOTS.Tests.DI` | EditMode | `CUVARA_DOTS_VCONTAINER` | full stack (+ observed wherever VContainer resolves) | 7 / ≥ 5 | `RegisterDotsViews` resolution, root-scope ownership, scope disposal uninstalls views, messaging fallbacks |

The Netcode and Prediction counts equal their floors, so those two floors can no longer fail for a
reason other than a removed test. The Editor floor (≥ 100) is far below its count (235): it proves
the assembly ran, not that every fixture did.

### Samples in CI

Every row copies **every folder under `Samples~/`** into the project's `Assets/` (`for sample in
package/Samples~/*/`), so each sample that its `defineConstraints` allow gets a compiler. Only two
assemblies are asserted by name:

- `Cuvara.DOTS.Samples.HybridViews` must compile in every row;
- `Cuvara.DOTS.Samples.NetworkedPrediction` must compile in the two netcode rows (netcode present,
  full stack) and must be **absent** in the other four (its `defineConstraints` are under test).

`AnimationAndEvents` (`CUVARA_NETCODE`), `PhaseBShowcase` (core part always; `.Netcode` with
netcode; `.Physics` with `com.unity.physics`) and `StressBenchmark` are imported with the others but
have **no per-assembly assertion**. StressBenchmark was excluded before 0.34.0 because it did not
compile (an outdated `IViewAssetProvider` implementation and no `Unity.Physics` asmdef reference).

**Still not tested anywhere in CI:** `Cuvara.DOTS.GameFoundation` at runtime (compiled only — its
provider needs a live `IAssetsManager`), `Cuvara.DOTS.Editor` (compiled only), `SpatialQuery`,
`RegisterDotsNetworkLifecycle` and `RegisterSimulationModel`, and MessagePipe *forwarding* (the
full-stack row compiles the adapters and resolves them; no test publishes through a real broker).
The samples are not run in CI at all; the only run is the recorded local Editor run (§6).

## 5. Platforms

| Platform | Evidence | Status |
|---|---|---|
| Editor (Linux, Mono) | the six CI rows above | the rows assert the floors listed; see "CI result status" in §4 for which runs were green |
| Editor (Windows, Mono) | the client project's Editor; one recorded local Play-mode run of two samples ([2026-12-24 sample runs](evidence/2026-12-24-sample-runs.md), Windows 11, Unity 6000.6.7f1, Editor `Debug` configuration) | runs; no recorded test-runner artefact |
| Standalone Windows / Linux (Mono2x, no stripping) | client CI builds | compiles; exercises neither IL2CPP nor the stripper — see `ROADMAP.md › Measurement caveat`. Not re-checked in this refresh |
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

There is **one recorded run** in this package's documentation and no capacity figure. The record is
[2026-12-24 sample runs](evidence/2026-12-24-sample-runs.md): `StressBenchmark` (pure DOTS and hybrid
mode) and `PhaseBShowcase` (four scenes), each run once in the Unity **Editor** Play mode on one
Windows 11 machine (Intel Core i5-14600KF, 32 GB RAM, other processes running), with Unity 6000.6.7f1
and the older pins netcode `v0.52.0` / `sgl-v0.7.0`. It shows:

- the StressBenchmark tiers 100, 1K, 10K, 1M and 10M entities completed in both modes (70 %
  simulation entities, 30 % Unity.Physics bodies; hybrid views capped at 50,000); the 100M tier was
  skipped because it does not fit in the free RAM. Pure-mode mean frame time went from 0.602 ms at
  100 entities to 157.676 ms at 10M. The record's own caveats apply: single run per mode, no repeat,
  no control arm, Editor overhead, not comparable with a player build. It is **not a capacity claim
  and not a regression baseline**;
- the first hybrid run found a sample defect (`HybridBenchmark.Start` used `world` before it was
  assigned), so `-stress-hybrid` could not have run before the fix that ships with the S14 changes;
- all 82 step assertions of the four PhaseBShowcase scenes passed; they assert state, not pixels
  (the scratch project had no theme style sheet, so UI rendering was not checked) and not
  performance.

Other numbers that must not be read as measurements:

- `Samples~/StressBenchmark/README.md`'s "100 → 1K → 10K → 1M → 10M → 100M entities" is the
  benchmark's *tier configuration*. The `[STRESS-BENCH]` line under it is a format example.
- `ParallelSchedulingBenchmark` (PlayMode) is a per-system crossover measurement that tunes
  `ParallelScheduling` thresholds; it is not a frame budget.
- The "~100 ms behind" figure in `NETCODE-INTEGRATION.md` is netcode's default `TargetDelay`
  configuration, not a measurement.

Capacity and budget numbers will appear here only with device, OS, Unity/package commits, backend
image, workload and p50/p95/p99 attached — the record format in the improvement plan, §10. The
2026-12-24 record has no backend image and no player build, so it does not qualify.

## 7. Corrections to earlier statements

| Where | Said | Actually |
|---|---|---|
| `CHANGELOG.md` 0.26.0 | Runtime.Physics ships a `CollisionEventSystem` | No such type exists in the source at 0.26.0, 0.27.1 or 0.35.0. `EntityCollision`/`EntityTriggerEvent` had no producer until 0.28.0, which added `PhysicsEventCollectorSystem`. |
| `Runtime/Views/MinimapBuffer.cs` (≤ 0.27.1) | "Populated by `MinimapDataSystem`" | No such system existed. The comment said so; `MinimapDataSystem` exists since 0.28.0. |
| `CHANGELOG.md` 0.27.0 | "NetworkEntitySpawned/Despawned lifecycle events" (Added) | 0.27.0 added the two structs and nothing published them. Publishing shipped in 0.28.0. |
| `README.md` (≤ 0.27.1) | install URL `com.cuvara.dots.git#v0.6.2`; "Not yet compiled against a Unity Editor" | The repository is `https://github.com/Cuvara/UnityDots.git`, the tag then was `v0.27.1`, and it has been compiled and tested in CI since 0.10.0. |
| `README.md` / `Documentation~` (≤ 0.27.1) | netcode ≥ 0.19.0 | ≥ 0.31.0 from 0.28.0, ≥ 0.40.0 for the adapter and ≥ 0.47.0 for the prediction driver since 0.30.0 / 0.31.0 (read from the asmdef `versionDefines`). |
| `ROADMAP.md` (≤ 0.27.1) | "In progress: nothing"; planned item 1 is the netcode adapter | The adapter shipped in 0.9–0.24; the roadmap had not been updated since 0.7.0. Rewritten. |
| `Documentation~/VIEW-PROVISIONING.md` | `PrimitiveViewAssetProvider` ships in `Runtime/` | It ships in `Samples~/HybridViews` (and a second copy, `PrimitiveViewProvider`, in `Samples~/NetworkedPrediction`). The package's runtime provider is `PooledViewAssetProvider`. |
| `Documentation~/VIEW-PROVISIONING.md` | "Sorting keys control draw order … stable across pool recycles" | `ViewSortingKey` is carried and **not applied** to any renderer; its own source comment says so. |
| This file (≤ 2026-12-24 revision), §2 | ECS remote interpolation: client "`SetStateAtTick` called from the snapshot handler" | The client has no `SetStateAtTick` call site at `b9b9720`; it feeds untimed states, which the adapter writes directly. Now stated in the row. |
| This file (≤ 2026-12-24 revision), §3 | Physics: "Absent: any collision/trigger collector"; "Tests / CI: None. No CI row installs `com.unity.physics`" | Contradicted §2 and §4 of the same file. The collector, the installers and the `Tests.Physics` assembly (41 tests, ≥ 35 floor in the physics row) exist. |
| This file (≤ 2026-12-24 revision), §2–§3 | Camera follow "no installer … not created by any bootstrap"; simulation systems "no uninstall"; MessagePipe adapters "no test assembly references `Cuvara.DOTS.DI`"; "in progress on `feat/pool-chunk` / `feat/bootstrap-config`" | `CameraFollowBootstrap` and `DotsSimulationBootstrap.Uninstall` exist, `Cuvara.DOTS.Tests.DI` references the DI assembly, and the work on those branches shipped in 0.28.0. |
