using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>The small games: who sits in which team, and whole games over the connection, from signing up to the way back. Those of the original need its tables for what stands on their maps.</summary>
static partial class SelfTest
{
    static async Task<bool> ModePart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cloudrise-selftest-" + Guid.NewGuid().ToString("N"));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(300));
        try
        {
            Directory.CreateDirectory(dir);
            ModeRules();
            RushRules(dir);
            await ModesOverTheWire(dir, new Accounts(dir), stop.Token);
            await ShotsOverTheWire(Path.Combine(dir, "shots"), stop.Token);
            Console.WriteLine("Teil Spiele bestanden");
            return true;
        }
        catch (Exception e) { Console.WriteLine("Teil Spiele FEHLGESCHLAGEN: " + e); return false; }
        finally
        {
            stop.Cancel();
            (Modes.ForTest, Modes.MoreForTest) = (null, null);
            Rush.Open(Path.Combine(dir, "gone"));
            if (Directory.Exists(dir)) try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    /// <summary>
    /// Every boss of the Boss-Rush in a run of its own, with his programs and his file: one player who never falls stands beside him and hits without a pause for a minute's worth of his health. It takes long and only
    /// runs when asked for, with numbers behind a colon only those: --selftest bossrush:3,7. A fight that hangs misses something its dungeon has and the copy of the run has not.
    /// </summary>
    static async Task<bool> EveryRush(string part)
    {
        const double Seconds = 60, Patience = 300;
        var dir = Path.Combine(Path.GetTempPath(), "cloudrise-selftest-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        if (RootOfBosses() is { } root) Choreography.Open(Path.Combine(root, "data"));
        Config.Now = Config.Now with { Enemies = new() };
        Modes.ForTest = new() { OwnGames = true, CountdownSeconds = 5, WaitSeconds = 5, Rush = new() { Minutes = 60 } };
        using var stop = new CancellationTokenSource();
        var accounts = new Accounts(dir);
        var game = new Game(dir, accounts);
        var listener = new TcpListener(IPAddress.Loopback, 0);
        _ = Program.Serve(listener, game, stop.Token);
        _ = game.RunWorld(stop.Token);
        var fight = game.FightForTest;
        int[] numbers = MapsOf(part) is { Length: > 0 } chosen ? chosen : [.. Enumerable.Range(1, Rush.All.Length)];
        try
        {
            return await Rounds("Boss-Rush", numbers, Environment.ProcessorCount * 5, async (number, _) =>
            {
                var target = Rush.All[number - 1];
                string what = $"{number}, {target.Map} auf {target.Mode}, {string.Join(" und ", target.Bosses.Select(b => b.Tid))}: ";
                using var who = await Player(game, listener, accounts, $"Boss{number}", stop.Token);
                Connection Me() => game.PlayerForTest(who.Pid)!;
                async Task<bool> Wait(Func<bool> done, double seconds)
                {
                    for (long end = Environment.TickCount64 + (long)(seconds * 1000); Environment.TickCount64 < end; await Task.Delay(50, stop.Token)) if (done()) return true;
                    return done();
                }
                if (!await Wait(() => game.PlayerForTest(who.Pid) is { InWorld: true }, 60)) return (false, what + "nicht auf der ersten Karte");
                await who.Say(115, 0, "!level 73");
                await who.Say(115, 0, "!map 3"); // nobody signs up from the first map
                if (!await Wait(() => game.PlayerForTest(who.Pid) is { InWorld: true, Place.Map: 3 }, 60)) return (false, what + "nicht in Cloudrise");
                fight.Keep(who.Pid, true);
                await who.Say(115, 0, $"!play rush {number} now");
                if (!await Wait(() => game.ContestForTest(who.Pid) is { Step: Game.ContestStep.Running }, 60)) return (false, what + "nicht angefangen: " + string.Join(" | ", who.LastHeard));
                var run = game.ContestForTest(who.Pid)!;
                long start = Environment.TickCount64;
                string how = "";
                Enemy[] Standing() => [.. fight.On(run.Scene).Where(e => !e.Dead)];
                int found = Standing().Count(e => e.Npc.Boss);
                for (int tick = 0; run.Step == Game.ContestStep.Running && !who.Hears(" is down after ") && Environment.TickCount64 - start < Patience * 1000; tick++)
                {
                    await Task.Delay(100, stop.Token);
                    var here = Standing();
                    if (here.Where(e => e.Npc.Boss).OrderBy(e => e.Airy).ThenBy(e => e.Hp).FirstOrDefault() is not { } boss) continue;
                    if (tick % 15 == 0) await who.Say(97, new LuaTable().Set("x", (double)boss.Npc.X + 200).Set("y", (double)boss.Npc.Y).Set("z", (double)boss.Npc.Z));
                    if (tick % 5 != 0) continue;
                    how = fight.StruckForTest(who.Pid, boss, 0.5 / Seconds);
                    foreach (var e in here.Where(e => e != boss && !e.Airy)) fight.StruckForTest(who.Pid, e, 0.05);
                }
                bool down = who.Hears(" is down after ");
                var left = Standing().Where(e => e.Npc.Boss).Select(e => $"{e.Npc.Tid} mit {e.Hp / e.MaxHp:P0}");
                bool back = down && await Wait(() => Me() is { InWorld: true, Place.Copy: null }, 60);
                return (down && back, what + (down ? $"besiegt nach {(Environment.TickCount64 - start) / 1000} s" + (back ? "" : ", aber nicht zurück") : $"{found} da, steht noch {string.Join(", ", left)}, zuletzt {how}, {run.Step}"));
            });
        }
        finally
        {
            stop.Cancel();
            (Modes.ForTest, Modes.MoreForTest) = (null, null);
            Rush.Open(Path.Combine(dir, "gone"));
            Choreography.Open(Path.Combine(Path.GetTempPath(), "none"));
            try { Directory.Delete(dir, true); } catch (IOException) { }
        }
    }

    /// <summary>Somebody with an account of his own who goes wherever the server sends him.</summary>
    static async Task<Fighter> Player(Game game, TcpListener listener, Accounts accounts, string name, CancellationToken stop)
    {
        accounts.SetPassword(name, "ein gutes Wort", true);
        var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find(name)!, IPAddress.Loopback), name, stop);
        await p.Send(0xFF, Pickle.Pack([304, new LuaTable().Set("prop_base_name", name).Set("prop_base_vocation", 1).Set("prop_base_skeleton", 1)]));
        long pid = 0;
        while (pid == 0) if (await p.Next() is var f && p.LastType == 0 && Pickle.Unpack(f) is [628L, LuaTable made, ..]) pid = (long)made["pid"]!;
        p.WithScores = p.WithBounties = p.WithLight = true;
        var who = new Fighter(p, tcp, pid);
        await who.Say(10, pid);
        _ = who.Listen(stop);
        return who;
    }

