---
id: SYS-SHOP
type: system
implementation: partial
reviewed_at: 2027-01-01
source_digest: 0f77d5fd2e66d87472556c717748117a2dbdeec61e702e08695142e898ad1adc
review_interval_days: 30
sources: [server/Mall.cs, server/Game.Mall.cs, server/Wallet.cs, server/ShopAdmin.cs, server/ShopSettings.cs, server/ShopArt.cs, server/Banners.cs, server/Charm.cs, server/Game.Charm.cs, server/Content.Charm.cs]
tests: [W03, W04, W05, W73]
---
# Shop

Wallet shares coins, clothing and mounts across an account. Worn outfits and favorites are character-specific. Operator data/shop.json can reload prices live. Settings in data/shop-settings.json override server configuration. Starting balance affects new accounts only. Banner positions default to off. A purchase locks the account wallet and saves payment and unlocks together. Every order ends with message 667, which unlocks the window for the next purchase. A stale price or unavailable item triggers a refreshed catalog. Shop management runs on loopback with a private key, normally game port + 200. Never publish admin URLs. Check banner refresh after restart. Gifts, coupons, bound currency and extra accessory slots remain incomplete.

## Worth of the wardrobe

The wardrobe adds up what an account has collected (容仪值). Every piece of clothing and every mount has its worth in the tables (`charming_degree`), some belong to a set of the page beside it (`charming_group`), and from a number of pieces on a set gives more. At six sums, from 1000 to 12000, there is a thing to take, once for each character. All numbers are those of the client, the server adds them up (`Charm`), tells them on arrival and with everything new, and hands out the rewards. Whether the original counted clothes the character itself cannot wear is unknown, here they count. The rewards of single sets are left out: the table names one for a fifth step, and no set that is open has five.

## Dyeing

**Not built, because the client of this version has no way to colour clothing** ([DYE-001](../05-Development/Tasks/DYE-001.md), read on 2027-01-01, not seen in any client):

- Among its windows, message names and script names nothing chooses, previews or applies a colour of clothing. The only pigment window [makes pigments](Cooking.md#pigments).
- The looks of the wardrobe (`exteriors`) name no colour and no dyeable part. Nothing in the client's tables asks for a pigment item.
- Dyeing in the Chinese original came with the expansion of April 2022 as 天衣织造, free choice of colours on two new outfits of the shop ([announcement](https://ol.gamersky.com/news/202204/1472880.shtml)). It names no pigments and no cost. This client has both outfits (looks 3519 to 3524 among them), but only as ordinary looks in one colour.

No source was found saying that the Western version ever offered dyeing. Searches in English and Chinese on 2027-01-01 found nothing about pigments either.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Shop.md)
