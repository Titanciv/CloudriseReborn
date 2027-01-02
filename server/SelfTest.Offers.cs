using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>What the merchants of the original asked: how its tables are read, and buying by them. All lines here are made up.</summary>
static partial class SelfTest
{
    static void OfferTables()
    {
        string folder = Directory.CreateTempSubdirectory("offers").FullName;
        try
        {
            string zip = Path.Combine(folder, Original.File);
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            {
                void Put(string name, string text) { using var w = new StreamWriter(z.CreateEntry(name == "index.txt" ? name : "data/tables/" + name).Open()); w.Write(text); }
                Put("index.txt", "1 test");
                Put("date/date.tab", "date_key\tdate\n\t\nsummer\t2022-7-28\nend\t2089-01-01\n");
                Put("item/itempart/money.tab", "ID\tname\n\t\n58\tToken\n166\tWrit\n169\tSeal\n");
                Put("item/itempart/ingredient.tab", "ID\tname\n\t\n580\tToken\n999\tUnheard of\n");
                Put("item/shop/purchase_restriction.tab", "ID\ttype\tindividual_max\tindividual_stamp\tindividual_period\n\t\t\t\t\n777\t1\t3\t2019-7-11-6-00-00\t604800000\n778\t\t\t\t\n");
                Put("item/shop/goods.tab", "shop_id\ttid\tserver_check\tprice\tcurrency1_tid\tcurrency1_count\tcurrency2_tid\tcurrency2_count\trep_restriction1\trep_restriction2\tguild_lv_restriction\tonsale_stamp\tshowgood\trestriction_id\n"
                    + "\t0_0\t-1\t*10\t\t\t\t\t\t\t\t\t1\t\n"
                    + "10\t1_1\t\t500\t\t\t\t\t31;4\t\t\t\t\t\n10\t1_2\t0#1\t500\t\t\t\t\t\t\t\t\t\t\n10\t1_3\t2#3#4\t0\t11_580\t7\t\t\t\t\t\t\t\t\n10\t1_4\t\t1\t\t\t\t\t\t\t\t\t\t\n"
                    + "10\t1_5\t\t1\t\t\t\t\t\t\t\t2030-02-04-06-00-00\t\t\n10\t1_6\t\t\t\t\t\t\t\t\t\tsummer-06:00\t\t\n10\t1_7\t\t1\t11_999\t5\t\t\t\t\t\t\t\t\n10\t1_8\t\t1\t\t\t\t\t\t\t\t\t0\t\n10\t1_10\t\t1\t\t\t\t\t\t\t\tend-06:00\t\t\n"
                    + "10\t1_9\t\t90\t2_166\t5\t2_169\t6\t49;12#28;11\t31;5\t3\t\t\t777\n10\t1_11\t0#1\t1\t2_170\t5\t\t\t\t\t\t\t\t\n10\t1_1\t3\t7\t\t\t\t\t\t\t\t\t\t\n11\t1_1\t\t1\t\t\t\t\t\t\t\t\t\t\n");
            }
            using var tables = Original.Open(zip)!;
            const int One = 1 << 24, Money = 2 << 24;
            var offers = Content.OfferContent(tables, shop => shop == 10, tid => tid is > One and < One + 20 and not One + 4 || tid >> 24 == 2, name => name switch { "Token" => Money + 58, "Writ" => Money + 168, _ => 0 });
            Expect(offers.Keys.SequenceEqual([10]) && offers[10].Where(o => o.Sold).Select(o => o.Tid - One).SequenceEqual([1, 3, 6, 9]) && offers[10].Where(o => !o.Sold).Select(o => o.Tid - One).SequenceEqual([5, 8, 10, 2]),
                "Offers: only shops with a use, what was for sale in the western version and is known to this client, and the price of what was not");
            Expect(offers[10][0] is { Money: 500, Coins.Length: 0, Guild: 0, Limit: null, Needs: [[[31, 4]]] } && offers[10][2].Money == -1, "Offers: a price, a level of reputation, and without a number the client's own price");
            Expect(offers[10][1].Coins is [[Money + 58, 7]] && offers[10][3].Coins is [[Money + 168, 5], [Money + 169, 6]], "Offers: a currency with a new number is found by its name");
            Expect(offers[10][3] is { Needs: [[[49, 12], [28, 11]], [[31, 5]]], Guild: 3, Limit: { Id: 777, Most: 3, Every: 604_800_000, Shared: true } }, "Offers: two levels together or another one alone, the level of the guild, and how many in a week");
        }
        finally { Directory.Delete(folder, true); }
    }

