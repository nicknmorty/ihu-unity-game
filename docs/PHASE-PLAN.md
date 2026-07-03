# Draft Build Phase Plan (assume ~20 min per diver run)

Each diver run is assumed to hard-stop around 20 minutes. Every phase must land its work as
commits BEFORE the wall. Any continuation diver: read SPEC.md, this file, and `git log` — then
execute the FIRST unchecked phase below. Commit in small chunks (every few minutes of work).
Do not rewrite committed work. Mark phases done by updating this file in your final commit.

- [x] P1. Engine/code: Core+Data+UI scripts, Editor bootstrap, minimal scene, manifest (commit 1b87e3d)
- [x] P2. Case content part A: case JSON skeleton matching CaseModels.cs exactly — locations, hotspots,
      suspects, evidence items, red herrings, accusation matrix, epilogues; intro/beat prose dense but
      dialogue trees may be stubbed. COMMIT. Copy to unity/Assets/StreamingAssets/ per CaseLoader path.
- [x] P3. Case content part B: full dialogue trees (300+ lines, follow-ups, mood/trust, present-evidence
      branches), replacing stubs. Commit per suspect if needed.
- [x] P4. Audio garnish: copy referenced mp3s from ihu-game-app/public/audio into StreamingAssets/audio
      per AudioManager expectations. Optional; skip if time-tight.
- [x] P5. Docs: CONTENT-SCHEMA.md, PC-SETUP.md, DRAFT-RISKS.md, README.md update.
- [x] P6. Sanity pass: JSON parse check (temp .py file; inline python -c blocked), field-by-field schema
      cross-check vs CaseModels.cs, fix content not code, final report.

Final report (last phase): file inventory, case synopsis w/ SPOILER-marked solution, risks, playtest steps.
