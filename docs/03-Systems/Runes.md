---
id: SYS-RUNES
type: system
implementation: implemented
reviewed_at: 2027-01-02
source_digest: c2412190ce72d2514bfd0d4d3927ec55054db607834d5efc931eaa90fce1d491
review_interval_days: 30
sources: [server/Runes.cs, server/Game.Runes.cs, server/SelfTest.Runes.cs]
tests: [K94]
---
# Runes

Runes (蕴灵, "Soulforce" in the English client) go into the large socket of [jewellery](Equipment.md#sockets-wear-and-stones), on the page "Advanced Socket" of the same window. Built on 2027-01-01 (EQP-006) from the tables and programs of the client. A [video of 2021](../CLIENT-TESTS.md) from the Western service shows the window, the price of the first level and where the material came from, and all three agree with the tables. Not seen in the client yet.

## How they work

- A rune is a curio of the collection (sub kind 101) with a level from 1 to 16. It is not used up: the same rune can go into several pieces, and only the highest one of a kind counts.
- Using an item of level N gives the rune at level N. Whoever has it at that level or a higher one gets ten experience for each level of the item instead. Level 2 takes 10, level 10 takes 450, level 16 takes 1870.
- Putting one in costs money and a Dragon Accessory (67109968), 300 silver at level 1 and 1200 at level 10. The piece keeps the level the rune has at that moment. What was in the socket is gone.
- 866 pieces of the client have such a socket, from item level 30 on. Nothing comes back when a piece is taken apart.

What a rune does is a passive that looks at one property (`prop_passive`, properties 502 to 542 and 2016, 2017). For most of them each level has four bits of its own in that number, and the helper `GetMaxPropValue` of the client counts the highest one: level 5 is 16 to the power of 4. The two against demons have the plain level. Many lose nine tenths of their effect at a certain level of the character, some at level 73 already, others far beyond what this version reaches. That is in the programs and in the hints of the client.

## Where they come from

- **Soulforce Chest** (16787092) at the merchant of the Qin League (NPC 2072, shop 11), as the client lists it. It lets the player choose one of eight. 300 tokens, our own price.
- **Soulforce Chest: Sage** (16789315) from twelve world bosses and quest 3502, with eight others.
- **Dragon Accessory** at the same merchant for 20 tokens, our own price. In 2021 it cost 5 gold and 1000 Cloud Rider Commands there.
- The video says that the chests came from daily quests. The client names no quest for them, so ours give none yet.

The client opens its window for talking to people under any name but `npc` (`addons/Dialog`). Boxes whose text says that one may choose use it: these chests and the boxes with gems, where chance decided before.

## What each one does

| Rune | Effect | Rests |
|---|---|---|
| Heavenly Cloud Stairway | A dodge lowers the damage of monsters for a while | 90 s |
| Fire Mountain Blade | Fire in front of the owner | 180 s |
| Earth-Shattering Battle Cry | Earth around the owner for 12 s | 180 s |
| First Tempered Blade | Gua Dazhuang falls from the sky onto the target | 120 s |
| Solid Ice Rune | Ice spikes around the target | 102 s, less with its level |
| Thunderous Rainbow | Two bolts and a short stun | less with its level |
| Dark Clouds and Wind | A share of the haste as speed | |
| Rolling Waves | Water on the target | 180 s |
| Break Matrix Formation | More damage, also to golden shells, above 90 percent health | |
| Cold Wind | Wind at the place of the target for 12 s | 180 s |
| Determined Spirit | More defence for 8 s | 180 s |
| Invincible Dragon | A shield | 180 s |
| Clear Reflection | Heals friends within 3 m | 180 s |
| Spiritual Dew | Heals friends within 5 m for 12 s | 180 s |
| Aura Concentration, Delicacy | Medicine and dishes do more | |
| Spring Rain | Healing that is too much goes to friends | |
| Aroma Tasting | Gathering takes less time | |
| Cutting Edges | The next hit hurts less | 60 s |
| Subtle Enlightenment | More experience for kills | |
| Unshakeable Monolith, Resolute Strike | Harder to hit critically, or more critical hits, for 5 s | 90 s |
| Armour-Piercing Light Beam | A beast with a beam | 120 s |
| Miasma Rain | Poison on the target for 10 s | 120 s |
| Ravenous Hydra | One hit hurts less after a dish with meat | 30 s |
| Shower of Peach Blossoms | Petals that heal | 120 s |
| Mysterious Return | Main attribute, less for each bonus of a set | |
| Sacred Blackstone, Herb Talisman | More healing, or cheaper skills, for 10 s | 120 s |
| Wild Surge | A wave | 120 s |
| Stone Rod Armour | Less damage for 5 s | 60 s |
| Ice Mirror Reflection, Lightning Flash | Answers a hit, or jumps between enemies | 60 s |
| Flame Rain | More attack for 10 s | 120 s |
| Vulture Demon Talon | More threat at the start of a fight | 120 s |
| Three Yannas' Art, Ancient Kingdoms Fragrance Dance | Health and attributes in certain late dungeons and raids | |

Without effect: Luxurious Festival (this server has no satiety), Spring Favour (the client has no program for it), and Decorative Curtain, which only colours comments in the client.

The 76 runes of the gem types 36 and 37 belong to the relics of the classes (`prop_num_fabao_*`). Their collections are not in the window of this version, so they are left out.

## For testing

`!runes` says which ones are at work, `!runes 5` gives all of them at level 5 with material, money and a piece that takes one. The self-test (`runen`) lets every program run at its highest level in a fight and asks for the box and the socket over the connection.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Equipment.md)