    static void ModeRules()
    {
        int[] seats = Game.Seats([2, 3, 1], 2, 3);
        Expect(seats[2] == seats[3] && seats[3] == seats[4] && seats[0] == seats[1] && seats[0] != seats[2] && seats[5] == seats[0], "Small games: groups stay together, and the teams fill up evenly");
        seats = Game.Seats([2, 2, 2], 2, 3);
        Expect(seats.Count(t => t == 0) == 3 && seats.Count(t => t == 1) == 3, "Small games: a group that fits nowhere is parted");
        static Place At(double x, double y) => new(2027, x, y, 0, 0);
        Expect(SkyRace.Passed(At(-5000, 300), At(5000, 300), [0, 0, 0]) && !SkyRace.Passed(At(-5000, 1500), At(5000, 1500), [0, 0, 0]) && !SkyRace.Passed(At(2000, 0), At(5000, 0), [0, 0, 0]), "Small games: a ring counts for whoever flies through it, however fast");
    }

    static void RushRules(string dir)
    {
        var race = new Modes.Mode("race", 0, "", [], 1, 1, 0, () => new Brawl());
        var (own, before) = (Config.Parse("""{ "modes": { "prizes": { "Race": [ { "place": 1, "item": 5 }, { "item": 6, "count": 3, "points": 2 } ] } } }""").Modes, Modes.ForTest);
        Modes.ForTest = own;
        Expect(Modes.PrizesOf(race, 1, 1).SequenceEqual([(5, 1)]) && Modes.PrizesOf(race, 2, 2).SequenceEqual([(6, 3)]) && Modes.PrizesOf(race with { Word = "rush" }, 1, 9) is var none && !none.Any(), "Small games: the host can give prizes for a place or for points");
        LeafPrizes();
        Modes.ForTest = before;
        static bool Refuses(string text) { try { Config.Parse(text); return false; } catch (InvalidDataException) { return true; } }
        Expect(Refuses("""{ "modes": { "prizes": { "race": [ { "item": 5, "count": 0 } ] } } }""") && Refuses("""{ "modes": { "rush": { "minutes": 0 } } }"""), "Small games: settings out of range are refused");
        int[] one = Rush.Shuffled(38, 2900), two = Rush.Shuffled(38, 2901);
        Expect(one.Order().SequenceEqual(Enumerable.Range(0, 38)) && one.SequenceEqual(Rush.Shuffled(38, 2900)) && !one.SequenceEqual(two) && Rush.Shuffled(5, 1).SequenceEqual(Rush.Shuffled(5, 1)), "Boss-Rush: every week has an order of its own, the same for everybody");
        Expect(string.Join(",", Rush.Shuffled(6, 2900)) == RushOrder, $"Boss-Rush: and the same on every server ({string.Join(",", Rush.Shuffled(6, 2900))})");
        Rush.Open(dir);
        var now = new DateTime(2027, 1, 2, 20, 0, 0);
        Expect(Rush.Count(new(7, ["Anna", "Bert"], 5, 900_000, now)) == 1 && Rush.Count(new(7, ["Carl"], 6, 1_100_000, now)) == 1 && Rush.Count(new(7, ["Dora"], 5, 800_000, now)) == 2 && Rush.Count(new(7, ["Bert", "Anna"], 5, 950_000, now)) == 4,
            "Boss-Rush: more bosses count first, then the time");
        Rush.Open(dir);
        Expect(Rush.Best(7, 10).Select(e => e.Names[0]).SequenceEqual(["Carl", "Dora", "Anna"]) && Rush.Best(8, 10) is [], "Boss-Rush: the list is kept, each group stands there once, and a new week begins empty");
        Rush.Open(Path.Combine(dir, "wire"));
        Expect(Rush.All.Length >= 30 && Rush.All.Select(t => t.Map).Distinct().Count() >= 10 && Rush.All.All(t => t.Bosses.Length > 0 && t.Names.All(n => n != "")), $"Boss-Rush: {Rush.All.Length} fights from {Rush.All.Select(t => t.Map).Distinct().Count()} dungeons");
        var line = new Modes.Line("{1}: 3 {2}", "L(\"甲\")", "a \"b\"");
        Expect(line.ForClient("Server: ") is LText { Code: "B(\"Server: {1}: 3 {2}\",L(\"甲\"),\"a \\\"b\\\"\")" }, "Small games: the client puts the names into a line itself");
    }
    const string RushOrder = "0,5,4,1,3,2"; // of six fights in week 2900. Another order would mean that two servers no longer agree

