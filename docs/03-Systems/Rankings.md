---
id: SYS-RANKINGS
type: system
implementation: implemented
reviewed_at: 2027-01-02
source_digest: 8564b7dca65123807411ef297caabe01319e00ccd13b99b8bf07becd5984d688
review_interval_days: 30
sources: [server/Rankings.cs, server/Game.Rankings.cs, server/Guilds.Ranking.cs]
tests: [T32]
---
# Rankings

The window of the client (`addons/RankList`, Ctrl+T by default) has no lists of its own. Names, columns and lines come from the server, the client only knows numbers and a sentence of explanation for each.

| Group | Lists |
|---|---|
| Players | Level, by experience if it is the same |
| Alliance | Activity of this week and of the last one, level |
| Dungeons | The twelve small ones, the hardest difficulty first, then the fastest |
| Raids | The fastest group at every difficulty, and who finished it first on this server |
| Small games | [Boss Rush](Modes.md) of the week |

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Windows.md#rankings)

- **Like the original:** level (101), activity of the alliances (202) and the dungeons (307 to 318) have the numbers and the order its explanations tell. The raids, the last week, the level of an alliance and the Boss Rush are ours. They have numbers without an explanation, so that none is wrong.
- **The clock of a run** begins when the first enemy falls and ends with what completes the dungeon: 100 percent in a small one, the last boss in a raid. Everybody inside hears the time and the place. A group stands in a list once, with its best time.
- **What does not count:** the story difficulty, which one plays alone, the optional maps of version 3, and every run in which an administrator used a command or a button that helps. Commands given before entering do not matter.
- **The week of the alliances** begins on Thursday at six. What they did in the old one is written down when somebody looks at the alliance for the first time in the new one, at the latest when the list is opened.
- Runs, the first ones and the weeks are in `data/rankings.json`: 50 groups for each difficulty, 60 weeks. Everything else is read from the database, at most every five seconds.

The client has more numbers: money, achievements, arena, friendship with the people of the story, the small games of the sects, fishing, and a *Trial of Memory* (试炼记忆, our translation) of the twelve dungeons with levels and times (319 to 330), which the western version never had.
