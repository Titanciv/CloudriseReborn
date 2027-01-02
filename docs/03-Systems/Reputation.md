---
id: SYS-REPUTATION
type: system
implementation: partial
reviewed_at: 2027-01-02
source_digest: 45e7e35476ef05980b30bfa012d77d9ffb608a9250c22a7dcffb0dfb3a76a2e1
review_interval_days: 30
sources: [server/Reputations.cs, server/Game.Reputation.cs, server/Content.Reputations.cs, server/SelfTest.Reputations.cs]
tests: [W15, W14, K20]
---
# Reputation

What the factions think of a character. Points are kept per character, the client reckons level and bar itself and also writes each gain into the chat.

34 factions are listed. A character sees only the one of the own class among the class factions, and five locked ones (guild, camps and similar) only once there are points with them, both estimates. Everybody starts at 0 of 600 points towards the first level. The client's tables count levels three higher than the window shows.

| Source | Points | Origin |
|---|---|---|
| 14 chapters of the main story | 80 to 150 | Client table `quest_chapter` |
| Biographies, first time only | as their window says | Client table `biography` |
| Bosses with a bounty, for faction 44 | 15 to 25, times the own share in the fight | Client table `chiyujinling_bosses` |
| Tasks of the guild, for faction 50 | 5 to 20, after a defeat in the arena 1 | Client table `guild_quest` |
| Quests, with the [tables of the original](Quests.md#as-in-the-original) | 5 to 200, mostly 10 or 20 | `quest_reward`, 1392 quests |
| A whole dungeon, with these tables | 100, the raids with one boss 200 on hard and extreme | `pubquest_reward`: for the faction of the place, once until the rewards reset. Its bosses no longer count for that one then. The money of the run comes with it, 900 to 9500 |
| Bosses of dungeons and raids | 20 normal, 30 hard, 40 heroic, 10 more in raids | **Estimate**, after the bounties and the lantern hunt |

Which dungeon counts for which factions, and from which level on it no longer does, comes from the texts of the client about each faction (`repute_source`). Story runs give nothing, practice runs only where a text names them, with 10 points and the same extra in raids. Each boss counts once per difficulty until its rewards reset, which is our own rule. Whether 梦与时空版本团队秘境 means the three raids of the war planes is our reading.

Chapters and biographies that were finished before export 105 are paid on the next entry. The server remembers what it has paid in `character_reputation_rewards`, points are in `character_reputations` (database step 21).

Recipes that ask for a reputation can be learned with enough of it. Among those in use these are three, for red, green and blue gems of level 5: the first level with faction 26.

`!reputation` lists the own points, `!reputation FACTION POINTS (player)` changes them for testing.

## Open

- Shop 539 of the last class. The other shops are built, see [Vendors](Vendors.md#merchants-of-the-factions)
- Biographies ask for reputation only with factions that dungeon bosses give. Factions 30, 47 and 49 lack such a source and stay waived: [BIO-001](../05-Development/Tasks/BIO-001.md)
- Lantern hunt (10 to 60 points for faction 30) and catches of [fishing](Fishing.md) beyond what their sale gives need their own systems first. Finds from [treasure maps](Treasure-Maps.md) give reputation when sold

Public sources: [声望](https://wiki.biligame.com/gjqtwiki/声望) describes quests and daily activities as sources and shops that open with the level, without numbers. Sharing between the characters of an account came with version 4.2, so it is left out here. No English guide with numbers was found.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Progress.md#reputation) · [Task](../05-Development/Tasks/REP-001.md)
