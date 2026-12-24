# Listing com.cuvara.dots on OpenUPM

This page describes how to list `com.cuvara.dots` on [OpenUPM](https://openupm.com), so consumers can install it from a scoped registry instead of a git URL.

Until the package is listed, the OpenUPM install route in the README does not work. Use the git URL fallback (`#v0.35.0`) in that case.

Status 2026-12-25: not listed; owner gate.

## Package file

OpenUPM reads one YAML file per package from the `openupm/openupm` repository, at `data/packages/com.cuvara.dots.yml`. Use this content:

```yaml
name: com.cuvara.dots
aliases: []
repoUrl: 'https://github.com/Cuvara/UnityDots'
trackingMode: git
displayName: Cuvara DOTS
description: Shared DOTS/ECS building blocks for Cuvara projects — reusable components, systems, jobs and authoring helpers built on Unity Entities, Burst, Collections and Mathematics.
licenseSpdxId: MIT
licenseName: MIT License
topics:
  - dots-and-ecs
  - utilities
hunter: Cuvara
gitTagPrefix: v
gitTagIgnore: ''
minVersion: '0.35.0'
createdAt: 0 # PLACEHOLDER: replace with the submission time in epoch milliseconds
```

Notes:

- Git tags in this repository are `vX.Y.Z`, so `gitTagPrefix` is `v`.
- `minVersion: '0.35.0'` makes OpenUPM build from the first release with unmanaged components onward and skip older tags.
- `createdAt` is a placeholder. Set it to the epoch milliseconds of the submission (for example `date +%s%3N`).
- `topics` must be slugs from `data/topics.yml` in the `openupm/openupm` repository. `dots-and-ecs` and `utilities` are valid slugs there. Check the file again before submitting, and adjust if a slug was renamed.
- `aliases: []` and `trackingMode: git` match the fields in other entries in `data/packages/`, for example `com.cysharp.unitask.yml`.
- `hunter` is the GitHub user name of the person who submits the package. Replace `Cuvara` with that person's GitHub login if the organization name is not a valid hunter.

## Steps

1. Fork `openupm/openupm` on GitHub.
2. Add `data/packages/com.cuvara.dots.yml` with the content above. As an alternative, use the form at <https://openupm.com/packages/add/>, which generates the same file and PR.
3. Open a pull request to `openupm/openupm`.
4. Wait for the OpenUPM review and merge. After the merge, the build pipeline publishes the existing `v*` tags that match `minVersion`.
5. Verify the listing:
   - Open <https://openupm.com/packages/com.cuvara.dots/> and check that version `0.35.0` shows a successful build.
   - In a test Unity project, run `openupm add com.cuvara.dots`, or paste the manifest snippet from the README install section.

## Consumer scopes

- The `com.cuvara` scope is enough for the core package. It covers `com.cuvara.dots` and the other `com.cuvara.*` packages.
- The dependencies of `com.cuvara.dots` (`com.unity.entities`, `com.unity.burst`, `com.unity.collections`, `com.unity.mathematics`) come from the Unity registry. They need no extra scope.
- Optional integrations (netcode, physics, GameFoundation, VContainer) are not dependencies of this package. A project that uses them adds the scopes for those packages itself.

## HUMAN GATE: openupm-submission

A person submits the pull request to `openupm/openupm`. An agent must not open it, because the listing is public and permanent under that person's GitHub identity.

Before the person submits:

- Confirm the tag `v0.35.0` exists on `Cuvara/UnityDots` and that `package.json` version matches.
- Confirm the repository is public and `LICENSE` is present.
- Fill `createdAt` and check `topics` and `hunter`.

The README OpenUPM route works only after the listing is merged and the build for `0.35.0` succeeds.
