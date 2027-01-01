---
id: SYS-GENERAL-PAGE
type: system
implementation: partial
reviewed_at: 2027-01-01
source_digest: e5c7799c61bfd5e5732ffc284512214a08dd80fa00aa76df4267b1473bb4ef11
review_interval_days: 30
sources: [server/General.cs, server/Game.General.cs]
tests: [W74, S55]
---
# General page

The page General of the skill window (K) shows functions (功能), [gestures](Windows.md) and the actions of outfits. This page is about the functions: group 401 of the client table `collection`. The client only says which one was pressed (85). What each of them did stood in a script of the original server, named in `script_file`.

## What works

| Function | Who has it | What it does | Rests |
|---|---|---|---|
| 1504 sit down | table level 40 | Skill 1000003 of the client with its own program and buff 1090020. Pressed again it casts 1000004 and gets up. Steps and blows end it. Not in a fight | 0.5 s |
| 666 another pose | everybody | The next of six poses for standing, or the next variant of a seated gesture. Everybody around sees the same | 5 s |
| 1511 to 1519 talisman of the class | everybody, one for the own class | A way to the place of the class opens in front of the player, also for the group. Beside the arrival one leads back to where he was, out of a dungeon to the place before it | 10 min |
| 735, 1054 talismans home | whoever has a home | The same to the own home. The portal there leads back, with 1054 as often as one likes | 10 and 5 min |
| 2181 journey | table level 73 | Opens the world map in its travel mode. A click on a map travels to its travel point, and the button on the title of the map window works as well | 90 min |
| 6518 guild chest | talent 104 of the guild | The bank of the guild for two minutes, for its members | 1 h |
| 6519 call the guild | talent 108 of the guild | Asks every guild member in the group whether to come. Not from a dungeon | 3 h |

Talent 103 of the guild saves 3 minutes of the talismans and 30 of the journey. These three talents can be bought since then.

## Where that comes from

- Sitting and the pose: `scripts/emotionaction/sitrecover` and `switch_idle_anim` are in the client. The pose is a stamp, property 168 for standing and 169 for a gesture. The client takes its rest by the number of poses, and begins the pose at that moment (`modules/asm/action_sync`). Property 170 is 1 once the player has chosen a pose, 2 while the client changes it by itself (58).
- The talisman of each class: `HearthStoneID` of `vocation_templ`. Where it leads, how long it rests and that the group may use the way: texts of `collection`. Places without a travel point of their own fall back to that of the map.
- The journey: `addons/Map/World/MapWorld` asks `map_transport.lua`, function `OnPlayerClickSceneIcon` (467). It only lets the player click maps with the value `MapTranspot.<map>.IsOpen`. Here all of them are open, as all travel points are.
- The guild: `guild_ability` 103, 104 and 108.

## Our own choice

- Who gets the talismans and the journey. The scripts that gave them out are not in the client. The guide of the client tells players to use the journey from the window for practice, which begins at table level 73.
- A way stays open for two minutes or until the one who opened it leaves. Its look is the portal of the dungeons.
- Outside a fight a player is healthy after eight seconds here anyway, so sitting down matters for the points of some classes and looks. See [Programs](Programs.md).

## Missing

- 123 fights everybody (the client's guide calls it slaughter and adds a list of enemies, guilt and a prison), 1474 the card game ([MIN-001](../05-Development/Tasks/MIN-001.md)), 1505 and 1509. The window shows them grey.
- 1170 records five minutes at a training post and lets others watch it, 1181, 1182 and 1211 leave and find traces and bottles, 6553 and 6554 need islands of guilds. The window hides them until somebody has them.
- The free journeys of the day (properties 341 and 342).
- The actions of outfits, group 502.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Windows.md)
