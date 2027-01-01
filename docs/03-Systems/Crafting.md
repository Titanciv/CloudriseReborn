---
id: SYS-CRAFTING
type: system
implementation: partial
reviewed_at: 2027-01-01
source_digest: 8443653348210d6366df0daed1314c1a1aaf8c8d27cc21e2fac2e21f291795c2
review_interval_days: 30
sources: [server/Crafting.cs, server/Game.Crafting.cs, server/Content.Nodes.cs]
tests: [B01, B02, B03, B53]
---
# Crafting

Gather, convert resources, refine, learn and craft. Reject full bags and leaving during work. Starting material capacity grows from 48 to 59 across twelve levels. The client lists which ores and herbs a map has (`item_source`), not where they grew. The export spreads them over everything one can walk to from the travel points of the map, with good distances, off travel points and people. The result is the same for everybody with the same export. It makes up to 30 spots of each kind, and `crafting.nodesPerKind` says how many of them are used (15 by default, the first ones already cover the whole map). Where the net of the ground is missing they stand where the enemies of the map live, otherwise around the travel point. These places, the crafting tables and trainers at the travel points and the gathering time are our own choice. Spots under water are left out since export 154 (21 of about 750), the surfaces come from the map itself.

Default gathering takes three seconds and the character waits 60 seconds to reuse the node. During a timed action the server checks ten times a second whether character, scene and life are the same and whether the player has moved more than 100 units. Then it ends at once, as it does when the client calls it off (255). A gathered node disappears for that player alone until it has grown again. Recipe production checks the required station before and after the wait. The server accepts a table within 800 units, while the UI checks about 500. Test the UI at close range. Talent points and critical outcomes remain open. Recipe scrolls of the reputation shops are sold by the food merchants for silver (own rule, setting crafting.reputationRecipes). Scrolls the client names as pocket level rewards arrive by mail on reaching profession level 4, 7 and 10. Scrolls from exploration and scrolls without a known source cannot be obtained.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Crafting.md)
