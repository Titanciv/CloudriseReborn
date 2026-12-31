# Duel messages

[Protocol index](../PROTOCOL.md) · [PvP](../03-Systems/PvP.md)

| ID | Starts at | Meaning |
|---|---|---|
| 185 | Client | Challenge a character ID |
| 763 | Server | Question: ID, name, deadline in server ms. A client with duels turned off declines at once |
| 478, 225 | Client | Accept or decline the asking ID |
| 491 | Server | Nothing comes of it, closes the question: ID, name |
| 316 | Server | Starts soon: ID and name of the other, begin, banner, unknown, own ID, own name. The banner has to exist already, the client draws a circle of 35 m around it |
| 483 | Server | Begins: ID of the other, second actor (here the banner). The client makes the first one hostile and removes the ghost figure that 316 has put on it |
| 347 | Server | Ends: ID of the other, 1 won or 0 lost. The client makes that one friendly again |

Property 188 (`prop_sys_target_duel`) with one's own ID makes the other hostile before every other rule, also in one party. With a third ID it makes him neutral. `pvpratio1` and `pvpratio2` replace the usual share of an effect if above 0. Which banner the original used is unknown, here it is NPC 13120. Duels between groups (532, 60, 589, 195, 429, 553, property 187) are not built.

## The two sides

| ID | Starts at | Meaning |
|---|---|---|
| 467 `scripts/camp/campchange.lua` | Client | `RecommendedCamp` asks for the window, `GetCampMemberStatus` `{nTargetCamp}` before the question, `OnPlayerClickCamp` `{nCamp}` joins, `QuitCampConfirm` and `QuitCamp` leave. 1 is red, 2 is blue |
| 714 `Guild`, `GuildCampChangeOpen` | Server | The question whether the guild shall change its side, with the side (0 is none) |
| 443 | Client | The leader has said yes: the side |
| 135 | Server | To all members: guild, its side now |
| 744 | Server | `PVPSelf.SYDTWeekKill` and `PVPSelf.SYDTDailyKillJMG` for a red player, `TXJ...` for a blue one: victories of the week and of the event of today |
| 714 `CampChange` | Server | `OpenRecommendedCamp` with true for red, `OnJoinCampCallback` with the side and two texts, how many play for it and whether one can join |
| 85 | Client | Collection 921 or 1064: the button for faction mode |

Property 35 (`prop_base_camp_choice`) is the side, 180 (`prop_sys_pvp_switch`, a truth value) the mode, 328 (`prop_switch_pvp_limit`) above 0 that somebody may fight at all. The scene of 772 needs `is_pvp`. With these four the client works out friends, enemies and the colours of the names by itself. Not seen in the client yet.
