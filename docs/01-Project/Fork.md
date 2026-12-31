# How this fork works

[Status](../STATUS.md) · [Modules](../02-Architecture/Modules.md) · [Findings](../10-Findings/README.md) · [Workflow](Workflow.md)

[Titanciv/CloudriseReborn](https://github.com/Titanciv/CloudriseReborn) rests on [RunZoR/CloudriseReborn](https://github.com/RunZoR/CloudriseReborn), called upstream here, and would not exist without it. Since 31 December 2026 both are built side by side. The reason is simple: many people and assistants work on everything at the same time, the same things were built twice, and every join brought conflicts. Now each version has its own `main`, always its newest state, and single parts travel between them.

## What counts

1. Each version keeps what it has. If both have built the same thing, nobody has to give theirs up, and good ideas are welcome in both directions.
2. What is new or repaired over there and missing here is taken one piece at a time. Finished work is not redone only to make both look alike.
3. The goal is the game as it was in the western version 2.1.19.42851. What the original never had is a tool of the game master or a switch that is off.
4. Every feature is a [module](../02-Architecture/Modules.md), so that either side can take a single one from the other.

## First steps

```powershell
git clone https://github.com/Titanciv/CloudriseReborn.git
cd CloudriseReborn
git remote add upstream https://github.com/RunZoR/CloudriseReborn.git
```

Start the assistant in this folder. It reads `AGENTS.md` and the [status](../STATUS.md) by itself. How to build and start the server is in [setup](../SETUP.md#from-source). That needs the .NET 10 SDK and the game itself, in version 2.1.19.42851. The tool for modules and the check of the documentation need Node.js 22.

## Who does what

| Part | Does | Leaves behind |
|---|---|---|
| Looking | Reads another client, plays, watches videos, asks people who were there | [Findings](../10-Findings/README.md), one file for each topic |
| Building | Compares a finding with 2.1.19.42851, builds it, tests it | A commit with its checks, and `built` in the finding |
| Playing | The owner and his friends try it in the real game | A line in the [client tests](../CLIENT-TESTS.md) |

One person can do several of these. Whoever only looks needs no .NET and no server.

## Several people at once

- **A branch says who is on what.** `git fetch` and `git branch -r` before you begin. Then make yours from the newest `main` and push it at once, still empty: `work/<topic>` to build, `findings/<topic>` to write something down. If there is one for your topic already, ask its owner or take another topic.
- One finished thing is one commit. When the self-test and the check of the documentation pass, join the newest `main` into your branch, test again, move `main` forward and delete the branch.
- `main` only moves forward. No force push, no rewritten commits.

## How conflicts stay away

- Every feature has its own files, also for its checks. The large files that belong to everybody (`Game.cs`, `Content.cs`, `Items.cs`, `World.cs`) get single lines.
- A finding is a file of its own, so nobody waits for anybody.
- `CHANGELOG.md`: Git keeps the entries of both by itself (`.gitattributes`). Look at the top once after a join.
- Dashboard and boards are written by `sync-docs.ps1`. In a conflict take either side and run it.
- `Content.Version`: the higher number plus one. `Database.Steps`: what is on `main` first, yours after it.
- Join `main` into your branch often. Small conflicts early are easier than a large one at the end.

## Upstream

**Looked at until e6bd7b1 (2026-12-31).** Change this line whenever you have looked further.

```powershell
git fetch upstream
git log --no-merges --oneline e6bd7b1..upstream/main
node tools/modules/modules.mjs compare upstream/main
node tools/modules/modules.mjs take NAME upstream/main    # a whole function
node tools/modules/modules.mjs pick COMMIT                # a single repair
```

Read each new commit and decide. Missing here, or a repair: take it alone, as a module or as a single commit. Our status, boards and instructions stay as they are, `pick` sees to that, and our `Content.Version` goes up by one if the export changes. Something both have built: leave it, but look whether theirs knows something ours does not. Name the commit of upstream in the changelog. A `git merge upstream/main` would bring everything at once with all conflicts, so it is not used.

Not taken so far, because both had built it at the same time and this version keeps its own:

| Upstream | Here |
|---|---|
| `Portraits.cs`, kept for the account | `Honors.cs`, for each character |
| `Game.StoryWays.cs` | `Secluded.cs`, for all quests |
| `Fight.BossPrograms.cs`, `Fight.Projectiles.cs` | The [programs](../03-Systems/Programs.md) of the client, for everybody |
| Boss files without programs, up to 804b82d | `bosses/plain`, for a server with `enemies.programs` off |
| The four bosses of 1022 (c52529a) | Our files for them, with recorded times and the programs of the client |

In the other direction everybody is welcome to take whatever is useful, the licence is the same. [Pull request 7](https://github.com/RunZoR/CloudriseReborn/pull/7) stays open with the state of 31 December (branch `classes-and-dungeons`), without what belongs to this fork alone. Everything newer can be taken from `main`, module by module. Nobody writes there without a yes of the owner.

## What never goes in

Files, code, texts and pictures of any client. Keys or tools for protected files. Logs with names, addresses, passwords, `data/`. The licence is AGPL-3.0, everything here is public.
