# Draft Risks & Open Items

This file tracks known risks, open decisions, and blockers as of the P1-P4 draft relay.

## Code / Engine

| Risk | Severity | Notes |
|---|---|---|
| ConditionParser.cs and EffectExecutor.cs not yet written | HIGH | Dialogue conditions and effects currently reference grammar strings (see CONTENT-SCHEMA.md) that need a runtime parser. Without it, dialogue branches and evidence effects will not execute. Block on first playtest. |
| AudioManager not yet wired to stinger field | MEDIUM | The stinger field is set on witness-chaz but AudioManager.cs implementation detail is unknown at time of writing. Needs integration pass. |
| `autoNext` field in DialogueNode not yet implemented in runtime | MEDIUM | If nodes without choices need to auto-advance, this needs explicit handling. No current nodes depend on it but the schema supports it. |
| GameBootstrap.cs scene assembly is auto-generated | LOW | The bootstrap creates runtime objects via code. Any Unity version-specific API changes may require adjustment. |

## Content

| Risk | Severity | Notes |
|---|---|---|
| Dialogue condition grammar is assumed, not validated by runtime | HIGH | Strings like `"evidence:ev-gazpacho-vial AND evidence:ev-quasar-plant"` need exact parser support. The AND operator especially. |
| 300+ line dialogue target met (357 lines) but density could be uneven | LOW | Some nodes have 3 lines, some 6. P3 expand pass is done but a read-through for tone consistency is recommended. |
| No new ElevenLabs VO yet | LOW | Spec explicitly defers this to beta. Chaz stinger exists. Others: silence at draft. |
| Red herring evidence items need in-game contextual framing | LOW | Broken glass, Brix note, Glenda ledger are flagged redHerring:true internally but players need UI feedback that these are misleading AFTER solving, not before. UI decision for runtime. |

## Playtest Requirements

Before any external playtest:
1. Verify JSON loads without console errors (run the P6 sanity script).
2. Verify all 12 evidence items can be collected in a full playthrough (check grantsEvidence routing).
3. Verify the accusation flow reaches all three epilogue branches.
4. Verify Marzi dialogue trust/mood effects visibly change her behavior.
5. Verify Chaz stinger fires on dialogue open.
6. UI readable at 2560x1440.

## Known Missing (Beta scope, not draft scope)

- Full ElevenLabs VO pass (all 357 lines)
- ComfyUI portrait art for all 4 suspects
- Location backdrop art
- Evidence board visual design
- Save/load implementation
- Network co-op layer
- Mobile/tablet UI adjustments
