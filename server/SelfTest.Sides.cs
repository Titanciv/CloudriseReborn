using System.Buffers.Binary;

namespace CloudriseReborn;

static partial class SelfTest
{
    /// <summary>Who is whose enemy between the two sides, and that the program of the client switches it. 1 is red, 2 and 4 are blue, 3 has no side.</summary>
    static async Task SideRules()
    {
        // As game/actor_proxy.c of the client has it
        Expect(Sides.Relation(1, true, 2, true) == -1 && Sides.Relation(1, true, 1, true) == 1 && Sides.Relation(1, true, 2, false) == 0 && Sides.Relation(1, false, 2, true) == 0 && Sides.Relation(1, false, 2, false) == 1
            && Sides.Relation(0, true, 2, true) == 0 && Sides.Relation(0, false, 0, false) == 1, "Seiten: Feind ist nur, wer auf der anderen Seite ist und auch kämpft");
        Expect(Sides.IsOpen(new(3, 0, 0, 0, 0)) && !Sides.IsOpen(new(14, 0, 0, 0, 0)) && !Sides.IsOpen(new(HomeRules.Map, 0, 0, 0, 0)) && !Sides.IsOpen(new(1028, 0, 0, 0, 0)), "Seiten: gekämpft wird nur draußen, nicht in Cloudrise, daheim oder in Dungeons");
        Expect(Sides.Crowded(0, 0).Many == "人数均衡" && Sides.Crowded(10, 30).Many == "人数较少" && Sides.Crowded(30, 10).Many == "人数较多" && Sides.Smaller(3, 1) == Sides.Blue && Sides.Smaller(1, 3) == Sides.Red, "Seiten: das Fenster empfiehlt die kleinere");
        var kept = Sides.With(new LuaTable().Set("other", 5L), Sides.Blue, 77);
        Expect(Sides.Of(kept) == (Sides.Blue, 77) && kept["other"] is 5L && Sides.Of(null) == (0, 0) && Sides.Of(new LuaTable().Set("side", new LuaTable().Set("side", 9L))) == (0, 0), "Seiten: gespeichert bei den Einstellungen, Unsinn zählt nicht");

        // Victories: a new day and a new week begin at nothing, only the hours of the event count for the day, and the side stays
        var won = Sides.WithVictory(Sides.WithVictory(kept, 5, 3, false), 5, 3, true);
        Expect(Sides.Victories(won, 5, 3) == (1, 2) && Sides.Victories(won, 6, 3) == (0, 2) && Sides.Victories(won, 6, 4) == (0, 0) && Sides.Victories(null, 5, 3) == (0, 0) && Sides.Of(won) == (Sides.Blue, 77) && won["other"] is 5L
            && Sides.Victories(Sides.WithVictory(won, 6, 4, true), 6, 4) == (1, 1), "Seiten: Siege zählen für den Tag und die Woche");
        DateTime At(int day, int hour, int minute) => new(2026, 12, day, hour, minute, 0); // the 28th is a Monday
        Expect(Sides.IsEvent(At(29, 19, 30), 33) && !Sides.IsEvent(At(29, 19, 29), 33) && !Sides.IsEvent(At(28, 20, 0), 33) && Sides.IsEvent(At(26, 13, 0), 21) && Sides.IsEvent(At(27, 23, 0), 2534) && !Sides.IsEvent(At(27, 23, 1), 2534)
            && !Sides.IsEvent(At(26, 15, 0), 3), "Seiten: die Zeiten und Karten des Ereignisses stehen im Client");
        Expect(Sides.Apart(1, 2) && !Sides.Apart(1, 1) && !Sides.Apart(0, 2) && !Sides.Apart(1, 0) && Titles.All.Values.All(t => t.Fits(1) == t.Fits(1, Sides.None)) && !(new Titles.Title("x", 1, 0, ~0, [Sides.Red]) is var red && (red.Fits(1) || red.Fits(1, Sides.Blue) || !red.Fits(1, Sides.Red))), "Seiten: Titel einer Seite trägt nur, wer dazugehört");
        var folder = Path.Combine(Path.GetTempPath(), "cloudrise-selftest-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(folder);
            GuildSides.Open(folder);
            GuildSides.Keep(4, new("Wolken", Sides.Red, new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc)));
            GuildSides.Open(folder);
            Expect(GuildSides.Of(4, "wolken") is { Side: Sides.Red, Joined.Day: 1, Left: null } && GuildSides.Of(4, "Berge").Side == Sides.None && GuildSides.Of(5, "Wolken").Side == Sides.None, "Seiten: die einer Gilde übersteht einen Neustart, eine andere Gilde erbt sie nicht");
            File.WriteAllText(Path.Combine(folder, "guild-sides.json"), "{\"4\":{\"side\":1},\"5\":{\"name\":\"x\",\"side\":9},\"6\":null,\"7\":{\"name\":\"gut\",\"side\":2}}");
            GuildSides.Open(folder);
            Expect(GuildSides.Of(4, "").Side == 0 && GuildSides.Of(5, "x").Side == 0 && GuildSides.Of(7, "gut").Side == Sides.Blue, "Seiten: Unsinn in der Datei zählt nicht");
        }
        finally { Directory.Delete(folder, true); GuildSides.Open(Path.Combine(folder, "gone")); }

