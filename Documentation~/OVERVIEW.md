# Cuvara DOTS — Overview

Shared DOTS/ECS building blocks for Cuvara projects: hybrid entity-to-GameObject views,
chunk-aware provisioning, simulation scaffolding, and a netcode adapter that presents
replicated server entities as ECS entities.

## Architecture

```
com.cuvara.dots
├── Runtime/              Core: views, provisioning, simulation, system groups, modules, config validation
├── Runtime.Physics/      Unity.Physics bodies, shared colliders, movement bridge, collision/trigger events (opt-in)
├── Runtime.Netcode/      IEntityView over ECS (opt-in, requires com.cuvara.netcode)
├── Runtime.Netcode.Prediction/  Client-side prediction systems
├── Runtime.GameLogic/    Shared.GameLogic bridge (opt-in)
├── Runtime.GameFoundation/  GDK integration (opt-in)
├── Runtime.DI/           VContainer registration (opt-in)
├── Runtime.Physics/      Unity.Physics helpers (opt-in; no event collector — see SUPPORT-MATRIX)
└── Editor/               Editor tooling
```

All optional assemblies are gated by asmdef `versionDefines` + `defineConstraints`.
The core assembly references none of them and installs against four pinned Unity
dependencies alone (Entities, Burst, Collections, Mathematics).

## Key concepts

### Hybrid views

Entities carry `EntityViewRequest` + `ViewConfigRef`. The spawn system instantiates
pooled GameObjects from `IViewAssetProvider`, links them via `EntityViewLink`, and
syncs transforms every frame. Despawn returns the instance to the pool.

### Chunk provisioning

`ChunkViewProvisioner` warms and releases view assets per world chunk. When a chunk
unloads, views standing on its expiring keys are cascade-despawned first, then the
assets are released. Keys shared with other chunks survive. The cascade sink is a
required constructor argument; session-wide keys are pinned with `PinSessionKeysAsync`
so no chunk release can drop them. Contracts: `VIEW-PROVISIONING.md`.

### Netcode adapter

With `com.cuvara.netcode` >= 0.31.0 installed, `DotsNetcodeBootstrap.Install` creates
a `DotsEntityView` that implements `IEntityView`. Server snapshots become ECS entities
with `NetworkEntity`, `NetworkEntityState`, `ReconciliationAnchor`, and optionally a
`SnapshotSample` buffer for remote interpolation. Presence is reported through
`NetworkEntitySpawned`/`NetworkEntityDespawned` on `view.Lifecycle` (`NETWORK-LIFECYCLE.md`).

### What is and is not here

Not every type in the tree is a working feature. `SUPPORT-MATRIX.md` classifies each one
(implemented / integrated in client / sample-only / data-contract-only / planned) and records
the tested configurations and platforms. Read it before depending on minimap, physics events,
camera follow or 2D sorting.

### Simulation model

`ISimulationModel` wraps `Shared.GameLogic` behind an interface the ECS systems call.
With the shared-gamelogic package absent, `PassiveSimulationModel` returns false for
`IsAuthoritative` and movement/combat calls are skipped.

## System groups

See the system group tree in `README.md`. Key ordering:

1. `NetcodeSystemGroup` (InitializationSystemGroup) — snapshot apply
2. `GameplaySystemGroup` (SimulationSystemGroup) — movement, lifecycle
3. `ViewSystemGroup` (PresentationSystemGroup) — interpolation, spawn/despawn, transform sync

Order your own systems against these groups, never against the internal systems.

## Modules and configuration

Every optional piece installs through a bootstrap with `Install`/`Uninstall` and a recorded
owner scope — `MODULE-LIFECYCLE.md`. Configuration is validated at runtime and the catalog is
versioned so a rebuild can never swap a view silently — `CONFIG-VALIDATION.md`. Camera
follow policies (no/multi target, switch, teleport, reconnect reset) — `CAMERA-FOLLOW.md`. Physics
bodies, collider ownership, one-integrator rule and enter/stay/exit events — `PHYSICS.md`.

## Dependencies

Unity 6000.6 or newer — tested on **6000.6.7f1** with the Entities 6.6 package line.

| Package | Version | Required? |
|---------|---------|-----------|
| `com.unity.entities` | 6.6.0 | Yes |
| `com.unity.burst` | 2.0.0 | Yes |
| `com.unity.collections` | 6.6.0 | Yes |
| `com.unity.mathematics` | 1.4.0 | Yes |
| `com.cuvara.netcode` | >= 0.31.0 | Optional |
| `com.rpgmmo.shared-gamelogic` | any | Optional |
| VContainer | any | Optional |
| `com.unity.physics` | 6.6.0 (≥ 1.0.0 enables the assembly) | Optional |
