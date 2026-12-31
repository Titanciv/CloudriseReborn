---
id: SYS-SHOP
type: system
implementation: partial
reviewed_at: 2026-12-31
source_digest: a7286aa84b6468fd3f11b84b545de8ea1e5bb89141b86b6aca56ae3a1169c6d5
review_interval_days: 30
sources: [server/Mall.cs, server/Game.Mall.cs, server/Wallet.cs, server/ShopAdmin.cs, server/ShopSettings.cs, server/ShopArt.cs, server/Banners.cs, server/Charm.cs, server/Game.Charm.cs, server/Content.Charm.cs]
tests: [W03, W04, W05, W73]
---
# Shop

Wallet shares coins, clothing and mounts across an account. Worn outfits and favorites are character-specific. Operator data/shop.json can reload prices live. Settings in data/shop-settings.json override server configuration. Starting balance affects new accounts only. Banner positions default to off. A purchase locks the account wallet and saves payment and unlocks together. Every order ends with message 667, which unlocks the window for the next purchase. A stale price or unavailable item triggers a refreshed catalog. Shop management runs on loopback with a private key, normally game port + 200. Never publish admin URLs. Check banner refresh after restart. Gifts, coupons, bound currency and extra accessory slots remain incomplete.

## Worth of the wardrobe

The wardrobe adds up what an account has collected (容仪值). Every piece of clothing and every mount has its worth in the tables (`charming_degree`), some belong to a set of the page beside it (`charming_group`), and from a number of pieces on a set gives more. At six sums, from 1000 to 12000, there is a thing to take, once for each character. All numbers are those of the client, the server adds them up (`Charm`), tells them on arrival and with everything new, and hands out the rewards. Whether the original counted clothes the character itself cannot wear is unknown, here they count. The rewards of single sets are left out: the table names one for a fifth step, and no set that is open has five.

[Client checks](../CLIENT-TESTS.md) · [Wire reference](../04-Protocol/Shop.md)
