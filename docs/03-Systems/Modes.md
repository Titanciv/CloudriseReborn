---
id: SYS-MODES
type: system
implementation: partial
reviewed_at: 2027-01-02
source_digest: 5f856f975cedab01f466a734731e76b3b06621015d73888eeffc799759f771b9
review_interval_days: 30
sources: [server/Modes.cs, server/Game.Modes.cs, server/Fight.Modes.cs, server/Content.Modes.cs, server/Play.SkyRace.cs, server/Play.CloudRun.cs, server/Play.Horde.cs, server/Play.BossRush.cs, server/Rush.cs]
tests: [T47, T48, W82, W83, W84]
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
| `rush` | Boss-Rush | Our own, never in the original. Only where the host wants it |

None of them has been seen in the real client yet.

### Boss-Rush

Twenty minutes, one boss of the small dungeons after the other, all on extreme, for one to ten players. Each stands alone in a copy of his dungeon, and a victory leads to the next one. The clock only runs while there is something to fight, not on the way. Whoever falls stands again when the fight is over, won or lost. The bosses leave nothing behind.

- `!play rush` takes the order of this week. It is the same on every server, and the best groups of the week stand in `!play rush top`. The week begins on Thursday, like that of the original.
- `!play rush 3 7 12` takes only the bosses one chooses. Such a run does not count for the list. `!play rush list` has their numbers.
- The record is `rush-record.json` in the data folder. ([Rush.cs](../../server/Rush.cs))

## Settings

Under `modes` in `server.json`, all of them optional. The [window of the game master](GameMaster.md) has a switch for `ownGames` until the server stops. An administrator can always play them, also with his group, to try them out.

| Name | Meaning | If missing |
|---|---|---|
| `enabled` | Small games at all | true |
| `ownGames` | Also those that never were in the original | false |
| `closed` | Words of games nobody can play | none |
| `waitSeconds` | How long the last one who signed up waits for more | 30 |
| `countdownSeconds` | The countdown before a game | 10 |
| `prizes` | What the host gives for a game, by its word: a list of `{ "item": 123, "count": 1, "place": 3, "points": 5 }`. Without `place` everybody gets it, with `points` whoever has at least so many. In the Boss-Rush the points are the bosses | none |
| `rush` | `minutes` of fighting, `level` of equipment every boss is made for at least, `harder`: so many levels more with each boss that has fallen | 20, 0, 0 |

What the original gave for its games came from its server and is not in the client. Until somebody finds it out a game has no prize of its own.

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
- The server calls everything one after another: `Prepare` when all are there, `Begin`, `Tick` ten times a second, `Fell`, `Slain`, `Touched`, `Left`, then `End`. Nothing in a game needs a lock.
- `Of` is the game with its players, and has the tools: `Put` a figure of the client somewhere, `Away` with it, a `Foe` to fight (`crowd` if there are hundreds, then each client only has those around its player), `Hint` large letters, `CountDown`, `Move` somebody, `Renew` him, `Give` and `Take` a buff, a `Bar` of skills in place of his own, `MoveOn` to another map, `Show` a value on the board.
- A game whose board does not exist can use the tracker of the client for timed trials, with a goal, a counter and a clock that can stand still: `Track`, `Counted`, `Halt`, `TrackOver`.
- Whoever has `Of.Play.Order` as it is gets the places from who was first at the goal (`Done`), then from the points.
- Other skills: the export has those of every bar the client can put in place of somebody's own, with their effects and buffs (`rows-games.bin`), so `Bar` works for all games. What hangs on no bar belongs into `Play.Programs`.
- Places on the map: the client has the figures of its games, and with the [tables of the original server](Original-Tables.md) also where they stood. `Modes.LookOf` has their looks.
- A test: put the game into `Modes.MoreForTest` or play one of the real ones, see [SelfTest.Modes.cs](../../server/SelfTest.Modes.cs).

Searches whose maps, board and figures are known and that wait for somebody: Driving Snow (50), Duck Fight (88), Great Golden Pumpkins Banquet (215), Sunshine Circle (23), Dragonboat Race (147), Water Balloon Fight (207), Bird Brawl (187), World of Delicacies (130).

## What the client is told

| Message | What for |
|---|---|
| 490 | Values of the map: the board reads `RD.<record>.players`, the names, the points and `<Game>.GameState`. The end of a game is a time in the clock of the server |
| 714 `ActivityHint`, `ShowHint` | Large letters, and the countdown with its sound |
| 440, 754, 749, 427, 619 | The tracker of timed trials: begin, counter, clock, outcome, away with it |
| `SetTransFormBar` | Programs of the original put a bar of other skills under somebody's own. Kept per player until the game is over |

## Tests

`--selftest spiele` signs up over the connection, plays a game of two teams, a race through all rings, the run through the clouds, all camps of Demon Elimination and a Boss-Rush with a choice of two, and breaks a game on purpose. `--selftest bossrush` is long and only runs when asked for: every boss in a run of its own, with his programs, until he is down.