    static async Task OfferLife(string dir, CancellationToken all)
    {
        const int Limited = 9001;
        const long TenYears = 86_400_000L * 3650;
        long span = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() / TenYears;
        // The merchant of a faction, and something he sells more than once
        var (map, seller, shop) = Travel.Stations.Values.Select(s => s.Place.Map).Distinct().SelectMany(m => Shops.On(m).Select(s => (Map: m, s.Npc, s.Shop)))
            .First(s => Shops.FactionOf(s.Shop) != 0 && Shops.CurrencyOf(s.Shop) == 0 && Shops.GoodsOf(s.Shop).Any(g => Crafting.ScrollOf(g) != 0));
        int sold = Shops.GoodsOf(shop).First(g => Crafting.ScrollOf(g) != 0), at = Array.IndexOf(Shops.GoodsOf(shop), sold) + 1, faction = Shops.FactionOf(shop), other = Reputations.Factions.Keys.First(f => f != faction && Reputations.Factions[f].Open);
        var offers = new SortedDictionary<int, Origin.Offer[]>
        {
            [shop] = [new(sold, 1234) { Coins = [[Shops.DewCoin, 5], [Shops.Token, 2]], Needs = [[[faction, Reputations.Hidden + 2]], [[other, Reputations.Hidden + 1]]], Limit = new(Limited, 2, TenYears, 0, false) }],
        };
        foreach (int id in OtherShops.All) if (Shops.GoodsOf(id) is [var first, ..]) offers[id] = [new(first, 10) { Coins = [[OtherShops.Contribution, 3]], Guild = id == OtherShops.Guild ? 2 : 0 }];
        Origin.ForTest(new([], [], []) { Offers = offers });
        try
        {
            using var stop = CancellationTokenSource.CreateLinkedTokenSource(all);
            var accounts = new Accounts(dir);
            var game = new Game(dir, accounts);
            var listener = new TcpListener(IPAddress.Loopback, 0);
            var serve = Program.Serve(listener, game, stop.Token);
            accounts.SetPassword("Kunde", "ein gutes Wort", true);
            var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find("Kunde")!, IPAddress.Loopback), "Kunde", all);
            using var closing = tcp;
            static Task Say(Peer p, params object?[] m) => p.Send(0xFF, Pickle.Pack(m));
            static async Task<object?[]> Get(Peer p, long id) { while (true) if (await p.Next() is var f && p.LastType == 0 && Pickle.Unpack(f) is var m && Equals(m[0], id)) return m; }
            static async Task<List<object?[]>> Until(Peer p)
            {
                var said = new List<object?[]>();
                await p.Send(World.ClientTimeSync, new byte[13]);
                while (true) { var f = await p.Next(); if (p.LastType == World.TimeSync) return said; if (p.LastType == 0) said.Add(Pickle.Unpack(f)); }
            }
            async Task<List<object?[]>> Do(params object?[] m) { await Say(p, m); return await Until(p); }
            await Say(p, 304, new LuaTable().Set("prop_base_name", "Kunde").Set("prop_base_vocation", 1).Set("prop_base_skeleton", 1));
            long pid = (long)((LuaTable)(await Get(p, 628))[1]!)["pid"]!;
            await Say(p, 10, pid);
            await Get(p, 772);
            await p.Send(World.ClientEnter, new byte[21]);
            await Until(p);
            var c = game.PlayerForTest(pid)!;
            void GoTo(int scene, Quests.Npc npc) => c.Place = c.Place with { Map = scene, X = npc.X, Y = npc.Y, Z = npc.Z };
            static (LuaTable Shop, LuaTable[] Goods) Window(List<object?[]> said) => (LuaTable)said.Single(m => m[0] is 606L)[1]! is var w ? (w, [.. ((LuaTable)w["goods"]!).Array.Cast<LuaTable>()]) : default;
            static long? Left(LuaTable window) => ((window["purchase_restrictions_info"] as LuaTable)?[(long)Limited] as LuaTable)?["individual"] as long?;

