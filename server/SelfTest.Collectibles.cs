using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>Collections: where they come from, how they grow, what biographies ask of them, and finding, using and keeping them over the connection.</summary>
static partial class SelfTest
{
    static async Task<bool> CollectionPart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cloudrise-selftest-" + Guid.NewGuid().ToString("N"));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        try
        {
            Directory.CreateDirectory(dir);
            CollectionRules();
            await CollectionHunt(dir, new Accounts(dir), stop.Token);
            Console.WriteLine("Teil Sammlungen bestanden");
            return true;
        }
        catch (Exception e) { Console.WriteLine("Teil Sammlungen FEHLGESCHLAGEN: " + e); return false; }
        finally { stop.Cancel(); if (Directory.Exists(dir)) try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static void CollectionRules()
    {
        var all = Collectibles.All;
        Expect(all.Count > 1000 && all.All(e => e.Value.Demand is [0, ..] && e.Value.Demand.SequenceEqual(e.Value.Demand.Order())) && !all.Keys.Any(Collectibles.IsApart) && all.Values.Any(e => e.Shared) && all.Values.Any(e => !e.Shared), $"Collections: {all.Count} of the client, their levels in order");

        // Every one a biography asks for can be had by every class that can play it
        var gifts = Items.QuestItems.Where(q => Quests.All.ContainsKey(q.Quest)).Select(q => Items.UseOf(q.Item)).Concat(new[] { 11 }.SelectMany(Shops.GoodsOf).Select(Items.UseOf)).Where(u => u is { Collection: > 0, CollectionLevel: 0 }).Select(u => u!.Collection).ToHashSet();
        var missing = new List<string>();
        int asked = 0;
        foreach (var (id, b) in Biographies.List)
            foreach (int need in b.Collections)
            {
                asked++;
                for (int v = 0; v < 11; v++)
                {
                    if (!Combat.IsClass(v) || (b.Vocations & 1 << v) == 0 || Collectibles.IsApart(need)) continue;
                    var s = new Quests.State(v) { Level = Levels.Last };
                    var one = Collectibles.State.From(Wallet.From(new()), null, v);
                    if (!one.Fits(need) || !(need == Collectibles.Brush || Collectibles.HiddenWith(need).Any() || gifts.Contains(need) || Collectibles.Earned(s, Bag.From(null, v), false).Contains(need)
                        || Collectibles.Taught.TryGetValue(need, out var quests) && quests.Any(q => Quests.All.TryGetValue(q, out var x) && s.ForMe(x)))) missing.Add($"{id} class {v}: {need}");
                }
            }
        Expect(asked > 30 && missing.Count == 0, $"Collections: all {asked} the biographies ask for have a source" + string.Concat(missing.Select(m => ", " + m)));
        // What lies hidden: every place is on a map one can travel to, and every thing gives something
        var (things, lost) = (Collectibles.Hidden, new List<string>());
        foreach (var (id, h) in things)
            if (!Travel.Maps.ContainsKey(h.Map) || h.Collection == 0 && h.Items is not { Length: > 0 } || h.Collection > 0 && !all.ContainsKey(h.Collection) || h.Feeds > 0 && h.Collection == 0) lost.Add($"{id}");
        Expect(things.Count > 300 && things.Values.Select(h => h.Map).Distinct().Count() > 20 && lost.Count == 0, $"Collections: {things.Count} things lie hidden, each of them gives something" + string.Concat(lost.Select(l => ", not " + l)));
        Expect(things.Where(h => h.Value.Feeds > 0).GroupBy(h => h.Value.Collection).All(g => g.Count() <= all[g.Key].Demand.Length), "Collections: there are not more of a kind than its collection has levels");
        var seeker = Collectibles.State.From(Wallet.From(new()), null, 1);
        int single = things.First(h => h.Value is { Collection: > 0, Feeds: 0 } && seeker.Fits(h.Value.Collection)).Key, several = things.First(h => h.Value.Feeds > 0 && seeker.Fits(h.Value.Collection)).Key;
        Expect(seeker.Seeks(single) && seeker.Seeks(several) && !seeker.HasFound(single), "Collections: everything is still to be found at first");
        seeker.Add(things[single].Collection);
        seeker.Add(things[several].Collection);
        Expect(seeker.HasFound(single) && seeker.Seeks(several), "Collections: whoever has the collection has no use for the place, unless there are several that feed it");
        seeker.Found.Add(several);
        Expect(!Collectibles.State.From(Wallet.From(new()), null, 1, seeker.SaveFound()).Seeks(several), "Collections: what was found is remembered");

        // Levels, for one that grows by itself and one with a button
        var wallet = Wallet.From(new());
        var own = Collectibles.State.From(wallet, null, 1);
        int grows = all.First(e => e.Value is { Grows: true, Demand.Length: > 2 } && own.Fits(e.Key)).Key, raised = all.First(e => e.Value is { Grows: false, Demand: [_, > 0, ..] } && own.Fits(e.Key)).Key;
        Items.Use Feed(int id, int points) => new(1, 0, 0, [], Collection: id, CollectionExperience: points);
        Expect(own.Take(Feed(grows, all[grows].Demand[1])) && own.Get(grows) is { Level: 1, Experience: 0 } && !own.Take(Feed(grows, all[grows].Demand[1])) && own.Get(grows) is { Level: 2 }, "Collections: the first item gives it, the next one lets it grow");
        own.Take(Feed(grows, int.MaxValue));
        Expect(own.Get(grows)!.Value.Level == all[grows].Demand.Length && !own.Takes(Feed(grows, 1)), "Collections: nothing goes beyond the last level");
        own.Add(raised);
        Expect(!own.Raise(raised), "Collections: no level without the experience");
        own.Take(Feed(raised, all[raised].Demand[1]));
        Expect(own.Get(raised) is { Level: 1 } && own.Raise(raised) && own.Get(raised) is { Level: 2 } && !own.Add(raised), "Collections: the button of the window takes the next level");

        // Shared ones belong to the account, the others to the character
        int shared = all.First(e => e.Value.Shared && own.Fits(e.Key) && !own.Has(e.Key)).Key, alone = all.First(e => !e.Value.Shared && own.Fits(e.Key) && !own.Has(e.Key)).Key;
        own.Add(shared); own.Add(alone);
        var other = Collectibles.State.From(Wallet.From(wallet.Save()), null, 1);
        var back = Collectibles.State.From(Wallet.From(wallet.Save()), own.Save(), 1);
        Expect(other.Has(shared) && !other.Has(alone) && back.Ids.SequenceEqual(own.Ids) && back.Ids.All(id => back.Get(id) == own.Get(id)), "Collections: saved for the character or its account");

        // What characters have by what they did
        int[] Earned(int vocation, int level, bool back, params int[] done)
        {
            var bag = Bag.From(null, vocation);
            bag.SetLevel(Math.Max(level, Levels.First));
            var s = new Quests.State(vocation);
            s.Done.UnionWith(done);
            return [.. Collectibles.Earned(s, bag, back)];
        }
        Expect(Earned(1, 1, false).Length == 0 && Earned(1, 1, false, 1362).SequenceEqual([Collectibles.Mirror]) && new[] { 6, 7, 9 }.All(v => Earned(v, 1, false).SequenceEqual([Collectibles.Mirror])), "Collections: the mirror comes with the quest of the class, or at once for classes without one");
        Expect(Earned(1, Collectibles.BrushLevel - 1, false).Length == 0 && Earned(1, Collectibles.BrushLevel, false).SequenceEqual([Collectibles.Brush]), "Collections: the brush comes with its level");
        Expect(!Earned(1, 1, false, 890).Contains(1000) && Earned(1, 1, true, 890).Contains(1000), "Collections: a reward from before there were collections counts on arrival");
        var carries = Bag.From(null, 1);
        carries.Give(16777615, 1);
        var did = new Quests.State(1);
        did.Done.Add(890);
        Expect(!Collectibles.Earned(did, carries, true).Contains(1000), "Collections: whoever still carries the item uses it");

        // The conditions: one collection, two of them, and none for one of the day
        var reader = new Quests.State(1) { Level = Levels.Last };
        var had = new HashSet<int>();
        bool Allows(int id, params int[] today) => Biographies.Allows(reader, Bag.From(null, 1), 0, id, today, had.Contains, _ => true);
        foreach (int id in new[] { 15, 29 }) foreach (var need in Biographies.List[id].Needs) reader.Standing.Add(need.Faction, 100_000);
        Expect(!Allows(15) && Allows(15, 15), "Collections: a biography stays shut without its book, except as one of the day");
        had.UnionWith([292, 27]);
        Expect(Allows(15) && !Allows(29), "Collections: the book opens it, another one needs both");
        had.Add(Collectibles.Mirror);
        Expect(Allows(29), "Collections: with both it opens");
    }

    static async Task CollectionHunt(string dir, Accounts accounts, CancellationToken all)
    {
        const int Letter = 292, Story = 15, Twins = 322, Cream = 303, Bark = 1000, BarkItem = 16777615, Page = 134, PageItem = 16777348, NextPage = 16777349;
        int letter = Collectibles.HiddenWith(Letter).Single();
        long book = Collectibles.UidOf(letter);
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(all);
        var game = new Game(dir, accounts);
        var listener = new TcpListener(IPAddress.Loopback, 0);
        var serve = Program.Serve(listener, game, stop.Token);
        _ = game.RunWorld(stop.Token);

        static Task Say(Peer p, params object?[] m) => p.Send(0xFF, Pickle.Pack(m));
        static async Task<object?[]> Get(Peer p, long id) { while (true) if (await p.Next() is var f && p.LastType == 0 && Pickle.Unpack(f) is var m && Equals(m[0], id)) return m; }
        static async Task<List<object?[]>> Until(Peer p)
        {
            var said = new List<object?[]>();
            await p.Send(World.ClientTimeSync, new byte[13]);
            while (true)
            {
                var f = await p.Next();
                if (p.LastType == World.TimeSync) return said;
                if (p.LastType == 0) said.Add(Pickle.Unpack(f));
            }
        }
        static async Task<List<object?[]>> Do(Peer p, params object?[] m) { await Say(p, m); return await Until(p); }
        static async Task<List<object?[]>> Arrive(Peer p) { await Get(p, 772); await p.Send(World.ClientEnter, new byte[21]); return await Until(p); }
        static bool Hears(List<object?[]> said, string part) => said.Any(m => m[0] is 378L && m[3] is string s && s.Contains(part, StringComparison.Ordinal));
        // The row of the list the client gets on arrival
        static LuaTable? Listed(List<object?[]> said, int id) => ((LuaTable)said.Single(m => m[0] is 587L)[1]!).Array.OfType<LuaTable>().FirstOrDefault(r => Equals(r.Array[0], (long)id))?.Array[1] as LuaTable;
        async Task<(Peer P, TcpClient Tcp, long Pid)> Join(string account, string name, long pid = 0)
        {
            if (accounts.Find(account) is null) accounts.SetPassword(account, "ein gutes Wort", account == "Sammler");
            var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find(account)!, IPAddress.Loopback), account, all);
            p.WithMall = p.WithBiographies = p.WithHidden = true;
            if (pid == 0)
            {
                await Say(p, 304, new LuaTable().Set("prop_base_name", name).Set("prop_base_vocation", 1).Set("prop_base_skeleton", 1));
                pid = (long)((LuaTable)(await Get(p, 628))[1]!)["pid"]!;
            }
            await Say(p, 10, pid);
            return (p, tcp, pid);
        }
        // Everything until the cast bar closes, null if none was shown
        async Task<List<object?[]>?> Work(Peer p, params object?[] m)
        {
            var said = await Do(p, m);
            if (!said.Any(x => x[0] is 519L)) return null;
            for (int i = 0; i < 400 && !said.Any(x => x[0] is 544L); i++) { await Task.Delay(30, all); said.AddRange(await Until(p)); }
            return said;
        }

