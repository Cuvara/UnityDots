PASS: PR and CI pending (filled in after `gh pr checks --watch`)

# Run report - s14-packages-mvp / unitydots (integration)

Candidate SHA: 17c6d7f17c65325fad500e2e78b6fc9b3f029855   (`git rev-parse HEAD` in the QA tree: 17c6d7f17c65325fad500e2e78b6fc9b3f029855 - equal)
QA agent: claude (claude-opus-5-5)   Implementers: dots-sgl-pin: claude-sonnet-5-5; dots-samples-run: claude-sonnet-5-5; dots-support-matrix: claude-sonnet-5-5; dots-release: claude-sonnet-5-5
Tree: C:/Workspaces/UnityIndie/feat-packages-s14-packages-mvp-dots (integration checkout, branch feat/packages/s14-packages-mvp, base origin/main e4326b5)

Diff `origin/main...HEAD`: 12 files (+445/-103): `.github/workflows/ci.yml`, `CHANGELOG.md`, `Documentation~/OPENUPM.md`,
`Documentation~/SUPPORT-MATRIX.md`, `Documentation~/SUPPORT-POLICY.md`, `Documentation~/evidence/2026-12-24-sample-runs.md`,
`README.md`, `Samples~/StressBenchmark/{HybridBenchmark.cs,README.md,StressBenchmarkBase.cs,StressBenchmarkBootstrap.cs}`,
`package.json`. No change under `Runtime*/`, `Editor/`, `Tests/` or `.github/scripts/`.

## Acceptance criteria
| Task | Criterion | State | Evidence |
|---|---|---|---|
| dots-sgl-pin | no sgl-v0.7.0 or netcode#v0.52.0 pin left in ci.yml or README | PASS | `grep -n "sgl-v0.7.0\|v0.52.0" .github/workflows/ci.yml README.md` exit 1 (no hit); ci.yml:173,319,674 `#sgl-v0.12.0`; ci.yml:314,669 `#v0.56.0`; README.md:258-259,290-291 updated |
| dots-sgl-pin | SimulationSeamGoldenVectorTests and SimConstantsParityTests pass at sgl-v0.12.0 with counts | PASS | Local EditMode run, scratch project resolved `sgl-v0.12.0` and netcode `v0.56.0` (packages-lock.json): SimulationSeamGoldenVectorTests 35/35 passed, SimConstantsParityTests 6/6 passed, 0 failed (editmode.xml) |
| dots-sgl-pin | PR CI green on all rows, floors unchanged or raised | PASS (floors) / external (CI) | Floors: `git diff origin/main...HEAD -- .github/scripts/` empty; README floors unchanged (GameLogic >= 41, Netcode >= 120, Prediction >= 37); local counts meet them (41, 120, 37). PR CI is the external check `unitydots.package/ci`, graded in step 4 (`gh pr checks --watch`); a red row stops the run there |
| dots-samples-run | every StressBenchmark tier and every PhaseBShowcase scene has a recorded result | PASS | `Documentation~/evidence/2026-12-24-sample-runs.md`: pure and hybrid tiers 100, 1K, 10K, 1M, 10M PASS with numbers, 100M SKIPPED with reason (RAM); PhaseBShowcase ModulesAndConfig 27/0, PoolAndChunks 22/0, PhysicsEvents 17/0, LifecycleEventsAndMinimap 16/0 (82/82) |
| dots-samples-run | record committed with no host names | PASS | committed in 0a41503; `grep -i` for the host name, the Windows user name, `C:/Users`, `C:\Users`, `DESKTOP-`, `LAPTOP-` in the record: exit 1 (no hit). Machine described by class only |
| dots-support-matrix | matrix header and rows describe the 0.35.x source; changed rows listed | PASS | SUPPORT-MATRIX.md:3-7 "source at the topic head ... (0.35.0 plus the S14 changes)", Runtime/Editor/Tests byte-identical to v0.35.0 (confirmed: diff touches none of them). Changed rows (from 7acb405/1742117 and the CHANGELOG): header and pins; added rows view-config validation, module lifecycle, managed-state interop, ingestion metrics, entity pose and game events, SpatialQuery, AnimationAndEvents and PhaseBShowcase samples; ECS remote interpolation reclassed implemented; network lifecycle events reclassed integrated in client; sample-run record linked; stale "in progress" wording removed |
| dots-support-matrix | SUPPORT-POLICY pins agree with ci.yml | PASS | SUPPORT-POLICY.md:58 netcode `v0.56.0`, :59 `sgl-v0.12.0` = ci.yml:173,314,319,669,674; third-party pins in CHANGELOG (VContainer 1.18.0, UniTask 2.5.11, MessagePipe 1.8.2) = ci.yml:675-678,788-789 |
| dots-release | version bump and dated heading with pin lines in one commit | PASS | 4850f5e changes only `package.json` (0.35.0 -> 0.35.1) and `CHANGELOG.md` (`## [0.35.1] - 2026-12-25` with the moved-pin lines sgl-v0.7.0 -> sgl-v0.12.0, netcode v0.52.0 -> v0.56.0) |
| dots-release | report ends with READY_TO_TAG unitydots v0.35.1 | PASS | patch is correct: no Runtime/Editor/Tests change, no API change; sample flag is additive to a sample. `package-ready.py`: version 0.35.1, tag_exists False, previous_tag v0.35.0, changelog_section True, check_metas pass, dirty_paths 0; only NOT READY reason is the branch (tag is cut from `main` after merge) |

