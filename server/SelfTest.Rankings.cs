using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>The window with the rankings: what is kept, what the client gets, and a run through a dungeon that counts.</summary>
static partial class SelfTest
{
    static async Task<bool> RankingPart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cloudrise-selftest-" + Guid.NewGuid().ToString("N"));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(150));
        try
        {
            Directory.CreateDirectory(dir);
            RankingRules(Path.Combine(dir, "kept"));
            Rankings.Open(dir);
            var accounts = new Accounts(dir);
            var game = new Game(dir, accounts);
            var listener = new TcpListener(IPAddress.Loopback, 0);
            _ = Program.Serve(listener, game, stop.Token);
            _ = game.RunWorld(stop.Token);
            await RankingsOverTheWire(game, listener, accounts, dir, stop.Token);
            stop.Cancel();
            await game.Closed(TimeSpan.FromSeconds(3));
            Console.WriteLine("Teil Ranglisten bestanden");
            return true;
        }
        catch (Exception e) { Console.WriteLine("Teil Ranglisten FEHLGESCHLAGEN: " + e); return false; }
        finally { stop.Cancel(); Rankings.Open(Path.Combine(dir, "gone")); if (Directory.Exists(dir)) try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static void RankingRules(string dir)
    {
        const int Hard = 3, Normal = 2;
        Directory.CreateDirectory(dir);
        Rankings.Open(dir);
        static Rankings.Member[] Of(params int[] pids) => [.. pids.Select(p => new Rankings.Member(p, $"P{p}", 1))];
        static Rankings.Run Run(int mode, long time, params int[] pids) => new(1001, mode, time, new(2027, 1, 2, 12, 0, 0), Of(pids));
        Expect(Rankings.Runs(1001).Length == 0 && Rankings.FastestRuns().Length == 0 && Rankings.FirstRuns().Length == 0, "Rankings: at first nobody stands in them");
        (int Place, bool First)[] places = [Rankings.Count(Run(Normal, 90_000, 1, 2)), Rankings.Count(Run(Normal, 60_000, 3)), Rankings.Count(Run(Normal, 75_000, 2, 1)), Rankings.Count(Run(Normal, 80_000, 1, 2)), Rankings.Count(Run(Hard, 200_000, 4))];
        Expect(places.SequenceEqual([(1, true), (1, false), (2, false), (2, false), (1, true)]), $"Rankings: the place of every run among its difficulty, and who was the first ({string.Join(' ', places)})");
        string Times() => string.Join(' ', Rankings.Runs(1001).Select(r => $"{r.Mode}:{r.Time / 1000}"));
        Expect(Times() == "3:200 2:60 2:75", $"Rankings: the hardest first, then the fastest, a group once with its best time ({Times()})");
        for (int i = 0; i < 60; i++) Rankings.Count(Run(Normal, 100_000 + i, 100 + i));
        Expect(Rankings.Runs(1001).Count(r => r.Mode == Normal) == 50 && Rankings.Runs(1001)[0].Mode == Hard, "Rankings: of every difficulty the fifty best are kept");

        Rankings.EndWeek("2026-12-24", 7, "Clouds", 120);
        Rankings.EndWeek("2026-12-24", 7, "Clouds", 999);
        Rankings.EndWeek("2026-12-24", 8, "Hills", 300);
        Rankings.EndWeek("2026-12-31", 7, "Clouds", 0);
        Rankings.EndWeek("", 9, "None", 50);
        Rankings.Open(dir);
        Expect(Rankings.Runs(1001).Length == 51 && Rankings.WeekOf("2026-12-24").Select(w => (w.Name, w.Activity)).SequenceEqual([("Hills", 300L), ("Clouds", 120L)]) && Rankings.WeekOf("2026-12-31").Length == 0,
            "Rankings: runs and weeks survive a restart, a week counts once and only with activity");
        for (int i = 0; i < 70; i++) Rankings.EndWeek(new DateTime(2027, 1, 7).AddDays(7 * i).ToString("yyyy-MM-dd"), 7, "Clouds", 1);
        Expect(Rankings.WeekOf("2026-12-24").Length == 0 && Rankings.WeekOf(new DateTime(2027, 1, 7).AddDays(7 * 69).ToString("yyyy-MM-dd")).Length == 1, "Rankings: old weeks go");
        File.WriteAllText(Path.Combine(dir, "rankings.json"), "{ not");
        Rankings.Open(dir);
        Expect(Rankings.Runs(1001).Length == 0, "Rankings: a broken file only means that they begin again");

        var boards = Rankings.Boards(map => $"{map}");
        if (Dungeons.All.Count == 0) { Expect(boards.Length == 5, "Rankings: without dungeons only the other lists"); return; }
        Expect(boards.Select(b => b.Number).Distinct().Count() == boards.Length && Dungeons.All.Where(d => !d.Value.Raid && !Travel.Later.ContainsKey(d.Key) && d.Key is not (1047 or 1064)).All(d => boards.Any(b => b.Number == Rankings.NumberOf(d.Key) && b.Name == $"{d.Key}"))
            && boards.All(b => Math.Abs(b.Width + b.Values.Concat(b.Labels).Sum(c => c.Width)) <= 1.001 && b.Values.Length <= 3 && b.Labels.Length <= 6), $"Rankings: {boards.Length} lists, every small dungeon has one of its own, and all columns fit");
        // Everything else stands in two lists: what is worth most first, and who was the first
        static Rankings.Run Raid(int map, int mode, long time, int hour, params int[] pids) => new(map, mode, time, new(2027, 1, 3, hour, 0, 0), Of(pids));
        foreach (var run in new[] { Raid(1010, 1, 900_000, 1, 1, 2), Raid(1010, 2, 950_000, 2, 1, 2), Raid(1010, 1, 800_000, 3, 3, 4), Raid(1017, 5, 700_000, 4, 5), Raid(1048, 4, 999_000, 5, 6), Raid(1010, 99, 1, 6, 7) }) Rankings.Count(run);
        string Maps(Rankings.Run[] runs) => string.Join(' ', runs.Select(r => $"{r.Map}/{r.Mode}:{r.Members[0].Pid}"));
        Expect(Maps(Rankings.FastestRuns()) == "1048/4:6 1017/5:5 1010/2:1 1010/1:3" && Maps(Rankings.FirstRuns()) == "1010/1:1 1010/2:1 1017/5:5 1048/4:6", $"Rankings: raids by their worth with the fastest group, and by who was first ({Maps(Rankings.FastestRuns())}, {Maps(Rankings.FirstRuns())})");
    }

    static async Task RankingsOverTheWire(Game game, TcpListener listener, Accounts accounts, string dir, CancellationToken stop)
    {
        using var a = await Player(game, listener, accounts, "Ranka", stop);
        using var b = await Player(game, listener, accounts, "Rankb", stop);
        async Task Until(Func<bool> what, string said) { for (int i = 0; i < 100 && !what(); i++) await Task.Delay(50, stop); Expect(what(), said); }
        object?[]? Last(Fighter who, Func<object?[], bool> which) => who.Messages.LastOrDefault(which);
        static bool Calls(object?[] m, string function) => m is [(long)World.InvokeClient, Rankings.Window, string f, ..] && f == function;
        static object?[] Cells(object? row) => ((LuaTable)row!).Array is var cells ? [.. cells] : [];
        // All lists, by number: their group, name and columns
        async Task<Dictionary<long, (string Group, LuaTable List)>> Lists(Fighter who)
        {
            who.Forget();
            await who.Say(Rankings.AskLists);
            await Until(() => who.Got(m => Calls(m, "OnRankHeader")), "Rankings: the window gets its lists");
            var tree = (LuaTable)Last(who, m => Calls(m, "OnRankHeader"))![6]!;
            return tree.Array.Cast<LuaTable>().SelectMany(g => g.Array.Cast<LuaTable>().Select(l => ((string)g["name"]!, l))).ToDictionary(x => (long)x.l["ID"]!, x => x);
        }
        async Task<object?[]> Page(Fighter who, int number, int page = 1)
        {
            who.Forget();
            await who.Say(Rankings.AskPage, number, page);
            await Until(() => who.Got(m => m is [(long)Rankings.Page, ..]), $"Rankings: list {number} comes");
            return Last(who, m => m is [(long)Rankings.Page, ..])!;
        }
        async Task<(bool Found, long Place)> Own(Fighter who, int number)
        {
            who.Forget();
            await who.Say(Game.InvokeServer, Rankings.Script, "GetRankListItemBySubjectUID", number, 0, false, true);
            await Until(() => who.Got(m => Calls(m, "OnUpdateMyRankInfo") && Equals(m[4], (long)number)), $"Rankings: the own place in list {number}");
            var m = Last(who, m => Calls(m, "OnUpdateMyRankInfo"))!;
            return (m[3] is true, (long)m[5]!);
        }
        static string Column(LuaTable list, int i) => ((LuaTable)((LuaTable)list["tableHeaderList"]!).Array[i]!) is var c ? $"{c["index"]}/{c["orderIndex"]}/{c["type"]} {c["text"]} {c["format"]}".TrimEnd() : "";

        await Until(() => game.PlayerForTest(a.Pid) is { InWorld: true } && game.PlayerForTest(b.Pid) is { InWorld: true }, "Rankings: two players");
        var lists = await Lists(a);
        Expect(lists.Count == (Dungeons.All.Count == 0 ? 5 : 19) && lists[Rankings.Levels] is { Group: "Players" } levels && ((LuaTable)levels.List["tableHeaderList"]!)["object_type"] is 0L && Column(levels.List, 0) == "3/1/1 Name" && Column(levels.List, 1) == "8/2/3 Alliance" && Column(levels.List, 2) == "5/3/2 Level"
            && lists[Rankings.BossRush].List is var rush && Column(rush, 2) == "6/3/2 Time TIME_HOUR", $"Rankings: {lists.Count} lists with groups, names and columns");

        await a.Say(115, 0, "!level 30 Ranka");
        await Until(() => game.PlayerForTest(a.Pid)?.Items?.Level is > 20, "Rankings: one of them rises");
        await Task.Delay(1500, stop); // until it is written down
        game.ForgetRankingsForTest();
        var page = await Page(b, Rankings.Levels);
        var rows = ((LuaTable)page[3]!).Array;
        Expect(page is [_, 1L, 1L, _, (long)Rankings.Levels, false] && rows.Count == 2 && Cells(rows[0]) is [1L, long first, "Ranka", 1L, 30L, "", "", ""] && first == a.Pid && Cells(rows[1]) is [2L, _, "Rankb", 1L, 1L, ..], "Rankings: the highest level stands first");
        Expect(await Own(a, Rankings.Levels) is (true, 1) && await Own(b, Rankings.Levels) is (true, 2) && await Own(a, Rankings.GuildWeek) is (false, 0), "Rankings: everybody finds the own place, without a guild none");

        foreach (object?[] bad in new object?[][] { [Rankings.AskPage], [Rankings.AskPage, "101", 1], [Rankings.AskPage, 9999, 1], [Rankings.AskPage, 103, 1], [Rankings.AskPage, 1L << 40, 1],
            [Game.InvokeServer, Rankings.Script, "GetRankListItemBySubjectUID"], [Game.InvokeServer, Rankings.Script, "GetRankListItemBySubjectUID", "x"], [Game.InvokeServer, Rankings.Script, "Other", 101] }) await b.Say(bad);
        Expect((await Page(b, Rankings.Levels, 50))[1] is 1L && b.Messages.Count(m => m is [(long)Rankings.Page, ..]) == 1, "Rankings: wrong questions get no answer, a page that is not there gives the last one");

        // A guild, this week and the one before
        game.SaveGuildForTest(new(5, "Wolken", 5, "", "", DateTime.UtcNow, [.. Enumerable.Range(1, 10).Select(n => new Guild.Rank(n, $"Rank {n}", 11 - n, n < 4, 0))], [new(a.Pid, 1, "", DateTime.UtcNow)], []) { Level = 3, Week = Guilds.LastWeek, Activity = 77 });
        game.ForgetRankingsForTest();
        page = await Page(b, Rankings.GuildLastWeek);
        Expect(((LuaTable)page[3]!).Array is [LuaTable { Array: [1L, 5L, "Wolken", 0L, 77L, "", "", "Ranka"] }], "Rankings: what a guild did last week stays when the new one begins");
        Expect(((LuaTable)(await Page(b, Rankings.GuildWeek))[3]!).Array.Count == 0 && ((LuaTable)(await Page(b, Rankings.GuildLevels))[3]!).Array is [LuaTable { Array: [1L, 5L, "Wolken", 0L, 3L, 1L, "", "Ranka"] }], "Rankings: the new week begins at nothing, its level stays");

        if (Dungeons.All.Count == 0) return;
        // A run through the smallest dungeon, once with the help of a command and once without
        const int Cave = 1012, Mode = 2;
        async Task Through(bool helped)
        {
            a.Forget();
            await a.Say(115, 0, $"!dungeon {Cave} {Mode}");
            await Until(() => game.PlaceForTest(a.Pid)?.Copy is { Map: Cave }, "Rankings: into a dungeon");
            if (helped) await a.Say(115, 0, "!coins");
            await Task.Delay(300, stop);
            var copy = game.PlaceForTest(a.Pid)!.Copy!;
            for (int i = 0; i < 300 && !a.Hears("This run took") && !(helped && copy.HasSeen("ranked")); i++)
            {
                foreach (var enemy in game.FightForTest.On(copy.Uid)) game.FightForTest.Slay(enemy.Npc.Uid, a.Pid); // the ordinary ones belong to the hundred percent
                if (a.Got(m => m is [289L, ..])) await a.Say(303, true); // the scene after him is over
                if (game.PlaceForTest(a.Pid) is { } at) await a.Say(97, new LuaTable().Set("x", at.X).Set("y", at.Y).Set("z", at.Z)); // as every client does all the while: the server looks after a player then
                await Task.Delay(100, stop);
            }
        }
        var runner = game.PlayerForTest(a.Pid)!;
        var pay = Origin.RunOf(Cave, Mode);
        (long Money, int Points) Has() => (runner.Items!.Money, pay is { Renown: [var g, ..] } ? runner.Quests!.Standing.PointsOf(g.Faction) : 0);
        var had = Has();
        await Through(helped: false);
        if (pay is not null)
        {
            await Until(() => Has().Points == had.Points + pay.Renown[0].Points, "Rankings: a dungeon that is done gives the reputation of the original");
            Expect(Has().Money >= had.Money + Config.Now.Money(pay.Money), "Rankings: and its money");
            had = Has();
        }
        Expect(a.Hears("This run took") && a.Hears("Nobody on this server has done it before you"), "Rankings: after the last boss one hears the time and the place");
        int number = Rankings.NumberOf(Cave);
        Expect(lists[number].Group == "Dungeons" && (string)lists[number].List["name"]! == Travel.TitleOf(Cave)[1] && lists[Rankings.Fastest].Group == "Raids" && Column(lists[Rankings.Fastest].List, 1) == "8/2/3 Raid" && Column(lists[Rankings.Fastest].List, 4) == "6/5/2 Date DATE", $"Rankings: the dungeon has a list ({number}), the raids have theirs");
        page = await Page(b, number);
        Expect(((LuaTable)page[3]!).Array is [LuaTable { Array: [1L, 1L, LuaTable group, 0L, > 0L, > 1_700_000_000_000L, "", { } difficulty] }] && group[a.Pid] is LuaTable me && me["name"] is "Ranka" && me["vocation"] is 1L && $"{difficulty}".Contains("普通"), "Rankings: the group, its time, the day and the difficulty");
        Expect(await Own(a, number) is (true, 1) && await Own(b, number) is (false, 0), "Rankings: who was in the group finds it");
        Rankings.Count(new(1010, 1, 65_000, DateTime.Now, [new(b.Pid, "Rankb", 1)]));
        game.ForgetRankingsForTest();
        foreach (int shared in new[] { Rankings.Fastest, Rankings.First })
            Expect(((LuaTable)(await Page(a, shared))[3]!).Array is [LuaTable { Array: [1L, 1L, LuaTable, 0L, 65_000L, long, "", "Xuanjiu Jade Palace", { }] }] && await Own(b, shared) is (true, 1), $"Rankings: a raid with its name ({shared})");
        await Through(helped: true);
        Expect(!a.Hears("This run took") && Rankings.Runs(Cave).Length == 1, "Rankings: a run with the help of commands does not count");
        if (pay is not null) Expect(Has().Points == had.Points, "Rankings: and nobody is paid for it twice a day");
        Expect(File.Exists(Path.Combine(dir, "rankings.json")), "Rankings: kept in a file of their own");
    }
}