        const int Strikes = 900401, Bursts = 900403, Heals = 900402;
        var places = new Dictionary<long, Place> { [1] = new(3, 0, 0, 0, 0), [2] = new(3, 200, 0, 0, 180), [3] = new(3, 150, 50, 0, 0), [4] = new(3, 250, 0, 0, 180) };
        var sent = new List<object?[]>();
        var shown = new List<byte[]>();
        var fight = new Fight((_, _, _, f) => { lock (sent) shown.Add(f); }, (_, _, m) => { lock (sent) sent.Add(m); }, (_, _) => { }, places.GetValueOrDefault, (_, _, _) => { }, _ => Stats.Bare, _ => null,
            (_, _, _) => { }, (_, _, _) => { }, _ => [1, 2, 3, 4]);
        static Lua.Table Row(params (string Name, object? Value)[] all) { var t = new Lua.Table(); foreach (var (name, value) in all) t[name] = value; return t; }
        static Lua.Table Skill(long effect) => Row(("cast_time", 0L), ("launch_time", 10L), ("cast_distance", 500L), ("ie_id", Lua.Table.Of(effect)), ("ie_time", Lua.Table.Of(1L)));
        var real = Library.Open();
        bool original = real?.Program($"combat/skill/{Sides.Switch}") is not null;
        fight.UsePrograms(true, new Library(name => name == $"combat/skill/{Sides.Switch}" ? real?.Program(name) : null, (kind, id) => (kind, id) switch
        {
            ("skill", Sides.Switch) => Row(("cast_time", 100L), ("launch_time", 10L), ("cast_distance", 0L)),
            ("skill", Strikes) => Skill(1), ("skill", Heals) => Skill(2), ("skill", Bursts) => Skill(3),
            ("effect", 1) => Row(("effect_type", 4L), ("IFF", 1L), ("target_relation", 1L), ("range_type", 1L), ("property1", 17L), ("ratio1", 9.0), ("pvpratio1", 2.0), ("resource", 1L)),
            ("effect", 2) => Row(("effect_type", 5L), ("IFF", 2L), ("target_relation", 2L), ("range_type", 1L), ("property1", 95L), ("ratio1", 1.0), ("resource", 1L)),
            ("effect", 3) => Row(("effect_type", 4L), ("IFF", 1L), ("target_relation", 1L), ("range_type", 2L), ("range_param1", 1000L), ("max_effected", 10L), ("property1", 17L), ("ratio1", 1.0), ("resource", 1L)),
            _ => null,
        }));
        var (rests, hints, beaten) = (new List<(int, int)>(), new List<string>(), new List<(long, long)>());
        (fight.RestButton, fight.Hinted, fight.Beaten) = ((_, button, time) => { lock (sent) rests.Add((button, time)); }, (_, text) => { lock (sent) hints.Add(text); }, (who, by, all) => { lock (sent) beaten.AddRange(all.Select(one => (who, one))); });
        async Task<(long By, long To, double Much)[]> Use(long by, int skill, long target, int wait = 150)
        {
            lock (sent) sent.Clear();
            fight.Cast(by, places[by], new World.Cast(skill, target, new byte[45]));
            await Task.Delay(wait);
            lock (sent) return [.. sent.Where(m => m[0] is World.CombatResult).Select(m => ((long)m[1]!, (long)m[2]!, Math.Abs((double)m[7]!)))];
        }
        using var stop = new CancellationTokenSource();
        var run = fight.Run(stop.Token);
        fight.TakeSide(1, Sides.Red);
        foreach (long blue in new[] { 2L, 4 }) fight.TakeSide(blue, Sides.Blue);
        Expect(await Use(1, Strikes, 2) is [] && !fight.SideOf(1).Fights, "Seiten: gewählt ist noch nicht gekämpft");
        if (original)
        {
            await Use(1, Sides.Switch, 0, 600);
            Expect(fight.SideOf(1) == (Sides.Red, true) && shown.Any(f => f.AsSpan().SequenceEqual(World.FightsForSide(1, true))), "Seiten: das Programm des Clients schaltet ein");
            lock (sent) Expect(rests.Select(r => r.Item1).Order().SequenceEqual(Sides.Buttons) && rests.All(r => r.Item2 is > 0 and <= 86_400_000) && hints is [var on] && on.Contains("已开启"), $"Seiten: danach ruhen die Knöpfe bis sechs Uhr ({string.Join(' ', rests)}, {string.Join(' ', hints)})");
            await Use(3, Sides.Switch, 0, 400);
            Expect(!fight.SideOf(3).Fights, "Seiten: ohne Seite schaltet das Programm nichts");
        }
        else fight.SetFights(1, true);
        Expect(await Use(1, Strikes, 2) is [] && await Use(2, Strikes, 1) is [], "Seiten: wer selbst nicht kämpft, wird nicht getroffen");
        Expect(await Use(1, Heals, 3) is not [(1, 3, _)], "Seiten: wer kämpft, hat mit Unbeteiligten nichts zu tun");
        foreach (long blue in new[] { 2L, 4 }) fight.SetFights(blue, true);
        Expect(await Use(1, Strikes, 2) is [(1, 2, > 0)] && await Use(2, Strikes, 1) is [(2, 1, > 0)], "Seiten: jetzt treffen sich beide");
        Expect((await Use(1, Bursts, 0)).Select(h => h.To).Order().SequenceEqual([2, 4]) && await Use(2, Strikes, 4) is [], "Seiten: eine Fläche trifft alle der anderen Seite, sonst niemanden");
        fight.Spare(4, 60_000);
        Expect(await Use(1, Strikes, 4) is [] && await Use(4, Strikes, 1) is [], "Seiten: wer gerade erst ankommt oder aufsteht, wird in Ruhe gelassen");
        fight.Spare(4, 0);
        fight.AreMates = (a, b) => (a, b) is (1, 2) or (2, 1);
        Expect(await Use(1, Strikes, 2) is [] && await Use(1, Strikes, 4) is [(1, 4, > 0)], "Seiten: wer in einer Gruppe ist, tut sich nichts");
        fight.AreMates = (_, _) => false;
        places[4] = places[4] with { Map = 14 }; places[1] = places[1] with { Map = 14 };
        Expect(await Use(1, Strikes, 4) is [], "Seiten: auf einer friedlichen Karte auch nicht");
        places[4] = places[4] with { Map = 3 }; places[1] = places[1] with { Map = 3 };
        for (int i = 0; i < 200 && fight.DeathOf(2) is null; i++) await Use(1, Strikes, 2, 30);
        Expect(fight.DeathOf(2) is not null && beaten.Contains((2, 1)), "Seiten: wer verliert, fällt wirklich, und man erfährt durch wen");
        fight.TakeSide(4, Sides.None);
        Expect(fight.SideOf(4) == (Sides.None, false) && await Use(1, Strikes, 4) is [] && !fight.SetFights(4, true), "Seiten: wer sie verlässt, ist draußen");
        stop.Cancel();
        await run;
    }

    /// <summary>The same over the connection: the window, joining, the buttons, what the other one sees, and leaving.</summary>
    static async Task Sided(Game game, Peer a, long pidA, Peer b, long pidB, Func<Peer, object?[], Task<(List<object?[]> Said, List<byte[]> Frames)>> send)
    {
        static bool Has(List<byte[]> frames, byte[] wanted) => frames.Any(f => f.AsSpan().SequenceEqual(wanted));
        static LuaTable With(string key, long side) => new LuaTable().Set(key, side);
        Task<(List<object?[]> Said, List<byte[]> Frames)> Ask(Peer p, string what, LuaTable? values = null) => send(p, values is null ? [Game.InvokeServer, Sides.Script, what] : [Game.InvokeServer, Sides.Script, what, values]);
        var before = Sides.ForTest;
        try
        {
            Sides.ForTest = new() { Peaceful = [] };
            Expect((await Ask(a, "RecommendedCamp")).Said.Any(m => m is [(long)World.InvokeClient, Sides.Window, "OpenRecommendedCamp", bool]), "Seiten: das Fenster geht auf");
            Expect((await Ask(a, "GetCampMemberStatus", With("nTargetCamp", 1))).Said.Any(m => m is [(long)World.InvokeClient, Sides.Window, "OnJoinCampCallback", 1L, LText, LText]), "Seiten: vor dem Beitritt fragt es nach");
            foreach (var bad in new object?[][] { [Game.InvokeServer, Sides.Script, "OnPlayerClickCamp"], [Game.InvokeServer, Sides.Script, "OnPlayerClickCamp", With("nCamp", 7)], [Game.InvokeServer, Sides.Script, "GetCampMemberStatus", "x"] })
                Expect(!(await send(a, bad)).Frames.Any(f => Has([f], World.TakesSide(pidA, 1))), "Seiten: Unsinn bleibt ohne Folgen");
            var (said, frames) = await Ask(a, "OnPlayerClickCamp", With("nCamp", 1));
            Expect(Has(frames, World.TakesSide(pidA, Sides.Red)) && Sides.Buttons.All(k => said.Any(m => m is [277L, long id, LuaTable, 0L] && id == k)), "Seiten: beigetreten, die Knöpfe sind da");
            Expect(Has((await send(b, [115, 0, ""])).Frames, World.TakesSide(pidA, Sides.Red)), "Seiten: andere sehen die Seite");
            Expect(!Has((await Ask(a, "OnPlayerClickCamp", With("nCamp", 2))).Frames, World.TakesSide(pidA, Sides.Blue)), "Seiten: wechseln geht nicht einfach so");
            Expect((await send(a, [115, 0, "!side"])).Said.Any(m => m.Any(x => x is string s && s.Contains("the red side"))), "Seiten: !side sagt, wo man ist");
            (_, frames) = await send(a, [85, Sides.Buttons[0]]);
            for (int i = 0; i < 300 && !Has(frames, World.FightsForSide(pidA, true)); i++) { await Task.Delay(50); frames.AddRange((await send(a, [115, 0, ""])).Frames); }
            Expect(Has(frames, World.FightsForSide(pidA, true)), "Seiten: der Knopf schaltet den Kampf ein");
            Expect(!Has((await send(b, [85, Sides.Buttons[0]])).Frames, World.FightsForSide(pidB, true)), "Seiten: wer keine hat, kann nichts einschalten");
            Expect(!Has((await Ask(b, "OnPlayerClickCamp", With("nCamp", 2))).Frames, World.TakesSide(pidA, Sides.None)), "Seiten: der andere wählt blau");
            // The page for fights between players counts it for everybody who has helped
            game.FightForTest.Beaten!(pidB, pidA, [pidA]);
            var here = game.PlayerForTest(pidA)!.Place;
            bool heard = a.WithBounties; // the test client leaves such values out otherwise
            a.WithBounties = true;
            (said, _) = await send(a, [97, new LuaTable().Set("x", here.X).Set("y", here.Y).Set("z", here.Z)]); // the server looks at what has happened whenever somebody says where he is
            a.WithBounties = heard;
            Expect(said.Any(Counts), "Seiten: ein Sieg zählt auf der Seite im Charakterfenster");
            bool Counts(object?[] m) => m is [744L, long who, LuaTable values, ..] && who == pidA && values[Sides.Counters(Sides.Red).Weekly] is 1L && values[Sides.Counters(Sides.Red).Daily] is 0L or 1L;
        }
        finally { Sides.ForTest = before; }
        // The administrator leaves at once, everybody else from the next week on
        await send(a, [115, 0, "!side leave"]);
        await send(b, [115, 0, "!side leave"]);
    }

    /// <summary>A guild chooses a side: the window, who may, what the members see, and who does not fit in any more. The leader is an administrator, the member and the stranger are not.</summary>
    static async Task GuildSided(long guild, Peer leader, Peer member, long pidMember, Peer stranger, Func<Peer, object?[], Task<List<object?[]>>> send, Func<string, long, Task<bool>> saved)
    {
        static LuaTable With(long side) => new LuaTable().Set("nCamp", side);
        object?[] Choose(long side) => [Game.InvokeServer, Sides.Script, "OnPlayerClickCamp", With(side)];
        static bool Now(List<object?[]> said, long guild, long side) => said.Any(m => m is [(long)Guilds.SideChosen, long g, long s] && g == guild && s == side);
        static bool Fails(List<object?[]> said, long why) => said.Any(m => m is [(long)Guilds.Error, long e, ..] && e == why);
        static bool Hears(List<object?[]> said, string text) => said.Any(m => m.Any(x => x is string s && s.Contains(text)));
        const long NotYours = -8607542151222925755, OthersInside = 7945692411075597470;
        var before = Sides.ForTest;
        try
        {
            Sides.ForTest = new() { Peaceful = [], Level = 1 };
            Expect((await send(member, [115, 0, "!guild side red"])).Any(m => m is [(long)World.InvokeClient, "Guild", "GuildCampChangeOpen", 1L]), "Gildenseite: das Fenster des Clients fragt noch einmal nach");
            Expect(Fails(await send(member, [Guilds.WishSide, 1]), NotYours), "Gildenseite: nur die Leitung darf wählen");
            Expect(Now(await send(leader, [Guilds.WishSide, 1]), guild, Sides.Red) && Now(await send(member, [115, 0, ""]), guild, Sides.Red), "Gildenseite: gewählt, alle Mitglieder erfahren es (135)");
            Expect(Fails(await send(leader, [Guilds.WishSide, 1]), NotYours) && await send(leader, [Guilds.WishSide, 2]) is var early && !Now(early, guild, Sides.Blue) && Hears(early, "again in 60 days"), "Gildenseite: danach muss sie 60 Tage ruhen");
            Expect((await send(leader, [288, 1, 7])).Any(m => m is [(long)Guilds.List, LuaTable { Array: var all }, ..] && all.OfType<LuaTable>().Any(g => Equals(g["id"], guild) && g["camp"] is 1L)), "Gildenseite: die Liste der Gilden zeigt sie");
            Expect(Hears(await send(member, Choose(2)), "Your guild fights for the red side"), "Gildenseite: ein Mitglied kann nicht zur anderen Seite");
            await send(member, Choose(1));
            Expect((await send(leader, [115, 0, ""])).Any(m => m is [552L, _, LuaTable did] && Equals(did["pid"], pidMember) && did["camp"] is 1L), "Gildenseite: die anderen sehen, welche Seite ein Mitglied hat (552)");
            Expect(Fails(await send(leader, [115, 0, "!guild side blue"]), OthersInside), "Gildenseite: solange einer drüben ist, kann die Gilde nicht wechseln");
            Expect(await saved($"SELECT value FROM character_properties WHERE character_id = {pidMember} AND name = '{Sides.Actor}'", 1), "Gildenseite: die Seite steht auch für Abwesende in der Datenbank");
            await send(stranger, Choose(2));
            Expect(Hears(await send(stranger, [37, guild]), "fights for the other side"), "Gildenseite: Gegner können sich nicht bewerben");
            Expect(Now(await send(leader, [115, 0, "!guild side none"]), guild, Sides.None), "Gildenseite: der Admin nimmt sie sofort zurück");
        }
        finally { Sides.ForTest = before; }
    }
}
