# CloudriseReborn, fork of Titanciv: instructions for every assistant

Read this file and the [current status](docs/STATUS.md) before every task, also after a context reset. Claude loads both by itself. Then only what the task needs: its page in `docs/03-Systems`, the protocol, the [client tests](docs/CLIENT-TESTS.md) it touches. [How this fork works](docs/01-Project/Fork.md) is for the first time.

Speak German with the owner, short and without technical terms, unless asked otherwise. Write code comments, notes, file names, commits and the changelog in English. Leave localized guides and original identifiers as they are.

The goal is a complete independent server for Swords of Legends Online 2.1.19.42851, the western version that closed on 2023-06-30, as it was in the original. AGPL-3.0. Everything committed is public. Only the owner changes the visibility of the repository.

## This fork

- It is built side by side with [upstream](https://github.com/RunZoR/CloudriseReborn), on whose work it rests. Many people work on everything at once, and joining both all the time only brought conflicts. So each version has its own `main`, and single parts travel between them.
- If both have built the same thing, each keeps its own and learns from the other. Do not redo finished work only to make both look alike.
- Every feature is a [module](docs/02-Architecture/Modules.md): files named after it, few lines elsewhere, one commit. So either side can take a single one: `node tools/modules/modules.mjs`.
- Several people work here, each with an assistant. Run `git fetch` and `git branch -r` first, a branch says that somebody is on it. Push your own at once, still empty.
- Look for new [findings](docs/10-Findings/README.md) before you build. What you learn from another version, a video or a guide goes there first, in own words.
- Stay friendly towards upstream and its people in everything public: notes, commits, changelog. Write to them, a comment or a pull request, only with a yes of the owner.

## Before editing

- Run `git status --short --branch`. Stop and ask about changes that are not yours. Never overwrite or discard them. Move a clean `main` forward with `git merge --ff-only origin/main`.
- Before building something of the game, look at public sources and at the data of the client. Note links and what stays a guess. What the original never had is a tool of the game master or a switch that is off.
- One worker per folder. Several tasks at once need a branch and a worktree each, see the [workflow](docs/01-Project/Workflow.md). Only one session uses the game.
- Never change the folder of the game without asking and a backup. Never bypass a protection of a client, encrypted files stay closed. Announce a restart of the server before anybody is disconnected. Stop only processes you started.
- Never delete data/. Back up before changes to the storage, keep the reading of old saves (Place.From, Quests.State.From, OldSaves), append to the end of Database.Steps only. No world data in players.db. Use IStorage for players and SafeFile for new files of the server.
- Content comes from the installed tables through server/Content.cs. Raise Version when the export changes. Nothing of a client goes into Git: no files, texts, pictures. Nor paths of a computer, private logs, credentials, data/, analyse/skripte/ or analyse/arbeitsdaten/.
- The default is 127.0.0.1 without passwords. A LAN needs -Lan, private addresses and passwords. The internet needs -Internet, passwords and TLS for the traffic of the game. No switches to turn that off, and a configuration alone never opens anything. Never change ports or firewall rules on the owner's PC.
- The server checks values, ownership and distance (CanTalk). Use Allowed for uncertain rules that might hit an honest client. Administrators may go on with a line "Rule:" in the log.

## Finish every change

1. Run `dotnet build server -c Release` and `dotnet run -c Release --project server -- --selftest`. New messages get steps in it. Never commit failing tests. Some parts need the installed game, see [testing](docs/06-Testing/Strategy.md).
2. Only what somebody saw in the real game counts as seen. Everything else is "self-test only". Correct the pages, tests and guesses the change touches, and [status](docs/STATUS.md) where it is no longer right. Say in your answer what still fails.
3. Put an entry on top of `CHANGELOG.md` in the same commit, under the date in Berlin (## YYYY-MM-DD, newest first). One English line for players, starting with `- New:`, `- Improved:` or `- Fixed:`, then a short bold title and one simple sentence. Details go below, indented: cases, files, export, database step, how far it was tested. Never reword older entries.
4. Run `pwsh -File tools/docs/sync-docs.ps1`, then `pwsh -File tools/docs/check-docs.ps1` (or `node tools/docs/docs.mjs sync` and `check`). Look at what is staged. One commit for each finished change, a short English subject, then push. `main` only moves forward.
