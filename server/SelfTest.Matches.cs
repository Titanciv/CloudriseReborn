using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>The arena: how teams are made, what a result changes, who may hit whom, and a whole match over the connection.</summary>
static partial class SelfTest
{
    static async Task<bool> ArenaPart()
    {
        var dir = Path.Combine(Path.GetTempPath(), "cloudrise-selftest-" + Guid.NewGuid().ToString("N"));
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(120));
        try
        {
            Directory.CreateDirectory(dir);
            ArenaRules(dir);
            await ArenaMatchOverTheWire(dir, new Accounts(dir), stop.Token);
            Console.WriteLine("Teil Kampfplatz bestanden");
            return true;
        }
        catch (Exception e) { Console.WriteLine("Teil Kampfplatz FEHLGESCHLAGEN: " + e); return false; }
        finally
        {
            stop.Cancel();
            Matches.ForTest = null;
            if (Directory.Exists(dir)) try { Directory.Delete(dir, true); } catch (IOException) { }
            Matches.Open(Path.Combine(dir, "gone"));
        }
    }

    static void ArenaRules(string dir)
    {
        static Matches.Candidate One(long pid, long group = 0, bool heals = false) => new(pid, group, heals);
        for (int seed = 0; seed < 40; seed++)
        {
            var dice = new Random(seed);
            var (red, blue) = Matches.Split([One(1, 5), One(2, 5), One(3), One(4)], dice);
            if (red.Length != 2 || blue.Length != 2 || red.Contains(1) != red.Contains(2)) throw new Exception($"Arena: seed {seed} tears a group apart");
            (red, blue) = Matches.Split([One(1, 5), One(2, 5), One(3, 5), One(4, 5)], dice);
            if (red.Length != 2 || blue.Length != 2) throw new Exception($"Arena: seed {seed} leaves four friends against nobody");
            (red, blue) = Matches.Split([One(1, heals: true), One(2, heals: true), One(3), One(4), One(5), One(6)], dice);
            if (red.Length != 3 || blue.Length != 3 || red.Contains(1) == red.Contains(2)) throw new Exception($"Arena: seed {seed} puts both healers on one side");
            (red, blue) = Matches.Split([.. Enumerable.Range(1, 9).Select(i => One(i, i <= 5 ? 7 : 0, i is 1 or 2 or 3))], dice);
            if (Math.Abs(red.Length - blue.Length) > 1 || red.Concat(blue).Distinct().Count() != 9) throw new Exception($"Arena: seed {seed} makes teams of {red.Length} and {blue.Length}");
        }
        Expect(true, "Arena: groups stay together if that works out, healers go to both sides, and nobody is one player short of more than one");

        Matches.Open(dir);
        void Fights(int winner) => Matches.Count(Matches.Small, [(1, "Anna", Matches.Red, false), (2, "Bert", Matches.Blue, false)], winner);
        int Score(long pid) => Matches.Of(Matches.Small, pid).Score;
        Fights(Matches.Red);
        Expect(Matches.Of(Matches.Small, 1) is { Name: "Anna", Won: 1, Lost: 0, Score: 1016 } && Matches.Of(Matches.Small, 2) is { Won: 0, Lost: 1, Score: 1000 }, "Arena: a victory between equals is worth 16, and in the first two steps a defeat costs nothing");
        for (int i = 0; i < 40; i++) Fights(Matches.Red);
        int before = Score(1);
        Fights(Matches.Red);
        int usual = Score(1) - before;
        before = Score(1);
        Fights(Matches.Blue);
        Expect(usual < 8 && Score(2) - 1000 > 20 && before > 1200 && Score(1) < before, $"Arena: an expected victory counts little ({usual}), a surprise a lot, and from 1200 on a defeat costs something");
        Fights(-1);
        Matches.Open(dir);
        Expect(Matches.Best(Matches.Small, 1) is [{ Name: "Anna", Won: 42, Lost: 1 }] && Matches.Best(Matches.Large, 5) is [] && Matches.Of(Matches.Small, 3) is { Won: 0, Score: 1000 }, "Arena: the record is kept in a file for each kind of arena, and a draw changes nothing");
        Expect(Matches.After(Matches.Small, 1500, false, 1, false) == 1500 && Matches.After(Matches.Small, 1605, false, 1, false) is < 1600 and >= 1500 && Matches.After(Matches.Small, 2000, false, 1, false) < 2000 && Matches.After(Matches.Small, 1210, false, 1, false) == 1200,
            "Arena: one falls out of a step and out of a rank only where the client says so");
        Expect(Matches.After(Matches.Small, 1000, true, 0.5, true) == 1020 && Matches.After(Matches.Small, 2000, false, 0.5, true) == 1992, "Arena: whoever heals wins a little more and loses a little less");
        Expect(Matches.Data is { Small.Length: > 15, Large.Length: > 15, Searches: [{ Id: Matches.Small, Size: 3 }, { Id: Matches.Large, Size: 5 }, { Id: Matches.Practice, Size: 3 }] }, "Arena: the searches and the ranks come from the client");
        var bag = Bag.From(null, 1);
        var now = new DateTime(2027, 1, 1, 20, 0, 0);
        int Seals(int score, bool won, int friends, DateTime at) => Game.Prize(bag, Matches.Small, score, won, friends, at).Given.Where(g => g.Tid == Matches.Seal).Sum(g => g.Count);
        Expect(Game.Prize(bag, Matches.Small, 1000, false, 1, now).Given is [(Matches.Heart, 20), (Matches.HalfToken, 40)] && Seals(1000, true, 1, now) == 80 && Seals(2100, true, 1, now) == 88, "Arena: everybody gets something, the seals for a victory rise with the rank");
        Expect(Seals(1000, true, 2, now) == 130 && Seals(1000, true, 3, now) == 160 && Seals(1000, true, 3, now) == 160 && Seals(1000, true, 3, now) == 80 && Seals(1000, true, 3, now.AddDays(1)) == 160, "Arena: friends get more for the first three victories of a day");
        int all = 80 + 88 + 130 + 160 + 160 + 80 + 160;
        for (int i = 0; i < 60; i++) all += Seals(1000, true, 1, now);
        Expect(all == 2600 && Seals(1000, true, 1, now.AddDays(7)) == 80, "Arena: a week has an end, and the next one begins anew");
        var (money, halves) = (bag.Money, bag.Count(Bag.OtherHalf));
        bag.Give(Bag.FirstHalf, halves + 30);
        bag.Give(Bag.OtherHalf, 10);
        Expect(bag.JoinHalves() == halves + 10 && bag.Money == money + 100L * (halves + 10) && bag.Count(Bag.FirstHalf) == 20 && bag.Count(Bag.OtherHalf) == 0 && bag.JoinHalves() == 0, "Arena: two halves of a token turn into silver, what has no other half stays");
        foreach (var g in Matches.Grounds)
            Expect(Math.Sqrt(Math.Pow(g.RedEnd[0] - g.BlueEnd[0], 2) + Math.Pow(g.RedEnd[1] - g.BlueEnd[1], 2)) > 5000 && Travel.Maps.ContainsKey(g.Small) && Travel.Maps.ContainsKey(g.Large) && Matches.Data.Searches[0].Maps.Contains(g.Small) && Matches.Data.Searches[1].Maps.Contains(g.Large)
                && new[] { g.RedEnd, g.BlueEnd }.All(e => Math.Abs(Floor.At(g.Small, e[0], e[1], e[2]) - e[2]) < 150), $"Arena: map {g.Small} is there, and both teams begin on the ground, far from each other");
    }

    /// <summary>A player of the test who listens in the background.</summary>
    sealed class Fighter(Peer peer, TcpClient tcp, long pid) : IDisposable
    {
        public readonly long Pid = pid;
        readonly Lock _gate = new();
        readonly SemaphoreSlim _sends = new(1);
        readonly List<string> _heard = [];
        readonly List<byte[]> _frames = [];
        readonly List<object?[]> _messages = [];
        public object?[][] Messages { get { lock (_gate) return [.. _messages]; } }
        public bool Got(Func<object?[], bool> what) { lock (_gate) return _messages.Any(what); }
        public bool Hears(string part) { lock (_gate) return _heard.Any(h => h.Contains(part, StringComparison.Ordinal)); }
        public bool Sees(byte[] frame) { lock (_gate) return _frames.Any(f => f.AsSpan().SequenceEqual(frame)); }
        public string[] LastHeard { get { lock (_gate) return [.. _heard.Where(h => h.StartsWith("Server", StringComparison.Ordinal)).TakeLast(3)]; } }
        public void Forget() { lock (_gate) { _heard.Clear(); _frames.Clear(); _messages.Clear(); } }
        public Task Say(params object?[] m) => Send(0xFF, Pickle.Pack(m));
        /// <summary>He uses a skill, begun at this time by the clock of his client.</summary>
        public Task Cast(int skill, long target, long time)
        {
            var body = new byte[233];
            BinaryPrimitives.WriteInt64LittleEndian(body, time);
            BinaryPrimitives.WriteInt32LittleEndian(body.AsSpan(165), skill);
            BinaryPrimitives.WriteInt64LittleEndian(body.AsSpan(169), target);
            return Send(World.ClientCast, body);
        }
        /// <summary>He lets go of a skill he was holding.</summary>
        public Task LetGo() => Send(World.ClientChargeEnd, new byte[24]);
        async Task Send(byte type, byte[] data)
        {
            await _sends.WaitAsync();
            try { await peer.Send(type, data); } finally { _sends.Release(); }
        }

        public async Task Listen(CancellationToken stop)
        {
            try
            {
                while (!stop.IsCancellationRequested)
                {
                    var f = await peer.Next().WaitAsync(stop);
                    if (peer.LastType == World.SyncUpdate) lock (_gate) _frames.Add(f);
                    if (peer.LastType != 0) continue;
                    var m = Pickle.Unpack(f);
                    lock (_gate) { _heard.AddRange(m.OfType<string>()); _messages.Add(m); }
                    if (m is [772L, ..]) await Send(World.ClientEnter, new byte[21]);
                }
            }
            catch (Exception e) when (e is OperationCanceledException or IOException or ObjectDisposedException or EndOfStreamException) { }
        }
        public void Dispose() => tcp.Dispose();
    }

    static async Task ArenaMatchOverTheWire(string dir, Accounts accounts, CancellationToken all)
    {
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(all);
        Matches.ForTest = new() { CountdownSeconds = 10, WaitSeconds = 600 };
        Matches.Open(Path.Combine(dir, "wire")); // without those of the rules
        Game.ArenaScale = 0.1;
        var game = new Game(dir, accounts);
        var listener = new TcpListener(IPAddress.Loopback, 0);
        var serve = Program.Serve(listener, game, stop.Token);
        _ = game.RunWorld(stop.Token);

        // Both listen all the time: each one enters the maps it is sent to, and keeps what it hears
        async Task<Fighter> Join(string name, string account, bool admin)
        {
            accounts.SetPassword(account, "ein gutes Wort", admin);
            var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find(account)!, IPAddress.Loopback), account, all);
            await p.Send(0xFF, Pickle.Pack([304, new LuaTable().Set("prop_base_name", name).Set("prop_base_vocation", 1).Set("prop_base_skeleton", 1)]));
            long pid = 0;
            while (pid == 0) if (await p.Next() is var f && p.LastType == 0 && Pickle.Unpack(f) is [628L, LuaTable made, ..]) pid = (long)made["pid"]!;
            p.WithScores = true;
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
            throw new Exception($"Arena: nothing came while waiting for {what}. {Last(a)} / {Last(b)}");
        }

        using var first = a = await Join("Ritter", "ritter", true);
        using var second = b = await Join("Räuber", "raeuber", false);
        Connection ca() => game.PlayerForTest(a.Pid)!;
        Connection cb() => game.PlayerForTest(b.Pid)!;
        await Until(() => game.PlayerForTest(a.Pid) is { InWorld: true }, "the first map");
        await Until(() => game.PlayerForTest(b.Pid) is { InWorld: true }, "the first map");
        await b.Say(528, Matches.Small, true, false, false, true, false);
        await Until(() => b.Hears("needs level 37"), "that the level is too low");
        await a.Say(115, 0, "!level 37 Räuber");
        await Until(() => cb().Items!.Level == 73, "the level");
        // Nobody is called away from the very first map, where everybody is alone
        await b.Say(115, 0, "!arena");
        await Until(() => b.Hears("nobody can call you from here"), "why it does not begin");
        await b.Say(115, 0, "!arena");
        await Until(() => b.Hears("signed off"), "signed off");
        await a.Say(115, 0, "!map 3");
        await Until(() => ca() is { InWorld: true, Place.Map: 3 }, "Cloudrise");
        await a.Say(115, 0, "!summon Räuber");
        await Until(() => cb() is { InWorld: true, Place.Map: 3 }, "Cloudrise");
        var (homeA, homeB) = (ca().Place, cb().Place);

        // From the client's window: sign up alone, be told about it, ask again, sign off
        await a.Say(528, Matches.Small, true, false, false, true, false);
        await Until(() => a.Got(m => m is [540L, 2L]), "signed up (540)");
        await a.Say(471, Matches.Small);
        await Until(() => a.Got(m => m is [781L, 2L, 0L, true, 0L, LuaTable { Hash: [{ Key: "state", Value: 0L }] }, long, ..]), "the state (781)");
        await a.Say(348, Matches.Small);
        await Until(() => a.Got(m => m is [2L, 2L, 0L, 0L]), "signed off (2)");
        await a.Say(528, 1, true, false, false, true, false);
        await Until(() => a.Hears("not open yet"), "an answer about battlefields");
        await a.Say(528, Matches.Small, false, false);
        await Until(() => a.Hears("Only the leader of a group"), "no group");
        Expect(game.MatchForTest(a.Pid) is null, "Arena: the buttons of the client sign up and off, and say why not");
        a.Forget();
        await a.Say(115, 0, "!arena");
        await Until(() => a.Hears("You wait for the arena"), "signed up with the command");
        await b.Say(115, 0, "!arena now");
        // Both are asked, with the teams for the window and for the loading screen
        object?[] Asked(Fighter who) => who.Messages.Last(m => m is [514L, ..]);
        await Until(() => a.Got(m => m is [514L, ..]) && b.Got(m => m is [514L, ..]), "the question whether they come (514)");
        Expect(Asked(a) is [514L, 2L, long number, LuaTable about, long patience and > 0, LuaTable { Array: [LuaTable { Array: [long one] }, LuaTable { Array: [long two] }] }, LuaTable screen] && about["match_info"] is "DPS"
            && new[] { one, two }.Order().SequenceEqual(new[] { a.Pid, b.Pid }.Order()) && screen["scene_tid"] is long where && Matches.IsArena((int)where) && ((LuaTable)((LuaTable)screen["team1"]!)[one]!)["idx"] is 1L && ((LuaTable)screen["team2"]!)[two] is not null,
            "Arena: the client is asked with both teams");
        long asked = (long)Asked(a)[2]!;
        await b.Say(430, Matches.Small, asked, 2);
        await Until(() => a.Got(m => m is [22L, 2L, long who, 2L, ..] && who == b.Pid) && a.Got(m => m is [125L, 2L, ..]) && b.Got(m => m is [2L, 2L, ..]) && a.Hears("You go on waiting"), "the refusal");
        Expect(game.MatchForTest(a.Pid) is null && game.MatchForTest(b.Pid) is null, "Arena: whoever refuses is off the list, the others go on waiting");
        a.Forget();
        b.Forget();
        await b.Say(528, Matches.Small, true, false, false, true, false);
        await Until(() => b.Got(m => m is [540L, 2L]), "signed up again");
        await b.Say(115, 0, "!arena now");
        await Until(() => a.Got(m => m is [514L, ..]) && b.Got(m => m is [514L, ..]), "the question");
        asked = (long)Asked(a)[2]!;
        await a.Say(430, Matches.Small, asked, 3); // the other one does not answer: the client would do it for him, and the time decides
        await Until(() => b.Got(m => m is [22L, 2L, long who, 3L, 1L, 2L] && who == a.Pid), "that one has accepted");
        await Until(() => b.Hears("Arena: you fight for"), "a match");
        await Until(() => a.Hears("Round 1 begins"), "round 1");
        await Until(() => b.Hears("Round 1 begins"), "round 1");
        var match = game.MatchForTest(a.Pid)!;
        Expect(match is not null && game.MatchForTest(b.Pid) == match && ca().Place.Copy == match.Copy && cb().Place.Copy == match.Copy && Matches.IsArena(ca().Place.Map) && match.Of(a.Pid)!.Team != match.Of(b.Pid)!.Team
            && Math.Sqrt(Math.Pow(ca().Place.X - cb().Place.X, 2) + Math.Pow(ca().Place.Y - cb().Place.Y, 2)) > 5000, "Arena: both are on a copy of an arena, in different teams, at both ends");
        Expect(!game.FightForTest.IsFoe(a.Pid, b.Pid), "Arena: nobody can be hit before the round begins");
        await Until(() => a.Hears("Fight!"), "the beginning");
        int sideB = match.Of(b.Pid)!.Team == Matches.Red ? Sides.Red : Sides.Blue;
        var near = ca().Place;
        await b.Say(97, new LuaTable().Set("x", near.X + 300).Set("y", near.Y).Set("z", near.Z));
        cb().Place = near with { X = near.X + 300 }; // the way is long, and the server would not believe a jump
        await a.Say(97, new LuaTable().Set("x", near.X).Set("y", near.Y).Set("z", near.Z));
        await Until(() => a.Sees(World.FightsForSide(b.Pid, true)), "the other team");
        Expect(game.FightForTest.IsFoe(a.Pid, b.Pid) && a.Sees(World.TakesSide(b.Pid, sideB)), "Arena: then the other one is an enemy, and the client is told so as soon as they see each other");

        game.FightForTest.Fall(b.Pid);
        int winner = match.Of(a.Pid)!.Team;
        await Until(() => a.Hears($"Round 1: {Matches.NameOf(winner)} has won"), "the end of round 1");
        await Until(() => b.Hears("You get up again with the next round"), "what happens to the fallen");
        Expect(match.Won[winner] == 1 && !game.FightForTest.IsFoe(a.Pid, b.Pid) && game.FightForTest.DeathOf(b.Pid) is not null, "Arena: whoever is left standing wins the round, the other one stays down until the next");
        await Until(() => b.Hears("Round 2 begins"), "round 2");
        Expect(game.FightForTest.DeathOf(b.Pid) is null && game.FightForTest.LifeOf(b.Pid) == 1, "Arena: both begin the next round with all of their health");
        a.Forget();
        await Until(() => a.Hears("Fight!"), "round 2 begins");
        game.FightForTest.Fall(b.Pid);
        int Coins(Connection c, int tid) => c.Items!.Count(tid);
        await Until(() => a.Hears("wins the match 2:0"), "the end of the match");
        await Until(() => a.Hears("score 1016 (+16), 1 victories, 0 defeats"), "the record");
        await Until(() => b.Hears("score 1000 (+0), 0 victories, 1 defeats"), "the record");
        Expect(Coins(ca(), Matches.Seal) == 80 && Coins(cb(), Matches.Seal) == 0 && Coins(ca(), Matches.Heart) == 20 && Coins(cb(), Matches.Heart) == 20 && Coins(cb(), Matches.HalfToken) == 40 && a.Sees(World.Arena(a.Pid, 1016, 1000)),
            "Arena: both get what the client promises, only the winner seals, and his window shows the new score");
        await Until(() => ca() is { InWorld: true, Place.Copy: null }, "the way back");
        await Until(() => cb() is { InWorld: true, Place.Copy: null }, "the way back");
        Expect(ca().Place.Map == homeA.Map && cb().Place.Map == homeB.Map && Math.Abs(ca().Place.X - homeA.X) < 1 && game.MatchForTest(a.Pid) is null && game.FightForTest.DeathOf(b.Pid) is null && !game.FightForTest.IsFoe(a.Pid, b.Pid), "Arena: afterwards everybody is back where he came from");

        // Somebody gives up
        foreach (var who in new[] { a, b }) { who.Forget(); await who.Say(528, Matches.Small, true, false, false, true, false); }
        await Until(() => a.Got(m => m is [540L, 2L]) && b.Got(m => m is [540L, 2L]), "both signed up");
        await a.Say(115, 0, "!arena now");
        await Until(() => a.Hears("Arena: you fight for"), "the second match");
        await Until(() => a.Hears("Fight!"), "its beginning");
        await Until(() => b.Hears("Fight!"), "its beginning");
        await b.Say(115, 0, "!leave");
        await Until(() => cb() is { InWorld: true, Place.Copy: null }, "the way out");
        await Until(() => a.Hears("wins the match"), "the victory");
        Expect(a.Hears("Räuber has left the arena") && Matches.Of(Matches.Small, a.Pid).Won == 2 && Matches.Of(Matches.Small, b.Pid).Lost == 2, "Arena: whoever leaves gives the match up");
        await Until(() => ca() is { InWorld: true, Place.Copy: null }, "the way back");
        await Task.Delay(1500, all); // the server takes one chat line a second in the long run
        await a.Say(115, 0, "!arena top");
        await Until(() => a.Hears("1. Ritter 1031 (2:0), 2. Räuber 1000 (0:2)"), "the best ones");
        // A group fights among itself: nothing is written down and nothing given
        Expect(game.GatherForTest(a.Pid, b.Pid), "Arena: both are in one group");
        foreach (var who in new[] { a, b }) who.Forget();
        await b.Say(528, Matches.Practice, false, false);
        await Until(() => b.Hears("Only the leader of a group"), "that only the leader may");
        await a.Say(528, Matches.Practice, false, false);
        await Until(() => a.Got(m => m is [514L, 194L, _, _, _, LuaTable all, ..] && all["team1"] is LuaTable { Hash.Count: 2 }), "the question");
        await Until(() => a.Hears("Fight!") && b.Hears("Fight!"), "practice");
        Expect(game.MatchForTest(a.Pid) is { Practice: true } practice && practice.Of(a.Pid)!.Team == Matches.Red && practice.Of(b.Pid)!.Team == Matches.Blue && game.FightForTest.IsFoe(a.Pid, b.Pid), "Arena: a group can fight among itself, the first half against the second");
        int seals = Coins(ca(), Matches.Seal);
        await b.Say(115, 0, "!leave");
        await Until(() => a.Hears("wins the match"), "the end of practice");
        await Until(() => ca() is { InWorld: true, Place.Copy: null }, "the way back");
        Expect(Coins(ca(), Matches.Seal) == seals && Matches.Of(Matches.Small, a.Pid).Won == 2, "Arena: practice gives nothing and is not written down");
        stop.Cancel();
        await serve;
        await game.Closed(TimeSpan.FromSeconds(3));
    }
}
