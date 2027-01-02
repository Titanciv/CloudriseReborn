---
id: SYS-PVP
type: system
implementation: partial
reviewed_at: 2027-01-02
source_digest: 4571f8d91ee83755f02035d1ba5585f9f3b1071d3e3e6104dd24a90cf814a7f7
review_interval_days: 30
sources: [server/Game.Duel.cs, server/Fight.Duel.cs, server/Matches.cs, server/Game.Matches.cs, server/Fight.Matches.cs, server/Content.Arena.cs, server/Sides.cs, server/Game.Sides.cs, server/Fight.Sides.cs, server/Fight.cs, server/Combat.cs]
tests: [K08, S08, S54, T44, T56]
---
# PvP

Duels are built. The entry in the menu of another player asks him, after ten seconds both can hit each other until one would fall. He keeps the last bit of health and has lost. Leaving the circle for five seconds or the map loses too, after five minutes nobody has won. Others can neither help nor hit the two.

Skills, healing and shields have 40% of their strength in a duel and one hit takes at most 12% of the health. Both numbers are custom rules, the original ones are not in the client. What the programs of skills and passives do differently between players counts in a duel (`IsRival`, property 24): shorter holds, less damage, passives that only help against monsters. [Arena](#the-arena) and the [two sides](#the-two-sides) use the same numbers. Battlefields are open: `Foes` decides who is an enemy.

## The arena

铭锋论剑 is three against three, 青锋小试 five against five. `Matches` holds the rules, `Game.Matches.cs` the way of a match, `Fight.Matches.cs` who may hit whom. Self-test only, [T44](../CLIENT-TESTS.md).

From the client:

- **The window** for fights between players (`addons/PVPEnter`) with its buttons for one player, for a group and for practice, the question whether one comes, and the loading screen with the faces of both teams. They use the messages of the [finder](../04-Protocol/Finder.md#the-arena). A player needs level 37.
- **The maps and the size of a team** (`arena_queue` 2, 3 and 194 for practice). Four maps of each kind are in use: 1902, 1907, 1908, 1909 and 1904, 1914, 1917, 1915. For the others the ends are not known yet.
- **The score and the ranks** (`pvprank`, `pvp5v5rank`): how much a victory and a defeat can move it in each step, what healers get on top, and where nobody falls back. In the first two steps a defeat costs nothing. The properties 199 and 201 carry it, `data/arena-record.json` keeps it.
- **What it gives**: 80 to 92 seals (33554601) for a victory, by rank, up to 2,600 to 3,000 a week, fewer for five against five. A group of two gets 50 more and one of three 80, three times a day. Everybody gets 20 hearts (33554468) and 40 halves of a token (33554492), whoever wins. The other halves (33554491) come from the daily dungeons. As the text of the token says, one of each turns into 100 silver as soon as both are in the bag (`Bag.JoinHalves`). Zhong Zu on Cloudrise takes the [seals](Vendors.md#equipment-against-players).
- **Practice**: a group fights among itself, the first half against the second, without score and prize.

Our own, because the client does not say it:

- Two rounds to win, five minutes each, then more players standing or more health decides. Everybody begins a round with all of his health, energy and skills. Both teams are out of their groups during the match, each has one of its own: the client takes a group for friends.
- Where the teams begin. Most of these maps have a room at both ends, the places follow from the net of the ground.
- The formula around the numbers of the ranks is the usual one: the less a victory was expected, the more it counts. Everybody begins at 1,000, where the client starts its war bands.
- A match begins with fewer players once nobody new has come for 30 seconds (`arena.waitSeconds`), even one against one. Opponents are not chosen by score, there are too few players for that. Groups of two may sign up together for three against three, the original wanted one or three.
- Open all day (`arena.allDay`). The original opened from eleven to one o'clock, five against five only at the weekend.

The page of the client will likely say that the season is over and nothing is given: its last season ended in 2023. The server gives everything all the same.

Not built: battlefields, war bands (战旅) with their ranking, the table of a match with damage and healing (the engine keeps it, its message is not known) and the weekly reward for hearts.

## The two sides

Red (天玄教) and blue (神一道天) fight in the open world. Everybody chooses for himself, and nobody can be hit who has not switched the fight on. `Sides` holds the rules, `Fight.Sides.cs` the fight, `Game.Sides.cs` the windows. Self-test only, [S54](../CLIENT-TESTS.md).

- **From the client.** The window for the choice (`addons/CampChange`), that one can only leave in the next week, and who is whose enemy (`game/actor_proxy.c`): both have to be on a map that allows it, both have to fight, and their sides differ. Friend of whoever fights is only his own side, everybody else has nothing to do with him, in both directions. A group leaves each other alone.
- **Faction mode** is skill 1000152. Its program is still in the client with the part of the server, and it runs here: it turns the mode over and lets both buttons for it (collections 921 and 1064 on the General page of the skill window) rest until six in the morning. The mode stays over a logout, because the rest does as well. Without the programs the button switches at once.
- **Where.** The whole open world except Cloudrise, never inside a dungeon or at home (`Sides.IsOpen`, told to the client as `is_pvp` of the map). Which maps the original left out is not known, `sides.peaceful` in server.json names them.
- **How hard.** As in a duel, 40 percent of the strength and at most 12 percent of the health at once. Whoever loses falls and gets up as after any defeat. Five seconds after arriving or getting up nobody can be hit and nobody can hit.
- **Guesses.** From level 37 on (`sides.level`), that everybody can always join (the original held the larger side back), which of the two buttons shows. The client counts the players of a side, here only those who are online.
- **Guilds.** A guild can fight for a side as well (`Guilds.Sides.cs`, `!guild side`). From the client: the window that asks the leader once more, that only the leader chooses, that no member may belong to the other side, and 60 days before a guild can do the same again (`sides.guildDays`). The side shows in the lists of guilds, members and applicants. Our conclusion from that: whoever belongs to the other side cannot come in, and a member cannot choose it. What opened the window in the original is unknown, no button of this version does. It is kept in `data/guild-sides.json`, not in the database, so that one players.db still fits every version of this server.
- **Titles and chapters** of a side are open to whoever belongs to it. The titles come off when he leaves it.
- **Victories.** Everybody who has hit the loser during the fight counts one. The page for fights between players in the window of the character shows them for the week and for today, for today only during the event below.
- **Not built.** Rewards for victories, the artifacts of the sides, maps that switch the mode on by themselves (the Valley of the Echoing Blades), the blood feud between two players (`animus`).

### The event of the original

`modules/pvpweekaward` still has all of it, so it can be built when rewards are due:

- Tuesday and Friday from 19:30 to 21:30, Saturday and Sunday from 13:00 to 23:00, on the maps 21, 33, 2508 and 2534.
- Four steps for the victories of a day. How many each step needs follows from how many the own side has: as many as those on the places 1000, 500, 200 and 100 of it have, at least 40, 100, 200 and 300.
- They give 10, 15, 15 and 10 pieces of 晖晶泥, taken the next day in the window for fights between players (467 `pvp_camp_killcount.lua`, `SendDailyKillAward`). The same material could drop from the loser on these maps, the less likely the more one had that week.
- Some 斗心 and 十洲令 for each victory of the week, everywhere outside.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Duels.md)
