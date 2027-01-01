# Finder messages

[Protocol index](../PROTOCOL.md)

| ID or exchange | Starts at | Meaning |
|---|---|---|
| 528 | Client | Enqueue: queue, alone, drop-in allowed, tank, damage, healer |
| 507 | Server | Role choice, 15 s UI |
| 227 | Client | Queue, tank, damage, healer and timeout |
| 540 | Server | Open waiting panel |
| 348 | Client | Cancel |
| 2 | Server | Close panels |
| 514 | Server | Match ID, match_info T/N/DPS, deadline ms and team1 roles |
| 430 | Client | Queue, match, 3 accept or 2 reject |
| 22 | Server | Player choice, accepted and total |
| 125 | Server | Match invalid |
| 471 | Client | Poll every 15 s |
| 781 | Server | State 0 waiting, 1 matched, 3 accepted, timeout and counts. Its third field with false removes the sign at the small map, send that once everybody has accepted |
| 766 | Server | Already queued player |

## The arena

The same messages with the numbers 2 (three against three), 3 (five against five) and 194 (practice of a group). Read from `modules/queue/queue`, `addons/SceneQueue`, `addons/PVPEnter` and `addons/ArenaLoading`, self-test only.

- 528: number, alone, unused, then tank, damage and healing. A group sends false for alone. Nobody is asked for a role with 507.
- 514 for kind 2 in the table: number, match, `{queue_id, match_info}`, milliseconds, both teams as a list of lists of player ids, then `{scene_tid, team1, team2}`. In the last one each team is `{[pid]={idx, portrait, name, voc, skill_mastery}}`: the loading screen shows it once that map loads. Practice is kind 4 and lists its players as the finder does.
- The rows 2 and 3 have `queuemust` 1: the window has no button to refuse and accepts by itself shortly before the time is over.
- Properties 199 and 201 are the scores, 200 and 202 those somebody is matched by. The window only opens with 964 not below 0 and 965 above 0.
- The buttons work in the hours the client knows, or always with the value `ForceOpenActivityMatch` of the map (490).
- 714 `PVPCountHint`, `GetUI`, winner, loser shows both faces. The client takes them from the figures, so it has to see both.

Interact via 11 then 714 EntranceToDungeonsNew.CrashDungeonsDoor(map, portal). Window closes beyond 5 m. Script dungeon_enter.lua dispatches PlayerEnterDungens(map, difficulty, portal[, companions]) or PlayerResetDungens(map, name) through 467. ReplenishPlayer, without values, comes from the button for new members in the group window. The button needs property 963 above 0, type 1 in the detail of the group (580) and a free place, and is checked again after 580, 183 and 739. 772 uses instance UID from 1000001, map template, difficulty and scene_type 1.
