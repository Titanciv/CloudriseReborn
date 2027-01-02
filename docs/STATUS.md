# Current status

[How this fork works](01-Project/Fork.md) · [Dashboard](00-Home/Dashboard.md) · [Roadmap](ROADMAP.md) · [Test evidence](CLIENT-TESTS.md) · [What was built until 2026-12-31](STATUS-LOG.md)

Every session reads this page, so it stays short and says only what is true now. Change it when something here stops being right. What a change did belongs to the [changelog](../CHANGELOG.md).

## Where we stand

| Part | State |
|---|---|
| Classes | All ten. Skills, buffs, passives and helpers run the [programs of the client](03-Systems/Programs.md) (`skillPrograms`, on by default). A bot has used all 710 skills. Missing: the goods of a merchant (1014014) and the four lessons for everybody, which need companions. |
| Dungeons, raids | 31 maps with 108 bosses, each with its own [fight](03-Systems/Bosses.md) on every difficulty (`bosses/`, for a server without programs `bosses/plain`). A bot walked through all of them to 100 percent and out again. Since 2 January [bridges, tiles and doors](03-Systems/Footing.md) are firm where they should be. Optional: 13 more maps of [version 3](03-Systems/Later-Maps.md) for whoever owns a Chinese client as well. |
| Story | The [main story](03-Systems/Quests.md) can be played with all classes from the first map to level 73, 94 biographies as well. Quests play their short talks without a window. Four scenes never play. |
| World | Bounties, world bosses, reputation, treasure maps, hunt for spirits, daily and weekly activities, crafting, housing. New since 1 January: [fishing](03-Systems/Fishing.md), [Heroic Events](03-Systems/Heroic-Events.md), exploring, [385 hidden things](03-Systems/Collections.md#hidden-in-the-world) to collect, the functions of the [General page](03-Systems/General-Page.md), ores and herbs [all over the maps](03-Systems/Crafting.md) |
| Together | Groups and raids with a search, trade, mail, auction, guilds with [tasks for groups](03-Systems/Guilds.md#tasks-of-the-week), [rankings](03-Systems/Rankings.md), duels, friends, reports and mutes. The red and the blue side fight in the open world, guilds can join one, and teams fight in the [arena](03-Systems/PvP.md#the-arena) for a score and equipment (both unseen). Missing: battlefields and war bands. Since 2 January [small games](03-Systems/Modes.md) on a common frame: a race, a run, a horde and the hide and seek of Halloween, and a snowball fight and a Boss-Rush where the host wants them (all unseen). |
| For the host | Window of the [game master](03-Systems/GameMaster.md) with dungeons of one's own, shop pages, game pack for a server without the game. Since 2 January the launcher asks for both games and adds the maps of version 3 with a button, tried without a Windows PC so far (W97) |

Content export 162, database step 27. With the [tables of the original server](03-Systems/Original-Tables.md) as a second source (optional, from a Chinese live client) enemies, patrols, sizes and the count of a dungeon are those of the original, and since 2 January also the [prices of the western merchants](03-Systems/Vendors.md#as-in-the-original) and the [goals of the quests](03-Systems/Quests.md#as-in-the-original).

## How sure that is

- **Seen in the game** is only what [client tests](CLIENT-TESTS.md) call `client-verified` or `partial`. The last evening of play was on 2027-01-01 with export 153. Three players on three PCs played together for two hours on 2026-12-29.
- **The whole self-test with both installed clients** ran on 2027-01-02 with export 155. What failed there is repaired and passed afterwards with the content of that run, the bot finished all 92 dungeons and difficulties.
- **Not in the client, so guessed**: chances and amounts of loot, prices and reputation of many merchants (known with the tables of the original), energy per blow, order and times of most raid fights, enemies between the bosses of raids (known with the tables of the original), where ores and herbs grow. The pages say so at each place. [Findings](10-Findings/README.md) about these help most.

## Next

1. An evening of play: W81 first, then W82, W84, W83, W85, W86, T47, T48, B55, S56, then K78 to K93, D68 to D96, W65 to W75, S54, S55, B13, B53, B54, K95, D97, W76, W78, with the tables of the original also W94 first, then W95 to W97 and W87 to W93, D98, D99, W77, T07, T10 to T12, T14, T18, T19, T22, T31, T32, T35, T36, T39, T44, T51. Start with one dungeon and one raid somebody knows well.
2. New [findings](10-Findings/README.md).
3. Raids: parts that run by themselves once somebody finds the right name, buff or helper. What is missing stands as `note` in the files of `bosses/`.
4. The rest of the [task board](05-Development/Task-Board.md).

## Known faults and gaps

- `Kill` in the programs of bosses does nothing to players.
- The [Book of Mysteries](05-Development/Tasks/EQP-007.md) (Alt+P) is empty. Window and prices are known, how many parchments a raid gives is for the host to decide.
- Not built: riding along on the fox (1083522), borrowing the shape of a Summoner's tiger (1083037), jumps by a passive, the rule for repeated control in a duel.
- The list of star sets stays empty (K14). The figure does not move while gathering. One client crashed once while it loaded a home (map 4001).
- Rows of tables a boss or skill asks for in vain stand in the log behind "Programs:". Say which one when you report a fight that hangs.
- Fights are as strong as in the original, which can be too much for a small group. The window of the game master lowers it, `bosses.byDifficulty` false is the old way.
- Raids and playing over the internet with more than three real players have not been tried. Bots have: upstream ran 50 to 300 of them for half an hour each without a lost connection ([OPS-001](05-Development/Tasks/OPS-001.md)). Here 200 of them take less than one processor core together with the bots, 1.4 GB of memory, and 4 to 16 kB a second each.

## Easy to get wrong

- A running server can be older than this folder. Look at its start line before you explain a fault, the export number alone does not tell.
- Whoever changes `Content*.cs` needs one run on a PC with the game before anybody relies on it.
- Boss warnings in large letters are off until a player types `!warnings on`.
- Grocers sell food only, unlike upstream (`gear.sellSupplies`). Limits of loot can be switched off (`dungeons.lootLimits`).
- Housing is finished. Open it again only for a fault somebody reported.
