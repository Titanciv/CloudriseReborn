namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

/// <summary>
/// What the shops asked, from the tables goods, purchase_restriction and date of the original. Its lines say for which versions of the game they are meant, so those of the western one can be told from the rest. Nothing else
/// names these prices: the client has a price for some things, but none in a currency, and no level of reputation.
/// </summary>
static partial class Content
{
    /// <summary>What the western client calls its own version (GetServerLocale in share/design_share).</summary>
    const string WesternVersion = "3";
    /// <summary>The western service closed on this day. What was to come later was never for sale there.</summary>
    static readonly DateTime LastDayOfSale = new(2023, 6, 30);

    /// <summary>The shops whose merchants stand on this server. The ordinary ones take what the client says.</summary>
    static bool HasOffers(int shop) => CoinShops.ContainsKey(shop) || FactionShops.Contains(shop) || ArenaShops.All.Contains(shop) || OtherShops.All.Contains(shop);

    /// <summary>A currency by its name. Of two with the same one the server uses the one that something gives, otherwise the older.</summary>
    static Func<string, int> CoinNamed(Table items)
    {
        var all = items.Where(i => i is { Key: long id, Value: Table } && id >> 24 == 2).ToLookup(i => Unwrapped(Str((Table)i.Value!, "name")).Trim(), i => (int)(long)i.Key);
        return name => name == "" ? 0 : all[name].OrderBy(n => !OtherShops.Given.Contains(n)).ThenBy(n => n).FirstOrDefault();
    }

    /// <summary>With the tables of the original a merchant also has what the client does not say of him, and there are some of whose goods it says nothing at all.</summary>
    static void AddOffers(Dictionary<string, Table> t, Dictionary<int, Shops.Shop> shops, SortedDictionary<int, Origin.Offer[]>? offers)
    {
        foreach (var (id, asked) in offers ?? [])
        {
            int[] more = [.. asked.Where(o => o.Sold).Select(o => o.Tid).Where(i => IsOfUse(t, i) || i >> 24 is 5 or 6 or 7)];
            if (shops.TryGetValue(id, out var known)) shops[id] = known with { Goods = [.. known.Goods.Union(more).Order()] };
            else if (more.Length > 0 && Sub(t["shops"], (long)id) is var row) shops[id] = new(row is null ? OtherShops.NameOf(id) : Str(row, "name"), row is null ? 4 : Int(row, "type"), more, 0, asked.SelectMany(o => o.Coins).Select(c => c[0]).FirstOrDefault());
        }
    }

    /// <summary>Where the merchant for Leaves of Joy stands: as the guide of the client says, otherwise as the original did.</summary>
    static IEnumerable<(int Map, int Npc, float[] Place)> LeisureMerchants(Source from)
    {
        const int Npc = OtherShops.LeisureMerchant;
        if (from.Original?.Offers.ContainsKey(OtherShops.Leisure) != true || Sub(from.Tables["npcs"], (long)Npc) is null) return [];
        var told = GuidePlaces(from.Tables).Where(p => p.Key.Tid == Npc).Select(p => (p.Key.Map, Npc, p.Value)).ToArray();
        return told.Length > 0 ? told : from.Original.Maps.SelectMany(m => m.Value.Folk.Where(f => f.Tid == Npc && !f.Apart).Take(1).Select(f => (m.Key, Npc, f.At))).Where(f => from.Stations.Values.Any(s => s.Map == f.Key));
    }

