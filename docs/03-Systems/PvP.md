---
id: SYS-PVP
type: system
implementation: partial
reviewed_at: 2026-12-31
source_digest: 69f87dd9bcb1a46fd058c0b0549749b69ade9f2ae9696a2d70fbfb1e4063f5e7
review_interval_days: 30
sources: [server/Game.Duel.cs, server/Fight.Duel.cs, server/Sides.cs, server/Game.Sides.cs, server/Fight.Sides.cs, server/Fight.cs, server/Combat.cs]
tests: [K08, S08, S54, T56]
---
# PvP

Duels are built. The entry in the menu of another player asks him, after ten seconds both can hit each other until one would fall. He keeps the last bit of health and has lost. Leaving the circle for five seconds or the map loses too, after five minutes nobody has won. Others can neither help nor hit the two.

Skills, healing and shields have 40% of their strength in a duel and one hit takes at most 12% of the health. Both numbers are custom rules, the original ones are not in the client. What the programs of skills and passives do differently between players counts in a duel (`IsRival`, property 24): shorter holds, less damage, passives that only help against monsters. Arena and battlefield are open: `Foes` decides who is whose enemy and is the place to start, then arena_queue 262, pvprank and pvp5v5rank. K08 is a prerequisite visibility check only.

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
