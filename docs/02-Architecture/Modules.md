# Modules

[Architecture](Overview.md) · [How this fork works](../01-Project/Fork.md) · [Programs](../03-Systems/Programs.md)

Every feature is a module: files named after it and only a few lines elsewhere. So a single one can go from one version of this project to another without joining the rest.

| File | Holds |
|---|---|
| `Shouts.cs` | The rules: what is allowed, what counts, how it is saved. No network. |
| `Game.Shouts.cs` | The messages of the client and what a player sees of it |
| `Fight.Shouts.cs` | What it does in a fight |
| `Content.Shouts.cs` | What it reads from the installed game |
| `SelfTest.Shouts.cs` | Its checks |

Not every module needs all five. A few consist of files with different names, `tools/modules/groups.json` puts those together.

## Look and take

Works in both directions and with any version Git has fetched. Node 22 is enough. Nothing is committed, and files with changes of your own are never overwritten.

```powershell
git remote add other https://github.com/Titanciv/CloudriseReborn.git   # once. From here it is upstream, see "How this fork works"
git fetch other
git checkout other/main -- tools/modules                # only if your version has not got the tool yet

node tools/modules/modules.mjs compare other/main       # what only they have, what only you have, and what each needs
node tools/modules/modules.mjs show Cards other/main    # files, needs, callers, notes, commits of one module
node tools/modules/modules.mjs take Cards other/main    # copies its files and lists the lines to add elsewhere
node tools/modules/modules.mjs pick 1a2b3c4             # brings one commit of theirs, for a repair that is no module
```

`take` copies only the files of the module. What other files need for it, whole functions and single lines, it prints with the place where they belong. Put them in by hand or let the assistant do it, because the same place often looks different in the other version. Then the compiler and the self-test tell what is missing.

`pick` leaves out what each version says about itself (status, boards, instructions, front page) and puts the entry of the commit on top of your changelog. What both have changed it names, and you solve that by hand.

Tried on 31 December 2026 with the card of a player (`Cards`): taken from here into upstream at b76931c it was one new file and six places in three others, and all its checks passed there.

Look at `needs` first. A module without it can be taken alone. One that needs `Programs` or `Bosses` rests on the way this fork runs skills and fights, see below.

## Write a module

- One commit brings it, with its checks and its page in `docs/03-Systems`.
- Other files only call it: a line in the list of messages, one when somebody enters the world, one in the export.
- Settings of the host get a section of their own in `server.json`. What a player chooses goes to the settings of the character (`IStorage.PreferenceKey`), so it needs no table.
- A new table goes to the end of `Database.Steps`. The numbers of both versions part from 26 on, so a `players.db` belongs to the version that wrote it.
- New content raises `Content.Version`. Each version makes its files in `data/content` from the game itself, so they are never copied from one to the other.
- Whatever came from the other version is named in the changelog, with its commit.

## Where both versions differ underneath

Good to know before a module that touches fights changes sides.

| Topic | Here |
|---|---|
| Skills of players and enemies | The programs of the client run for both (`skillPrograms` and `enemies.programs` in `server.json`, on by default). `Library.cs` opens them, `Fight.Stage.cs`, `Fight.Acts.cs`, `Fight.Figures.cs` and `Fight.Scripted.cs` run them. The tables are the way without them. Upstream runs the programs of a few bosses only. |
| Boss files | All fields of both versions work. With the program of a skill `zones`, `cover`, `mark` and `rush` leave the work to it. `by` means the skill that calls the helpers beside `spawn`, and the helper who uses it beside `skill`. What upstream calls `rises` is `breaks` here. |
| Bosses of 1012, 1040, 1041, 1042 and 1049 | Two files each. Ours run the programs and count by default, those of upstream are in `bosses/plain` and count when `enemies.programs` is off. `PlanOf` in `Fight.Choreography.cs` chooses. |
| Animals of the Summoners, movement of others | `SeenWith` tells what is said about a thing to those who see its master, `DummyAct.Casts` announces its skills. Whether somebody stands on the ground comes from the layers of height the client names (`Floor.Holds`). |
| Phantoms, puppets, interrupts, reach of skills | Solved in both, each its own way. The checks of upstream for them pass here (`SelfTest.Classes.cs` and part `zauber`). |
| Portraits | For each character, with its settings (`Honors.cs`). Upstream keeps them for the account, its table `account_portraits` stays empty here. |
| Places of a quest without a travel point | `Secluded.cs` and `Game.Secluded.cs`, for all quests. They ask with the window of the client, lead back out and know where a fallen player gets up. |
| Merchants | Grocers sell food only. `gear.sellSupplies` brings back the gems, stones and crystals. |
| Loot | The rules of upstream. `dungeons.lootLimits` switches the limits per day and week off. |
| Downloads | `$source` in `get-server.ps1` is empty, so that no download of upstream replaces this server. |

Checks and client tests of this fork begin at 51 (K51, D51, W51), so numbers of upstream never meet them.