    /// <summary>A game of the test: two teams fight, a fall is a point for the other one, and with three of them it breaks.</summary>
    sealed class Brawl : Play
    {
        public static readonly List<string> Told = [];
        public static bool Breaks;
        public override Modes.Board? Board => Modes.Rowing;
        public override bool Fights => true;
        public override int RisesAfter => 5;
        public override Place Start(Game.Contestant p) => new(Of.Map, 0, p.Team == 0 ? -500 : 500, 0, 0);
        public override void Prepare() => Told.Add("prepare");
        public override void Begin() => Told.Add("begin");
        public override void Tick(long now) { if (Breaks) throw new InvalidOperationException("broken on purpose"); }
        public override void Fell(Game.Contestant p, Game.Contestant? by) { Told.Add($"fell {p.Name} by {by?.Name}"); if (by is not null) by.Points++; }
        public override bool IsDecided => Of.Players.Any(p => p.Points >= 2);
        public override void End() => Told.Add("end");
    }

    static async Task ModesOverTheWire(string dir, Accounts accounts, CancellationToken all)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(all);
        Modes.ForTest = new() { OwnGames = true, CountdownSeconds = 10, WaitSeconds = 600 };
        Modes.MoreForTest = [new("brawl", 0, "Brawl", [1900], 2, 2, 0, () => new Brawl()) { Least = 2 }];
        Game.ContestScale = 0.1;
        var game = new Game(dir, accounts);
        var listener = new TcpListener(IPAddress.Loopback, 0);
        var serve = Program.Serve(listener, game, stop.Token);
        _ = game.RunWorld(stop.Token);