    /// <param name="wanted">The shops this server has a use for.</param>
    /// <param name="knows">Whether the installed client knows an item.</param>
    /// <param name="named">The currency with this name in the installed client, 0 if it has none. A later version gave some of them another number.</param>
    internal static SortedDictionary<int, Origin.Offer[]> OfferContent(Original tables, Func<int, bool> wanted, Func<int, bool> knows, Func<string, int> named)
    {
        var lines = tables.Rows("item/shop/goods.tab").Where(r => r.Int("shop_id") > 0 && wanted(r.Int("shop_id"))).ToArray();
        if (lines.Length == 0) return [];
        var days = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        foreach (var d in tables.Rows("date/date.tab")) if (DayOf(d.Own("date")) is { } day) days[d.Own("date_key")] = day;
        var limits = tables.Rows("item/shop/purchase_restriction.tab").Where(r => r.Int("ID") > 0 && r.Int("individual_max") > 0 && r.Num("individual_period") > 0)
            .GroupBy(r => r.Int("ID")).ToDictionary(g => g.Key, g => g.Select(r => new Origin.Limit(g.Key, r.Int("individual_max"), (long)r.Num("individual_period"),
                new DateTimeOffset(DayOf(r["individual_stamp"]) ?? DateTime.UnixEpoch).ToUnixTimeMilliseconds(), r.Int("type") == 1)).First());
        var names = new Dictionary<int, string>();
        foreach (var (kind, file) in new[] { (2, "money"), (11, "ingredient") })
            foreach (var r in tables.Rows($"item/itempart/{file}.tab")) if (r.Int("ID") > 0) names.TryAdd(kind << 24 | r.Int("ID"), r.Own("name").Trim());
        int Coin(int tid) => tid == 0 ? 0 : tid >> 24 is 2 or 11 && names.TryGetValue(tid, out var name) && named(name) is not 0 and var own ? own : knows(tid) ? tid : 0;

        var all = new SortedDictionary<int, Origin.Offer[]>();
        int later = 0;
        foreach (var shop in lines.GroupBy(r => r.Int("shop_id")))
        {
            // Of several lines for one thing the one that was for sale in the west comes first, then one it had but did not show, then that of another version: still better than a guess
            bool Ours(Original.Row g) => g["server_check"] is "" or "-1" || g["server_check"].Split('#').Contains(WesternVersion);
            bool Open(Original.Row g) => g["showgood"] != "0" && (g["onsale_stamp"] is not { Length: > 0 } since || SaleBegins(since) <= LastDayOfSale);
            var offers = new List<Origin.Offer>();
            foreach (var g in shop.OrderBy(g => Ours(g) ? Open(g) ? 0 : 1 : 2))
            {
                int tid = NumberOf(g["tid"]);
                if (tid == 0 || offers.Any(o => o.Tid == tid)) continue;
                int[][] coins = [.. Enumerable.Range(1, 3).Select(i => (Tid: NumberOf(g[$"currency{i}_tid"]), Count: g.Int($"currency{i}_count"))).Where(c => c.Tid != 0 && c.Count > 0).Select(c => new[] { Coin(c.Tid), c.Count })];
                bool sold = Ours(g) && Open(g);
                if (!knows(tid) || coins.Any(c => c[0] == 0)) { later++; continue; }
                if (!sold && !coins.All(c => OtherShops.Given.Contains(c[0]))) continue; // nobody could pay that here
                offers.Add(new(tid, long.TryParse(g["price"], out long money) ? money : -1)
                {
                    Sold = sold, Coins = coins, Guild = g.Int("guild_lv_restriction"), Limit = limits.GetValueOrDefault(g.Int("restriction_id")),
                    Needs = [.. Enumerable.Range(1, 3).Select(i => Pairs(g[$"rep_restriction{i}"])).Where(n => n.Length > 0)],
                });
            }
            if (offers.Count > 0) all[shop.Key] = [.. offers];
        }
        Program.Log($"The original server: {all.Values.Sum(o => o.Length)} prices in {all.Count} shops. {later} things are unknown to this version");
        return all;

        // "49;7#52;7": this level with the one and that with the other
        static int[][] Pairs(string cell) => [.. cell.Split('#', StringSplitOptions.RemoveEmptyEntries).Select(p => p.Split(';').Select(n => int.TryParse(n, out int v) ? v : 0).ToArray()).Where(p => p is [> 0, > 0])];
        // "1_655": a kind and a number in it
        static int NumberOf(string cell) => cell.Split('_') is [var kind, var number] && int.TryParse(kind, out int k) && int.TryParse(number, out int n) && k is > 0 and < 128 && n is > 0 and < 1 << 24 ? k << 24 | n : 0;
        // A day, or the name of one and an hour of that day
        DateTime? SaleBegins(string cell) => DayOf(cell) ?? (days.TryGetValue(System.Text.RegularExpressions.Regex.Replace(cell, @"-\d{1,2}:\d{2}$", ""), out var day) ? day : null);
        static DateTime? DayOf(string cell)
        {
            var n = cell.Split('-').Select(p => int.TryParse(p, out int v) ? v : -1).ToArray();
            return n is [>= 1970 and < 9999, >= 1 and <= 12, >= 1 and <= 31, ..] && n[2] <= DateTime.DaysInMonth(n[0], n[1]) && n.All(v => v >= 0) ? new DateTime(n[0], n[1], n[2]).AddHours(n.Length > 3 ? Math.Min(n[3], 23) : 0) : null;
        }
    }
}
