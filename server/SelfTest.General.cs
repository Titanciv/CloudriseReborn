using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>The functions of the General page: who has which, sitting down, another pose, the ways of the talismans and back, the journey, and what comes from the guild.</summary>
static partial class SelfTest
{
    static async Task<bool> GeneralPart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cloudrise-selftest-" + Guid.NewGuid().ToString("N"));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(150));
        try
        {
            Directory.CreateDirectory(dir);
            GeneralRules();
            await GeneralPage(dir, new Accounts(dir), stop.Token);
            Console.WriteLine("Teil Allgemein bestanden");
            return true;
        }
        catch (Exception e) { Console.WriteLine("Teil Allgemein FEHLGESCHLAGEN: " + e); return false; }
        finally { stop.Cancel(); if (Directory.Exists(dir)) try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static void GeneralRules()
    {
        int[] classes = [0, 1, 2, 3, 4, 5, 6, 7, 9];
        string[] places = ["临魁舟", "酩酊坊", "沉璧渊", "妙成山", "擎香海", "杳冥涧", "淇奥台", "信芳圃", "淇奥台"];
        Expect(classes.Zip(places).All(x => General.Knows(General.TalismanOf(x.First)) && Travel.Stations.TryGetValue(General.SchoolOf(x.First), out var s) && (Travel.SpotOf(General.SchoolOf(x.First))[0] == x.Second || Travel.TitleOf(s.Map)[0] == x.Second)),
            "General: the talisman of every class leads to the place its text names");
        Expect(General.Reaches(3) && General.Reaches(6) && !General.Reaches(HomeRules.Map) && !General.Reaches(1028) && Travel.Maps.Keys.Where(General.Reaches).All(m => General.GoalOf(m, null)?.Map == m), "General: the journey reaches the maps in the open and no dungeon");
        Expect(General.GoalOf(6, "XianYouJi") is { Map: 6 } market && General.GoalOf(6, "LanTaoShuiJia") is { Map: 6 } water && market != water && General.GoalOf(17, "JiuLongTan") is { Map: 17 } && General.GoalOf(6, "nowhere") == General.GoalOf(6, null) && General.GoalOf(99999, null) is null,
            "General: the places with a button of their own on the world map");
        long now = 1_798_800_000_123;
        for (long stamp = now - 20, i = 0; i < 12; i++, now += 5000)
        {
            long next = General.PoseAfter(stamp, now);
            if (next > now || now - next >= General.Poses || next % General.Poses != (stamp + 1) % General.Poses) throw new Exception($"General: pose {next} after {stamp} at {now}");
            stamp = next;
        }
        Expect(General.PoseAfter(0, now) % General.Poses == 1, "General: one pose after the other, and each begins now");
        Expect(General.RestOf(1511, false) == 600_000 && General.RestOf(1511, true) == 420_000 && General.RestOf(General.Journey, false) == 5_400_000 && General.RestOf(General.Journey, true) == 3_600_000 && General.RestOf(General.Mark, true) == 300_000,
            "General: how long they rest, and what the talent of the guild saves");
        if (Library.Open() is { } real)
            Expect(real.Program($"combat/skill/{General.SitDown}") is not null && real.Row("skill", General.SitDown) is not null && real.Row("skill", General.GetUp) is not null && real.Row("buff", General.Sitting) is not null, "General: the client's program for sitting is there with its rows");
    }

    static async Task GeneralPage(string dir, Accounts accounts, CancellationToken all)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(all);
        var game = new Game(dir, accounts);
        var listener = new TcpListener(IPAddress.Loopback, 0);
        var serve = Program.Serve(listener, game, stop.Token);
        _ = game.RunWorld(stop.Token);

        static Task Say(Peer p, params object?[] m) => p.Send(0xFF, Pickle.Pack(m));
        static async Task<object?[]> Get(Peer p, long id) { while (true) if (await p.Next() is var f && p.LastType == 0 && Pickle.Unpack(f) is var m && Equals(m[0], id)) return m; }
        static async Task<(List<object?[]> Said, List<byte[]> Frames)> Until(Peer p)
        {
            var said = new List<object?[]>();
            var frames = new List<byte[]>();
            await p.Send(World.ClientTimeSync, new byte[13]);
            while (true)
            {
                var f = await p.Next();
                if (p.LastType == World.TimeSync) return (said, frames);
                if (p.LastType == 0) said.Add(Pickle.Unpack(f));
                else frames.Add(f);
            }
        }
        static async Task<List<object?[]>> Do(Peer p, params object?[] m) { await Say(p, m); return (await Until(p)).Said; }
        static async Task<List<object?[]>> Arrive(Peer p) { await Get(p, 772); await p.Send(World.ClientEnter, new byte[21]); return (await Until(p)).Said; }
        static bool Hears(List<object?[]> said, string part) => said.Any(m => m[0] is 378L && m[3] is string s && s.Contains(part, StringComparison.Ordinal));
        static int[] Listed(List<object?[]> said) => [.. ((LuaTable)said.Single(m => m[0] is 587L)[1]!).Array.OfType<LuaTable>().Select(r => (int)(long)r.Array[0]!).Where(id => General.Knows(id)).Order()];
        static bool Loads(List<object?[]> said) => said.Any(m => m[0] is 772L);
        async Task<(Peer P, TcpClient Tcp, long Pid, Connection C)> Join(string account, int vocation, bool admin)
        {
            accounts.SetPassword(account, "ein gutes Wort", admin);
            var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find(account)!, IPAddress.Loopback), account, all);
            p.WithMall = p.WithBounties = true;
            await Say(p, 304, new LuaTable().Set("prop_base_name", account).Set("prop_base_vocation", vocation).Set("prop_base_skeleton", 1));
            long pid = (long)((LuaTable)(await Get(p, 628))[1]!)["pid"]!;
            await Say(p, 10, pid);
            return (p, tcp, pid, null!);
        }
        // The new things around a player: everything from our own range of numbers
        static long[] Called(Peer p) => [.. p.Around.Where(General.IsCalled)];
        async Task<long> Appears(Peer p)
        {
            for (int i = 0; i < 100 && Called(p).Length == 0; i++) { await Task.Delay(30, all); await Until(p); }
            return Called(p).SingleOrDefault();
        }

        var (a, tcpA, pidA, _) = await Join("Wanderin", 1, true);
        using var closingA = tcpA;
        var first = await Arrive(a);
        var c = game.PlayerForTest(pidA)!;
        Expect(Listed(first).SequenceEqual([General.Pose, General.TalismanOf(1)]), $"General: a new character has another pose and the talisman of the class ({string.Join(", ", Listed(first))})");
        Expect(first.Any(m => m is [744L, _, LuaTable t, ..] && t["\0\0MapTranspot.3.IsOpen"] is true), "General: the world map hears which maps are open");
        var (b, tcpB, pidB, _) = await Join("Begleiter", 2, false);
        using var closingB = tcpB;
        await Arrive(b);
        var d = game.PlayerForTest(pidB)!;
        var (x, tcpX, pidX, _) = await Join("Fremder", 3, false);
        using var closingX = tcpX;
        await Arrive(x);

        // A level brings more, without a new map
        await Do(a, 115, 0, $"!level {General.JourneyLevel - Levels.First + 1}");
        object?[] Walking() => [97, new LuaTable().Set("x", c.Place.X).Set("y", c.Place.Y).Set("z", c.Place.Z)];
        var news = new List<object?[]>();
        for (int i = 0; i < 100 && !news.Any(m => m is [277L, (long)General.Journey, ..]); i++) { await Task.Delay(50, all); news.AddRange(await Do(a, Walking())); }
        if (c.Items!.Level < General.JourneyLevel) throw new Exception($"General: level {c.Items.Level} is too low for the test");
        Expect(news.Any(m => m is [277L, (long)General.Sit, LuaTable, 0L]) && news.Any(m => m is [277L, (long)General.Journey, LuaTable, 0L]), "General: sitting and the journey come with a level");

        // All three on one map
        await Say(a, 115, 0, "!map 6");
        await Arrive(a);
        foreach (var (p, name) in new[] { (b, "Begleiter"), (x, "Fremder") }) { await Do(a, 115, 0, $"!summon {name}"); await Arrive(p); }
        await Say(a, 195, pidB);
        var box = (LuaTable)((LuaTable)(await Get(b, 656))[1]!).Array[0]!;
        await Say(b, 24, box["msg_id"], 0);
        await Get(a, 572); await Get(b, 572);

        // Another pose: the next one each time, for everybody around
        static bool Poses(byte[] f, long pid, out long stamp)
        {
            stamp = 0;
            for (long now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), t = now + 50; t > now - 20_000; t--) if (f.AsSpan().SequenceEqual(World.Posed(pid, false, t, 0))) { stamp = t; return true; }
            return false;
        }
        await Say(a, 85, General.Pose);
        long one = 0, two = 0;
        foreach (var f in (await Until(a)).Frames) if (Poses(f, pidA, out long s)) one = s;
        foreach (var f in (await Until(x)).Frames) if (Poses(f, pidA, out long s)) two = s;
        Expect(one != 0 && one == two && one % General.Poses == 1, "General: another pose, and the others see the same");

        // Sitting down, and the second press gets up. That it heals shows in the buff: outside a fight a player is healthy here anyway
        var fight = game.FightForTest;
        if (Library.Open() is not null && fight.HasProgram(General.SitDown))
        {
            await Do(a, 85, General.Sit);
            Expect(await Comes(() => fight.Carries(pidA, General.Sitting)), "General: sits down");
            await Task.Delay(600, all);
            await Do(a, 85, General.Sit);
            Expect(await Comes(() => !fight.Carries(pidA, General.Sitting)), "General: the same button gets up again");
            await Task.Delay(600, all);
            await Do(a, 85, General.Sit);
            Expect(await Comes(() => fight.Carries(pidA, General.Sitting)), "General: and down once more");
            for (int i = 0; i < 40 && fight.Carries(pidA, General.Sitting); i++)
            {
                c.Place = c.Place with { X = c.Place.X + 20 };
                await Do(a, Walking());
                await Task.Delay(50, all);
            }
            Expect(!fight.Carries(pidA, General.Sitting), "General: the first steps end it as well");
        }
        else Console.WriteLine("     without the programs of the client: sitting down is left out");

        // The talisman of the class: a way for the group, and one back
        var before = c.Place;
        await Do(a, 85, General.TalismanOf(1));
        long way = await Appears(a);
        Expect(way != 0 && await Appears(b) == way, "General: the talisman opens a way, and the group sees it");
        await Until(x);
        Expect(Called(x).Length == 0, "General: a stranger does not");
        Expect(!Loads(await Do(x, 11, way)), "General: and cannot use it");
        d.Place = d.Place with { X = d.Place.X + 3000 };
        Expect(!Loads(await Do(b, 11, way)), "General: not from afar");
        d.Place = before;
        await Say(b, 11, way);
        await Arrive(b);
        var school = Travel.Stations[General.SchoolOf(1)];
        Expect(d.Place.Map == school.Map && await Appears(b) == General.BackUid, "General: it leads to the place of the class, and one back stands there");
        d.Place = d.Place with { X = d.Place.X + 4000 };
        Expect(!Loads(await Do(b, 11, General.BackUid)) && d.Back is not null, "General: the way back is not open from afar");
        await Say(a, 11, way);
        var there = await Arrive(a);
        Expect(c.Place.Map == school.Map && await Appears(a) == General.BackUid && Listed(there).Contains(General.Journey), "General: the one who opened it goes the same way");
        await Say(a, 11, General.BackUid);
        await Arrive(a);
        Expect(c.Place.Map == before.Map && Math.Abs(c.Place.X - before.X) < 1 && Math.Abs(c.Place.Y - before.Y) < 1 && c.Back is null && Called(a).Length == 0, "General: back where the talisman was used, and nothing is left of the way");
        Expect(Called(a).Length == 0 && !(await Do(a, 85, General.TalismanOf(1))).Any(m => m[0] is 454L), "General: the talisman rests for a while");

        // The journey: the button opens the map, a click on a map travels there, then it rests
        Expect((await Do(a, 85, General.Journey)).Any(m => m is [714L, "Map", "OpenMap", 1L]), "General: the journey opens the map of the world");
        Expect(Hears(await Do(a, Game.InvokeServer, "scripts/collection/map_transport.lua", "OnPlayerClickSceneIcon", 1028, null, null, false), "No travel point"), "General: it does not lead into a dungeon");
        await Say(a, Game.InvokeServer, "scripts/collection/map_transport.lua", "OnPlayerClickSceneIcon", 17, "JiuLongTan", "17_JiuLongTan", false);
        await Arrive(a);
        Expect(c.Place.Map == 17, "General: a click on a map travels there");
        Expect(!Loads(await Do(a, Game.InvokeServer, "scripts/collection/map_transport.lua", "OnPlayerClickSceneIcon", 3)), "General: then the journey rests");
        Expect(Hears(await Do(x, Game.InvokeServer, "scripts/collection/map_transport.lua", "OnPlayerClickSceneIcon", 3), "cannot use this function") , "General: somebody of a low level cannot travel like that");

        // Home: two more talismans, and the portal there leads back, with the mark as often as one likes
        int planet = HomeRules.IsPlanet(101) ? 101 : throw new Exception("planet 101 is missing");
        if (game.HomesForTest.Buy("Wanderin", pidA, "Wanderin", planet, 3, "Blauberg") is null) throw new Exception("no home for the test");
        news.Clear();
        for (int i = 0; i < 100 && !news.Any(m => m is [277L, (long)General.Mark, ..]); i++) { await Task.Delay(50, all); news.AddRange(await Do(a, Walking())); }
        Expect(news.Any(m => m is [277L, (long)General.Home, ..]) && news.Any(m => m is [277L, (long)General.Mark, ..]), "General: a home brings the talismans that lead there");
        before = c.Place;
        await Do(a, 85, General.Mark);
        way = await Appears(a);
        await Say(a, 11, way);
        await Arrive(a);
        Expect(c.Place.Map == HomeRules.Map && c.Back is { Lasts: true }, "General: the way home");
        var gate = HomeRules.Npcs.Where(n => n.Map == HomeRules.Map && n.Npc.Tid == HomeRules.WorldPortal).Select(n => n.Npc).MinBy(n => Math.Pow(n.X - c.Place.X, 2) + Math.Pow(n.Y - c.Place.Y, 2))!;
        c.Place = c.Place with { X = gate.X, Y = gate.Y, Z = gate.Z };
        await Say(a, 11, gate.Uid);
        await Arrive(a);
        Expect(c.Place.Map == before.Map && Math.Abs(c.Place.X - before.X) < 1 && c.Back is { Lasts: true }, "General: the portal at home leads back to the mark, which stays");

        // From the guild: its chest and its members
        var office = Travel.Maps.Keys.SelectMany(m => Shops.On(m).Where(s => s.Shop == Shops.Guild).Select(s => (Map: m, s.Npc))).First();
        await Do(a, 115, 0, "!money 100000");
        await Say(a, 115, 0, $"!map {office.Map}"); await Arrive(a);
        c.Place = c.Place with { X = office.Npc.X, Y = office.Npc.Y, Z = office.Npc.Z };
        await Do(a, 554, "Wolken", 0, 4);
        await Do(a, 115, 0, "!guild exp 2000000");
        await Do(a, 115, 0, "!guild tokens 5000");
        await Do(a, 351, GuildRules.CallsChest);
        await Do(a, 351, GuildRules.CallsMembers);
        news.Clear();
        for (int i = 0; i < 100 && !news.Any(m => m is [277L, (long)General.Call, ..]); i++) { await Task.Delay(50, all); news.AddRange(await Do(a, Walking())); }
        Expect(news.Any(m => m is [277L, (long)General.Chest, ..]) && news.Any(m => m is [277L, (long)General.Call, ..]), "General: two more come with talents of the guild");
        Expect(Hears(await Do(a, 85, General.Call), "Nobody of your guild"), "General: nobody to call yet");
        double scale = Game.CastScale;
        try
        {
            Game.CastScale = 0.05;
            await Do(a, 85, General.Chest);
            long chest = await Appears(a);
            Expect(chest != 0 && (await Do(a, 11, chest)).Any(m => Equals(m[0], (long)Guilds.BankAll)), "General: the chest of the guild comes, and opens");
            await Do(a, 115, 0, "!level 30 Begleiter"); // a guild takes nobody below level 10
            await Say(a, 534, pidB);
            var asked = (LuaTable)((LuaTable)(await Get(b, 656))[1]!).Array[0]!;
            await Say(b, 433, pidA, 0, asked["msg_id"]);
            await Until(b);
            await Do(a, 85, General.Call);
            var call = (LuaTable)((LuaTable)(await Get(b, 656))[1]!).Array[0]!;
            Expect(call["tag"] is "scene", "General: whoever is called is asked");
            await Say(b, 24, call["msg_id"], 0);
            await Arrive(b);
            Expect(d.Place.Map == c.Place.Map && Math.Abs(d.Place.X - c.Place.X) < 1, "General: and comes to the caller");
        }
        finally { Game.CastScale = scale; }
        stop.Cancel();
        await serve;
    }
}