## Checks
`run-checks.py --repo unitydots --paths <12 diff paths> --tier fast` (evidence unitydots-20261225T033635-2984-d6438958.json):
| Tier | Check | State | Evidence |
|---|---|---|---|
| fast | unitydots.samples/check-metas | PASS | exit 0 (0.4 s) |
| fast | unitydots.package/check-metas | PASS | exit 0, shared output |
| fast | runner/canonical-checkout-guard | PASS | canonical checkout C:\Workspaces\UnityIndie\UnityDots unchanged |
| extended | unitydots.package/release-ready (`--approve release-ready`) | FAIL (expected pre-merge) | exit 1, single reason: `NOT READY: on branch 'feat/packages/s14-packages-mvp', releases of com.cuvara.dots are tagged from 'main'`; every other field ready |
| external | unitydots.package/ci | external, step 4 | UnityDots ci.yml on the PR |
| external | unitydots.samples/ci-unity | external, step 4 | sample compile steps in the same CI rows |
| - | floor-script self-test | PASS | `.github/scripts/test_assert_test_floors.py`: 11/11 self-tests passed |
| - | Unity EditMode, all testables (local) | PASS | held `unity-test` lock 20:40Z-20:45Z; Unity 6000.6.7f1 PID 20504, scratch `%TEMP%/s14-dots-integ-qa/proj` (full-stack + physics manifest, dots `file:` this checkout, netcode `#v0.56.0`, `#sgl-v0.12.0`): 481/481 passed, 0 failed, 0 skipped. Per assembly: Tests.Editor 235, Tests.Netcode 120, Tests.GameLogic 41, Tests.Physics 41, Tests.Prediction 37, Tests.DI 7. `Test run completed. Exiting with code 0 (Ok).` Lock released, Editor exited |
| - | sample compile at HEAD (local) | PASS | all five `Samples~` copied from HEAD into the scratch `Assets/`: 0 `error CS` in editor.log; built StressBenchmark, PhaseBShowcase (+ .Netcode, .Physics), HybridViews, NetworkedPrediction, AnimationAndEvents dlls |
| - | relative links (SUPPORT-MATRIX, SUPPORT-POLICY, sample-run record, OPENUPM, README, StressBenchmark README, CHANGELOG) | PASS | 7 relative links, 0 broken |