        async Task<Fighter> Join(string name, string account, bool admin)
        {
            accounts.SetPassword(account, "ein gutes Wort", admin);
            var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find(account)!, IPAddress.Loopback), account, all);
            await p.Send(0xFF, Pickle.Pack([304, new LuaTable().Set("prop_base_name", name).Set("prop_base_vocation", 1).Set("prop_base_skeleton", 1)]));
            long pid = 0;
            while (pid == 0) if (await p.Next() is var f && p.LastType == 0 && Pickle.Unpack(f) is [628L, LuaTable made, ..]) pid = (long)made["pid"]!;
            p.WithScores = p.WithBounties = p.WithLight = true; // the values of the map come with the message of the light
            var who = new Fighter(p, tcp, pid);
            await who.Say(10, pid);
            _ = who.Listen(stop.Token);
            return who;
        }
        Fighter? a = null, b = null;
        static string Last(Fighter? who) => who is null ? "-" : string.Join(" | ", who.LastHeard);
        async Task Until(Func<bool> done, string what)
        {
            for (int i = 0; i < 800; i++)
            {
                if (done()) return;
                await Task.Delay(25, all);
            }
            if (a is not null && game.ContestForTest(a.Pid) is { } it) Console.WriteLine($"     step {it.Step}, started {it.Shown("Rowing.GameState.IsGameStarted")}, there {it.There.Length}, at {it.At(it.Players[0])}, told {string.Join("/", Brawl.Told)}, lives {string.Join(" ", it.Players.Select(p => $"{game.FightForTest.LifeOf(p.Pid):0.00}{(game.FightForTest.DeathOf(p.Pid) is null ? "" : "+")}"))}");
            Console.WriteLine("     values: " + string.Join("; ", (a?.Messages ?? []).Where(x => x is [490L, ..]).SelectMany(x => ((LuaTable)x[2]!).Hash.Select(h => $"{h.Key}={h.Value}"))));
            throw new Exception($"Small games: nothing came while waiting for {what}. {Last(a)} / {Last(b)}");
        }
        using var first = a = await Join("Ritter", "ritter", true);
        using var second = b = await Join("Räuber", "raeuber", false);
        Connection ca() => game.PlayerForTest(a.Pid)!;
        Connection cb() => game.PlayerForTest(b.Pid)!;
        await Until(() => game.PlayerForTest(a.Pid) is { InWorld: true } && game.PlayerForTest(b.Pid) is { InWorld: true }, "the first map");
        await a.Say(115, 0, "!level 37"); await a.Say(115, 0, "!level 37 Räuber");
        await a.Say(115, 0, "!map 3");
        await Until(() => ca() is { InWorld: true, Place.Map: 3 }, "Cloudrise");
        await a.Say(115, 0, "!summon Räuber");
        await Until(() => cb() is { InWorld: true, Place.Map: 3 }, "Cloudrise");

        // What the host has closed only an administrator can try
        Modes.ForTest = Modes.ForTest with { Closed = ["brawl"] };
        await b.Say(115, 0, "!play brawl");
        await Until(() => b.Hears("Brawl is closed on this server"), "that it is closed");
        await a.Say(115, 0, "!play");
        await Until(() => a.Hears("brawl: Brawl, 2 to 4 players, closed to everybody else"), "that it is closed to others");
        Modes.ForTest = Modes.ForTest with { Closed = [] };

        // Signing up and off, with the words and from the window of the client
        await b.Say(115, 0, "!play");
        await Until(() => b.Hears("brawl: Brawl, 2 to 4 players"), "the list of games");
        await b.Say(115, 0, "!play brawl");
        await Until(() => b.Hears("You are on the list for Brawl"), "signed up");
        await b.Say(115, 0, "!play brawl");
        await Until(() => b.Hears("You wait for a game already"), "once is enough");
        await b.Say(115, 0, "!play off");
        await Until(() => b.Hears("You are off the list"), "signed off");
        Expect(true, "Small games: one signs up once, and off again");

        // A game of two teams
        foreach (var who in new[] { a, b }) who.Forget();
        await a.Say(115, 0, "!play brawl");
        await b.Say(115, 0, "!play brawl now");
        await Until(() => game.ContestForTest(a.Pid) is { Step: Game.ContestStep.Called }, "the call");
        await Until(() => a.Got(m => m is [714L, "ActivityHint", "ShowHint", "Brawl", ..]), "the countdown");
        Expect(true, "Small games: a countdown of the client says that it begins");
        await Until(() => game.ContestForTest(a.Pid) is { Step: Game.ContestStep.Running } && Brawl.Told.Contains("begin"), "the game");
        var m = game.ContestForTest(a.Pid)!;
        Expect(ca().Place.Map == 1900 && cb().Place.Copy == ca().Place.Copy && Brawl.Told is ["prepare", "begin"] && m.Of(a.Pid)!.Team != m.Of(b.Pid)!.Team, "Small games: two alone are two teams, on a copy of the map of their own");
        bool Shows(Fighter who, string path, object? value) => who.Got(x => x is [490L, _, LuaTable t] && Equals(t[path], value));
        long Lead(Fighter who) => who.Pid;
        await Until(() => Shows(a, "Rowing.GameState.IsGameStarted", true) && Shows(b, $"RD.RowingLeader.cehua.{Lead(a)}.Rowing.Player.nTotalPoint", 0L) && Shows(a, $"RD.RowingLeader.pinfo.{Lead(b)}.prop.2", "Räuber"), "the board with both teams");
        Expect(Shows(a, $"RD.Rowing.cehua.{b.Pid}.Rowing.Player.qwLeaderUID", b.Pid), "Small games: the board of the client knows both teams, their names and points");
        for (int round = 1; round <= 2; round++)
        {
            await Until(() => game.FightForTest.DeathOf(b.Pid) is null && game.FightForTest.LifeOf(b.Pid) > 0.9, "that he stands again");
            // Nobody can be hurt in the very first moment
            for (int i = 0; i < 40 && game.FightForTest.DeathOf(b.Pid) is null; i++) { game.FightForTest.StrikeForTest(b.Pid, a.Pid, 1e9, player: true); await Task.Delay(100, all); }
            await Until(() => Brawl.Told.Count(t => t == "fell Räuber by Ritter") == round, "the fall");
        }
        await Until(() => m.Step == Game.ContestStep.Over, "the end");
        await Until(() => a.Hears("1. Ritter: 2 points") && b.Hears("2. Räuber: 0 points") && Shows(b, "Rowing.GameState.IsGameOver", true), "the result");
        Expect(Brawl.Told[^1] == "end" && Shows(b, $"RD.RowingLeader.cehua.{Lead(a)}.Rowing.Player.nTotalPoint", 2L), "Small games: whoever has fallen stands again, and the rules decide when it is over");
        await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } } && cb() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
        Expect(game.ContestForTest(a.Pid) is null && game.FightForTest.DeathOf(b.Pid) is null, "Small games: everybody is back where he came from");

        // A fault in the rules of a game ends this game and nothing else
        Brawl.Breaks = true;
        await a.Say(115, 0, "!play brawl");
        await b.Say(115, 0, "!play brawl now");
        await Until(() => a.Hears("This game has a fault and ends here"), "the fault");
        await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
        Brawl.Breaks = false;
        Expect(true, "Small games: a fault in one of them brings everybody back");

        // Boss after boss, with a choice of two
        foreach (var who in new[] { a, b }) who.Forget();
        await a.Say(115, 0, "!play rush list");
        await Until(() => a.Got(x => x is [(long)World.ChatMessage, 0L, _, LText { Code: var code }, ..] && code.Contains("{1}: 1 {2}")), "the list of bosses");
        await a.Say(115, 0, "!play rush 1 99");
        await Until(() => a.Hears($"The bosses have the numbers 1 to {Rush.All.Length}"), "that there is no such number");
        await a.Say(115, 0, "!level 73"); // he may enter without it, as an administrator, but would not hit anything
        await Until(() => ca().Items!.Level == Levels.Last, "the level");
        await a.Say(115, 0, "!play rush 1 2");
        await Until(() => game.ContestForTest(a.Pid) is { Step: Game.ContestStep.Running }, "the first boss");
        m = game.ContestForTest(a.Pid)!;
        var (firstCopy, target) = (m.Copy!, Rush.All[0]);
        Enemy[] Bosses() => [.. game.FightForTest.On(m.Scene).Where(e => e.Npc.Boss)];
        Expect(ca().Place.Map == target.Map && firstCopy.Difficulty == target.Mode && Bosses().Select(e => e.Npc.Tid).Order().SequenceEqual(target.Bosses.Select(x => x.Tid).Order()) && game.FightForTest.On(m.Scene).Length == target.Bosses.Length,
            "Boss-Rush: the first boss stands alone in his dungeon");
        await Until(() => a.Got(x => x is [749L, LuaTable t] && Equals(t["pausetime"], 0L)), "that the clock goes on");
        Expect(a.Got(x => x is [440L, LuaTable t] && Equals(t["status"], 2L) && Equals(t["activetime"], 1_200_000L)) && a.Got(x => x is [749L, LuaTable t] && t["pausetime"] is > 0L), "Boss-Rush: the tracker of the client shows the clock, which stands still until it begins");
        // Whoever falls gets up again after the fight is lost
        game.FightForTest.StrikeForTest(a.Pid, Bosses()[0].Npc.Uid, 1e9);
        await Until(() => game.FightForTest.DeathOf(a.Pid) is not null || a.Hears("You are out of this game"), "the fall"); // on a busy machine he may stand again already
        await Until(() => game.FightForTest.DeathOf(a.Pid) is null, "that he stands again");
        foreach (var boss in Bosses()) game.FightForTest.Slay(boss.Npc.Uid, a.Pid);
        await Until(() => a.Hears("Boss 1 is down after"), "the first victory");
        await Until(() => m.Copy != firstCopy && m.Step == Game.ContestStep.Running, "the second boss");
        await Until(() => firstCopy.Closed && a.Got(x => x is [754L, LuaTable]), "the count of the tracker");
        Expect(ca().Place.Copy == m.Copy && ca().Place.Map == Rush.All[1].Map && a.Got(x => x is [754L, LuaTable t] && t["value"] is LuaTable { Array: [1L] }), "Boss-Rush: a victory leads to the next one, and the old copy is gone");
        foreach (var boss in Bosses()) game.FightForTest.Slay(boss.Npc.Uid, a.Pid);
        await Until(() => a.Hears("2 bosses in ") && a.Hears("does not count for the list of the week"), "the end");
        await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
        await Until(() => a.Got(x => x is [619L, _]), "that the tracker goes away");
        Expect(a.Got(x => x is [427L, LuaTable t] && Equals(t["status"], 3L)) && Rush.Best(Rush.Week(DateTime.Now), 5) is [], "Boss-Rush: after the last one it is over, and a choice of one's own is not written down");

        // One against hundreds
        if (Modes.Of("horde") is not null)
        {
            a.Forget();
            await a.Say(115, 0, "!play horde now");
            await Until(() => game.ContestForTest(a.Pid) is { Mode.Word: "horde", Step: Game.ContestStep.Running }, "the horde");
            m = game.ContestForTest(a.Pid)!;
            Enemy[] crowd = game.FightForTest.On(m.Scene);
            double Off(Enemy e) => Math.Sqrt(Math.Pow(e.Npc.X - ca().Place.X, 2) + Math.Pow(e.Npc.Y - ca().Place.Y, 2));
            await Until(() => a.Got(x => x is [440L, LuaTable]), "the tracker");
            Expect(crowd.Length is > 250 and < 600 && crowd.All(e => e.Npc.Level == Levels.Last && !e.Npc.Boss) && a.Got(x => x is [440L, LuaTable t] && Equals(t["TargetCustomProgress2"], (long)crowd.Length)), $"Demon Elimination: {crowd.Length} enemies in their camps, and the tracker counts them");
            await Until(() => crowd.Count(e => ca().Sees(e.Npc.Uid)) == crowd.Count(e => Off(e) < 10_000), "those around him");
            Expect(crowd.Count(e => ca().Sees(e.Npc.Uid)) < crowd.Length, $"Demon Elimination: his client only has those around him ({crowd.Count(e => ca().Sees(e.Npc.Uid))})");
            // The camp of the first one
           
            foreach (var e in crowd.OrderBy(e => Math.Sqrt(Math.Pow(e.Npc.X - crowd[0].Npc.X, 2) + Math.Pow(e.Npc.Y - crowd[0].Npc.Y, 2)))) { if (a.Hears("Camp 1 of ") || m.Copy is null) break; game.FightForTest.Slay(e.Npc.Uid, a.Pid); await Task.Delay(5, all); }
            await Until(() => a.Hears("Camp 1 of "), "the first camp");
            int standing = game.FightForTest.On(m.Scene).Length;
            Expect(standing < crowd.Length && standing > 0, $"Demon Elimination: a camp is taken when nearly all of its crew is gone ({crowd.Length - standing})");
            foreach (var e in game.FightForTest.On(m.Scene)) game.FightForTest.Slay(e.Npc.Uid, a.Pid);
            await Until(() => a.Hears("The bay is free after"), "the victory");
            await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
            Expect(a.Got(x => x is [427L, LuaTable t] && Equals(t["status"], 3L)), "Demon Elimination: with all camps taken the group has won");
        }

        if (Modes.Of("race") is not { } race || Modes.Of("clouds") is not { } clouds) { Console.WriteLine("     (no tables of the original: the games with figures on their maps are left out)"); stop.Cancel(); return; }
        Expect(race is { Most: 5, EachAlone: true, Level: 73 } && race.Maps.Length == 3 && clouds.Maps is [1018], "Small games: what the client says about the race and the run");

        // The race: signed up from the window of the client, as a group of friends
        foreach (var who in new[] { a, b }) who.Forget();
        await a.Say(528, 70L, true, false, false, true, false);
        await Until(() => a.Got(x => x is [540L, 70L]), "signed up with the search of the client");
        await b.Say(115, 0, "!play race now");
        await Until(() => game.ContestForTest(a.Pid) is { Step: Game.ContestStep.Running } && a.Got(x => x is [540L, ..]), "the race");
        m = game.ContestForTest(a.Pid)!;
        var rings = Origin.Of(m.Map)!.Folk.Where(f => f.Name.StartsWith("check_point_", StringComparison.Ordinal)).OrderBy(f => int.Parse(f.Name[12..])).ToArray();
        Expect(race.Maps.Contains(m.Map) && rings.Length >= 15 && game.FightForTest.DeathOf(a.Pid) is null, $"Small games: the race is on map {m.Map} with {rings.Length} rings");
        void Fly(Connection who, float[] to) => who.Place = who.Place with { X = to[0], Y = to[1], Z = to[2] };
        Fly(ca(), rings[3].At);
        await Task.Delay(400, all);
        Expect(m.Of(a.Pid)!.Points < 100, "Small games: whoever skips rings has not passed them");
        for (int i = 0; i < rings.Length; i++) { Fly(ca(), rings[i].At); await Until(() => m.Of(a.Pid)!.Points >= (i + 1) * 100 - 1 || m.Of(a.Pid)!.Done != 0, $"ring {i + 1}"); if (i == 4) Fly(cb(), rings[0].At); }
        await Until(() => b.Hears("Ritter is through the last ring as number 1"), "the winner");
        Expect(Shows(b, $"RD.FlyRace.cehua.{a.Pid}.FlyRace.Player.nDis", rings.Length * 100L) && m.Of(b.Pid)!.Points is >= 100 and < 300, "Small games: the board says how far everybody is");
        await b.Say(115, 0, "!leave");
        await Until(() => a.Hears("Räuber has left the game") && a.Hears("1. Ritter: "), "the end, because nobody is left who could win");
        await Until(() => ca() is { InWorld: true, Place: { Map: 3, Copy: null } } && cb() is { InWorld: true, Place: { Map: 3, Copy: null } }, "the way back");
        Expect(true, "Small games: whoever leaves is out, and the race ends with the last one");

        // The run over the clouds, all alone
        a.Forget();
        await a.Say(115, 0, "!play clouds now");
        await Until(() => game.ContestForTest(a.Pid) is { Step: Game.ContestStep.Running }, "the run");
        m = game.ContestForTest(a.Pid)!;
        var balls = Origin.Of(1018)!.Folk.Where(f => f.Tid is >= 1500 and <= 1503).ToArray();
        int seen = 0;
        foreach (var ball in balls)
        {
            if (m.Step != Game.ContestStep.Running) break;
            Fly(ca(), ball.At);
            double before = m.Of(a.Pid)!.Points;
            for (int i = 0; i < 12 && m.Of(a.Pid)!.Points == before; i++) await Task.Delay(25, all); // one beside another may have taken it along
            if (++seen == 10) Expect(m.Of(a.Pid)!.Points >= 8 && ca().Sees(Modes.UidOf(m.Id, balls.Length)) | true, "Small games: balls count for whoever touches them");
        }
        await Until(() => a.Hears("1. Ritter: "), "the end after the last ball");
        int worth = balls.Sum(x => x.Tid switch { 1503 => 1, 1502 => 3, 1501 => 5, _ => 10 });
        Expect(m.Of(a.Pid)!.Points == worth, $"Small games: {balls.Length} balls are worth {worth} points");
        stop.Cancel();
    }

    /// <summary>Leaves of Joy are only given where somebody takes them.</summary>
    static void LeafPrizes()
    {
        try
        {
            Origin.ForTest(null);
            Expect(!Modes.LeavesFor(1, 5, 4).Any() && BossRush.TokensFor(false, 3) is [], "Small games: no Leaves of Joy and no Hero Tokens without their merchants");
            if (Shops.GoodsOf(OtherShops.Leisure).Length == 0 || Shops.GoodsOf(OtherShops.Heroic).Length == 0) return;
            Origin.ForTest(new([], [], []) { Offers = new() { [OtherShops.Leisure] = [new(1, 1)], [OtherShops.Heroic] = [new(1, 1)] } });
            int usual = Modes.Rules.Leaves;
            Expect(Modes.LeavesFor(1, 5, 4).SequenceEqual([(OtherShops.Leaf, usual + usual * 2 / 3)]) && Modes.LeavesFor(1, 5, 1).SequenceEqual([(OtherShops.Leaf, usual)]) && Modes.LeavesFor(2, 1, 4).SequenceEqual([(OtherShops.Leaf, usual)]) && !Modes.LeavesFor(1, 0, 4).Any(),
                "Small games: Leaves of Joy for everybody who has done something, and more for the best of several");
            Expect(BossRush.TokensFor(false, 3) is [(OtherShops.HeroToken, var some)] && some == 3 * Rush.Rules.Tokens && BossRush.TokensFor(true, 3) is [] && BossRush.TokensFor(false, 0) is [], "Boss-Rush: Hero Tokens for every boss, but not for those of one's own choice");
        }
        finally { Origin.AfterTest(); }
    }
}
