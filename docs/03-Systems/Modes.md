---
id: SYS-MODES
type: system
implementation: partial
reviewed_at: 2027-01-02
source_digest: 87321ad51048cf6fe5feff5c4a5e0b74f3b9e344c80c93f75d75271c8887c462
review_interval_days: 30
sources: [server/Modes.cs, server/Game.Modes.cs, server/Fight.Modes.cs, server/Content.Modes.cs, server/Play.SkyRace.cs, server/Play.CloudRun.cs, server/Play.Horde.cs, server/Play.BossRush.cs, server/Play.Snow.cs, server/Play.Pumpkins.cs, server/Rush.cs]
tests: [T47, T48, W82, W83, W84, W85, W86]
---
# Small games

The original had a lot of small games: races, a run through the clouds, snowball fights, hide and seek, cooking, tug-of-war, one group against hordes. The western client still has the search, the board beside the map, the maps and the figures of most of them. What it never had are the rules, those were on the original server. All of these games go the same way, so the server has that way once, and each game only says what is special about it.

[Matches of teams](PvP.md) · [Dungeons](Dungeons.md) · [Programs of skills](Programs.md) · [Client checks](../CLIENT-TESTS.md)

## How a game goes

1. Somebody signs up, alone or as the leader of a group: with `!play WORD`, or in the client's own search for its games. `!play` lists what there is.
2. A game begins when it is full, or when nobody new has come for half a minute and there are enough. A group stays together, and teams fill up evenly.
3. Everybody hears of it a few seconds before, then all go to a copy of the map that belongs to this game alone. A dungeon, a fight or a film comes first: whoever is busy is waited for.
4. A countdown with the sound of the client. Nobody can be hurt during it.
5. The game itself, with the board of the client beside the map: who plays, how many points, how much time is left.
6. The places, a prize, and after a few seconds the way back to where everybody came from. The exit button of the map leads there at any time.

A fault in the rules of one game ends this one game, everybody is brought back, and the rest of the server does not notice. ([Game.Modes.cs](../../server/Game.Modes.cs))

## What is there

