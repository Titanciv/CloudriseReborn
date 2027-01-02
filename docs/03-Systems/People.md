---
id: SYS-PEOPLE
type: system
implementation: implemented
reviewed_at: 2027-01-02
source_digest: dd3974803af76c7f798c30cf9d40f1cee4ae75b292c4e625627f99921fc07421
review_interval_days: 30
sources: [server/Bystanders.cs, server/Game.Bystanders.cs, server/Strolls.cs, server/Content.Bystanders.cs, server/Content.Gates.cs, server/Festivals.cs, server/Content.Festivals.cs, server/Game.Festivals.cs]
tests: [W94, W95, W96]
---
# People of the towns

The western client does not know who stood in the streets. Without the [tables of the original](Original-Tables.md) a map only has the people of its quests, its merchants and teachers. With them about 14,400 more are there: citizens, guards, children, cats, carts, students of every sect. In Chang'an that is 1200 figures, 220 of them at once around the market.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/World.md#everyday-people)

## Who is there

- From `maps/<map>/actors.tab`, for maps of the open world only, and only whoever the western client knows.
- The original kept ordinary people in the folders `Common`, `通用` and `通用简化npc` of `npc_list`. Festivals, games and dungeons have folders of their own and came with scripts, so they are left out. The same goes for everything with a date, a quest or another layer of the map.
- Left out as well: whoever has no body, ores and herbs (they have [places of their own](Crafting.md)), and creatures one can fight (`prop_npc_org` 15 and 16). Those are [enemies](Enemies.md#where-they-stand).
- **Persons of the story** stood there once for every part of it, each with a number of his own, and a script showed the right one. Whoever we have on the map as well is left to the quests. Of any other person with several numbers only the first one comes (`Bystanders.Pick`).
- `"bystanders": false` in `data/server.json` sends them all away, also while the server runs.

## What they do

- **They stand as they did**: sitting, talking, with a fan, on guard (`normal_action`, a row of `monster_action`, and single movements). Our own people have that from there too.
- **Some walk.** 390 guards and travellers go along the ways of the original, alone or in step as a group, with its pauses. About 340 animals and children stroll around their place. How long these rest is an estimate. Where somebody is follows from the time (`Strolls`), so nothing has to be moved on a map without players.
- **They say their line** when they are clicked, see [Quests](Quests.md#as-in-the-original). Whoever has none cannot be clicked.
- A player has those within 80 m around him, as in the original (`default_syncrange_radius`), on the flying islands within 200 m. They go at a quarter more. At most 40 come every half second, the closest first.

## Portals

About 30 portals of the open world say where they lead: from most maps to Cloudrise, from there to Changfu Garden and Dragon Turtle Island, and back. A click runs the bar of the original, then one comes out where `transport_config` says. Portals whose name is no map stay away, what they did was written in scripts: the transfer runes of the sects, the entrance of Changhe Altar and most of those inside of one map.

## Festivals

`date/event_info.tab` names the days of every festival of a year up to 2033, each begins and ends at six in the morning. `!festivals` tells everybody which one is on and which come next (`Festivals`).

- At the **Spring Festival** 394 people more are in the streets of Chang'an and Jiangdu, children, traders and somebody who writes the signs for the doors. In 2027 that is from 4 to 25 February.
- The [decorations](Windows.md) of four festivals hang on the days of the calendar. Without these tables the moon and our own days decide as before.
- Names come from the western client where it has one. Our own translations are Spring Festival (辞旧迎新), Lantern Festival (赏灯解谜), Spring Outing (踏青寻柳), Children's Day (稚趣欢歌), Magpie Festival (鹊桥七夕), Mid-Autumn Festival (中秋祈月) and Winter Solstice (冬至飞雪).

## Open

- What one could do at a festival: its quests, games and merchants came with scripts. The banquet of [Halloween](Modes.md) can be played all year.
- About 370 figures belong to ceremonies that took place once and stay away.
- Merchants among them whose title names a trade do not sell yet.
