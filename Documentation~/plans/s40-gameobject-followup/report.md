PASS: https://github.com/Cuvara/UnityDots/pull/48, CI green (7/7 jobs pass; 6 Test Results report runs skipping)

# Run report - s40-gameobject-followup / unitydots (integration)

Candidate SHA: dfc14bd240ce4971820bfe5537907bff1f2d5ae7   (`git rev-parse HEAD` in the QA tree: dfc14bd240ce4971820bfe5537907bff1f2d5ae7 - equal)
QA agent: claude (claude-opus-5-5)   Implementers: g9-dots-shared-contracts: codex (401, then claude-opus-5-5 fallback) + claude-sonnet-5-5; g13-parity-test: claude-sonnet-5-5 + claude-opus-5-5
Tree: integration branch feat/netcode/s40-gameobject-followup at dfc14bd

Tree identity: `git diff --stat 2985d69 dfc14bd` is empty, so the integration tree equals the g13 task head 2985d69
that the g13 verify session tested locally. dfc14bd parents: 7f3d8ba (g9 integrated), 2985d69 (g13).

## Acceptance criteria
| Task | Criterion | State | Evidence |
|---|---|---|---|
| g9-dots-shared-contracts | no duplicate contract types left in UnityDots | PASS | `grep -rn "interface IEntityAnimationReceiver\|interface IEntityStateView\|SessionCore"` over all .cs: no definition. All 5 `IEntityAnimationReceiver` users (Runtime.Netcode/EntityPoseViewSystem.cs:130, Samples~/AnimationAndEvents/Scripts/AnimationAndEventsShowcase.cs:324, Tests/Editor.Netcode/AdapterParityTests.cs:1346, Tests/Editor.Netcode/EntityPoseAndEventTests.cs:217) use the Netcode type. Only resolvers left are DOTS-layer `TypeArchetypeResolver`, `TypeMinimapCategoryResolver` (not Netcode copies). |
| g9-dots-shared-contracts | Migration block present | PASS | CHANGELOG.md:83 `### Migration` inside `## [0.36.0] - 2026-12-31`; package.json version 0.36.0; 8 netcode-gated asmdefs at versionDefines expression 0.58.0; ci.yml:314 and :669 pin `Netcode.git#v0.58.0`. |
| g9-dots-shared-contracts | CI green with counted jobs | PASS | PR #48 CI: 7/7 jobs pass (6 Unity test configurations + Validate package). |
| g9-dots-shared-contracts | READY_TO_TAG sent | NOT_RUN | Per g9 lead report, READY_TO_TAG v0.36.0 is sent by the run lead after the PR is green and merged to main (release-ready says releases are tagged from main). Not an integrator action. |
| g13-parity-test | parity test passes | PASS (local) | g13 verify run at 2985d69 (tree-identical): EditMode `total="461" passed="461" failed="0"`; all 7 `TheAdaptersAgreeOn*` Passed; 14 `[Test]` methods in Tests/Editor.Netcode/AdapterParityTests.cs. CI confirmation in the CI section. |
| g13-parity-test | red-proof evidence | PASS | red-proof run at 73cbee1 (parity test before the runtime-z fix): `total="138" passed="128" failed="10"`; TheAdaptersAgreeOnHeight, TheAdaptersAgreeOnEveryField, TheAdaptersAgreeOnActionAndAnimation Failed; message `[f0] mob-1.ServerZ: GameObject=1.5 DOTS=0` (CHANGELOG.md:29). Fault-injection tests (4, each adapter in turn) pass in the green run. |

## Checks
`run-checks.py --repo unitydots --tier all --approve release-ready` at dfc14bd:
| Tier | Check | State | Evidence |
|---|---|---|---|
| fast | unitydots.runtime/check-metas | PASS | exit 0; "All 246 Unity-visible tracked file(s) and 24 folder(s) have a .meta." |
| fast | unitydots.editor/check-metas | PASS | shared output |
| fast | unitydots.samples/check-metas | PASS | shared output |
| fast | unitydots.tests/check-metas | PASS | shared output |
| fast | unitydots.tests/test-floor-selftest | PASS | "11/11 self-tests passed." |
| fast | unitydots.package/check-metas | PASS | shared output |
| fast | runner/canonical-checkout-guard | PASS | canonical checkout unchanged |
| extended | unitydots.package/release-ready | FAIL (expected) | only blocker: "NOT READY: on branch 'feat/netcode/s40-gameobject-followup', releases of com.cuvara.dots are tagged from 'main'"; version 0.36.0, changelog_section True, check_metas pass, dirty_paths 0, tag_exists False |
| external | ci-unity x4, package/ci | HUMAN_REQUIRED | UnityDots ci.yml on this PR |

