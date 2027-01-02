---
id: SYS-LATER-MAPS
type: system
implementation: partial
reviewed_at: 2027-01-02
source_digest: 4f22c32306474b97ed9fd7c070528791a4a1295d11c1389a94d4278a6cb8b356
review_interval_days: 30
sources: [server/ClientCopy.cs, server/Game.LaterMaps.cs, server/Fight.Stagings.cs, server/Fight.Drawn.cs, server/Content.Original.cs, server/Travel.cs, server/Dungeons.cs]
tests: [W79, W80]
---
# Dungeons of version 3

The western client knows more than it can show. Its tables name the dungeons of version 3.0 to 3.2, and it has the looks, skills, programs, voices and loot lists of their bosses. Only the maps themselves are missing. Whoever has the Chinese live client installed as well can add them to a copy of his game, and this server then plays thirteen more dungeons and raids. It is an extra: without it nothing changes.

[Tables of the original server](Original-Tables.md) · [Switched floors](Footing.md) · [Bosses](Bosses.md) · [Client checks](../CLIENT-TESTS.md)

## Rules

- Nothing of either game is part of this project or handed on. Everybody makes the copy from his own two installations.
- Both games are only read. The copy links the archives of the western one, so it takes about 12 GB and not 60. Encrypted files stay closed.
- The server needs the copy once for its content. A player needs it to enter one of these maps. For everybody else the way is shut with a word of explanation, because his client would stand still at the loading screen.

## How to

1. Install both games on one drive with about 20 GB of free room.
2. Press "Add the dungeons of version 3 …" in the launcher, or run `add-maps.cmd` once. It writes `data\game` and tells the launcher to start that copy from now on.
3. Start the server. It makes its content anew, which takes a few minutes.
4. As an administrator `!dungeon 1051 2`, or any other number below.

`--add-maps FOLDER` on the command line puts the copy elsewhere, on the same drive. Running it again brings the copy up to date. ([ClientCopy.cs](../../server/ClientCopy.cs))

## The server asks the client

Nothing a client says by itself tells which maps it has. So the server lets it look for one file of an added map (message 714, `DoClientEnvScript`) and gets the answer as message 467. Until it comes the client counts as one without the maps. A dungeon or a map it lacks is refused, and whoever logs in on such a place begins at the travel point of Cloudrise. ([Game.LaterMaps.cs](../../server/Game.LaterMaps.cs))

## What is there

| Map | Name | State on 2027-01-02 |
|---|---|---|
| 1051 | Bloodthirsty Vineyard | Played to the exit in the real client, with voices and both portals. A floor there has an empty body in the western game, the copy takes the repaired one |
| 1053 | Ruined City of Jichang | Lids over the pits and doors stand. The traps do nothing yet, the way down to the third boss is a portal |
| 1055 | Desert Ship | The ship stands and does not sail. The Divine Vulture waits on it, the other two bosses on the ground |
| 1059 | Redwater Crypt | All bosses fight. The Sky Foal is the spirit of a dragon, his body only shows him |
| 1060 | Wuye Village | The two wolves come one after another, Silver Neck lurks unseen until both are down |
| 1061, 1070 | Eye of the Flame, parts 1 and 2 | Without the heights of its own form (`m45#core`) everybody floated in the real client, the copy takes them now. The three rings of the last boss can be switched |
| 1065 | Burial Chamber Talisman | The Gushe Battle Rune has no skills of his own. In the original he takes possession of four figures one after another, not built |
| 1066 | Giant Sandworm | One fights him from the ship, which stands |
| 1067 | Bloodthirsty Beast | Beaten in the real client |
| 1068 | Puppet Priest | The Night Codger fights |
| 1071, 1072 | Upper and Lower Yinming Spring | Bridges of light carry, see [switched floors](Footing.md) |

Names, places and rules of the fights come from the client. What only the scripts of the original server did stands in `Stagings`: who waits beside a fight, which buff somebody begins with, who stands by the players. ([Fight.Stagings.cs](../../server/Fight.Stagings.cs))

## Rules of our own

The tables of the western client end before these dungeons do. Until somebody finds something better:

- Its enemies grow evenly up to level 290. From 295 on its rows belong to the smaller numbers of a later version, so an enemy above that goes on the way the last steps did. ([Combat.cs](../../server/Combat.cs))
- It has equipment up to level 390 but values only up to 315. They go on in a straight line as well. ([Equips.cs](../../server/Equips.cs))
- A boss is never weaker in a harder form than in an easier one, even where his row says so.
- Ordinary enemies of these maps are only those the tables name. Nothing is filled up with a guess.

Two fights do not come to an end yet in the trial runs of the server: Silver Neck (15610) cannot be hurt any more below about 57 percent, and 18399 of Upper Yinming Spring below about 69. Both wait for something the scripts of the original server did.

## Where it ends

- **4.0** (map 39 and its dungeons): the western client has about half of the programs of these bosses. It breaks off while it loads the map, so the copy leaves it out. New kinds of trees and grass were missing in the tries so far.
- **4.2 and later**: no programs of the bosses at all. They would stand there and do nothing.
- Classes of later versions: the bow is complete in the western client but switched off. For the others programs and tables are missing.

## Tests

`--selftest erkundung` makes a copy of two small games, checks that only missing maps come in and nothing of the first game changes, and plays both kinds of players. `rundgang:1051,...` and `kaempfe:1051,...` need content with the maps.
