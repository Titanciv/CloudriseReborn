---
id: SYS-PVP
type: system
implementation: partial
reviewed_at: 2026-12-31
source_digest: a911606ebfafa273caec2988e30ef6a83d80275347df2451b81818fe2ac3b5b8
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
- **Not built.** The side of a guild, rewards for defeats, the daily list of them, the artifacts of the sides, maps that switch the mode on by themselves (the Valley of the Echoing Blades), the blood feud between two players (`animus`).

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Duels.md)
