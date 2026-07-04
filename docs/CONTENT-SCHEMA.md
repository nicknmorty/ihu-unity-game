# IHU Unity — Content Schema Reference

Version: 1.0 (matches CaseModels.cs as of P1 scaffold).
All case content lives in `content/` (source) and `unity/Assets/StreamingAssets/` (Unity runtime copy).
JSON loaded via `CaseLoader.Load(fileName)` using `JsonUtility.FromJson<CaseFile>`.

## Root: CaseFile

| Field | Type | Notes |
|---|---|---|
| caseId | string | Unique slug, e.g. `case-blackout-buffet` |
| title | string | Display title |
| tagline | string | One-liner on main menu |
| actionsPerDay | int | Default 6 |
| days | int | Default 2 |
| detectives | string[] | Two detective display names |
| intro | StoryBeat[] | Cold-open narration beats |
| dayTransitions | StoryBeat[] | Beat shown at end of each day (index = day-1) |
| locations | LocationDef[] | 3 locations |
| suspects | SuspectDef[] | 3 accusable + 1+ witness |
| evidence | EvidenceDef[] | 10-15 items |
| dialogues | DialogueTree[] | One tree per suspect/witness |
| accusation | AccusationSetup | Full trial setup |
| epilogues | Epilogue[] | win / partial / janus |

## StoryBeat

| Field | Type | Notes |
|---|---|---|
| id | string | Unique |
| title | string | Panel header |
| text | string | Dense prose, `\n\n` paragraph breaks |
| audio | string | Filename in StreamingAssets/audio (optional) |

## LocationDef

| Field | Type | Notes |
|---|---|---|
| id | string | e.g. `loc-main-hall` |
| name | string | Display name |
| blurb | string | Hub screen blurb |
| color | string | Hex, e.g. `#2E1B47` |
| hotspots | HotspotDef[] | ~4 per location |
| suspectsPresent | string[] | Suspect ids interrogatable here |

## HotspotDef

| Field | Type | Notes |
|---|---|---|
| id | string | e.g. `hs-body` |
| name | string | Display name |
| shortDesc | string | One-liner button label |
| text | string | Dense examination prose, 150-300 words |
| grantsEvidence | string[] | Evidence ids granted on first examine |
| setsFlags | string[] | Flag names set on first examine |
| cond | string | Visibility condition (see Condition Grammar) |
| followUpText | string | Extra prose shown when followUpCond passes |
| followUpCond | string | Condition for followUpText |

## SuspectDef

| Field | Type | Notes |
|---|---|---|
| id | string | e.g. `suspect-marzi` |
| name | string | Display name |
| role | string | Job/title |
| color | string | Portrait silhouette hex |
| bio | string | Cast intro text |
| stinger | string | Audio filename in StreamingAssets/audio |
| startTrust | int | 0-100, initial trust level |
| startMood | string | Initial mood tag |
| dialogue | string | DialogueTree id |
| evidenceResponses | EvidenceResponse[] | Evidence-to-node routing |
| defaultEvidenceNode | string | Fallback when no evidence match |
| accusable | bool | False for witnesses |

## EvidenceResponse

| Field | Type | Notes |
|---|---|---|
| evidenceId | string | Evidence id |
| node | string | Dialogue node id to jump to |

## EvidenceDef

| Field | Type | Notes |
|---|---|---|
| id | string | e.g. `ev-gazpacho-vial` |
| name | string | Display name |
| source | string | Where/how found |
| detail | string | Evidence board detail text |
| keyEvidence | bool | Counts toward supported accusation |
| redHerring | bool | Marked as misleading in retrospect |

## DialogueTree

| Field | Type | Notes |
|---|---|---|
| id | string | e.g. `dlg-marzi` |
| suspectId | string | Owning suspect id |
| entryNode | string | Default entry node |
| entryOverrides | EntryOverride[] | Condition-gated alternate entries, checked in order |
| nodes | DialogueNode[] | All nodes |

## EntryOverride

| Field | Type | Notes |
|---|---|---|
| cond | string | Condition string |
| node | string | Node id to enter if condition passes |

## DialogueNode

| Field | Type | Notes |
|---|---|---|
| id | string | Unique within tree |
| lines | DialogueLine[] | Sequential lines displayed before choices |
| effects | string[] | Applied on node entry (once-only if `once=true`) |
| once | bool | Effects fire only on first visit |
| choices | ChoiceDef[] | Player choices (empty = autoNext or conversation end) |
| autoNext | string | If set and no choices, auto-advance to this node |

## DialogueLine

| Field | Type | Notes |
|---|---|---|
| speaker | string | Suspect id, `narrator`, `detective`, or `detective2` |
| text | string | Line content |

## ChoiceDef

| Field | Type | Notes |
|---|---|---|
| text | string | Button label |
| next | string | Next node id, or `end` to close dialogue |
| cond | string | Visibility condition |
| effects | string[] | Applied when choice is selected |
| consequence | string | Toast/journal entry shown on selection |

## AccusationSetup

| Field | Type | Notes |
|---|---|---|
| culpritId | string | **SPOILER** — the actual killer |
| methodId | string | The actual method id |
| methods | MethodOption[] | All method options shown to player |
| keyEvidenceIds | string[] | Evidence that supports the correct accusation |
| minSupportingEvidence | int | Minimum key evidence needed for supported result |
| reviewScript | ReviewStep[] | Mandatory review-gate walkthrough |
| reviewClosing | string | Text after the walkthrough |

## MethodOption

| Field | Type | Notes |
|---|---|---|
| id | string | e.g. `method-poison` |
| text | string | Player-facing description |

## ReviewStep

| Field | Type | Notes |
|---|---|---|
| title | string | Step header |
| text | string | Dense recap prose |
| evidenceId | string | Optional: highlight this evidence card |

## Epilogue

| Field | Type | Notes |
|---|---|---|
| id | string | `epilogue-win`, `epilogue-partial`, or `epilogue-janus` |
| title | string | Panel header |
| text | string | Epilogue prose |
| audio | string | Optional stinger |

## Condition Grammar

Condition strings are evaluated by the runtime condition parser (see `ConditionParser.cs`).

| Pattern | Meaning |
|---|---|
| `flag:flag-name` | True if flag has been set |
| `evidence:ev-id` | True if evidence item is in collection |
| `mood:suspect-id:tag` | True if suspect mood currently matches the tag |
| `trust:suspect-id:>=N` | True if suspect trust is at least N |
| `trust:suspect-id:<=N` | True if suspect trust is at most N |
| `A AND B` | Both conditions must be true |
| `A OR B` | Either condition must be true |
| `NOT A` | Condition must be false |

## Effect Grammar

Effect strings are applied by the runtime effect executor.

| Pattern | Meaning |
|---|---|
| `grant:ev-id` | Add evidence to collection |
| `flag:flag-name` | Set a flag |
| `trust:suspect-id:+N` | Increase trust by N |
| `trust:suspect-id:-N` | Decrease trust by N |
| `mood:suspect-id:tag` | Set suspect mood |

## Accusation Outcome Logic

| Condition | Result |
|---|---|
| Correct culprit + correct method + >= minSupportingEvidence key evidence | **epilogue-win** |
| Correct culprit + correct method + < minSupportingEvidence key evidence | **epilogue-partial** (recoverable) |
| Confident (flag) + wrong culprit or wrong method | **epilogue-janus** (JANUS fail) |
| Not confident + wrong culprit or wrong method | **epilogue-partial** (recoverable) |