## Regressions
- Full local EditMode suite of every package test assembly (481 tests, listed above) at the new pins: 0 failed. PlayMode not run locally (Tests.Runtime is PlayMode; CI rows run `testMode: all`).

Failing at base: none
Fixed: none

## Edge and failure cases
- `-stress-max-entities` absent: `Float(...,0f)` -> sentinel -> `int.MaxValue`, no tier skipped; value >= int.MaxValue also maps to `int.MaxValue` (no overflow). Read in StressBenchmarkBootstrap.cs; not re-run in Unity (record states the default path was not re-run).
- Hybrid with no default world: logs error and disables (HybridBenchmark.cs:40-46); compiled, not exercised.
- Netcode v0.56.0 + sgl-v0.12.0 together: first resolution of this pair; resolved and 481 tests passed locally.
- Sample-run record ran at the old pins (netcode v0.52.0, sgl-v0.7.0); the record states its pins, so it is not presented as evidence for the new pins.

## NOT_RUN
- unitydots.package/ci - `gh pr checks <pr> --watch` - external; graded in step 4 after the PR opens.
- PlayMode suites - local run was EditMode only; CI rows run them.

## Findings
- Documentation~/SUPPORT-MATRIX.md:3-4 nit - header says "0.35.0 plus the S14 changes"; after the 0.35.1 bump it could name `0.35.1` directly. Not blocking.
- Documentation~/SUPPORT-POLICY.md:49 nit - Unity floor row names `com.cuvara.dots 0.35.0` at `1807fae`; still true for the floor, refresh at next policy edit.
- README.md:255 nit - git fallback URL stays `#v0.35.0` (a valid tag); move to `#v0.35.1` after the tag exists.

## Gate
Command: `factory-pipeline.py gate <plan s14-packages-mvp>`   Result: READY (`Gate: READY_FOR_PR  (deliver: pr)`, exit 0)
- Blockers: none. First gate run reported `unitydots: fast checks not PASS on the integrated tree: check-metas STALE, test-floor-selftest STALE`; `run-checks.py --repo unitydots --tier fast --paths <diff> Tests` then recorded unitydots.tests/check-metas PASS and unitydots.tests/test-floor-selftest PASS (evidence unitydots-20261225T034627-19532-f954863b.json) and the rerun was READY.
- Open notes the gate asks to report: unitydots ci-unity HUMAN_REQUIRED (PR CI), release-ready FAIL (only reason: not on `main`), ci HUMAN_REQUIRED (PR CI).
- Commands the gate printed (UnityDots): `git -C 'C:\Workspaces\UnityIndie\UnityDots' push -u origin feat/packages/s14-packages-mvp`; `gh pr create --base origin/main --head feat/packages/s14-packages-mvp --title '<plan title>' --body-file '<final report.md>'`; `gh pr checks <pr> --watch`. Run from the integration checkout (same repository, same branch).

## PR
- URL: pending
- Title: S14: close the package MVP gaps - SGL v0.12.0 pins, ContentClient tests, sample runs, support matrix, social sample PlayMode tests, transition flake, README git URL, releases
- Base: main   Head: feat/packages/s14-packages-mvp

## CI
Command: `gh pr checks <pr> --watch`
Final state: pending

## Release
READY_TO_TAG unitydots v0.35.1 after the PR merges into `main` and CI is green on the merge commit (patch: no Runtime, Editor or Tests change; tagging stays with the owner).

## Cost
- Sessions: 4 task leads with their implement, review and QA sessions (dots-sgl-pin, dots-samples-run, dots-support-matrix, dots-release), plus this integrator session
- Models: implement claude-sonnet-5-5; lead claude-opus-5-5 medium; review claude-opus-5-5 high (SAME_MODEL, codex unavailable); task QA claude-sonnet-5-5 high; integrator claude-opus-5-5 medium
- Tokens: not recorded

VERDICT: PASS
