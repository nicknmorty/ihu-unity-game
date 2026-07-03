# IHU Unity Game — Draft Build

Interdimensional Homicide Unit: The Game. 2D visual-novel / point-and-click mystery.
Draft build targeting a first complete, playable case.

## Status

- [x] P1: Engine scaffolding, core scripts, Unity project, minimal scene, manifest
- [x] P2: Case content skeleton (The Blackout Buffet) — all schema fields populated
- [x] P3: Full dialogue trees (78 nodes, 357 lines)
- [x] P4: Audio garnish (chaz.mp3 stinger)
- [x] P5: Docs (CONTENT-SCHEMA.md, PC-SETUP.md, DRAFT-RISKS.md)
- [ ] P6: Sanity pass (JSON validation, schema cross-check)

## The Case

**The Blackout Buffet** — Someone poisoned the gazpacho during the IHU Annual Budget Appropriations Dinner at The Seventh Dimension Diner. The victim is Ambassador Vrell Dautrix, trade liaison, certified irritant, and now definitely dead. Detectives have two days.

## Repo Layout

```
unity/          ← Unity project root (open this folder in Unity Hub)
  Assets/
    Scripts/IHU/    ← C# game code
    Scenes/         ← Main.unity scene
    StreamingAssets/ ← Case JSON + audio (runtime content)
docs/           ← SPEC, PHASE-PLAN, CONTENT-SCHEMA, PC-SETUP, DRAFT-RISKS
content/        ← Source case JSON (edit here, copy to StreamingAssets)
```

## Quick Start

See `docs/PC-SETUP.md` for full instructions.

1. Clone repo.
2. Open `unity/` in Unity Hub.
3. Hit Play. Case loads from `StreamingAssets/case-blackout-buffet.json`.

## Content Schema

See `docs/CONTENT-SCHEMA.md` for the full field reference, condition grammar, and effect grammar.

## Architecture Notes

- All case content is data-driven JSON; no code changes needed to add a new case.
- Single authoritative `GameState` class; all mutations go through action events.
- Designed for eventual hot-seat co-op and later network layer (no direct UI→state mutation).
- `CaseLoader.DefaultCaseFileName = "case-blackout-buffet.json"` — change to swap cases.
