---
id: SYS-ORIGINAL-TABLES
type: system
implementation: partial
reviewed_at: 2027-01-02
source_digest: ea1aecdd825ea2adfb4dfee7c1f66ef721603a7b1d972f82132777addee231fc
review_interval_days: 30
sources: [server/Original.cs, server/Origin.cs, server/Content.Original.cs, server/Fight.Habits.cs]
tests: [D98, D99, W77, W97]
---
# Tables of the original server

The western client does not say where most enemies stood, how they fought or what a dungeon counted. The Chinese live client, which anybody can still install, has the tables of its server in the open (`data/tables`). Whoever has both on one PC can use it as a second source. It is optional: without it everything stays measured and guessed as before.

## Rules

- Nothing of the second client is part of this project. Only the code that reads it is here, never a table, a list taken from one, or a screenshot of one.
- Files its maker has encrypted stay closed, as with the western client.
- The installed western client decides who exists. Whoever and whatever it does not know is left out, because it could not show it.
- The second client is of a later version. Where it contradicts a place the western client names, the western one counts.

## How it gets in

- The launcher asks for both folders. The server looks at the second one (`--second-client`), refuses one without these tables and keeps it in `data/second-client.txt`. Nothing chosen, it looks where WeGame installs games (`WeGameApps\rail_apps` on every drive). `secondClient` in `data/server.json` comes before both, `"off"` switches it off. ([Original.cs](../../server/Original.cs))
- The tables go once into `data/original.zip`, about 25 MB, without the texts in other languages. After that the second client can go. A server elsewhere only needs this file or the finished `data/content`. Players need nothing.
- The export writes `data/content/original.json` from it ([Content.Original.cs](../../server/Content.Original.cs)). It runs again when the file or the game changes. The server reads it through [Origin.cs](../../server/Origin.cs).

## What is used

| Table | For |
|---|---|
| `maps/<map>/actors.tab`, `actors_quest.tab` | Places of ordinary enemies by difficulty, of people whose place was guessed, of secret bosses and levers, and everybody who fills the [towns](People.md), with how he stands and where he walks |
| `relate_hmap_mask` in `actors.tab` | The [floor](Footing.md) that is firm while a figure stands: tiles, doors, walls |
| `maps/<map>/path_list.tab`, `path/*.tab`, `npc/ai/patrol/patrol_array.tab` | Patrols: the way, the waiting times, and the formation of a group |
| `maps/<map>/triggers.tab` | The area of a boss fight and the places quests lead to: a circle, a box or a polygon |
| `maps/transport_config.tab` | Where one arrives in a dungeon, and behind a [portal](People.md#portals) |
| `npc/ai/ai_data.tab` | How somebody fights: usual attack, skills in the order of their importance with first time, pause, chance, distance, health and buffs, what follows what, how far and how wide he looks, how far he follows |
| `quest/quest_target.tab`, `quest/quest_main.tab` | The line, place and number of every goal of a quest, what has to be used for it and what one gets for that ([Quests](Quests.md#as-in-the-original)) |
| `date/event_info.tab` | The days of the [festivals](People.md#festivals) |
| `npc/npc_text.tab` | What somebody says who is clicked ([Quests](Quests.md#as-in-the-original)) |
| `quest/areaquest_main.tab`, `areaquest_target.tab` | Where the events of the world are and how many they want ([Heroic Events](Heroic-Events.md)) |
| `item/itempart/itemtask.tab`, `npc/npc_list.tab` (`prop_npc_sing_*`) | How long it takes to use something for a quest or to work on a thing, the words on the bar and the movement |
| `quest/pubquest_target.tab` | What the window of a dungeon counts: points for each kind, how many are needed, the weight of a line, and where the chests stand |
| `npc/npc_numeric.tab`, `npc/numeric_tpl/*` | How long a boss fight was planned, for how many, and how hard he hits a large group ([Bosses](Bosses.md#how-long-a-fight-was-meant-to-last)) |
| `item/shop/goods.tab`, `item/shop/purchase_restriction.tab`, `date/date.tab`, `item/itempart/money.tab` and `ingredient.tab` | What the merchants of the western version asked and from when on, 1220 prices in 32 shops ([Vendors](Vendors.md#as-in-the-original)) |
| `npc/npc_list.tab` | How large somebody is, for 4517 kinds. The western client has no size of anybody. A size in `data/sizes.json` comes first ([Bosses](Bosses.md)) |

- **Counting.** A strong enemy is worth about four weak ones, and a boss counts in the line of the enemies too. In Frostbitten Path 78 to 80 percent of the ordinary enemies are needed, in others between 43 and 98. The sum of the points of everybody who stands there and the number that is asked for fit together in every small dungeon, which speaks for the places as well.
- **Boss fights.** Files in `server/bosses` come first. The table only fills in for bosses and enemies without one. Of 269 files 942 skills are in both, and the times measured from warnings fit the table within a few seconds.
- **Later changes.** An enemy whose usual attack this version does not know keeps the one that was known of him. Whoever stands at 0 0 0 in the tables had no place yet and is left out.
- **Open world.** Every kind stands in all of its places, without the level, which the tables leave open there. They get the one of the quest that asks for them, or the usual one of their map.

## Checked

- All of it runs in the self-test with a small invented set of tables. The reading from a second client on a PC worked on 2027-01-02: 5775 tables in a second, 6691 enemies on 164 maps, 206 ways, 118 areas of fights and 4793 ways of fighting. 6601 numbers are unknown to this version and stay away. The test series ran with this content, a bot walked through all 92 dungeons and difficulties with these enemies to 100 percent and out again, and of 751 kinds 746 strike (`--selftest gegner`). The other five did no harm to a player in the original either.
- Three sizes the owner remembered, measured by eye against his recordings, are exactly those of the table (184, 205 and 5665).
- In the game: [D98](../CLIENT-TESTS.md), D99 and W77.

## Not used yet

Strength of ordinary enemies and the golden shell of bosses (`npc/npc_numeric.tab`), poses and day times of people, loot (`npc_drop.tab`, `dropcenter`), how many ores and herbs grow on a map (`gathers.tab`), menus of people, revival points and merchants in dungeons, shouts. Shops with a mark of the western version that are not open yet: the Book of Mysteries (2111 to 2119), the shops of its festivals (1274, 1282, 1298, 1310) and the equipment of its earlier versions against players (1257 to 1263, 1284 to 1305). See [ORG-001](../05-Development/Tasks/ORG-001.md).