| Word | Game | State on 2027-01-02 |
|---|---|---|
| `race` | Flying competition (search 70, three maps) | Rings in their order, whoever is through the last one first has won. The boosts of the course are missing |
| `clouds` | Through the Clouds and the Storm (search 85) | Collect the balls on the way down. What each kind was worth is our own guess |
| `horde` | Demon Elimination (search 31, map 2504), one to five players | Five camps around a bay with 492 sailors, where the original had them. A camp is taken when nine of ten are gone, a portal leads back from it, and with all five taken the group has won. Twenty minutes, our own guess |
| `pumpkins` | Great Golden Pumpkins Banquet (search 215, map 2053), the hide and seek of Halloween, up to ten players | See [below](#the-banquet-of-the-pumpkins). Open all year unless the host closes it |
| `snow`, `snowfield` | Driving Snow (searches 50 and 51), a snowball fight of up to five or ten players | See [below](#the-snowball-fight). The client has all of it, but the western version never opened it: only where the host wants it |
| `rush` | Boss-Rush | Our own, never in the original. Only where the host wants it |

None of them has been seen in the real client yet.

### The snowball fight

Everybody is a snowman and throws at everybody else. What he can do comes from the programs of the client (buff 1201, skills 381 to 384): 120 health, 10 to 15 for a hit, twice as much on the head, 80 for the large one every fifteen seconds, which also hits whoever stands beside it, and new snowballs by himself after the last of 24. Where one begins and the 36 blocks of ice of the small map come from the [tables of the original](Original-Tables.md). A point for everybody one knocks over, back after three seconds at the place farthest from the others, five minutes: those are our own. Whoever is alone finds five snowmen that hold still.

### The banquet of the pumpkins

One side are pumpkin spirits. They see what around them they can become (Q), become it by using it, and fly for a while (E). After half a minute the others come in. They throw a pumpkin that shows whoever hides within two metres of where it lands (Q), and two arrows are the end of a spirit (E, held and let go). All of that are programs of the client, and 80 things and 36 sweets lie where they did. Players wrote down how it went: four minutes, the spirits have won if one of them is left, and points for the time, for sweets and for everybody who is found. How many points that are (1 a second, 10 and 60) and that a sweet is back after twenty seconds are our own. Whoever is alone is a spirit for the first half and a seeker for the second.

### Boss-Rush

Twenty minutes, one boss of the small dungeons after the other, all on extreme, for one to ten players. Each stands alone in a copy of his dungeon, and a victory leads to the next one. The clock only runs while there is something to fight, not on the way. Whoever falls stands again when the fight is over, won or lost. The bosses leave nothing behind.

- `!play rush` takes the order of this week. It is the same on every server, and the best groups of the week stand in `!play rush top`. The week begins on Thursday, like that of the original.
- `!play rush 3 7 12` takes only the bosses one chooses. Such a run does not count for the list. `!play rush list` has their numbers.
- Every boss in the order of the week gives five Hero Tokens, where the [Hero Token Shop](Vendors.md#as-in-the-original) is open: a horse, titles and portraits, never equipment. Bosses of one's own choice give none.
- The record is `rush-record.json` in the data folder. ([Rush.cs](../../server/Rush.cs))

## Settings

Under `modes` in `server.json`, all of them optional. The [window of the game master](GameMaster.md) has a switch for `ownGames` until the server stops. An administrator can always play them, also with his group, to try them out.

| Name | Meaning | If missing |
|---|---|---|
| `enabled` | Small games at all | true |
| `ownGames` | Also those that never were in the western version | false |
| `closed` | Words of games nobody can play | none |
| `waitSeconds` | How long the last one who signed up waits for more | 30 |
| `countdownSeconds` | The countdown before a game | 10 |
| `leaves` | Leaves of Joy for everybody who has done something in a game, and two thirds more for the best of several. Only on a server whose [Leisureland Shop](Vendors.md#as-in-the-original) is open | 15 |
| `prizes` | What the host gives for a game, by its word: a list of `{ "item": 123, "count": 1, "place": 3, "points": 5 }`. Without `place` everybody gets it, with `points` whoever has at least so many. In the Boss-Rush the points are the bosses | none |
| `rush` | `minutes` of fighting, `level` of equipment every boss is made for at least, `harder`: so many levels more with each boss that has fallen, `tokens` for each of them | 20, 0, 0, 5 |

What the original gave for its games came from its server. The texts of the western client name Leaves of Joy as the currency of this side of the game, and a later version gives 10 or 15 of its own currency for a game and 15 or 25 to the winner (`leisure/leisure_activity.tab`). That is where our number comes from. Without the merchant for these leaves a game has no prize of its own.

## A new game

A game is one class in one file, `server/Play.Something.cs`, and one line in `Play.Games()`. Everything above is there already. The smallest one that works, two teams who fight for three minutes:

```csharp
sealed class Skirmish : Play
{
    internal static Modes.Mode? Mode() => Modes.FromClient("skirmish", 50, "Skirmish", () => new Skirmish());

    public override Modes.Board? Board => Modes.Snow;      // the board of the client for this map
    public override int Seconds => 180;
    public override bool Fights => true;                   // the teams can hurt each other
    public override Place Start(Game.Contestant p) => new(Of.Map, p.Team == 0 ? -500 : 500, 0, 0, 0);
    public override void Fell(Game.Contestant p, Game.Contestant? by) { if (by is not null) by.Points++; }
}
```

- `Modes.FromClient` takes the number of players, the maps and the level from the search of the client. Without one in the original: `new Modes.Mode("word", 0, "Title", maps, teams, size, level, ...)`, which only exists with `ownGames`.
- The server calls everything one after another: `Prepare` when all are there, `Begin`, `Tick` ten times a second, `Fell`, `Risen`, `Struck`, `Used`, `Slain`, `Touched`, `Left`, then `End`. Nothing in a game needs a lock.
- `Of` is the game with its players, and has the tools: `Put` a figure of the client somewhere, `Away` with it, a `Foe` to fight (`crowd` if there are hundreds, then each client only has those around its player), `Hint` large letters, `CountDown`, `Move` somebody, `Renew` him, `Give` and `Take` a buff, a `Bar` of skills in place of his own, `MoveOn` to another map, `Show` a value on the board.
- Another body: most games of the client have a buff that makes one into a snowman, a pumpkin or a hunter. `Give` it, and its bar, its health and its second energy come along, with [shots at the cross](Programs.md#shots-at-the-cross) and all. `Wear` is any body one likes, `Plain` his own again, `NeverFalls` for somebody who is only out of the game and not dead, `Raise` for more of that energy, `Glow` for a bright edge around a thing. With the end everybody is himself again.
- A game whose board does not exist can use the tracker of the client for timed trials, with a goal, a counter and a clock that can stand still: `Track`, `Counted`, `Halt`, `TrackOver`.
- Whoever has `Of.Play.Order` as it is gets the places from who was first at the goal (`Done`), then from the points.
- Other skills: the export has those of every bar the client can put in place of somebody's own, and every buff that brings such a bar, with their effects (`rows-games.bin`), so `Bar` and `Give` work for all games. What hangs on no bar belongs into `Play.Programs`, a figure that stands on none of the maps into `Play.Figures`.
- Places on the map: the client has the figures of its games, and with the [tables of the original server](Original-Tables.md) also where they stood. `Modes.LookOf` has their looks.
- A test: put the game into `Modes.MoreForTest` or play one of the real ones, see [SelfTest.Modes.cs](../../server/SelfTest.Modes.cs).

Searches whose maps, board and figures are known and that wait for somebody: Duck Fight (88), Sunshine Circle (23), Dragonboat Race (147), Water Balloon Fight (207), Bird Brawl (187), World of Delicacies (130).

**Duck Fight** is the large one: everybody against everybody on a beach that gets smaller, up to 100 teams of five. Nearly all of it is in the client and runs with what is here now, only the rules are missing:

- Map 2547. The tables of the original have 75 chests there, 53 of level 3, 13 of level 4 and 9 of level 5, and one boss.
- Buff 1922 is the duck before the game with the bar 180, buff 1918 the one in it with the bar 179. Skills 827 to 830 are four water guns (shots at the cross), 843 to 846 change between them, 850 to 853 fill them again, 831 to 833 and 849, 854, 855 are three telescopes, 834 and 835 things to throw, 836 to 838 give air, 839, 856, 857 are three shields and 840, 858, 859 three helmets.
- Buffs 1940 to 1946 say which gun and which telescope somebody has found. 1925 to 1927 and 1933 to 1939 are what one can wear or improve, 1928 hurts whoever is outside, 1929 is somebody who has been knocked over and waits for a friend, 1930 the winner, 1931 somebody who looks on.
- The circles on the map draw themselves (addons/SnowBattleGround, also for map 2018) from the values `SnowBG.SecurityZone.CurrX`, `CurrY`, `CurrZ`, `CurrRadius`, `CurrRefreshTimeSec`, the same with `Next`, and `StageIndex`. `SnowBG.GamePlayPhase` is 0 before, 1 during and 2 after the game, `PlayersCount`, `ValidTeamsCount` and `WinnersCount` are the numbers beside it.

## What the client is told

| Message | What for |
|---|---|
| 490 | Values of the map: the board reads `RD.<record>.players`, the names, the points and `<Game>.GameState`. The end of a game is a time in the clock of the server |
| 714 `ActivityHint`, `ShowHint` | Large letters, and the countdown with its sound |
| 440, 754, 749, 427, 619 | The tracker of timed trials: begin, counter, clock, outcome, away with it |
| `SetTransFormBar` | Programs of the original put a bar of other skills under somebody's own. Kept per player until the game is over |

## Tests

`--selftest spiele` signs up over the connection, plays a game of two teams, a race through all rings, the run through the clouds, all camps of Demon Elimination, a Boss-Rush with a choice of two, a snowball fight and a banquet of the pumpkins shot by shot, and breaks a game on purpose. The last two need `rows-games.bin`, which only an export from an installed client writes. `--selftest bossrush` is long and only runs when asked for: every boss in a run of its own, with his programs, until he is down.
