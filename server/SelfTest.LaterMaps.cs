using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace CloudriseReborn;

static partial class SelfTest
{
    const string WithoutMaps = "kartenlos"; // players of these accounts do not count as having the maps of a later version

    /// <summary>Two small games made here: the first knows a map only by name, the second has it. Nothing of a real game is needed.</summary>
    static void LaterMapRules(string dir)
    {
        // What the tables of this client know no more goes on as it was
        Expect(Combat.Fighter(300)[1] > Combat.Fighter(290)[1] && Combat.Fighter(375)[1] > 1.1 * Combat.Fighter(330)[1] && Combat.Fighter(375)[0] / Stats.Fitting(Levels.Last, 375) is > 0.05 and < 0.2,
            "Later maps: enemies beyond 290 grow on together with the equipment");
        static double Best(int level) => Equips.All.Where(t => Equips.Of(t) is { Pvp: false, Quality: >= 4 } k && k.Level == level).Order().Take(200).SelectMany(t => Equips.Draw(t) is var (basic, random) ? basic.Concat(random) : []).Where(v => v.Prop == "prop_num_add_vit").Select(v => (double)v.Amount).DefaultIfEmpty().Max();
        if (Best(315) is > 0 and var known && Best(375) is var beyond) Expect(beyond > known * 1.1 && beyond < known * 2, $"Later maps: equipment of level 375 has values as well ({known:0} at 315, {beyond:0})");
        static byte[] T(string s) => Encoding.Latin1.GetBytes(s);
        string root = Path.Combine(dir, "spiele");
        string Client(string name, Dictionary<string, byte[]> files)
        {
            string client = Path.Combine(root, name), data = Path.Combine(client, "data");
            foreach (var folder in new[] { "data", "bin64", "tools" }) Directory.CreateDirectory(Path.Combine(client, folder));
            File.WriteAllText(Path.Combine(client, "bin64", "gujianol.exe"), name);
            File.WriteAllText(Path.Combine(client, "tools", "editor.exe"), name);
            var list = files.Select(f => (Sha: Convert.ToHexStringLower(SHA1.HashData(f.Value)), f.Key, f.Value)).ToArray();
            ArchiveFiles.Write(data, 0, 99, [.. list.DistinctBy(l => l.Sha).Select(l => (l.Sha, (Func<byte[]>)(() => ArchiveFiles.Wrap(l.Value))))]);
            File.WriteAllBytes(Path.Combine(data, "_index"), ArchiveFiles.Wrap(ArchiveFiles.Extend([], list.Select(l => (l.Sha, l.Key)))));
            return client;
        }

        // The form of a file: one and more blocks, a full one, nothing at all
        var random = new Random(5);
        bool same = true;
        foreach (int size in new[] { 0, 1, 5000, 0x40000, 0x40001, 0x80000, 0x80001, 1_300_000 })
        {
            var content = new byte[size];
            random.NextBytes(content);
            same &= ArchiveFiles.Unwrap(ArchiveFiles.Wrap(content)).AsSpan().SequenceEqual(content);
        }
        Expect(same && ArchiveFiles.Checksum("123456789"u8) == 0xBB3D, "Later maps: a file comes out of its blocks as it went in");
        var many = Client("viele", Enumerable.Range(0, 4500).ToDictionary(i => $"asset/v/{i:0000}.bin", BitConverter.GetBytes));
        var all = new GameArchive(many);
        Expect(Directory.GetFiles(Path.Combine(many, "data"), "data*").Length == 2 && all.Names.Count() == 4500 && Enumerable.Range(0, 4500).All(i => BitConverter.ToInt32(all.Read($"asset/v/{i:0000}.bin")) == i),
            "Later maps: more files than one archive can list go into two");

        var first = new Dictionary<string, byte[]>
        {
            ["asset/hmaps/m1/info.block"] = T("m1"), ["asset/hmaps/m2/info.block"] = T("m2"), ["asset/models/a/old.model"] = T("old"), ["asset/models/a/bare.model"] = T("bare"), ["asset/textures/ground.dds"] = T("ground"),
            ["asset/models/building/m99/floor.model"] = T("floor"), ["asset/models/building/m99/floor.hkt"] = [], ["asset/models/a/other.model"] = T("first"),
        };
        var second = new Dictionary<string, byte[]>(first)
        {
            ["asset/hmaps/m99/info.block"] = T("m99"), ["asset/hmaps/m98/info.block"] = T("m98"), ["asset/hmaps/m2#deep/info.block"] = T("below m2"), ["asset/maps/m2/more.dds"] = T("more"), ["asset/maps/m99/params.xml"] = T("air"), ["asset/maps/textures/surface/sand.dds"] = T("sand"), ["asset/hmaps/m99/0_0.block"] = T("heights"),
            ["asset/maps/m99/elems.xml"] = T("<file index=\"0\">models\\n\\New_01.model</file><file>models\\a\\bare.model</file><file>models\\a\\other.model</file><file>models\\none.model</file>"),
            ["asset/models/n/New_01.model"] = T("\0\0\u0012textures\\n\\New_d.tga\0\0..\\n\\part.mtl\0"), ["asset/models/n/New_01.hkt"] = T("body"), ["asset/textures/n/New_d.dds"] = T("picture"), ["asset/models/n/part.mtl"] = T("part"),
            ["asset/models/a/bare.hkt"] = T("its body"), ["asset/models/building/m99/floor.hkt"] = T("a body at last"), ["asset/models/a/other.model"] = T("second"), ["asset/models/n/unused.model"] = T("nobody"),
        };
        string[] expected = ["asset/hmaps/m2#deep/info.block", "asset/hmaps/m99/0_0.block", "asset/hmaps/m99/info.block", "asset/maps/m2/more.dds", "asset/maps/m99/elems.xml", "asset/maps/m99/params.xml", "asset/maps/textures/surface/sand.dds", "asset/models/a/bare.hkt", "asset/models/building/m99/floor.hkt",
            "asset/models/n/New_01.hkt", "asset/models/n/New_01.model", "asset/models/n/part.mtl", "asset/textures/n/New_d.dds"];
        string west = Client("west", first), later = Client("spaeter", second), target = Path.Combine(root, "kopie");
        string[] named = ["m1", "m2", "m2#deep", "m99", "m99#gone", "m50", ""];
        // Both folders of the launcher: the game itself or the one WeGame keeps it in, and never the western version by mistake
        string china = Client(Path.Combine("rail_apps", "china"), new() { ["data/tables/maps/14/actors.tab"] = T("x") }), notes = Path.Combine(root, "merkt");
        Expect(Original.Remember(west, notes) == Original.WrongGame && Original.Remember(Path.Combine(root, "nirgends"), notes) == Original.NoGame && Original.Remember("", notes) == Original.NoGame && Original.Find("", notes) is null,
            "Second game: a folder without it is refused");
        Expect(Original.Remember($"\"{Path.GetDirectoryName(china)}\" ", notes) == 0 && Original.Find("", notes) == Path.GetFullPath(china) && Original.Remember(china + Path.DirectorySeparatorChar, notes) == 0 && Original.Find("", notes) == Path.GetFullPath(china)
            && Original.Find("off", notes) is null && Original.Find(west, notes) == west && Original.Remember("off", notes) == 0 && Original.Find("", notes) is null, "Second game: the chosen folder is found again, data/server.json comes first");
        var said = new List<string>();
        string Sum(string client) => string.Join(",", Directory.GetFiles(client, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal).Select(f => Path.GetFileName(f) + Convert.ToHexString(SHA1.HashData(File.ReadAllBytes(f)))));
        var (before, beforeToo) = (Sum(west), Sum(later));
        var made = ClientCopy.Make(west, later, target, said.Add, named, 0);
        Expect(made is { Archives: 1 } && made.Maps.SequenceEqual(["m2#deep", "m99"]) && made.Files == expected.Length, $"Later maps: only what the first game knows by name is added, a map and another form of one, with {made?.Files} files");
        var (copy, lists, source) = (new GameArchive(target), new GameArchive(west), new GameArchive(later));
        var added = copy.Names.Where(n => lists.ShaOf(n) != copy.ShaOf(n)).Order(StringComparer.Ordinal).ToArray();
        Expect(added.SequenceEqual(expected) && expected.All(n => copy.Read(n).AsSpan().SequenceEqual(second[n])), "Later maps: what the map needs is in, also what its pieces name, a missing body and the repaired floor");
        Expect(first.Keys.Except(expected).All(n => copy.Read(n).AsSpan().SequenceEqual(first[n])) && !copy.Lists("asset/hmaps/m98/info.block") && !copy.Lists("asset/models/n/unused.model"),
            "Later maps: everything else stays as the first game has it");
        Expect(File.Exists(Path.Combine(target, "bin64", "gujianol.exe")) && !Directory.Exists(Path.Combine(target, "tools")) && ClientFolder.IsClient(target) && ClientCopy.OriginOf(target) == Path.GetFullPath(west) && ClientCopy.OriginOf(west) == west,
            "Later maps: the copy is a game of its own and knows where it comes from");
        var archive = new ClientArchive(target);
        Expect(archive.IsAdded("asset/hmaps/m99/info.block") && !archive.IsAdded("asset/hmaps/m1/info.block") && !new ClientArchive(west).IsAdded("asset/hmaps/m1/info.block"), "Later maps: the export can tell what has been added");
        Expect(ClientCopy.Make(west, later, target, said.Add, named, 0) is { } again && again.Files == made!.Files && Sum(west) == before && Sum(later) == beforeToo, "Later maps: made once more it is the same, and both games are as they were");
        Expect(ClientCopy.Make(west, later, Path.Combine(west, "kopie"), said.Add, named, 0) is null && ClientCopy.Make(west, later, Path.Combine(later, "data"), said.Add, named, 0) is null
            && ClientCopy.Make(west, later, target, said.Add, ["m1"], 0) is null && ClientCopy.Make(west, later, target, said.Add, named, long.MaxValue / 2) is null, "Later maps: not inside of a game, not without need and not on a full disk");
    }

