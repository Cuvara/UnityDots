# Support policy

Support policy for `com.cuvara.dots`. It covers three things:

- the support window,
- how to report an issue,
- the compatibility rows for this package.

The matrix rows below are copied from
[PACKAGE-COMPATIBILITY.md](https://github.com/Cuvara/rpg-mmo-server/blob/develop/backend/docs/PACKAGE-COMPATIBILITY.md)
**as of 2026-12-22**. That file is the canonical record. If this page and that file differ,
that file wins.

## Support window

Applies to every row below and to every package in the matrix:

- The **latest minor** (`0.N`) is supported.
- The **previous minor** (`0.N-1`) gets fixes until the next minor (`0.N+1`) ships.
  Example: with netcode `0.53` latest, `0.52` gets fixes until `0.54` ships.
- All four packages are pre-1.0: **any minor may break**. Before moving a pin across a
  minor, read the package's `CHANGELOG.md` entry for that release. Where a release has
  migration notes they sit in that entry (UnityDots: `### Migration` subsections; Netcode:
  inline under a **BREAKING** item; UIToolkit: `Documentation~/MIGRATION-0.8.md` for 0.8).
  SGL changes are in `Shared.GameLogic/CHANGELOG.md`.
- An engine contract MAJOR bump is a breaking change for any customer SGL; a MINOR bump is
  additive.

For this package, the migration notes are the `### Migration` subsections in
[CHANGELOG.md](../CHANGELOG.md).

The Unity floor below is part of the window: a package minor does not support an editor
below its floor.

## Compatibility matrix

| Engine contract | SGL tag | com.cuvara.netcode | com.cuvara.dots | com.cuvara.uitoolkit | Status |
|-----------------|---------|--------------------|-----------------|----------------------|--------|
| **0.2** | `sgl-v0.10.0` | `v0.53.0` | `v0.35.0` | `v0.10.0` | **Current** |
| 0.1 | `sgl-v0.9.0` | `v0.53.0` | `v0.35.0` | `v0.10.0` | Superseded 2026-12-09 |

A row means the client pinned this set of versions together on `develop`. It does not mean
that the CI of this package ran against that set.

The client `develop` manifest (IndieRPGMMOAdventure `4e802cf`) now pins dots `v0.35.1`
together with netcode `v0.57.0`, uitoolkit `v0.12.0` and `sgl-v0.14.0`. The canonical file
has no row for that set yet. The rows above are therefore unchanged, and the canonical file
still wins.

## Unity floor

| Package | `package.json` `"unity"` | Source |
|---------|--------------------------|--------|
| com.cuvara.dots `0.35.1` | `6000.6` | UnityDots `1f87b69` (tag `v0.35.1`) `package.json` |
| com.cuvara.dots `0.36.0` | `6000.6` | UnityDots `package.json` (tag `v0.36.0` pending, READY_TO_TAG) |

**Unity floor is 6000.6** for the three client packages. SGL declares a lower floor
(`6000.3`) because it is pure C# with no Unity dependency.

## CI pins

The 0.36.0 adapter and prediction assemblies require `com.cuvara.netcode` **≥ 0.58.0**.
Below that floor, both compile out; the optional DI netcode integration and netcode test/sample
gates use the same floor. This source migration does not revise the historical compatibility
rows above. See [CHANGELOG migration notes](../CHANGELOG.md#migration) for the animation
interface's new namespace in `Cuvara.Netcode.Runtime`.

| Package CI | Pins | Current row | Lag | Source |
|------------|------|-------------|-----|--------|
| UnityDots | netcode `v0.58.0` | `v0.53.0` | CI is 5 minors ahead of the Current row | Unreleased `.github/workflows/ci.yml` (`com.cuvara.netcode` entries) |
| UnityDots | `sgl-v0.14.0` | `sgl-v0.10.0` | CI is 4 minors ahead of the Current row; the contract file `tools/sgl-template/engine-contract-version` at `sgl-v0.14.0` reads `0.4`, ahead of the Current row's `0.2` | UnityDots `ed33bfa` `.github/workflows/ci.yml` (`com.rpgmmo.shared-gamelogic` entries) |

The client `develop` manifest (IndieRPGMMOAdventure `4e802cf`, read 2026-12-25) pins
netcode `v0.57.0`, `sgl-v0.14.0`, dots `v0.35.1` and uitoolkit `v0.12.0`. Against that
manifest, the UnityDots CI netcode pin (`v0.58.0`) is one minor ahead and the CI SGL pin is equal
(`sgl-v0.14.0`). The Current row above is older than the
client manifest: it still reflects the 2026-12-22 revision of the canonical file. Both CI
pins therefore lead the Current row. The pins are not a
statement that the client has integrated those versions.

- UnityDots declares no `com.cuvara.netcode` or SGL dependency in `package.json`
  (neither `dependencies` nor any `x-*` key; `dependencies` lists Entities, Burst,
  Collections, Mathematics only). The CI rows add both by hand.

## Feature classes

This page does not classify features. See [SUPPORT-MATRIX.md](SUPPORT-MATRIX.md) for the
classification of each feature and module, the tested configurations and the platforms.

Only features classed **implemented** and **integrated in client** are in support scope.
Features classed **data-contract-only**, **sample-only** or **planned** are not supported
features.

## Reporting an issue

Open a GitHub issue at <https://github.com/Cuvara/UnityDots/issues>.

First check the support window. For a version outside it, the answer is to upgrade.

Include:

- the package version or git tag,
- the Unity editor version,
- the Entities version,
- the netcode and SGL pins, if present,
- the platform and scripting backend,
- a minimal repro,
- the expected result and the actual result.

Do not report a security problem in a public issue. Use GitHub private vulnerability
reporting on the repository (the Security tab). If that is not available, open an issue that
asks for a private contact. Put no details of the problem in that issue.