            GoTo(map, seller);
            c.Items!.Pay(1_000_000 - c.Items.Money);
            var (window, goods) = Window(await Do(11, seller.Uid));
            var row = goods[at - 1];
            Expect(Equals(row["tid"], (long)sold) && Equals(row["price"], 1234L) && Equals(row["currency1_tid"], (long)Shops.DewCoin) && Equals(row["currency1_count"], 5L) && Equals(row["currency2_tid"], (long)Shops.Token) && Equals(row["currency2_count"], 2L),
                "Offers: the window shows money and both currencies");
            Expect(row["rep_restriction"] is LuaTable { Array.Count: 2 } ways && Equals(((LuaTable)ways.Array[0]!)[(long)faction], Reputations.Hidden + 2L) && Equals(((LuaTable)ways.Array[1]!)[(long)other], Reputations.Hidden + 1L)
                && Equals(row["restriction_id"], (long)Limited) && Left(window) == 2, "Offers: and the two ways to be allowed, and how many are left");
            Task<List<object?[]>> Buy(long id, int thing, int many = 1, long? from = null) => Do(29, from ?? seller.Uid, id, thing, many, -1);
            static bool Tells(List<object?[]> said, string word) => said.Any(m => m.Any(v => v is string s && s.Contains(word)));
            Expect(Tells(await Buy(shop, at), "reputation") && c.Items.Count(sold) == 0, "Offers: nothing without reputation");
            await Do(115, 0, $"!reputation {other} 100000");
            c.Items.Give(Shops.DewCoin, 12); c.Items.Give(Shops.Token, 3);
            Expect(Tells(await Buy(shop, at, 2), "currency") && c.Items.Count(sold) == 0 && c.Items.Count(Shops.DewCoin) == 12 && c.Items.Money == 1_000_000, "Offers: the other faction will do, but one currency too few buys nothing and costs nothing");
            var said = await Buy(shop, at);
            Expect(c.Items.Count(sold) == 1 && c.Items.Money == 1_000_000 - 1234 && c.Items.Count(Shops.DewCoin) == 7 && c.Items.Count(Shops.Token) == 1 && said.Any(m => m is [644L, (long)Limited, 1L, ..]), "Offers: everything is paid at once, and the client hears how many are left");
            c.Items.Give(Shops.DewCoin, 100); c.Items.Give(Shops.Token, 100);
            Expect(Tells(await Buy(shop, at, 2), "only buy 1") && (await Buy(shop, at)).Any(m => m is [644L, (long)Limited, 0L, ..]) && Tells(await Buy(shop, at), "more of this") && c.Items.Count(sold) == 2, "Offers: no more than the limit says");
            Expect(Bag.From(c.Items.Save(), 1).BoughtOf(Limited, span) == 2 && c.Items.BoughtOf(Limited, span + 1) == 0 && Left(Window(await Do(11, seller.Uid)).Shop) == 0, "Offers: that is kept, and the next span begins anew");

            // One merchant with several shops, where the content has them
            if (Shops.GoodsOf(OtherShops.Guild).Length > 0 && Travel.Stations.Values.Select(s => s.Place.Map).Distinct().SelectMany(m => Shops.On(m).Select(s => (Map: m, s.Npc, s.Shop))).FirstOrDefault(s => s.Shop == Shops.Guild && s.Npc.Tid == OtherShops.GuildMerchant) is { Npc: { } manager } office)
            {
                GoTo(office.Map, manager);
                said = await Do(11, manager.Uid);
                Expect(said.All(m => m[0] is not (606L or (long)Guilds.Open)) && said.Any(m => m[0] is (long)SharedBank.Choice), "Offers: the guild manager asks what it is about");
                Expect((await Do(SharedBank.Chosen, "npc", (long)Shops.Guild, null, null)).Any(m => m[0] is (long)Guilds.Open), "Offers: the guild");
                await Do(11, manager.Uid);
                goods = Window(await Do(SharedBank.Chosen, "npc", (long)OtherShops.Guild, null, null)).Goods;
                Expect(Equals(goods[0]["guild_lv_restriction"], 2L) && Equals(goods[0]["currency1_tid"], (long)OtherShops.Contribution), "Offers: or his goods");
                c.Items.Give(OtherShops.Contribution, 50);
                int mine = Shops.GoodsOf(OtherShops.Guild)[0];
                Expect(Tells(await Buy(OtherShops.Guild, 1, 1, manager.Uid), "need a guild") && Shops.Buy(c, manager.Uid, OtherShops.Guild, 1, 1, 1) is { } low && low.Contains("level 2") && c.Items.Count(mine) == 0
                    && Shops.Buy(c, manager.Uid, OtherShops.Guild, 1, 1, 2) is null && c.Items.Count(mine) == 1 && c.Items.Count(OtherShops.Contribution) == 47, "Offers: only for members of a guild that is far enough");
            }
            stop.Cancel();
            await serve;
            await game.Closed(TimeSpan.FromSeconds(3));
        }
        finally { Origin.AfterTest(); }
    }
}
