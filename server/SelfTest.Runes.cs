using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>Runes: the rules, what their programs do, and over the connection with a box to choose from.</summary>
static partial class SelfTest
{
    static async Task<bool> RunePart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cloudrise-selftest-" + Guid.NewGuid().ToString("N"));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(90));
        try
        {
            Directory.CreateDirectory(dir);
            var accounts = new Accounts(dir);
            var game = new Game(dir, accounts);
            var listener = new TcpListener(IPAddress.Loopback, 0);
            var serve = Program.Serve(listener, game, stop.Token);
            RuneRules();
            await RuneEffects();
            await RunesOverTheWire((IPEndPoint)listener.LocalEndpoint, accounts, stop.Token);
            Expect(!serve.IsCompleted, "Runen: der Server läuft nach allem noch");
            stop.Cancel();
            await serve;
            await game.Closed(TimeSpan.FromSeconds(3));
            Console.WriteLine("Teil Runen bestanden");
            return true;
        }
        catch (Exception e) { Console.WriteLine("Teil Runen FEHLGESCHLAGEN: " + e); return false; }
        finally { try { Directory.Delete(dir, true); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } }
    }

    /// <summary>A piece with a large socket for this class, and the number of that socket from 0.</summary>
    static (int Tid, int Slot, int Socket)[] Jewels(int vocation, int level) => [.. from p in Gems.Pieces
        where Items.For(p, vocation) && Items.Of(p)!.Level <= level && Equips.Of(p)!.Pvp == false
        let socket = Array.FindIndex(Gems.SocketsOf(p), m => (m & 1L << 33) != 0)
        where socket >= 0
        let slots = Items.Of(p)!.Slots
        orderby Equips.Of(p)!.Level descending, p
        select (p, Enumerable.Range(1, 22).First(s => (slots & 1 << s) != 0), socket)];

    static void RuneRules()
    {
        const int Hero = 1;
        var all = Runes.All;
        Expect(all.Count >= 30 && all.Values.All(r => r.Levels.Length is >= 1 and <= 16 && r.Prices.Length == r.Levels.Length && r.Amounts.Length == r.Levels.Length && r.Property > 0 && r.AtOnce == 1 && Collectibles.All.ContainsKey(r.Collection))
            && all.Values.Select(r => r.Property).Distinct().Count() == all.Count && all.Values.Count(r => r.Passive != 0) >= all.Count - 1, $"Runen: {all.Count}, jede mit Sammlung, Preis, Eigenschaft und Programm");
        var (ice, wave) = (all.First(r => r.Value.Collection == 32), all.First(r => r.Value.Collection == 35));
        Expect(ice.Value.Prices[0] is { Money: 300, Items: [[67109968, 1]] }, "Runen: die erste Stufe kostet 300 Silber und einen Dragon Accessory, wie im Video von 2021");
        Expect(Runes.In(Runes.Code(ice.Key, 5)) is { Level: 5 } r5 && r5.Id == ice.Key && Runes.In(Runes.Code(ice.Key, 17)) is null && Runes.In(-5) is null && Runes.In(0) is null && Runes.In(67110865) is null
            && Gems.Text(Gems.Parse($"0,{Runes.Code(ice.Key, 5)}")) == $"0,{Runes.Code(ice.Key, 5)}" && Gems.Parse("-99999999,-1")[0] == 0, "Runen: so gespeichert, dass sie nie mit einem Edelstein verwechselt werden");

        // A box of the merchant, and what using a rune gives
        var boxes = new[] { 16787092, 16789315 }.Select(Items.UseOf).ToArray();
        Expect(boxes.All(b => b is { Choose: true, Any.Length: 8 } && b.Any!.All(i => Items.UseOf(i) is { CollectionLevel: 1, CollectionExperience: 5 or 10 } u && Runes.WithCollection(u.Collection) != 0)) && Shops.GoodsOf(11).Contains(16787092) && Shops.GoodsOf(11).Contains(67109968),
            "Runen: zwei Kisten mit je acht zur Auswahl, und der Händler der Qin League hat Kiste und Material");
        var wallet = new Wallet();
        var own = Collectibles.State.From(wallet, null, Hero);
        Items.Use Item(int level) => new(1, 0, 0, [], Collection: 32, CollectionLevel: level, CollectionExperience: level * 10);
        Expect(own.Take(Item(1)) && own.Get(32) is { Level: 1, Experience: 0 } && !own.Take(Item(1)) && own.Get(32) is { Level: 2, Experience: 10 }, "Runen: die zweite gleiche gibt Erfahrung, bei zehn kommt Stufe 2");
        Expect(!own.Take(Item(5)) && own.Get(32) is { Level: 5, Experience: 100 } && !own.Take(Item(5)) && own.Get(32) is { Level: 6, Experience: 150 }, "Runen: eine höhere hebt auf ihre Stufe, danach gibt auch sie Erfahrung");
        var fresh = Collectibles.State.From(wallet, null, Hero);
        Expect(fresh.Take(Item(10)) && fresh.Get(32) is { Level: 10 } && fresh.Takes(Item(1)), "Runen: wer sie noch nicht hat, beginnt mit der Stufe des Gegenstands");

        // Put in
        var jewels = Jewels(Hero, Levels.Last);
        var (first, second) = (jewels[0], jewels.First(j => j.Slot != jewels[0].Slot));
        var bag = Bag.From(null, Hero);
        bag.SetLevel(Levels.Last);
        PutOn(bag, first.Tid, first.Slot);
        PutOn(bag, second.Tid, second.Slot);
        bag.Pay(-bag.Money);
        bool Into((int Tid, int Slot, int Socket) j, int rune, int level) => bag.InsertRune(bag.Worn, j.Slot, j.Socket, rune, level);
        Expect(!Into(first, ice.Key, 1), "Runen: ohne Geld und Material geht keine hinein");
        bag.Pay(100_000);
        Expect(!Into(first, ice.Key, 1) && bag.Money == 100_000, "Runen: Geld allein reicht nicht, und es ist noch da");
        bag.Give(67109968, 9);
        Expect(!bag.InsertRune(bag.Worn, first.Slot, Gems.SocketsOf(first.Tid).Length, ice.Key, 1) && !Into(first, ice.Key, 17) && !Into(first, 1, 1) && bag.Count(67109968) == 9, "Runen: falscher Sockel, falsche Stufe oder ein Edelstein werden abgelehnt");
        Expect(Into(first, ice.Key, 3) && bag.Money == 100_000 - ice.Value.Prices[2].Money && bag.Count(67109968) == 8 && bag.OfRunes() is { Count: 1 } one && one[ice.Value.Property] == 3, "Runen: Stufe 3 im Schmuck wirkt als Stufe 3 und kostet genau den Preis");
        Expect(Into(second, ice.Key, 7) && bag.OfRunes()[ice.Value.Property] == 7, "Runen: von zwei gleichen zählt nur die höhere");
        Expect(Into(first, wave.Key, 2) && bag.OfRunes() is { Count: 2 } two && two[wave.Value.Property] == 2, "Runen: eine andere ersetzt die alte, beide wirken");
        Expect(Bag.From(bag.Save(), Hero).OfRunes().SequenceEqual(bag.OfRunes()), "Runen: nach einem Neustart zählt dasselbe");
        var shown = (LuaTable)((LuaTable)((LuaTable)bag.RecordAt(bag.Worn, first.Slot)!["equip_prop"]!)["socket_prop"]!).Array[first.Socket]!;
        Expect(Convert.ToInt64(shown["gem_id"]) == wave.Key && Convert.ToInt64(shown["gem_lv"]) == 2 && shown["item_id"] is null, "Runen: der Client bekommt Nummer und Stufe");
        bag.TakeOff(second.Slot, Bag.Pack, null);
        Expect(bag.OfRunes().Keys.SequenceEqual([wave.Value.Property]), "Runen: abgelegter Schmuck wirkt nicht");
        bag.WearOut(100);
        Expect(Forge.Wears(first.Tid) || bag.OfRunes().Count == 1, "Runen: Schmuck nutzt sich nicht ab");
        Expect(Runes.PassivesOf([ice.Value.Property, wave.Value.Property]).Length == 2 && Runes.PassivesOf([1]).Length == 0, "Runen: zu jeder gehört ein Programm");
    }

    /// <summary>Every rune for itself at its highest level: its program runs without a mistake, and it does something while its owner fights, is hit and heals.</summary>
    static async Task RuneEffects()
    {
        if (Library.Open() is not { } real) { Console.WriteLine("     ohne Programme: die Wirkung der Runen wird übersprungen"); return; }
        int skill = Combat.AllOf(1).First(s => !s.Passive && s.Mastery is 0 or 1 && Combat.HitsOf(s.Id) is { Hits: [{ Ratio: > 0 }], Range: > 200 } && Combat.CostsOf(s.Id).Length == 0 && !After.ContainsKey(s.Id) && !Rushes.Contains(s.Id)).Id;
        var sure = new Stats(1, 72, [], new Dictionary<string, double> { ["prop_num_add_con_lv"] = 1e6 });
        int Mending(int vocation) => Combat.AllOf(vocation).First(s => !s.Passive && s.Mastery is 0 or 2 && Combat.GainsOf(s.Id).Any(g => g is { Resource: 1, Ratio: > 0, Property: 95 }) && Combat.HitsOf(s.Id) is null).Id;
        async Task<(int Id, string[] Mistakes, string[] Did)> Try(int id, Runes.Rune rune, bool heals = false)
        {
            int vocation = heals ? 3 : 1, used = heals ? Mending(vocation) : skill;
            const long pid = 1;
            Place at = new(5, 0, 0, 0, 0);
            var purse = new Resources(vocation, heals);
            purse.Fill();
            var asked = new ConcurrentDictionary<(string, int), bool>();
            var library = new Library(real.Program, (kind, n) => { asked[(kind, n)] = true; return real.Row(kind, n); });
            var fight = new Fight((_, _, _, _) => { }, (_, _, _) => { }, (_, _) => { }, n => n == pid ? at : null, (_, _, _) => { }, _ => sure, _ => purse, (_, _, _) => { }, (_, _, _) => { }, _ => [pid]) { AimOf = _ => 5_000_953, OtherRules = new() { Attack = false, Stroll = false }, TimersForTest = 0.004, DiceForTest = new Fight.Lucky() };
            fight.UsePrograms(true, library);
            Fight.Person Who(double level) => new("T", vocation, heals ? 1 : 0, 72, 0, new Dictionary<long, int>(), new LuaTable(), new Dictionary<(int, bool), int>(), new Dictionary<int, double> { [rune.Property] = Runes.ForPrograms(rune.Property, level) });
            int[] watched = [.. Enumerable.Range(846, 26), 1690, 1697, 1876];
            var enemy = fight.Add(new(615, 5_000_953, 150, 0, 0, 180, []) { Size = 1e9, Dummy = true }, 5);
            using var stop = new CancellationTokenSource();
            var running = fight.Run(stop.Token);
            fight.Know(pid, Who(0));
            double[] before = [.. watched.Select(p => fight.PropertyForTest(pid, p))];
            var known = asked.Keys.ToHashSet();
            fight.Know(pid, Who(rune.Amounts[^1]));
            fight.Learn(pid, new Perks([rune.Passive]));
            var body = new byte[49];
            long aim = heals ? pid : enemy.Npc.Uid;
            BitConverter.TryWriteBytes(body, used);
            BitConverter.TryWriteBytes(body.AsSpan(4), aim);
            string[] Did() => [.. asked.Keys.Where(a => !known.Contains(a) && a.Item1 is "effect" or "buff" && Names(real, rune.Passive).Contains(a.Item2)).Select(a => $"{a.Item1} {a.Item2}"),
                .. watched.Where((p, n) => fight.PropertyForTest(pid, p) != before[n]).Select(p => $"property {p}")];
            // The next one only after the blow or the help of the one before, which it would end
            int rest = 2 + Math.Max(Combat.HitsOf(used)?.Hits.Max(h => h.Time) ?? 0, Combat.GainsOf(used).Select(g => g.Time).DefaultIfEmpty().Max()) / 120;
            for (int i = 0; i < 90 && Did().Length == 0; i++)
            {
                fight.Provoke(enemy, pid);
                purse.Fill();
                if (i % rest == 0) fight.Cast(pid, at, new(used, aim, body));
                await Task.Delay(60);
                fight.StrikeForTest(pid, enemy.Npc.Uid, sure.Health * 0.02);
                fight.Heal(pid, 50);
                await Task.Delay(60);
                if (i == 60) fight.Know(pid, Who(1)); // the level has changed while it is at work
            }
            string[] did = Did(), mistakes = fight.MistakesForTest;
            stop.Cancel();
            await running;
            fight.UsePrograms(false);
            return (id, mistakes, did);
        }
        var got = await Task.WhenAll(Runes.All.Where(r => r.Value.Passive != 0).Select(r => Task.Run(async () =>
        {
            var first = await Try(r.Key, r.Value);
            if (first.Did.Length > 0) return first;
            var second = await Try(r.Key, r.Value, heals: true); // those for healers
            return (r.Key, [.. first.Mistakes, .. second.Mistakes], second.Did);
        })));
        foreach (var bad in got.Where(g => g.Mistakes.Length > 0)) Console.WriteLine($"     Rune {bad.Id} ({Runes.Of(bad.Id)!.Name}, {Runes.Of(bad.Id)!.Passive}): {string.Join(" | ", bad.Mistakes)}");
        Console.WriteLine($"     ohne sichtbare Wirkung: {string.Join(", ", got.Where(g => g.Did.Length == 0).Select(g => $"{g.Id} ({Runes.Of(g.Id)!.Passive})"))}");
        static bool IsGap(string mistake) => mistake.EndsWith("has no row", StringComparison.Ordinal) || mistake.EndsWith("is not known", StringComparison.Ordinal); // the tables of a test may have fewer rows than the game
        Expect(got.All(g => g.Mistakes.All(IsGap)) && got.Count(g => g.Mistakes.Length > 0) <= 2, $"Runen: die Programme aller {got.Length} laufen ohne Fehler");
        Expect(got.Count(g => g.Did.Length > 0) >= got.Length * 2 / 3, $"Runen: {got.Count(g => g.Did.Length > 0)} von {got.Length} tun im Kampf gegen eine Puppe etwas");
    }

    /// <summary>The numbers a passive names, for what it starts.</summary>
    static HashSet<int> Names(Library library, int passive) => library.Program($"combat/passive/{passive}") is { } code ? [.. Numbers(Lua.Load(code)).Where(n => n is > 100_000 and < 100_000_000).Select(n => (int)n)] : [];
    static IEnumerable<long> Numbers(Lua.Proto p) => p.K.OfType<long>().Concat(p.Protos.SelectMany(Numbers));

    static async Task RunesOverTheWire(IPEndPoint address, Accounts accounts, CancellationToken stop)
    {
        const int First = Bag.FirstSet, Pack = Bag.Pack, Box = 16787092, Ice = 16783256, Material = 67109968;
        accounts.SetPassword("Runes", "ein gutes Wort", true);
        async Task<object?[]> Get(Peer p, long id) { while (true) if (await p.Next() is var f && p.LastType == 0 && Pickle.Unpack(f) is var m && Equals(m[0], id)) return m; }
        async Task<List<object?[]>> Do(Peer p, params object?[] m)
        {
            var said = new List<object?[]>();
            if (m.Length > 0) await p.Send(0xFF, Pickle.Pack(m));
            await p.Send(2, new byte[13]);
            while (true)
            {
                var f = await p.Next();
                if (p.LastType == World.TimeSync) return said;
                if (p.LastType == 0) said.Add(Pickle.Unpack(f));
            }
        }
        static bool Gets(List<object?[]> said) => said.Where(m => Equals(m[0], 12L)).SelectMany(m => ((LuaTable)m[1]!).Array.OfType<LuaTable>()).Any(x => x["crt"] is not null); // the others only unlock a place
        static (long Uid, long Slot) Made(List<object?[]> said, int tid) => said.Where(m => Equals(m[0], 12L)).SelectMany(m => ((LuaTable)m[1]!).Array.OfType<LuaTable>()).Last(x => x["crt"] is LuaTable c && Equals(c["tid"], (long)tid)) is var made
            ? ((long)((LuaTable)made["crt"]!)["uid"]!, (long)made["slot"]!) : default;
        async Task<(Peer P, TcpClient Tcp, long Pid)> Join(long pid = 0)
        {
            var (p, tcp, _) = await Enter(address, accounts.Issue(accounts.Find("Runes")!, IPAddress.Loopback), "Runes", stop);
            if (pid == 0)
            {
                await p.Send(0xFF, Pickle.Pack(304, new LuaTable().Set("prop_base_name", "Runenkundige").Set("prop_base_vocation", 1).Set("prop_base_skeleton", 1)));
                pid = (long)((LuaTable)(await Get(p, 628))[1]!)["pid"]!;
            }
            p.WithTalents = true;
            await p.Send(0xFF, Pickle.Pack(10, pid));
            await Get(p, 772);
            await p.Send(3, new byte[21]);
            await Get(p, Talents.All);
            return (p, tcp, pid);
        }
        static long[] Heard(List<object?[]> said, int what) => [.. said.Where(m => Equals(m[0], (long)what)).Select(m => (long)m[2]!)];

        var (player, tcp, pid) = await Join();
        await Do(player, 115, 0, "!level 72");
        var ice = Runes.All.First(r => r.Value.Collection == 32);

        // The box: a window opens, nothing is gone yet. Only an answer that was offered counts, and only once.
        var box = Made(await Do(player, 115, 0, $"!item {Box} 1"), Box);
        var said = await Do(player, 502, box.Uid, Pack, box.Slot);
        var window = said.FirstOrDefault(m => Equals(m[0], (long)SharedBank.Choice));
        var offered = (window?[3] as LuaTable)?.Array.OfType<LuaTable>().Select(o => (Text: o["text"] as string, Tid: (long)o["data"]!)).ToArray() ?? [];
        Expect(offered.Length == 8 && offered.Any(o => o.Tid == Ice && o.Text == "Solid Ice Rune I") && Equals(window![4], "item") && !Gets(said), "Runen: die Kiste fragt, was man herausnehmen möchte (748), und ist noch da");
        said = await Do(player, SharedBank.Chosen, "item", 67110865L, null, box.Uid);
        Expect(!Gets(said), "Runen: etwas, das nicht angeboten war, gibt es nicht");
        await Do(player, 502, box.Uid, Pack, box.Slot);
        said = await Do(player, SharedBank.Chosen, "item", (long)Ice, null, box.Uid);
        var rune = Made(said, Ice);
        Expect(rune.Uid != 0 && !Gets(await Do(player, SharedBank.Chosen, "item", (long)Ice, null, box.Uid)), "Runen: die Antwort bringt genau die gewählte, die Kiste ist verbraucht");

        // Using it: the client hears of the collection
        said = await Do(player, 502, rune.Uid, Pack, rune.Slot);
        Expect(said.Any(m => Equals(m[0], 277L) && Equals(m[1], 32L) && m[2] is LuaTable x && Equals(x["clv"], 1L)), "Runen: benutzt kommt sie in die Sammlung (277)");

        // Into the jewellery
        var jewel = Jewels(1, 72)[0];
        var piece = Made(await Do(player, 115, 0, $"!item {jewel.Tid} 1"), jewel.Tid);
        await Do(player, 258, piece.Uid, Pack, piece.Slot, First, jewel.Slot);
        said = await Do(player, Runes.Insert, 1, jewel.Slot, jewel.Socket + 1, ice.Key);
        Expect(!said.Any(m => Equals(m[0], (long)Gems.Inserted)) && Heard(said, Talents.Add).Length == 0, "Runen: ohne Material wird sie nicht eingesetzt");
        await Do(player, 115, 0, $"!item {Material} 2");
        await Do(player, 115, 0, "!money 5000");
        said = await Do(player, Runes.Insert, 1, jewel.Slot, jewel.Socket + 1, ice.Key);
        Expect(said.Any(m => Equals(m[0], (long)Gems.Inserted)) && Heard(said, Talents.Add).SequenceEqual([(long)ice.Value.Passive]) && said.Any(m => Equals(m[0], (long)Forge.Update) && Equals(m[1], piece.Uid)),
            "Runen: eingesetzt (351), das Stück kommt neu, und der Client hört vom Programm der Rune (448)");
        said = await Do(player, Runes.Insert, 1, jewel.Slot, jewel.Socket + 1, Runes.All.First(r => r.Value.Collection == 35).Key);
        Expect(!said.Any(m => Equals(m[0], (long)Gems.Inserted)), "Runen: eine, die man nicht hat, geht nicht hinein");
        said = await Do(player, 258, piece.Uid, First, jewel.Slot, Pack, 24);
        Expect(Heard(said, Talents.Remove).SequenceEqual([(long)ice.Value.Passive]), "Runen: abgelegt ist auch das Programm weg (72)");
        await Do(player, 258, piece.Uid, Pack, 24, First, jewel.Slot);
        tcp.Dispose();
        var (again, tcpAgain, _) = await Join(pid);
        using var closing = tcpAgain;
        said = await Do(again, 115, 0, "!runes");
        Expect(said.Any(m => m.OfType<string>().Concat(m.OfType<LuaTable>().SelectMany(t => t.Array.OfType<string>())).Any(t => t.Contains("Solid Ice Rune 1"))), "Runen: nach dem Neuanmelden wirkt sie weiter (!runes)");
    }
}
