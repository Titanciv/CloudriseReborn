namespace CloudriseReborn;

/// <summary>What something costs, and who may have it. With the tables of the original as it was there (see Content.Offers), otherwise by our own estimates in <see cref="Shops"/>.</summary>
static partial class Shops
{
    static Origin.Offer? OfferOf(int shop, int tid) => Config.Now.Merchants.Original ? Origin.OfferOf(shop, tid) : null;

    /// <summary>Both shops of the trader for seals have the same goods. In the original one of them took writs as well and fewer seals for it.</summary>
    static string Called(int shop, string usual) => shop is not (ArenaShops.ForSeals or ArenaShops.ForSealsAlone) || Find(shop).Goods is not [var first, ..] || OfferOf(shop, first) is not { } o ? usual
        : o.Coins.Length > 1 ? "Equipment for writs and seals of the arena" : "The same for more seals and no writs";

    /// <summary>Whether somebody takes Leaves of Joy here.</summary>
    public static bool HasLeisure => HasGoods(OtherShops.Leisure) && Stands(OtherShops.Leisure);
    /// <summary>The same for Hero Tokens.</summary>
    public static bool HasHeroes => HasGoods(OtherShops.Heroic) && Stands(OtherShops.HeroHost);
    static bool Stands(int shop) => Data.Merchants.Values.Any(m => m.ContainsValue(shop));
    static bool HasGoods(int shop) => Sells(shop) && Data.Shops.GetValueOrDefault(shop) is { Goods.Length: > 0 };

    /// <summary>One of it: money and currencies, all of them at once.</summary>
    internal static (long Money, (int Tid, int Count)[] Coins) PriceOf(int id, Shop shop, int tid)
    {
        double rate = Config.Now.Merchants.Prices;
        if (OfferOf(id, tid) is { } o)
            return (o.Money < 0 ? Items.PriceOf(tid) : (long)Math.Round(o.Money * rate), [.. o.Coins.Select(c => (c[0], Math.Max(1, (int)Math.Round(c[1] * rate))))]);
        var (currency, count) = CoinsFor(shop, tid);
        return currency == 0 ? (MoneyPrice(shop, tid), []) : (0, [(currency, count)]);
    }

    /// <summary>The ways to be allowed to buy it. One of them is enough, and every level of reputation in it is needed.</summary>
    static Reputations.Need[][] NeedsOf(int id, Shop shop, int tid) => OfferOf(id, tid) is { } o
        ? [.. o.Needs.Select(way => way.Where(n => Reputations.Factions.ContainsKey(n[0])).Select(n => new Reputations.Need(n[0], n[1])).ToArray()).Where(way => way.Length > 0)]
        : NeedOf(shop, tid) is { } one ? [[one]] : [];

    /// <summary>The level the guild of the buyer has to have, 0 if he needs none.</summary>
    static int GuildFor(int id, int tid) => Math.Max(id == OtherShops.Guild ? 1 : 0, OfferOf(id, tid)?.Guild ?? 0);

    /// <summary>Which of the spans of a limit it is now.</summary>
    static long SpanOf(Origin.Limit limit) => Math.Max(0, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - limit.Since) / limit.Every;
    static int LeftOf(Bag bag, Origin.Limit limit) => Math.Max(0, limit.Most - bag.BoughtOf(limit.Id, SpanOf(limit)));
    const long Forever = 86_400_000L * 365 * 5;

    /// <summary>How many of what is still to be had, for the window.</summary>
    static LuaTable LimitsOf(int id, Shop shop, Bag bag)
    {
        var all = new LuaTable();
        foreach (var limit in shop.Goods.Select(tid => OfferOf(id, tid)?.Limit).OfType<Origin.Limit>().DistinctBy(l => l.Id))
            all.Set(limit.Id, new LuaTable().Set("individual", (long)LeftOf(bag, limit)).Set("individual_period", limit.Every).Set("type", limit.Shared ? 1L : 0L));
        return all;
    }
    /// <summary>The client takes off what was bought only with this message: the limit, and how many are left of it.</summary>
    const int LimitNews = 644;

    /// <summary>Why somebody may not have it, null if he may.</summary>
    static string? Refusal(Connection c, int id, Shop shop, int tid, long count, int guild)
    {
        if (GuildFor(id, tid) is > 0 and var least && guild < least) return guild == 0 ? "You need a guild for this." : $"Your guild needs level {least} for this.";
        var ways = NeedsOf(id, shop, tid);
        if (ways.Length > 0 && !ways.Any(way => way.All(n => c.Quests?.Standing.Meets(n) == true)))
            return "This needs " + string.Join(" or ", ways.Select(way => string.Join(" and ", way.Select(n => $"level {n.Level - Reputations.Hidden}")))) + " of the reputation with this faction.";
        if (OfferOf(id, tid)?.Limit is { } limit && LeftOf(c.Items!, limit) is var left && count > left)
            return left > 0 ? $"You can only buy {left} more of this." : limit.Every >= Forever ? "You cannot buy more of this." : "You cannot buy more of this for now.";
        return null;
    }
}

/// <summary>
/// Shops of the western version of whose goods only the tables of the original tell. Two merchants who are here anyway run them beside what they already do, and one has a place of his own. Apart from
/// <see cref="Shops"/>, because the export needs them before there are any shops to load.
/// </summary>
static class OtherShops
{
    /// <summary>For contributions to the guild, at the guild manager of Cloudrise.</summary>
    public const int Guild = 1200, GuildMerchant = 2019;
    /// <summary>For Leaves of Joy.</summary>
    public const int Leisure = 1267, LeisureMerchant = 20103;
    /// <summary>For the tokens of the hardest difficulty, at the merchant of the shop <see cref="HeroHost"/>.</summary>
    public const int HeroHost = 11, Heroic = 1281, HeroToken = 33554575;
    static readonly (int Shop, string Name)[] Heroes = [(Heroic, "Hero Token Shop"), (1299, "Floral Palace Hero Token Shop"), (1314, "Langquan Hero Token Shop")];
    public static readonly int[] All = [Guild, Leisure, .. Heroes.Select(h => h.Shop)];

    /// <summary>What a member gets for a task of the guild. The client shows this one in its window.</summary>
    public const int Contribution = 33554451;
    public const int Leaf = 33554540;
    /// <summary>The currencies something on this server gives. A few names are on two of them.</summary>
    public static readonly int[] Given = [Contribution, Leaf, Shops.DewCoin, Shops.SandalNote, Shops.Token, Shops.DreamSand, Shops.Attendance, Shops.Writ, Matches.Seal];

    public static string NameOf(int shop) => shop switch { Guild => "Alliance Merchant", Leisure => "Leisureland Shop", _ => Heroes.FirstOrDefault(h => h.Shop == shop).Name ?? "" };

    /// <summary>Several shops of one merchant, with what he calls them. Only those that have goods.</summary>
    public static (int Shop, string Name)[] With(int shop, Func<int, bool> has) =>
        shop == Shops.Guild || shop == Guild ? has(Guild) ? [(Shops.Guild, "It is about a guild"), (Guild, "Goods for Alliance Contribution")] : []
        : shop == HeroHost || Heroes.Any(h => h.Shop == shop) ? Heroes.Where(h => has(h.Shop)).ToArray() is { Length: > 0 } open ? [(HeroHost, "Goods of the Qin Mausoleum Alliance"), .. open] : [] : [];
}
