---
id: SYS-COLLECTIONS
type: system
implementation: partial
reviewed_at: 2027-01-01
source_digest: 460cb3823955f06d8defc2480f29b926c871d6d2d64eef39f3c2dbaf83a789ca
review_interval_days: 30
sources: [server/Collectibles.cs, server/Game.Collectibles.cs, server/Content.Collectibles.cs, server/Content.Hidden.cs]
tests: [W72, W75, T22]
---
# Collections

The window for collections (藏品) lists curios, toys, books and a few tools. The server records what a character has, saves it and sends it to that window. [Biographies](Quests.md#biographies) ask for some of them. Self-test only, [W72](../CLIENT-TESTS.md) is open. Messages are in the [mounts protocol](../04-Protocol/Mounts.md#collections).

## What there is

The client table `collection` has 2701 rows. The export takes the 1227 the window shows, below version 3000, of the kinds 1 curios, 2 toys, 3 books and 7 tools, and the brush 2001 of kind 4. The flag `share` of the client decides whether one belongs to the character or to all characters of the account (304 of them). Later versions of the game shared more. Mounts, gestures, elixirs, the compass 1508, the seal 1035 and the lantern 1038 keep their own systems.

About 460 have a source here so far:

- Items with `Effect_collection`. Quests give 100 collections, merchants sell 6 and enemies drop 4. A second item of a collection one has is refused and not used up. Merchants do not sell it either.
- Items that raise a collection by a level or give it experience. Some collections grow by themselves, others wait for the button of the window.
- 385 [lie hidden](#hidden-in-the-world) in the world, among them the twelve the biographies ask for.
- The mirror 95 comes with the quest of the class that carries its name, the token 1348 with quest 3629, the brush 2001 with the client's level 73 (shown as 37).
- The [pearl](Companions.md#the-pearl) 1796 comes with the quest about companions and is the only one of these with a lasting effect here.

## Hidden in the world

The client has a table of everything hidden (`treasure`, 639 rows): the figure, what it gives (a collection, silver, coins of the treasure hunters, one item), how long it takes, and whether the map shows it from the start. Where each lies was only on the original server. Players wrote it down, `server/Content.Hidden.cs` holds these places for 385 of them on 25 maps.

- Only whoever has not found a thing sees it, from 100 metres on. Beyond 120 it is gone again, because the compass of the client points at everything it knows of.
- The compass (1508) is on by itself where something is left to find. The client shows the way at the top of the screen and plays its sound close by. Whoever switches the compass off keeps it off, also after the next login.
- A click within 3.5 m takes the thing after five seconds. Several of a kind feed one collection: the first gives it, each of the others one point of experience for the next level (the glass dancer 322, the salted fish 333 and five more).
- The map counts them and marks what is found with an open chest. With `collections.onMap` in server.json it shows the others as well.
- What was found is kept with the settings of the character. Whoever already has a collection does not find it again.

- F and a right click take it. The right click needs property 52 on the figure. The line in the chat is a link to the collection, so that a letter or book can be read at once.

The heights come from the client's own map of heights: on the ground, on the table or cupboard, one or two floors up, or on top of the roof, as the note of the place says. Without that map the thing lies on the closest ground one can walk to.

## Which ones biographies ask for

36 biographies ask for one to three of 20 collections (`LimitCollection`): 27, 95, 134, 142, 143, 144, 292, 355, 503, 505, 726, 728, 1000, 1023, 1035, 1038, 1248, 1348, 1508 and 2001. Everybody has the compass and the seal here, so these conditions are always met. A biography of the day asks for none, as in the client's script. What runs or was finished stays open. The self-test checks that every class can get every collection its biographies need.

## Characters from before

On arrival a character gets what its finished quests would have given, if the item is no longer in its bag, bank or waiting. Whoever still has the item uses it. The mirror, the token, the brush and the pearl come the same way. Collections from merchants, drops and hidden places were never recorded and have to be found. A biography that was open but not started can therefore be locked now.

## Estimates

- The hidden places come from a list of 2020 with whole metres (gbyhn.com.tw). For the twelve that a Chinese wiki names as well, both agree to two metres. Nobody has compared them in the client yet. In the installed game 337 lie right at their place. Maps 10, 13 and 99 have no readable heights, so the 47 there lie where an enemy or a traveller stands, mostly within 100 m and up to 270. One on map 10 is left out. Where floors lie above each other (69 places) the one is taken on which somebody stands within 60 m, otherwise the closest on the map.
- Everybody has the compass from the start. In the original a chain of quests gave it (2646 to 1420), and its text describes the sign at the top of the screen and the sound.
- The reach is taken from the treasure maps, the 100 metres from how far one sees players.
- Three classes (6, 7 and 9) have no quest for the mirror and own it from the start.
- That the token 1348 comes with the last step of its chain of quests.
- Reason 7 in message 277 opens a new book, read from the client's script.
- Prices are those of the client or the usual ones of a shop for coins.

## Not built

- What using a collection does, beyond opening books, which the client does itself, and the pearl, which works by itself. The server says that it has no effect yet.
- Values a collection adds. Only six of the shown ones have any.
- The places of about 90 more hidden things, and sources of about 770 collections: events, achievements, fishing, the store.
- The experience for the star map that some hidden things gave (`reward_pargonexp`), because the star map has no experience here.
- What six of them do besides, by a program of the original server (`scripts` of the table).
- Music, cards and the other kinds of the table.

Administrators: `!collection ID (player)` gives one. `!collection find` leads to the closest hidden thing one lacks, with a number to that of a collection. `!collection map` shows all of a map on the map.

Public sources, read on 2026-12-31: [藏品](https://wiki.biligame.com/gjqtwiki/藏品) (kinds and sources, of a later version) and the page of each collection such as [142](https://wiki.biligame.com/gjqtwiki/藏品:142) with map and coordinates. They agree with the hints in the client's table `biography`. English sources did not explain collections. For 1035, 1038 and 1508 the wiki has nothing.

Read on 2027-01-01: a [list of the hidden things](https://www.gbyhn.com.tw/) with places (only the numbers were used), and a western [guide](https://gamesfuze.com/?p=1888) that counts 362 of them and names the quest for the compass.
