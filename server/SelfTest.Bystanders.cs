using System.Net;
using System.Net.Sockets;
using System.Text.Json;

namespace CloudriseReborn;

/// <summary>The everyday people: who of the original stands on a map beside our own, and that a player has those around him. All of them are made up.</summary>
static partial class SelfTest
{
    static async Task<bool> BystanderPart()
    {
        string dir = Directory.CreateTempSubdirectory("bystanders").FullName;
        using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(2));
        try
        {
            Config.Now = Config.Now with { Bystanders = true };
            BystanderTables();
            Feasts();
            BystanderRules();
            Strolling();
            await BystandersOverTheWire(dir, stop.Token);
            Console.WriteLine("Teil Leute bestanden");
            return true;
        }
        catch (Exception e) { Console.WriteLine("Teil Leute FEHLGESCHLAGEN: " + e); return false; }
        finally { stop.Cancel(); Game.CastScale = 1; Bystanders.ForTest(null); Sayings.ForTest(null); Origin.AfterTest(); if (Directory.Exists(dir)) try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static void Feasts()
    {
        Origin.ForTest(null);
        var noon = new DateTime(2027, 1, 2, 12, 0, 0);
        Expect(Festivals.IsOn(Festivals.NewYear, noon) is null && Festivals.Told(noon).Count() == 1 && Decorations.On(4, new(2027, 2, 6))!["newyear"] is true && Decorations.On(4, new(2027, 2, 24))!["newyear"] is false, "Festivals: without a calendar the moon says when the new year is");
        Origin.ForTest(new([], [], []) { Calendar = new() { [Festivals.NewYear] = [["2026-2-12", "2026-03-05"], ["2027-2-4", "2027-02-25"]], ["2021Winter"] = [["2026-12-17", "2027-01-07"]], [Festivals.Kites] = [["2020-4-1", "2020-4-22"]] } });
        Expect(Festivals.IsOn("2021Winter", noon) is true && Festivals.IsOn("2021Winter", new(2026, 12, 17, 5, 59, 0)) is false && Festivals.IsOn("2021Winter", new(2027, 1, 7, 6, 0, 0)) is false && Festivals.IsOn(Festivals.NewYear, noon) is false && Festivals.IsOn(Festivals.Kites, noon) is false,
            "Festivals: each has its days, which begin at six");
        Expect(Festivals.Told(noon).SequenceEqual(["Winter Solstice: until 7 January", "Spring Festival: 4 February to 25 February"]) && Decorations.On(4, new(2027, 2, 24))!["newyear"] is true, "Festivals: what is on, what comes next, and the lanterns hang as long");
        const string Since = "chinesenewyear_start-06:00:00", Until = "chinesenewyear_end-06:00:00";
        Expect(!Festivals.IsBetween(Since, Until, noon) && Festivals.IsBetween(Since, Until, new(2027, 2, 4, 6, 0, 0)) && !Festivals.IsBetween(Since, Until, new(2027, 2, 25, 6, 0, 0)) && Festivals.IsBetween("chinesenewyear_start+1-06:00:00", "chinesenewyear_start+2-06:00:00", new(2027, 2, 5, 12, 0, 0))
            && !Festivals.IsBetween("chinesenewyear_start+1-06:00:00", "chinesenewyear_start+2-06:00:00", new(2027, 2, 4, 12, 0, 0)) && !Festivals.IsBetween("nobody", "", noon) && !Festivals.IsBetween("other_start-06:00:00", "other_end-06:00:00", noon), "Festivals: whoever comes for one or for a single day of it");
        Origin.AfterTest();
    }

    static Dictionary<string, JsonElement> Body(string name, string model, params string[] no)
    {
        var look = new Dictionary<string, JsonElement> { ["prop_base_model_id"] = JsonSerializer.SerializeToElement(model), ["prop_npc_race"] = JsonSerializer.SerializeToElement(1), ["prop_npc_org"] = JsonSerializer.SerializeToElement(12) };
        if (name != "") look["prop_base_name"] = JsonSerializer.SerializeToElement($"L(\"{name}\")");
        foreach (var field in no) look[field] = JsonSerializer.SerializeToElement(0);
        return look;
    }

    static void BystanderTables()
    {
        string folder = Directory.CreateTempSubdirectory("bystandertables").FullName;
        try
        {
            string zip = Path.Combine(folder, Original.File);
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            {
                void Put(string name, string text) { using var w = new StreamWriter(z.CreateEntry(name == "index.txt" ? name : "data/tables/" + name).Open()); w.Write(text); }
                Put("index.txt", "1 test");
                Put("npc/npc_list.tab", "ID\tcategory\n\t\n1\t通用\\\\青男\n2\tCommon\\\\Town\\\\Story\n3\t活动\\\\Festival\n4\tCommon\\\\Town\n5\tCommon\\\\Town\n6\t系统\\\\秘境\n7\tCommon\\\\Town\\\\氛围\n".Replace("\\\\", "\\"));
                Put("maps/3/actors.tab", "templ_id\tx\ty\tz\tyaw\tuuid\tpath\trandom_move_range\tnormal_action\toverwrite_action_idle\tstarttime\tplanes\tpatrol_array_leader_nickName\tendtime\n" + string.Concat(Enumerable.Repeat("\t", 13)) + "\n"
                    + "1\t10\t0\t0\t-90\tscene_1\t8\t0\t505\n1\t20\t0\t0\t0\tLead\t8\n1\t30\t0\t0\t0\tx\t0\t0\t0\t\t\t\tLead\n2\t40\t0\t0\t0\ty\t0\t300\t0\tc10\n2\t50\t0\t0\t0\tz\t0\t0\t0\t\t\tm03_3\n1\t60\t0\t0\t0\tw\t0\t0\t0\t\tfest-06:00:00\n3\t70\t0\t0\n4\t80\t0\t0\n5\t90\t0\t0\n6\t100\t0\t0\n7\t110\t0\t0\n9\t120\t0\t0\n"
                    + "1\t130\t0\t0\t0\tv\t0\t0\t0\t\tvery_start-06:00:00\t\t\tpatch30_start-06:00:00\n1\t140\t0\t0\t0\tn\t0\t0\t0\t\tpatch30_start-06:00:00\t\t\tvery_end-06:00:00\n");
                Put("maps/3/path_list.tab", "ID\tszPathName\tszPathType\n\t\t\n8\tround\tloop\n");
                Put("maps/3/path/round.tab", "fX\tfY\tfZ\tdwWaitMS\n\t\t\t\n0\t0\t0\t0\n100\t0\t0\t500\n");
                Put("maps/transport_config.tab", "SceneID_To\tSceneID_From\tTransName\tType\tfX\tfY\tfZ\tRotationAngle\tfYaw\n\t\t\twild\t\t\t\t\t\n14\t\t\twild\t1\t2\t3\t-10\t\n14\t3\t\twild\t4\t5\t6\t0\t-20\n14\t2\tx\twild\t7\t8\t9\n");
            }
            using var tables = Original.Open(zip)!;
            static Dictionary<object, object?> Row(string name, string model, long org = 12) => new() { ["prop_base_name"] = $"L(\"{name}\")", ["prop_base_model_id"] = model, ["prop_npc_org"] = org };
            var npcs = new Dictionary<int, Dictionary<object, object?>> { [1] = Row("Man", "man"), [2] = Row("Hero", "hero"), [3] = Row("Lantern", "lamp"), [4] = Row("步云洲传送门", "portal_city"), [5] = Row("Ghost", "nil"), [6] = Row("步云洲", "portal_raid"), [7] = Row("Wolf", "wolf", 16) };
            var file = Content.OriginalContent(tables, [3], npcs.GetValueOrDefault, _ => true, open: map => map == 3);
            var folk = file.Maps[3].Folk;
            Expect(folk.Length == 13 && folk.Index().Where(f => f.Item.Everyday).Select(f => f.Index).SequenceEqual([0, 1, 2, 3, 11]) && folk.Index().Where(f => f.Item.Plain).Select(f => f.Index).SequenceEqual([0, 1, 2, 11]), $"People: no quest, no festival, no dungeon, nobody to fight, nobody without a body and nobody of version 3 ({string.Join(' ', folk.Index().Where(f => f.Item.Everyday).Select(f => f.Index))})");
            Expect(folk[0] is { Way: 8, Band: 0, Pose: 505, At: [10, 0, 0, 270] } && folk[1] is { Way: 8, Band: 1, Aside: null } && folk[2] is { Way: 8, Band: 1, Aside: not null } && folk[3] is { Way: 0, Wander: 300, Idle: "c10" } && folk[5].Time is ["fest-06:00:00", ""] && file.Maps[3].Ways.ContainsKey(8)
                && file.Looks.Keys.SequenceEqual([1, 2]), "People: how they stand, on which way, in whose company, and their looks");
            Expect(Content.OriginalContent(tables, [3], npcs.GetValueOrDefault, _ => true).Maps[3].Folk.All(f => !f.Everyday), "People: only the open world has them");
            var gates = Content.GateContent(tables, new Dictionary<int, string> { [3] = "长安城区", [14] = "步云洲", [99] = "步云洲" }, npcs.GetValueOrDefault, _ => null);
            Expect(gates is { Count: 1 } && gates[3] is [{ Tid: 4, Map: 14, At: [80, 0, 0, 0], Arrive: [4, 5, 6, 340] }] && tables.ArrivalFrom(14, 77) is [1, 2, 3, 350] && tables.ArrivalFrom(15, 3) is null && Content.GoalOf("前往长合山") == "长合山", "People: a portal leads where its name says, and one comes out where the original said");
        }
        finally { Directory.Delete(folder, true); }
    }

    static void BystanderRules()
    {
        var looks = new Dictionary<int, Dictionary<string, JsonElement>>
        {
            [1] = Body("Soldier", "man"), [2] = Body("Soldier", "man"), [3] = Body("Hero", "hero"), [4] = Body("Hero", "hero"), [5] = Body("Hero", "hero"), [6] = Body("Sage", "sage"), [7] = Body("Sage", "sage"),
            [8] = Body("Smith", "man"), [9] = Body("", "cart"), [10] = Body("Cook", "man"),
        };
        static Origin.Someone At(int tid, float x, bool plain = false) => new(tid, [x, 0, 0, 90]) { Everyday = true, Plain = plain };
        static Quests.Npc Ours(int tid, float x, Dictionary<string, JsonElement> look) => new(tid, 100_000 + tid, x, 0, 0, 0, look);
        Origin.Someone[] folk =
        [
            At(1, 0, true), At(1, 1000, true), At(2, 2000, true), // three soldiers, one of them is our own
            At(3, 3000), At(4, 4000), At(5, 5000),                 // the hero of a story, once for every part of it. We have him
            At(6, 6000), At(7, 7000),                              // another one, whom we do not have
            At(8, 8000) with { Pose = 505, Idle = "c10", Size = [2, 2] }, At(9, 9000), At(10, 10_000), At(10, 10_030) with { Everyday = false },
        ];
        var faces = Bystanders.Faces(looks.Values);
        var all = Bystanders.Pick(folk, [Ours(1, 50, looks[1]), Ours(4, 90_000, looks[4]), Ours(77, 9_020, looks[10])], looks.GetValueOrDefault, faces, 500);
        Expect(faces.SetEquals(["hero", "sage"]) && all.Select(n => n.Tid).SequenceEqual([1, 2, 6, 8]) && all.Select(n => n.Uid).SequenceEqual([501L, 502L, 506L, 508L]), $"People: soldiers stay except for the one who is ours, a hero of ours is left to us, of another only the first stays, and nobody stands inside of somebody ({string.Join(' ', all.Select(n => n.Tid))})");
        Expect(all[3] is { Pose: 505, Idle: "c10", Habit: "", Bystander: true, Stretch: [2, 2], Face: 90 } && Bystanders.Pick(folk, [], looks.GetValueOrDefault, faces, 0).Length == 8 && Bystanders.Pick(folk, [], _ => null, faces, 0).Length == 0, "People: they keep how they stand");
        var pose = new Props();
        pose.Add(224, 505L);
        pose.Add(79, "c10");
        Expect(World.Posed(all[3])!.AsSpan().SequenceEqual(World.Update(508, pose)) && World.Posed(all[0]) is null, "People: and the client hears of it after they have appeared");
    }

    /// <summary>A guard there and back, a group of two in a circle, and a dog around its place.</summary>
    static void Strolling()
    {
        const int Map = 3, There = 1, Around = 2;
        static Quests.Npc One(int i, float x, float y, Bystanders.Stroll way) => new(900_000 + i, Bystanders.First + i, x, y, 0, 0, Body("One", "man")) { Bystander = true, Stroll = way };
        Origin.ForTest(new(new() { [Map] = new([], null) { Ways = new() { [There] = new(false, [[0, 0, 0], [1500, 0, 0], [1500, 3000, 0]], [0, 2000, 0]), [Around] = new(true, [[0, 0, 0], [3000, 0, 0], [3000, 3000, 0]], [0, 0, 0]) } } }, [], []));
        Bystanders.ForTest(new Dictionary<int, Quests.Npc[]> { [Map] = [One(0, 0, 0, new(There, 0, null, 0)), One(1, 0, 0, new(Around, 7, null, 0)), One(2, -100, 50, new(Around, 7, [-100, 50], 0)), One(3, 5000, 5000, new(0, 0, null, 400))] });
        var all = new Strolls();
        const long Begin = 1_000_000;
        static long Of(int i) => Bystanders.First + i;
        static bool Is(Place p, double x, double y) => Math.Abs(p.X - x) < 1 && Math.Abs(p.Y - y) < 1;
        var set = all.Step(Map, Begin).Where(m => m.Uid != Of(3)).ToArray();
        Expect(set.Length == 3 && set[0] is { Speed: 150 } && Is(set[0].From, 0, 0) && Is(set[0].To, 1500, 0) && set[0].To.Face == 0 && Is(set[1].To, 3000, 0) && Is(set[2].To, 2900, 50), "People: everybody on a way sets out, whoever walks beside somebody keeps his place");
        Expect(all.Of(Map, Of(0), Begin + 5000) is ({ } half, { } goal, 150) && Is(half, 750, 0) && Is(goal, 1500, 0) && all.Of(Map, Of(0), Begin + 10_500) is ({ } stands, null, _) && Is(stands, 1500, 0), "People: where somebody is follows from the time");
        Expect(all.Step(Map, Begin + 11_000).All(m => m.Uid != Of(0)) && all.Step(Map, Begin + 12_001).Any(m => m.Uid == Of(0) && Is(m.To, 1500, 3000) && m.To.Face == 90), "People: he waits where the original did, and turns");
        all.Step(Map, Begin + 40_000);
        Expect(all.Of(Map, Of(0), Begin + 41_000) is (_, { } back, _) && Is(back, 1500, 0), "People: at the end of a way that is no circle he goes back");
        Expect(all.Of(Map, Of(1), Begin + 41_000) is (_, { } third, _) && Is(third, 3000, 3000) && all.Of(Map, Of(2), Begin + 41_000) is (_, { } beside, _) && Is(beside, 2950, 2900), "People: the one beside him turns with him");
        for (long t = Begin; t < Begin + 300_000; t += 500) all.Step(Map, t);
        Expect(all.Of(Map, Of(3), Begin + 300_000) is ({ } dog, _, _) && Math.Sqrt(Math.Pow(dog.X - 5000, 2) + Math.Pow(dog.Y - 5000, 2)) <= 401 && all.Of(Map, 5, Begin) is null, "People: an animal stays around its place");
        Bystanders.ForTest(null);
        Origin.AfterTest();
    }

    static async Task BystandersOverTheWire(string dir, CancellationToken stop)
    {
        var accounts = new Accounts(dir);
        var game = new Game(dir, accounts);
        var listener = new TcpListener(IPAddress.Loopback, 0);
        _ = Program.Serve(listener, game, stop);
        _ = game.RunWorld(stop);
        accounts.SetPassword("Townsman", "ein gutes Wort", true);
        var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find("Townsman")!, IPAddress.Loopback), "Townsman", stop);
        using var closing = tcp;
        var walker = new Walker(game, p, stop);
        var c = await walker.Arrive("Townsman", 0);
        // A town with a person every metre
        var station = Travel.Stations.Values.First(s => s.Map == 3).Place;
        float x = (float)station.X, y = (float)station.Y, z = (float)station.Z;
        const int Here = Bystanders.First;
        var quiet = Body("Passer-by", "man", "prop_npc_show_name", "prop_npc_hover");
        Quests.Npc[] row = [.. Enumerable.Range(0, 300).Select(i => new Quests.Npc(900_000 + i % 2, Here + i, x + 100 * i, y, z, 0, i % 2 == 0 ? Body("Passer-by", "man") : quiet) { Bystander = true, Pose = i == 0 ? 505 : 0 })];
        Bystanders.ForTest(new Dictionary<int, Quests.Npc[]> { [3] = row });
        // and one who walks towards him from far away, in big steps
        Origin.ForTest(new(new() { [3] = new([], null) { Ways = new() { [1] = new(true, [[x + 12_000, y, z], [x + 7_900, y, z], [x + 7_800, y, z]], [0, 0, 60_000]) } } }, [], []));
        row = [.. row, new(900_001, Here + 300, x + 7_950, y, z, 0, quiet) { Bystander = true, Stroll = new(1, 0, null, 0) }];
        Bystanders.ForTest(new Dictionary<int, Quests.Npc[]> { [3] = row });
        Sayings.ForTest(new() { [900_000] = new("Passer-by", [new("L(\"x\")", 1)]) });
        await game.GoForTest(c, station, stop);
        int Seen() => row.Take(300).Count(n => c.Sees(n.Uid));
        Expect(await walker.Until(() => c.InWorld && c.Place.Map == 3 && Seen() > 0) && Seen() <= 40 && c.Sees(Here), $"People: the closest ones come first ({Seen()})");
        Expect(await walker.Until(() => Seen() == 80) && !c.Sees(Here + 80) && c.Around.Count == 81 && c.Sees(Here + 300), $"People: in the end everybody within 80 metres, and who walks there ({Seen()})");
        walker.Said.Clear();
        await walker.Say(11, (long)Here);
        Expect(await walker.Until(() => walker.Said.Any(m => m is [378L, 50L, ..])), "People: a click, and he says his line");
        walker.Said.Clear();
        await walker.Say(11, (long)Here + 50);
        await walker.Say(11, (long)Here + 1);
        await walker.Say(11, (long)Here + 299);
        await walker.Until(() => false, patience: 400);
        Expect(!walker.Said.Any(m => m is [378L, 50L, ..]), "People: whoever is too far away, has no line or is not in sight says nothing");
        c.Place = c.Place with { X = x + 9_000 };
        Expect(await walker.Until(() => c.Sees(Here + 169)) && c.Sees(Here) && Seen() == 170, $"People: further on others come, and nobody goes at once ({Seen()})");
        c.Place = c.Place with { X = x + 11_000 };
        Expect(await walker.Until(() => !c.Sees(Here + 10) && c.Sees(Here + 189)) && c.Sees(Here + 11), "People: whoever is a good way out of sight goes");
        Config.Now = Config.Now with { Bystanders = false };
        Expect(await walker.Until(() => Seen() == 0) && c.Around.IsEmpty, "People: the host can send them all away");
        Config.Now = Config.Now with { Bystanders = true };
        Expect(await walker.Until(() => Seen() > 100), "People: and have them back");
        // A portal
        var goal = Travel.Stations.Values.First(s => s.Map == 14).Place;
        Bystanders.ForTest(new Dictionary<int, Quests.Npc[]> { [3] = [.. row, new(900_002, Bystanders.FirstGate, (float)c.Place.X + 200, y, z, 0, quiet) { Bystander = true, Leads = goal }, new(900_002, Bystanders.FirstGate + 1, (float)c.Place.X + 3000, y, z, 0, quiet) { Bystander = true, Leads = goal }] });
        Expect(await walker.Until(() => c.Sees(Bystanders.FirstGate) && c.Sees(Bystanders.FirstGate + 1)), "People: portals are there like everybody else");
        Game.CastScale = 0.05;
        await walker.Say(11, (long)Bystanders.FirstGate + 1);
        await walker.Until(() => false, patience: 500);
        Expect(c.Place.Map == 3, "People: one that is too far away does not take anybody");
        walker.Said.Clear();
        await walker.Say(11, (long)Bystanders.FirstGate);
        Expect(await walker.Until(() => c.InWorld && c.Place.Map == 14 && c.Around.IsEmpty) && Seen() == 0, "People: on another map nobody of them is left");
    }
}
