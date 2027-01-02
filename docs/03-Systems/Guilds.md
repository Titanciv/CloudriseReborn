---
id: SYS-GUILDS
type: system
implementation: partial
reviewed_at: 2027-01-02
source_digest: fd21686606727ef15175434cc8479b48949a96af62064546233dd38379e0670a
review_interval_days: 30
sources: [server/Guilds.cs, server/Guilds.Bank.cs, server/Guilds.Growth.cs, server/Guilds.Together.cs, server/Game.GuildTasks.cs, server/GuildRules.cs, server/Game.Guilds.cs, server/Game.Windows.cs, server/Game.Forge.cs]
tests: [S04, S05, S56]
---
# Guilds

Ten ranks, offline applications, leadership and chat. Leaders cannot delete their character. Weekly skills can be prepaid for four weeks. Day resets at 06:00, week on Thursday. Implemented effects include pages 2/7/10/13/15, membership 4/9/12/14/16, XP 1/6, postage 11, gathering 101, half the revive-here cooldown with 105 and a 10% repair discount with 113. Bank pages hold 60 slots. Check both page rights on swap. Storage and bag change together. Disband requires empty storage. Land, war, boss, rename and repair fund remain open.

## Tasks of the week

Thirteen tasks stand in the guild window. Each time one is done the guild gets activity, and at 250, 500, 750 and 1000 points, and when a task is complete, experience and tokens. The member gets Alliance Contribution and reputation with the guild (faction 50). All numbers come from the client table `guild_quest`, and its text says that a task can be done again and again.

| Task | What counts |
|---|---|
| 1, 3, 13, 14 | The first login of a day, a finished quest, and both for members who are new |
| 5 | A small dungeon above the story mode, by a group of at least five of whom more than half belong to the guild |
| 7 | A boss of a raid, by such a group |
| 4 | A match of the arena by a whole team of one guild. After a defeat every member gets one contribution and one point |
| 8 | The boss of the week by ten members together: the bounty for teams that message 756 names, or the world boss that the map marks. Which bounty the original chose is not known, ours go in turn |
| 6, 9 to 12 | Not yet: battlefields, the hunt, the treasure and the kitchen of a guild |

- A group counts once and not once for every member. [Companions](Battle-Companions.md) make it up to five but belong to no guild. ([Guilds.Together.cs](../../server/Guilds.Together.cs))
- `guild.smallGroup` (5) and `guild.largeGroup` (10) in `server.json` lower these numbers for a server with few players.
- The contributions are spent at the [guild manager of Cloudrise](Vendors.md#as-in-the-original).

## Ways to invite

Leader, Deputy and Officer may invite by default, new members may not. The invited player needs level 10, no guild and has to be in the game. An invitation lasts 60 seconds, and after a no the same guild can ask again only when that time is over (our own rule).

| Way in the client | Sends | Shown when |
|---|---|---|
| Menu of a targeted player or group member | 534 | The figure has guild 0 (property 106) |
| Menu of a name in the chat | 534 | The link of the name says guildID 0 |
| Menu of a friend or private chat | 534 | guild_name of the contact is empty, the server always sends it empty |
| Guild window, applications, add a member | 56 | The right to invite |

Read from the client scripts. One real client sent 534 from a menu on 2026-12-29, the others are unverified.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Guilds.md)
