# IHU Unity Game — SPEC v1 (LOCKED 2026-07-03)

## Locked decisions

1. **Format:** 2D visual-novel / point-and-click hybrid. Deliberately conservative for the first legit game build.
2. **Players:** hot-seat shared screen for draft + beta. Networking (tailnet-hosted co-op) is a stated LATER goal — architect state/input so a network layer can be added without a rewrite (single authoritative GameState, serializable actions, no direct UI->state mutation).
3. **Content:** replay-safe standalone case for draft/beta (no Case #005, no JANUS arc spoilers; light season flavor OK). Brand-new storyline begins at official release after concept is proven.
4. **Art:** placeholder art in the draft (solid-color/silhouette portraits, simple backdrops, clean typography). ComfyUI-generated art lands at beta.
5. **Engine:** Unity is installed and available on your dev machine (Windows 11). OpenClaw Unity Plugin (unity-plugin skill v1.6.1, ~100 editor control tools) is available for editor automation/verification.

## Player experience pillars (from Case #004 post-op feedback)

- DENSE narrative text — story beats read like the chat-era cases, not summaries.
- Real back-and-forth character dialogue: interrogations with follow-ups, interjections, banter.
- Choices visibly connected to story consequences (show cause → effect).
- Immersion over speed: no timer pressure; pacing controlled by players.
- Non-clunky UI: readable at 1440p on a couch, mouse-first, big hit targets.

## Core loop (vertical slice)

1. **Case intro** — narrated cold-open, dense scene-setting text, cast introduction.
2. **Investigation turns** — detectives alternate turns (hot-seat). Each turn: pick a location, examine hotspots, or interrogate a suspect. Shared action budget per in-game day (e.g. 6 actions/day, 2 days) so choices matter but nothing is missable-by-accident (critical clues have redundant paths).
3. **Dialogue system** — branching trees; suspect mood/trust state; evidence can be PRESENTED inside dialogue to unlock branches; contradictions call-out-able.
4. **Evidence board** — collected clues with source + detail; players can link clues; board is always accessible.
5. **Review gate** — before accusing, a mandatory case-review scene walks the board (season rule: confidence must be earned).
6. **Accusation trial** — pick culprit + method + supporting evidence. Wrong-but-supported gets a recoverable partial fail; confident-and-wrong gets the JANUS-flavored fail state. Right + supported = full win with epilogue.

## Vertical slice content scope

- 1 case: self-contained murder at an interdimensional venue (author fresh; replay-safe).
- 3 locations, ~4 hotspots each.
- 3 suspects + 1 comic-relief witness (reuse IHU cast archetypes where it helps; Chaz cameo welcome).
- ~10-15 evidence items, 3 red herrings.
- Dialogue: 300+ lines total minimum, written dense.
- 1 full accusation flow with all outcome branches.
- Save/load (single JSON save slot is fine).
- Audio: reuse existing character MP3 stingers from ihu-game-app/public/audio where fitting; NO new paid VO in the draft (full ElevenLabs VO pass at beta).

## Technical contract

- Unity 2D, URP or built-in (whichever the installed editor defaults to; do not fight the install).
- C#; all case content data-driven: JSON (StreamingAssets) or ScriptableObjects — JSON preferred so the GM pipeline can generate future cases without touching code.
- Deterministic content schema documented in docs/CONTENT-SCHEMA.md (locations, hotspots, suspects, dialogue nodes, evidence, accusation matrix).
- Architecture ready for later networking: central GameState + action/event pattern (see locked decision 2).
- Mouse-first input; ESC pause; no external network calls at runtime.
- Repo layout: unity/ (Unity project root: Assets/, Packages/, ProjectSettings/), docs/, content/ (source case JSON).
- Must open cleanly in Unity Hub from the repo's unity/ folder on the PC.

## Draft acceptance checklist

- Boots to main menu → new game → full case playable start-to-verdict without editor intervention.
- All slice content present; no TODO dead-ends in dialogue.
- Evidence board + present-evidence-in-dialogue functional.
- Review gate enforced before accusation.
- Save/load round-trips mid-case.
- Readable UI at 2560x1440 fullscreen.
