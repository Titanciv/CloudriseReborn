# How this fork works

[Status](../STATUS.md) · [Modules](../02-Architecture/Modules.md) · [Findings](../10-Findings/README.md) · [Workflow](Workflow.md)

[Titanciv/CloudriseReborn](https://github.com/Titanciv/CloudriseReborn) is a version of its own. It began as a copy of [RunZoR/CloudriseReborn](https://github.com/RunZoR/CloudriseReborn), called upstream here, and goes its own way since 31 December 2026. `main` is always the newest state.

## What counts

1. What was built here stays. From upstream comes what is missing here or repairs something, nothing else.
2. Nobody rebuilds, renames or moves our work to look like upstream. If both have built the same thing, ours stays, and a better idea of the other one goes into it.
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
- Conflicts in `CHANGELOG.md` and the client tests: keep both sides. The dashboard and the boards are written by `sync-docs.ps1`.

## Upstream

**Looked at until e6bd7b1 (2026-12-31).** Change this line whenever you have looked further.

```powershell
git fetch upstream
git log --no-merges --oneline e6bd7b1..upstream/main
node tools/modules/modules.mjs compare upstream/main
node tools/modules/modules.mjs take NAME upstream/main    # a whole function
node tools/modules/modules.mjs pick COMMIT                # a single repair
```

Read each new commit and decide. Missing here and good, or a repair: take it alone, as a module or as a single commit. Our status, boards and instructions stay as they are, `pick` sees to that, and our `Content.Version` goes up by one if the export changes. Something we have built ourselves: leave it. Name the commit of upstream in the changelog. A `git merge upstream/main` would bring everything, so it is not used.

Left out so far, because this fork has its own:

| Upstream | Here |
|---|---|
| `Portraits.cs`, kept for the account | `Honors.cs`, for each character |
| `Game.StoryWays.cs` | `Secluded.cs`, for all quests |
| `Fight.BossPrograms.cs`, `Fight.Projectiles.cs` | The [programs](../03-Systems/Programs.md) of the client, for everybody |
| Boss files without programs, up to 804b82d | `bosses/plain`, for a server with `enemies.programs` off |
| The four bosses of 1022 (c52529a) | Our files for them, with recorded times and the programs of the client |

In the other direction upstream may take whatever it likes, the licence is the same. [Pull request 7](https://github.com/RunZoR/CloudriseReborn/pull/7) stays open with the state of 31 December (branch `classes-and-dungeons`), without what belongs to this fork alone. Everything newer can be taken from `main`, module by module. Nobody writes there without a yes of the owner.

## What never goes in

Files, code, texts and pictures of any client. Keys or tools for protected files. Logs with names, addresses, passwords, `data/`. The licence is AGPL-3.0, everything here is public.
