PASS: PR pending, CI pending

# Run report - s18-release-prep / unitydots (integration)

Candidate SHA: 0fbc1448592fa1a12ca838c7c7c94415811e57a5   (`git rev-parse HEAD` in the QA tree: 0fbc1448592fa1a12ca838c7c7c94415811e57a5 - equal)
QA agent: claude   Implementers: dots-support-docs: see plan
Tree: C:/Workspaces/UnityIndie/chore-release-s18-release-prep-int-dots

## Acceptance criteria
| Task | Criterion | State | Evidence |
|---|---|---|---|
| dots-support-docs | docs name v0.35.1 | PASS | `Documentation~/SUPPORT-MATRIX.md` header names release 0.35.1, tag `v0.35.1` = `1f87b69` (verified: `git log -1 --format=%h v0.35.1` = `1f87b69`), base `origin/main` `c102e7f` (verified); `SUPPORT-POLICY.md` Unity floor row names `0.35.1` / `1f87b69`. 4 matches of `0.35.1` in SUPPORT-MATRIX.md, 3 in SUPPORT-POLICY.md. Client pins quoted (dots `v0.35.1`, netcode `v0.57.0`, uitoolkit `v0.12.0`, `sgl-v0.14.0`) match `IndieRPGMMOAdventure` `4e802cf:Packages/manifest.json` (= `origin/develop`). CI netcode pin `v0.57.0` matches `.github/workflows/ci.yml:314` and `:669`. Remaining `0.35.0` mentions are historical (canonical compatibility rows, CHANGELOG claim audit) or the client sample path `Assets/Samples/Cuvara DOTS/0.35.0`, which still exists at client `4e802cf`. |

## Checks
| Tier | Check | State | Evidence |
|---|---|---|---|
| fast | unitydots.package/check-metas | PASS | exit 0 (0.6 s) |
| fast | runner/canonical-checkout-guard | PASS | canonical checkout C:\Workspaces\UnityIndie\UnityDots unchanged |
| extended | unitydots.package/release-ready | HUMAN_REQUIRED | release check, not required for a docs change |
| external | unitydots.package/ci | HUMAN_REQUIRED | UnityDots ci.yml on the PR; graded after the PR opens |

Summary: PASS 2, HUMAN_REQUIRED 2. Evidence file: `C:\Users\duycu\.local\state\rpg-factory\evidence\ee8bb0b032b6\runs\unitydots-20261225T120322-22404-0270f249.json`. No Unity test run (docs-only change); the `unity-test` resource was not needed.

## Regressions
- none run - the branch diff against `main` touches only `Documentation~/SUPPORT-MATRIX.md` and `Documentation~/SUPPORT-POLICY.md`; `git diff --quiet v0.35.1 HEAD -- Runtime* Editor Tests Samples~` exits 0 (code byte-identical to the tag).

Failing at base: none
Fixed: none

## Edge and failure cases
- File list claim "between the tag and `c102e7f` only ci.yml, CHANGELOG.md, README.md, OPENUPM.md, SUPPORT-MATRIX.md, SUPPORT-POLICY.md changed" - `git diff --name-only v0.35.1 origin/main` - exactly those 6 files.
- Stale `v0.35.0` references left in edited sections - grep of both files - only historical rows and the still-true client sample path.

## NOT_RUN
- unitydots.package/ci - external, runs on the PR (step 4).
- unitydots.package/release-ready - extended, not required for this change.

## Findings
- none

## Gate
Command: `factory-pipeline.py gate C:\Users\duycu\.claude\plans\s18-release-prep.plan.json`   Result: READY (Gate: READY_FOR_PR, exit 0, deliver: pr)
- Blockers: none
- Notes for unitydots: release-ready STALE, ci HUMAN_REQUIRED; dots-support-docs SAME_MODEL review (codex unavailable).
- Commands the gate printed: `git -C 'C:\Workspaces\UnityIndie\UnityDots' push -u origin chore/release/s18-release-prep`; `gh pr create --base origin/main --head chore/release/s18-release-prep --title 'Release prep: Netcode v0.57.1, unity-build-workflows v7.1.0, stale package compatibility docs' --body-file '<final report.md>'`; `gh pr checks <pr> --watch`. Run from the integration checkout (same branch), with `--base main`.
- An earlier gate run at 2026-12-25T05:04Z was NOT READY (blockers in other repos only); this run reuses the integration QA recorded PASS at the unchanged candidate SHA 0fbc144.

## PR
- URL: pending
- Title: Release prep: Netcode v0.57.1, unity-build-workflows v7.1.0, stale package compatibility docs
- Base: main   Head: chore/release/s18-release-prep

## CI
Command: `gh pr checks <pr> --watch`
Final state: pending

## Cost
- Sessions: 1 (integrator)
- Models: integrator claude-opus-5-5
- Tokens: not recorded

VERDICT: PASS
