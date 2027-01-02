---
id: SYS-FOOTING
type: system
implementation: partial
reviewed_at: 2027-01-02
source_digest: 9503a774c85b16fb69fbc3a9117fbf8e29a1a6aa119fc383caafcb71bbddcc1a
review_interval_days: 30
sources: [server/Footing.cs, server/Content.Footing.cs, server/HeightMap.cs, server/Fight.Stagings.cs, server/Content.Original.cs]
tests: [W81]
---
# Floors and walls that can be switched

Every floor in the heights of a map carries a number. 1 is the ground and 2 the water. Any other one is only firm for a client while the server says so: a bridge that appears in the middle of a fight, tiles a boss tears away, a door, the wall around a game. Until 2027-01-02 this server never said it, so players fell through such bridges and walked through such walls.

[Heights of a map](../04-Protocol/Terrain.md) · [Frame 25](../04-Protocol/Frames.md#floors) · [Programs](Programs.md) · [Client checks](../CLIENT-TESTS.md)

## Where a number comes from

| Source | What it says | Example |
|---|---|---|
| `relate_hmap_mask` in the lists of the [original server](Original-Tables.md) | The floor belongs to a figure and is firm as long as it stands | 52 tiles in the hall of the third boss of Wild Demon Isle (1042), the door to the third boss of the Floral Palace (1009) |
| Programs of skills and buffs | `SetSpanMask` and `UnSetSpanMask` on the scene for everybody, on a player for him alone, `EnableNicknameRelateHmapMask` by the name of a figure | The boss of 1042 tears away eleven tiles (4101497), the priestess of Yinming Spring lights the bridges 101 to 106 one after another (3333820, 3333844) |
| The heights themselves | A floor that is a plate and has no ground under it can only be something to walk on, so it is firm from the beginning. Walls stay away until somebody asks for them | Bridge 107 of Yinming Spring |
| `Footing.Known` | What only the scripts of the original knew | The last floor of Yinming Spring (115 to 117) |

- On a player the words are the other way round: `SetSpanMask` takes the floor away from him, `UnSetSpanMask` gives it back. So the walls of a small game are only there for whoever plays it. Each client only moves its own figure, so it is told its own set.
- When a boss goes home, floors and hidden parts of the map are as they were before the fight. When he falls they stay, because the way on may lead over them.
- `SetSceneZoneVisible` shows or hides a part of the map the client keeps hidden, such as the light of a bridge. Whoever arrives later sees the same.
- A door whose name says to which boss it leads (`door_boss_3`) stands until the boss before him has fallen.

## Estimates and gaps

- Which numbers a map had from the beginning is not in the client. The rule about plates over nothing is our own (`Footing.Span.Carries`), and it only knows the parts of a map that were read for something else.
- The figures of towns with a number, such as the stoves of Chang'an (1023, 1024), are not switched on: nobody would notice, and one could stand in the way where ours are elsewhere.
- Barricades somebody could fight for (18650 in Yinming Spring) are not put up, they would block the way for good.
- `physics_mask` in the list of parts of a map (`elems.xml`) means the same number counted from 100, for the bodies of Havok. The client is not told about those. Seen so far: nothing that depends on it.
- No real client has seen any of this. W81.

## Tests

`--selftest erkundung` checks the message, both levels, the way back after a fight, the door, and how the heights tell a bridge from a wall.