    static async Task LaterMapTrip(string dir, Accounts accounts, CancellationToken all)
    {
        const int Plateau = 16, City = 14; // any map does for the test, as long as it counts as one of the later ones
        const string There = "asset/hmaps/only-a-test/info.block";
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(all);
        var really = Travel.Later;
        Travel.Later = new Dictionary<int, string>(really) { [Plateau] = There };
        var game = new Game(dir, accounts);
        var listener = new TcpListener(IPAddress.Loopback, 0);
        _ = Program.Serve(listener, game, stop.Token);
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
        static async Task<List<object?[]>> Arrive(Peer p) { await Get(p, 772); await p.Send(World.ClientEnter, new byte[21]); return await Until(p); }
        async Task<(Peer P, TcpClient Tcp, long Pid)> Join(string account, long pid = 0)
        {
            if (accounts.Find(account) is null) accounts.SetPassword(account, "ein gutes Wort", true);
            var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find(account)!, IPAddress.Loopback), account, all);
            if (pid == 0)
            {
                await Say(p, 304, new LuaTable().Set("prop_base_name", account).Set("prop_base_vocation", 1).Set("prop_base_skeleton", 1));
                pid = (long)((LuaTable)(await Get(p, 628))[1]!)["pid"]!;
            }
            await Say(p, 10, pid);
            return (p, tcp, pid);
        }
        static bool Asks(List<object?[]> said) => said.Any(m => m is [(long)World.InvokeClient, "SYSTEM", "DoClientEnvScript", string text, ..] && text.Contains(There) && text.Contains("RemoteInvokeToServer"));
        static bool Tells(List<object?[]> said, string words) => said.Any(m => m.Any(v => v is string s && s.Contains(words, StringComparison.Ordinal)));
        static Task Answer(Peer p, params object?[] maps) { var has = new LuaTable(); has.Array.AddRange(maps); return Say(p, Game.InvokeServer, "scripts/cloudrise/later_maps.lua", "Has", has); }

        var (a, tcp, pid) = await Join(WithoutMaps + "1");
        using var closing = tcp;
        Expect(Asks(await Arrive(a)), "Later maps: the server asks a client which of them it has");
        var c = game.PlayerForTest(pid)!;
        int at = c.Place.Map;
        await Say(a, 115, 0, $"!map {Plateau}");
        Expect(Tells(await Until(a), "does not have the map") && c.Place.Map == at, "Later maps: nobody goes where his game has no map");
        await Answer(a, (long)Plateau, 1L, "x", -5L);
        await Until(a);
        await Say(a, 115, 0, $"!map {Plateau}");
        await Arrive(a);
        Expect(c.Place.Map == Plateau && c.LaterMaps!.SetEquals([Plateau]), "Later maps: with the map the way is open");
        // He signs out there and comes back with a game that does not have it
        tcp.Close();
        for (int i = 0; i < 100 && game.PlayerForTest(pid) is not null; i++) await Task.Delay(50, all);
        var (b, tcp2, _) = await Join(WithoutMaps + "1", pid);
        using var closing2 = tcp2;
        await Arrive(b);
        Expect(game.PlayerForTest(pid)!.Place.Map == City, "Later maps: whoever was there last and no longer has the map begins in Cloudrise");
        Travel.Later = really;
        stop.Cancel();
    }
}
