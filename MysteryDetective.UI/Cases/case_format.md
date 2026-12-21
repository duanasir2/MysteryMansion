
# Mystery Mansion - Case Format

This document describes the fields that `CaseLoader` actually reads from `case.json`.
(The earlier draft used `title`/`roomId` for clues; the real files use `name`/`foundAt`.)

All fields are camelCase in JSON. Fields marked *optional* may be left out;
older case files without them still load.

## 1. Case Information

| Field | Required | Description |
|---|---|---|
| caseId | yes | Unique ID of the case |
| title | yes | Name of the mystery |
| description | yes | Short introduction of the crime |
| startingRoomId | optional | Room where the player starts (default `R01`) |
| crimeWindow | optional* | `{ roomId, startTime, endTime }` - where and when the crime happened |
| culpritId | optional* | ID of the actual culprit (secret, internal game data) |
| requiredEvidence | optional* | Clue IDs that must be presented to prove the case |
| minCluesForAccusation | optional | Clues needed before the player may accuse |
| requireAllInterrogations | optional | `true` = every suspect must be questioned before accusing |
| solution | optional | Story shown on the result screen after the accusation |

\* Needed for a playable case. `CaseValidator` refuses to start a game without them.

## 2. Suspects

| Field | Required | Description |
|---|---|---|
| id | yes | Unique suspect ID |
| name | yes | Suspect's name |
| description | yes | Short character description |
| role | optional | Job or position |
| interrogation | optional | List of lines spoken during the interrogation, in order |
| questions | optional | The detective's questions; question N is asked before answer N |
| evidenceResponses | optional | Object of `clueId: "reaction"` - extra line spoken if the player already holds that clue |
| schedule | optional | List of `{ roomId, startTime, endTime }` - where the suspect claims to have been |

## 3. Clues

| Field | Required | Description |
|---|---|---|
| id | yes | Unique clue ID |
| name | yes | Name of the clue |
| description | yes | What the player sees |
| foundAt | yes | Room ID where the clue is found |
| detail | optional | Detective's analysis, shown after collection |
| importance | optional | 0 - 100, used by the Max-Heap ranking |
| pointsTo | optional | Suspect IDs the clue may relate to (can be misleading) |

A clue may be connected to multiple suspects.
A clue does not always directly identify the culprit.

## 4. Room scenes (scenes.json)

`scenes.json` (same folder) makes the rooms explorable. Positions are in
picture pixels (`referenceWidth` x `referenceHeight`, normally 640 x 360).

| Field | Description |
|---|---|
| rooms[].roomId | Room this scene belongs to |
| rooms[].floorY | Height of the line the characters stand on |
| rooms[].hotspots[] | Searchable places: `id`, `name`, `x`, `y`, `width`, `height`, `standX`, `text`, optional `clueId` |
| suspects[] | `suspectId`, `roomId`, `x`, `facingLeft` - where each suspect waits |

Rules checked by `SceneLoader`: rooms and suspects must exist, hotspots must be
inside the picture, hotspot IDs must be unique, and every clue must be hidden in
exactly one hotspot of the room given by its `foundAt`.

## 5. Time format

Times use 24-hour `HH:mm`, for example `21:15`.
An interval must start before it ends. Intervals that only touch
(`21:00-21:30` and `21:30-22:00`) do not overlap.

## 6. Validation Rules (checked by CaseLoader and CaseValidator)

- Every case must have a caseId, title and description.
- Suspect IDs and clue IDs must be unique.
- Every room ID (clues, schedules, crime window) must exist in mansion.json.
- culpritId, pointsTo and evidenceResponses must refer to existing suspects/clues.
- requiredEvidence must refer to existing clues.
- importance must be between 0 and 100.
- Every time interval must be valid.
- Every room and clue must be reachable from the starting room (BFS).
- Exactly one culprit must be defined per case.

## 7. Important Notes

- The culpritId is internal game data.
- The player must not see the culprit before solving the case.
- Cases should be designed so the culprit can be identified
  through investigation and evidence.
- All cases must follow this format.