        // The seconds of the cast bar stay as they are: the other parts run at the same time and share their scale
        {
            var (a, tcp, pid) = await Join("Sammler", "Sammler");
            var first = await Arrive(a);
            Expect(Listed(first, Treasures.Compass) is not null && Listed(first, Letter) is null, "Collections: a new character has the compass and no book");
            var c = game.PlayerForTest(pid)!;
            var (other, tcpOther, otherPid) = await Join("Zuschauer", "Zuschauer");
            using var closingOther = tcpOther;
            await Arrive(other);

            // A book hidden in the world, which a biography asks for
            await Do(a, 115, 0, "!level 73");
            c.Quests!.Done.UnionWith(Biographies.List[Story].Quests);
            foreach (int before in Biographies.List[Story].Before) c.Quests.Told.TryAdd(before, 1);
            foreach (var need in Biographies.List[Story].Needs) c.Quests.Standing.Add(need.Faction, 100_000);
            await Say(a, 115, 0, $"!collection find {Letter}");
            var there = await Arrive(a);
            Expect(Listed(there, Collectibles.Brush) is { } brush && brush["clv"] is 1L && brush["count"] is 1L && brush["stamp"] is long and > 0, "Collections: the brush is there with level 73, as the client reads it");
            Expect(a.Around.Contains(book) && ((LuaTable)there.Single(m => Equals(m[0], (long)Biographies.All))[2]!)[(long)Story] is 0L, "Collections: the book lies there, its biography is shut");
            await Do(a, 115, 0, "!summon Zuschauer");
            await Arrive(other);
            Expect(other.Around.Contains(book) && other.Around.Contains(pid), "Collections: somebody without the book sees one of their own");
            var player = game.PlayerForTest(otherPid)!; // an administrator may do it from afar
            player.Place = player.Place with { X = player.Place.X - 800 };
            Expect(await Work(other, 11, book) is null && !player.Collected!.Has(Letter), "Collections: too far away to take it");
            static object?[] Count(List<object?[]> said) => said.Last(m => m is [714L, "TREASURE", "InitPosEnd", ..]);
            int[] hall = [.. Collectibles.HiddenOn(c.Place.Map)];
            Expect(Count(there) is [_, _, _, 0L, long of, long hallMap, LuaTable { Hash.Count: 0 }, 0L] && of == hall.Length && hallMap == c.Place.Map && a.Found is { Hash.Count: 0 }, "Collections: the map counts what lies hidden there, and marks nothing before it is found");
            var found = await Work(a, 11, book);
            Expect(found is not null && found.Any(m => m is [277L, (long)Letter, LuaTable r, 7L] && r["clv"] is 1L) && !a.Around.Contains(book), "Collections: found, the client opens the book, and it is gone from the world");
            Expect(found!.Any(m => m is [152L, (long)Story, 1L]), "Collections: its biography opens at once");
            Expect(Count(found!) is [_, _, _, 1L, _, _, LuaTable { Hash: [{ Key: long marked, Value: string spot }] }, _] && marked == letter && spot == $"{Collectibles.Hidden[letter].Place[0]:0}#{Collectibles.Hidden[letter].Place[1]:0}" && a.Found?[(long)letter] is true && Hears(found!, $"1 of {hall.Length} found"),
                "Collections: it is counted and marked on the map");
            Expect(await Work(a, 11, book) is null, "Collections: only once");
            await Until(other);
            Expect(other.Around.Contains(book), "Collections: it still lies there for the other one");

            // Two of a kind: the first gives the collection, the second feeds it. They also give money
            int[] twins = [.. Collectibles.HiddenWith(Twins)];
            long purse = c.Items!.Money;
            async Task<List<object?[]>> Dig(int thing)
            {
                await Say(a, 115, 0, $"!collection find {Collectibles.Hidden[thing].Collection}");
                var said = await Arrive(a);
                Expect(a.Around.Contains(Collectibles.UidOf(thing)), $"Collections: {Collectibles.Hidden[thing].Name} lies there");
                said.AddRange(await Work(a, 467, "scripts/system_modules/treasure/treasure.lua", "OnTreasureHover", Collectibles.UidOf(thing)) ?? []);
                return said;
            }
            int near = twins.OrderBy(t => t).First();
            var one = await Dig(near);
            Expect(one.Any(m => m is [277L, (long)Twins, LuaTable, _]) && c.Collected!.Get(Twins) is { Level: 1, Experience: 0 }, "Collections: the first of two gives the collection");
            int far = twins.Single(t => t != near);
            var two = await Dig(far);
            Expect(!two.Any(m => m is [277L, (long)Twins, ..]) && two.Any(m => m is [558L, (long)Twins, ..]) && c.Collected!.Get(Twins) is { Experience: 1 } && c.Collected.Raise(Twins), "Collections: the second feeds it, and the next level can be taken");
            Expect(c.Items.Money == purse + twins.Sum(t => Config.Now.Money(Collectibles.Hidden[t].Money)) && twins.All(t => c.Collected.Found.Contains(t)), "Collections: both give their money and are remembered");
            // And one that gives a coin of the treasure hunters
            int cream = Collectibles.HiddenWith(Cream).Single(), coins = c.Items.Count(Treasures.Coin);
            await Dig(cream);
            Expect(c.Items.Count(Treasures.Coin) == coins + 1, "Collections: another one gives a coin for the merchant of the treasure hunters");

            // Only from nearby, and gone again from afar
            int seen = Collectibles.HiddenOn(c.Place.Map).Where(c.Collected.Seeks).First();
            var at = Collectibles.Hidden[seen].Place;
            async Task Stand(double away)
            {
                c.Place = c.Place with { X = at[0] + away, Y = at[1], Z = at[2] };
                game.WatchThingsForTest(c);
                await Until(a);
            }
            await Stand(20_000);
            bool hidden = !a.Around.Contains(Collectibles.UidOf(seen));
            await Stand(9_000);
            bool shown = a.Around.Contains(Collectibles.UidOf(seen));
            await Stand(11_000);
            bool stays = a.Around.Contains(Collectibles.UidOf(seen));
            await Stand(13_000);
            Expect(hidden && shown && stays && !a.Around.Contains(Collectibles.UidOf(seen)), "Collections: a hidden thing shows from 100 metres on and goes beyond 120");

            // A right click on somebody else is the same as talking to him: the client sends it for everything one can use
            bool same = false;
            foreach (var n in Quests.On(c.Place.Map).Take(60))
            {
                c.Place = c.Place with { X = n.X + 100, Y = n.Y, Z = n.Z };
                long[] Ids(List<object?[]> said) => [.. said.Select(m => m[0]).OfType<long>()];
                if (Ids(await Do(a, 11, n.Uid)) is not { Length: > 0 } talk || talk.All(m => m == 378)) continue; // who only says a line does not say it twice at once
                same = Ids(await Do(a, 467, "scripts/system_modules/treasure/treasure.lua", "OnTreasureHover", n.Uid)).SequenceEqual(talk);
                break;
            }
            Expect(same, "Collections: a right click on somebody else is the same as talking to him");

            // The compass is on by itself. Whoever switches it off keeps it off
            Expect(game.WearsForTest(pid, Treasures.Sensing) && !c.CompassOff, "Collections: the compass points at them by itself");
            await Do(a, 85, Treasures.Compass);
            Expect(!game.WearsForTest(pid, Treasures.Sensing) && c.CompassOff, "Collections: the compass can be switched off");
            Expect(Count(await Do(a, 115, 0, "!collection map")) is [_, _, _, _, long every, _, LuaTable { Hash.Count: var marks }, _] && marks == every, "Collections: the command marks all of this map");
            await Do(a, 115, 0, "!collection map");

            // From an item, once
            async Task<List<object?[]>> Use(int tid)
            {
                var row = ((LuaTable)c.Items!.Save()["items"]!).Array.OfType<LuaTable>().First(i => Equals(i.Array[3], (long)tid));
                return await Do(a, 502, row.Array[2], row.Array[0], row.Array[1]);
            }
            await Do(a, 115, 0, $"!item {BarkItem} 2");
            var used = await Use(BarkItem);
            Expect(used.Any(m => m is [277L, (long)Bark, LuaTable, 7L]) && c.Items!.Count(BarkItem) == 1, "Collections: an item gives one and is used up");
            await Task.Delay((Items.PauseOf(BarkItem)?.Time ?? 0) + 200, all); // the item rests for a moment
            Expect(Hears(await Use(BarkItem), "already have") && c.Items!.Count(BarkItem) == 1, "Collections: a second one is not used up");

            // The page a merchant sells, and its next level
            Expect(Shops.GoodsOf(11).Contains(PageItem), "Collections: the merchant of the alliance sells the page");
            await Do(a, 115, 0, $"!item {PageItem} 1");
            await Do(a, 115, 0, $"!item {NextPage} 1");
            Expect(!(await Use(NextPage)).Any(m => m[0] is 558L or 277L) && c.Items!.Count(NextPage) == 1, "Collections: no second level without the first");
            await Use(PageItem);
            Expect((await Use(NextPage)).Any(m => m is [558L, (long)Page, 2L, _]) && c.Items!.Count(NextPage) == 0, "Collections: the second page completes the book");

            // The button for the next level
            int button = Collectibles.All.First(e => e.Value is { Grows: false, Demand: [_, > 0, ..] } && e.Key != Page && c.Collected!.Fits(e.Key)).Key;
            await Do(a, 115, 0, $"!collection {button}");
            Expect(!(await Do(a, 53, button)).Any(m => m[0] is 558L), "Collections: the button does nothing without the experience");
            c.Collected!.Take(new(1, 0, 0, [], Collection: button, CollectionExperience: Collectibles.All[button].Demand[1]));
            Expect((await Do(a, 53, button)).Any(m => m is [558L, long id, 2L, _] && id == button), "Collections: the button takes the next level");
            Expect(Hears(await Do(a, 85, button), "no effect"), "Collections: one without an effect says so");
            Expect(!(await Do(a, 53, 999_999)).Any(m => m[0] is 558L) && !(await Do(a, 53, "x")).Any(m => m[0] is 558L), "Collections: unknown ones are refused");

            int shared = Collectibles.All.First(e => e.Value.Shared && c.Collected!.Fits(e.Key) && !c.Collected.Has(e.Key)).Key;
            Expect((await Do(a, 115, 0, $"!collection {shared}")).Any(m => m is [277L, long id, LuaTable, 0L] && id == shared), "Collections: the command gives one");
            // The quest with the mirror
            Expect(!c.Collected!.Has(Collectibles.Mirror), "Collections: no mirror without its quest");
            await game.EndForTest(c, 1362, all);
            Expect((await Until(a)).Any(m => m is [277L, (long)Collectibles.Mirror, LuaTable, 0L]), "Collections: the quest gives the mirror");

            // Another character of the account, then the first one again
            await Closes(game, tcp);
            var (b, tcpB, _) = await Join("Sammler", "Geschwister");
            var second = await Arrive(b);
            Expect(Listed(second, shared) is not null && Listed(second, Letter) is null, "Collections: another character of the account has only the shared ones");
            await Closes(game, tcpB);
            var (again, tcpAgain, _) = await Join("Sammler", "Sammler", pid);
            using var closing = tcpAgain;
            var back = await Arrive(again);
            Expect(twins.All(t => again.Found?[(long)t] is true) && again.Found?[(long)letter] is true, "Collections: what was found is known after a new login");
            Expect(!game.WearsForTest(pid, Treasures.Sensing), "Collections: and the compass is still off");
            Expect(Listed(back, Letter) is not null && Listed(back, Page)!["clv"] is 2L && Listed(back, button)!["clv"] is 2L && Listed(back, Collectibles.Mirror) is not null && !again.Around.Contains(book)
                && ((LuaTable)back.Single(m => Equals(m[0], (long)Biographies.All))[2]!)[(long)Story] is 1L, "Collections: all of it is there after a new login");
        }
        stop.Cancel();
        await serve;
        await game.Closed(TimeSpan.FromSeconds(3));
        using var db = new Database(dir);
        var saved = db.Load("Sammler").Single(x => Equals(x["prop_base_name"], "Sammler"))[IStorage.CollectionKey] as LuaTable;
        Expect(saved is not null && saved.Array.OfType<LuaTable>().Any(r => Equals(r.Array[0], (long)Letter)) && (db.LoadAccount("Sammler")["collections"] as LuaTable)?.Array.Count > 0, "Collections: kept in the database, apart for character and account");
    }
}
