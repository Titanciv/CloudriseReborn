# Findings

[How this fork works](../01-Project/Fork.md) · [Template](../99-Templates/Finding.md) · [Research](../07-Research/Research.md)

What somebody learned about the game outside of this repository: in the files of another version, in a video, in a guide, or by having been there. One file for each topic, written so that somebody who never sees the source can build it.

## Rules

1. **Own words.** Facts only: numbers, IDs, order, times, conditions, names of messages. No files, no copied code, no texts or pictures of the game, not even for comparison.
2. **What is encrypted or protected stays closed.** No way around a protection, no keys. What can only be read that way is not a finding.
3. **Leave the running servers alone.** The Chinese version is alive and belongs to its maker. Playing and watching is fine. Changed clients, recorded traffic and experiments with its servers are not.
4. **Name the version and the place.** Which client, which file or table, which minute of the video. We look at the same place in 2.1.19.42851, because numbers and skills have changed since.
5. **Say how sure it is:** read, seen, remembered or guessed.

## How to hand one in

Copy the [template](../99-Templates/Finding.md) to `docs/10-Findings/YYYY-MM-DD-topic.md` and fill it in. Commit it on a branch `findings/topic`, push, done. A commit with findings alone needs no line in the changelog or the status. Whoever has no access to this repository sends the text to the owner.

`status` in the head of the file says what became of it:

| Status | Means |
|---|---|
| new | Nobody has looked at it yet |
| same | 2.1.19.42851 says the same, can be built |
| different | 2.1.19.42851 says something else, the file tells what counts here |
| built | It is in the server, with the commit |
| question | Something is unclear, the question stands at the end of the file |

`git grep -l "^status: new" docs/10-Findings` shows what waits. Whoever builds looks there first.

## What helps most

Only the original server knew these. The client of 2.1.19 does not tell them, so much of it is a guess here today.

1. **Raids.** Order and times of the parts of 1007, 1008, 1016, 1017, 1026, 1029, 1033, 1034, 1048, 1050, 1056 and 1057, and what starts a part: health, time or somebody's death. Each guess has a `note` in `bosses/*.json`.
2. **Loot.** What each boss and chest gave on each difficulty, how many pieces, how often a week. Where plain stones for strengthening, gems and crystals came from.
3. **Enemies between the bosses**, above all in raids: where they stood, which ones walked and where, who called whom.
4. **Ways inside dungeons.** Portals between the parts, and where the entrance of Flight from the Heart Demon II (1064) stood.
5. **Merchants.** Prices, currencies and the reputation they asked for. Two goods are unknown: those of the merchant a Spearmaster calls (skill 1014014, NPC 8493).
6. **Every day and every week.** Which activities came on which day, how many counted, what they gave.
7. **How a class felt.** What is slower, weaker or missing compared with the original.

Worth a look in the files of a newer version:

1. **What has changed since 2.1.19.** Patch notes are public. A skill or boss nobody has touched since can be compared number by number, everything else only by its idea.
2. **What our client only mentions.** Messages the server sends and what the client does with them. [What nobody answers yet](../03-Systems/Windows.md#what-nobody-answers-yet) lists those we do not understand.
3. **Fights.** Effects that hold the course of a boss fight, see [where it is](../03-Systems/Bosses.md#where-the-course-of-a-fight-is). For 1007, 1008 and 1009 they told more than any guide.
4. **Places.** Paths of enemies, portals and areas that are readable there and missing here.