Unity tests: not rerun in this session (no unity-test lock taken). Local evidence comes from the g13 verify session
at tree-identical 2985d69: Unity 6000.6.7f1 batchmode, CI netcode-present manifest, EditMode 461/461
(Tests.Editor 235, Tests.GameLogic 44, Tests.Netcode 145, Tests.Prediction 37).

## Regressions
- Suites outside the owned paths that ran, with counts: Tests.Editor 235/235, Tests.GameLogic 44/44, Tests.Prediction 37/37 (g13 verify run at 2985d69, tree-identical).

Failing at base: none
Fixed: none

## Edge and failure cases
- Fault injection (pos, hp, actionSeq, events into each adapter only) - AdapterParityTests fault tests - the diff names field, entity and frame (pass in green run).
- Netcode absent / below 0.58.0 - asmdef versionDefines 0.58.0 gate; ci.yml netcode-absent row asserts Cuvara.DOTS.Netcode.dll absent - graded on PR CI.

## NOT_RUN
- UnityDots CI (6 configurations) - `gh pr checks <pr> --watch` - runs on this PR.
- READY_TO_TAG - run lead after merge to main; tag is a human gate.
- PlayMode Tests.Runtime (floor 29) locally - not run; CI covers it.

## Findings
- Tests/Editor.Netcode/AdapterParityTests.cs:329 minor AssertFaultNamed still exempts the Height group from the stray check (review minor, not fixed) - drop the exemption in a follow-up.
- Runtime.Netcode.Prediction/LocalPredictionSystem.cs:282 minor predicted local transform uses ToWorld(x, y), so DOTS-predicted local player stays planar - follow-up.
- .github/workflows/ci.yml minor Cuvara.DOTS.Tests.Netcode floor stays >= 120 while 145 run locally - raise in a follow-up.

QA verdict recorded: PASS at dfc14bd.

## Gate
Command: `factory-pipeline.py gate <plan>`   Result: NOT READY (exit 1), plan-level only
- Blockers: `BLOCKER client: integration branch feat/netcode/s40-gameobject-followup does not exist`
- Every UnityDots item of the gate is clean. Open UnityDots checks: CI (graded below) and release-ready (tags come from main only).

The UnityDots leg ships first. The client leg (client-pin-bump, g11-client-gameobject-proof) follows after the
com.cuvara.dots v0.36.0 tag, which needs this PR merged to main. The run lead authorized this push and PR without a
READY gate, under the owner's standing approval for PRs in this plan.

## PR
- URL: https://github.com/Cuvara/UnityDots/pull/48
- Title: feat(netcode)!: consume Netcode v0.58.0 contracts and add cross-adapter parity test (0.36.0)
- Base: main   Head: feat/netcode/s40-gameobject-followup

## CI
Command: `gh pr checks <pr> --watch`
| Check | State | Link |
|---|---|---|
| Validate package | pass (10s) | https://github.com/Cuvara/UnityDots/actions/runs/53008143460/job/164130914464 |
| Unity Tests (no optional packages) | pass (6m6s) | https://github.com/Cuvara/UnityDots/actions/runs/53008143460/job/164130914886 |
| Unity Tests (GameFoundation present) | pass (6m16s) | https://github.com/Cuvara/UnityDots/actions/runs/53008143460/job/164130914912 |
| Unity Tests (full stack - netcode, VContainer, MessagePipe) | pass (7m45s) | https://github.com/Cuvara/UnityDots/actions/runs/53008143460/job/164130914927 |
| Unity Tests (netcode present) | pass (7m11s) | https://github.com/Cuvara/UnityDots/actions/runs/53008143460/job/164130914952 |
| Unity Tests (netcode absent) | pass (8m11s) | https://github.com/Cuvara/UnityDots/actions/runs/53008143460/job/164130915036 |
| Unity Tests (physics present) | pass (10m21s) | https://github.com/Cuvara/UnityDots/actions/runs/53008143460/job/164130915142 |
| Test Results (6 report runs, one per configuration) | skipping | - |

Final state: green - 7 of 7 jobs pass, 0 fail, run 53008143460 at a3d6b14.

## Cost
- Sessions: 2 integrator sessions (QA, then push and PR); task sessions as listed in the g9 and g13 lead reports
- Models: integrator claude-opus-5-5
- Tokens: not recorded

VERDICT: PASS

🤖 Generated with [Claude Code](https://claude.com/claude-code)
