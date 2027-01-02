using System.Net;
using System.Net.Sockets;

namespace CloudriseReborn;

/// <summary>What a quest wants besides one talk: several of something, a thing from the bag, an exact place. How the tables of the original are read, and playing it. All lines here are made up.</summary>
static partial class SelfTest
{
    static async Task<bool> ErrandPart()
    {
        string dir = Directory.CreateTempSubdirectory("errands").FullName;
        using var stop = new CancellationTokenSource(TimeSpan.FromMinutes(3));
        try
        {
            ErrandTables();
            await ErrandLife(dir, stop.Token);
            Console.WriteLine("Teil Aufträge bestanden");
            return true;
        }
        catch (Exception e) { Console.WriteLine("Teil Aufträge FEHLGESCHLAGEN: " + e); return false; }
        finally { stop.Cancel(); if (Directory.Exists(dir)) try { Directory.Delete(dir, true); } catch (IOException) { } }
    }

    static void ErrandTables()
    {
        string folder = Directory.CreateTempSubdirectory("errandtables").FullName;
        try
        {
            string zip = Path.Combine(folder, Original.File);
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            {
                void Put(string name, string text) { using var w = new StreamWriter(z.CreateEntry(name == "index.txt" ? name : "data/tables/" + name).Open()); w.Write(text); }
                Put("index.txt", "1 test");
                Put("quest/quest_main.tab", "ID\tName\tAcceptActionItemIDs\tAcceptActionItemNums\n\t\t\t\n11\ta\t3_7#3_8#1_5\t2\n12\tb\t\t\n13\tc\t3_9\t1\n");
                Put("quest/quest_target.tab", "ID\tTargetRegionID1\tTargetRegionDescription1\tTargetRegionTraceScene1\tTargetMonsterIDs1\tTargetMonsterNum1\tTargetMonsterDescription1\tTargetInterGearNpcIDs1\tTargetItemNum1\tTargetItemDescription1\t"
                    + "TargetItemUseID1\tTargetItemUseNum1\tTargetItemUseDescription1\tTargetItemUseTraceScene1\tTargetItemUseTraceTriggers1\tTargetCustomProgressesDescription2\tTargetCustomProgressesTraceTriggers2\n"
                    + string.Concat(Enumerable.Repeat("\t", 16)) + "\n"
                    + "11\tGate\tGo \"there\"\t4\t21#22\t5\tFight\t31\t3\tPick\t3_7\t1\tRead it\t4\tHall\tWait\tYard\n12\tNowhere\tUnheard of\t4\t21\t1\tFight\n13\t0\t\t\t\t\t\t\t\t\t3_9\t1\tUse it\n");
                Put("quest/quest_reward.tab", "ID\tRewardGold\tRewardRepuID1\tRewardRepuXP1\tRewardRepuID2\tRewardRepuXP2\tRewardFixedItemIDs1\tRewardFixedItemNum1\tRewardFixedItemIDs2\tRewardFixedItemNum2\tRewardSelectItemIDs1\tRewardSelectItemNum1\tRewardSelectItemIDs2\tRewardSelectItemNum2\n"
                    + string.Concat(Enumerable.Repeat("\t", 13)) + "\n11\t130\t40\t10\t\t\t1_5\t3\tBelt#1#1\t1\t1_6\t1\t0#1_7\t1\n12\t\t-1\t20\t0#31\t5\t1_999\t1\n13\n99\t500\n");
                Put("quest/pubquest_reward.tab", "ID\tRewardMoney\tRewardRepuID\tRewardRepuXP\n\t\t\t\n1\t50\t1\t1\n10281\t\t\t\n10282\t900\t52\t100\n");
                Put("npc/npc_list.tab", "ID\tprop_npc_sing_time\tprop_npc_sing_text\tprop_npc_sing_action\n\t\t\t\n31\t4000\tPicking\t3\n32\t2000\tUnheard of\t9\n33\t\tPicking\t3\n");
                Put("quest/areaquest_main.tab", "ID\tSceneID\tTriggerID\n\t\t\n231\t6\tareaquest_231\n232\t6\t\n233\t6\tareaquest_233\n");
                Put("quest/areaquest_target.tab", "ID\tTargetMonsterIDs1\tTargetMonsterNum1\tTargetMonsterDescription1\tTargetGearIDs2\tTargetGearNum2\n\t\t\t\t\t\n231\t7#8\t12\tFight\t9\t3\n");
                Put("npc/npc_text.tab", "ID\tinteract1_text\tinteract1_weight\tinteract2_text\tinteract2_weight\n\t\t10000\t\t\n41\tUse it\t\tUnheard of\t500\n42\tUnheard of\t\t\t\n43\tFight\t30\tPick\t10\n");
                Put("item/itempart/itemtask.tab", "ID\tusable\tchant_time\tchant_text\tchant_action_id\tconsume_count\ttrigger_restriction\ttarget_id_restriction\n\t\t\t\t\t\t\t\n7\t1\t4000\tReading\t100\t1\t4|Hall\t\n8\t\t\t\t\t\t\t\n9\t1\t1000\tUsing\t2\t\t5|*\t41#42\n");
            }
            using var tables = Original.Open(zip)!;
            const int Lent = 3 << 24;
            HashSet<string> known = Content.Translated("1\tGo \"there\"\tx\r\n2\tFight\tx\r\n3\tPick\tx\n4\tRead it\tx\n5\tPicking\tx\n6\tReading\tx\n7\tEmpty\t\n8\tWait\tx\n9\tUse it\tx\n");
            Expect(known.Contains("Fight") && !known.Contains("Empty") && !known.Contains("x"), "Errands: what the client has a translation for");
            var errands = Content.ErrandContent(tables);
            Expect(errands.Keys.SequenceEqual([11, 12, 13]) && errands[11].Gives is [[Lent + 7, 2], [Lent + 8, 1], [(1 << 24) + 5, 1]] && errands[11].Aims.Select(a => (a.Kind, a.Count, a.Text)).SequenceEqual([("TargetRegion", 1, "Go \"there\""),
                ("TargetMonster", 5, "Fight"), ("TargetGear", 3, "Pick"), ("TargetItemUse", 1, "Read it"), ("TargetCustom", 1, "Wait")]) && errands[11].Aims[3] is { Item: Lent + 7, Map: 4, Area: "Hall" } && errands[11].Aims[4] is { Step: 2, Area: "Yard" }
                && errands[13].Aims.Length == 1, "Errands: goals of every kind with number, line and place, and what somebody gets for them");
            var bars = Content.BarContent(tables, tid => tid < 40, known.Contains, move => move is 3 or 100);
            Expect(bars.Keys.SequenceEqual([31, 32]) && bars[31] is { Time: 4000, Text: "L(\"Picking\")", Move: 3, Words: LText } && bars[32] is { Text: "", Move: 0, Words: string }, "Errands: how one works on a thing, without words or a movement the client does not know");
            var tools = Content.ToolContent(tables, _ => true, known.Contains, move => move is 3 or 100);
            Expect(tools.Keys.SequenceEqual([Lent + 7, Lent + 9]) && tools[Lent + 7] is { Spent: 1, Map: 4, Area: "Hall", Whom.Length: 0, Bar: { Time: 4000, Move: 100 } } && tools[Lent + 9] is { Spent: 0, Map: 5, Area: "", Whom: [41, 42] },
                "Errands: what is used from the bag, where and near whom");
            const int Thing = 1 << 24;
            var pays = Content.PayContent(tables, quest => quest < 20, tid => tid < Thing + 100);
            Expect(pays.Keys.SequenceEqual([11, 12, 13]) && pays[11] is { Money: 130, Goods: [{ Tid: Thing + 5, Count: 3, Vocation: -1 }], Choice: [{ Tid: Thing + 6, Vocation: -1 }, { Tid: Thing + 7, Vocation: 1 }], Renown: [{ Faction: 40, Points: 10, Vocation: -1 }] }
                && pays[12] is { Money: 0, Goods.Length: 0, Renown: [{ Faction: -1, Points: 20 }, { Faction: 31, Points: 5, Vocation: 1 }] } && pays[13] is { Money: 0, Goods.Length: 0, Choice.Length: 0, Renown.Length: 0 }, "Errands: money, things, a choice and reputation, all of it for everybody or for one class");
            Expect(Content.RunContent(tables) is { Count: 1 } runs && runs[10282] is { Money: 900, Renown: [{ Faction: 52, Points: 100 }] }, "Errands: what a dungeon gives that is done");
            var gatherings = Content.GatheringContent(tables);
            Expect(gatherings.Keys.SequenceEqual([231, 233]) && gatherings[231] is { Area: "areaquest_231", Aims: [{ Kind: "TargetMonster", Count: 12, Tids: [7, 8] }, { Kind: "TargetGear", Count: 3 }] } && gatherings[233].Aims.Length == 0, "Errands: where an event of the world is, and whom it wants how often");
            var said = Content.SayingContent(tables, known.Contains);
            Expect(said.Keys.SequenceEqual([41, 43]) && said[41] is [{ Text: "L(\"Use it\")", Weight: 10_000 }] && said[43] is [{ Weight: 30 }, { Text: "L(\"Pick\")", Weight: 10 }], "Errands: what people say, as far as the client can translate it");
            Sayings.Person both = new("Who", said[43]);
            Expect(Sayings.Choose(both, 0) == both.Lines[0] && Sayings.Choose(both, 0.74) == both.Lines[0] && Sayings.Choose(both, 0.76) == both.Lines[1] && Sayings.Choose(both, 1) == both.Lines[1], "Errands: a line comes as often as its weight says");
            static Quests.Quest Made(params Quests.Goal[] goals) => new("n", "d", "h", 1, 1, 4, 4, 1023, [], false, [], goals, null, null);
            float[] guess = [1, 2, 3, 0], middle = [500, 500, 50, 0];
            var quests = new SortedDictionary<int, Quests.Quest>
            {
                [11] = Made(new("TargetRegion", [], 4, guess), new("TargetMonster", [22, 21], 4, guess), new("TargetGear", [31], 4, guess), new("TargetCustom", [], 4, guess, 2)),
                [12] = Made(new("TargetRegion", [], 4, guess), new("TargetMonster", [23], 4, guess)), [13] = Made(), [14] = Made(new Quests.Goal("TargetDialog", [5], 4)),
            };
            Content.Fulfil(quests, errands, tools, known.Contains, (map, name) => map == 4 && name is "Gate" or "Hall" ? (middle, new Origin.Place(500, 500, 400, [], 0, 100)) : null, tid => tid != Lent + 8);
            var goals = quests[11].Goals;
            Expect(goals.Length == 5 && goals[0] is { Text: "L(\"Go \\\"there\\\"\")", Area.Radius: 400, Count: 1 } && goals[0].Place == middle && goals[1] is { Text: "L(\"Fight\")", Count: 5, Area: null } && goals[1].Place == guess && goals[2] is { Count: 3 }
                && goals[3] is { Text: "L(\"Wait\")", Area: null } && goals[4] is { Kind: "TargetItemUse", Item: Lent + 7, Area: not null, Walk: false } && quests[11].Gives is [[Lent + 7, 2]], "Errands: a quest gets its lines, numbers, places and things to use");
            Expect(quests[12].Goals is [{ Text: null, Area: null }, { Text: null, Count: 1 }] && quests[13].Goals is [{ Item: Lent + 9, Map: 5, Place: null }] && quests[14].Goals is [{ Text: null }], "Errands: where the tables say something else, a quest stays as it was");
            Expect(Quests.IsAt(goals[0], new(4, 800, 500, 20, 0)) && !Quests.IsAt(goals[0], new(4, 950, 500, 20, 0)) && !Quests.IsAt(goals[0], new(4, 500, 500, 900, 0)) && Quests.IsAt(goals[1], new(4, 900, 2, 3, 0)) && !Quests.IsAt(goals[1], new(4, 1100, 2, 3, 0)),
                "Errands: a place with borders is reached inside of them, any other from a few metres away");
        }
        finally { Directory.Delete(folder, true); }
    }

    /// <summary>Uses something a quest has lent, again and again until something has changed.</summary>
    static async Task<bool> Uses(Walker walker, Connection c, int tid, Func<bool> moved)
    {
        long next = 0;
        return await walker.Until(moved, async () =>
        {
            if (Environment.TickCount64 < next) return;
            next = Environment.TickCount64 + 300;
            if (SlotOf(c, tid) is >= 0 and var slot) await walker.Say(502, c.Items!.UidAt(LentPlace, slot), LentPlace, slot);
        });
    }
    const int LentPlace = 6; // the part of the bag for quests
    static int SlotOf(Connection c, int tid) => Enumerable.Range(0, 200).FirstOrDefault(i => c.Items!.At(LentPlace, i)?.Tid == tid, -1);

    static async Task ErrandLife(string dir, CancellationToken stop)
    {
        var accounts = new Accounts(dir);
        var game = new Game(dir, accounts);
        var listener = new TcpListener(IPAddress.Loopback, 0);
        _ = Program.Serve(listener, game, stop);
        _ = game.RunWorld(stop);
        const int Vocation = 0;
        accounts.SetPassword("Runner", "ein gutes Wort", true);
        var (p, tcp, _) = await Enter((IPEndPoint)listener.LocalEndpoint, accounts.Issue(accounts.Find("Runner")!, IPAddress.Loopback), "Runner", stop);
        using var closing = tcp;
        var walker = new Walker(game, p, stop);
        var c = await walker.Arrive("Runner", Vocation);
        var s = c.Quests!;
        // A quest on an ordinary map that only wants this one thing
        (int Id, Quests.Quest Quest, Quests.Goal Goal)? Find(Func<Quests.Goal, bool> fits) => Quests.All.Where(q => q.Value.Goals is [var only] && fits(only) && s.ForMe(q.Value) && q.Value.SubmitNpc != 0 && Biographies.Of(q.Key) == 0
            && Travel.Maps.ContainsKey(only.Map) && !Dungeons.All.ContainsKey(only.Map) && !Secluded.Is(only.Map)).Select(q => ((int, Quests.Quest, Quests.Goal)?)(q.Key, q.Value, q.Value.Goals[0])).FirstOrDefault();
        async Task Begin(int id, Place at)
        {
            s.Active.Clear();
            s.Active[id] = Quests.Accepted;
            s.Done.Remove(id);
            s.Moved.Add(id);
            await game.GoForTest(c, at, stop);
            Expect(await walker.Until(() => c.InWorld && c.Place.Map == at.Map), $"Errands: on the way to map {at.Map}");
            await walker.Say(244, id);
            await walker.Sync();
        }
        static Place By(Quests.Npc n) => new(0, n.X + 100, n.Y, n.Z, 0);
        LuaTable? Told(int id) => walker.Said.LastOrDefault(m => m is [100L, LuaTable t] && Equals(t["ID"], (long)id))?[1] as LuaTable;
        object? Far(int id, string kind) => ((Told(id)?["progress"] as LuaTable)?[kind] as LuaTable)?.Array[0];
        int tested = 0;

        if (Find(g => g.Hunt && g.Count > 1 && Quests.Enemies.GetValueOrDefault(g.Map, []).Any(n => g.Tids.Contains(n.Tid))) is var (hunt, _, prey))
        {
            tested++;
            await Begin(hunt, new(prey.Map, prey.Place![0], prey.Place[1], prey.Place[2], 0));
            c.Defeated.Enqueue((prey.Tids[0], 46, 1));
            Expect(await walker.Until(() => Equals(Far(hunt, "TargetMonster"), 1L), walker.Look) && s.Active[hunt] == Quests.Accepted && Quests.Steps(s, hunt) == 1, $"Errands: one of {prey.Count} is counted ({hunt})");
            var kept = Quests.State.From(Pickle.Unpack(Pickle.Pack(s.Save()))[0] as LuaTable, Vocation);
            Expect(kept.Some.GetValueOrDefault((hunt, 0)) == 1 && !kept.Has(hunt, 0) && kept.Active[hunt] == Quests.Accepted, "Errands: how far somebody is gets saved");
            for (int n = 1; n < prey.Count; n++) c.Defeated.Enqueue((prey.Tids[^1], 46, 1));
            Expect(await walker.Until(() => s.Active.GetValueOrDefault(hunt) == Quests.Ready, walker.Look) && Equals(Far(hunt, "TargetMonster"), (long)prey.Count) && s.Some.Count == 0, "Errands: with the last one it is done");
        }

        if (Find(g => g.Kind == "TargetGear" && g.Count > 1 && Origin.BarOf(g.Tids[0]) is { Move: > 0, Text.Length: > 0 }) is var (pick, _, things))
        {
            tested++;
            var all = Quests.On(things.Map).Where(n => things.Tids.Contains(n.Tid)).ToArray();
            Expect(all.Length >= things.Count && all.Select(n => n.Uid).Distinct().Count() == all.Length, $"Errands: as many things as the quest wants ({pick}: {all.Length} for {things.Count})");
            await Begin(pick, By(all[0]) with { Map = things.Map });
            Game.CastScale = 0.05;
            walker.Said.Clear();
            await walker.Until(() => c.Sees(all[0].Uid));
            await walker.Say(11, all[0].Uid);
            Expect(await walker.Until(() => Equals(Far(pick, "TargetGear"), 1L)) && walker.Said.Any(m => m is [519L, 0L, 0L, > 0L, LText, ..]) && walker.Said.Where(m => m is [579L, ..]).Select(m => (long)m[2]!).ToArray() is [> 0, 0]
                && await walker.Until(() => walker.Said.Any(m => m is [544L, true, ..])), "Errands: the bar has the words of the original, and the figure moves while it runs");
            Expect(!c.Sees(all[0].Uid), "Errands: one of several is gone for whoever has used it");
            await walker.Say(11, all[0].Uid);
            await walker.Until(() => false, patience: 400);
            Expect(Quests.Steps(s, pick) == 1, "Errands: nothing counts twice");
            c.Place = c.Place with { X = all[1].X + 100, Y = all[1].Y, Z = all[1].Z };
            Game.CastScale = 0.5;
            walker.Said.Clear();
            await walker.Say(11, all[1].Uid);
            await walker.Until(() => walker.Said.Any(m => m is [519L, ..]));
            await walker.Say(255);
            Expect(await walker.Until(() => walker.Said.Any(m => m is [544L, false, ..])) && Quests.Steps(s, pick) == 1 && c.Sees(all[1].Uid) && walker.Said.Last(m => m is [579L, ..])[2] is 0L, "Errands: whoever walks away has not done it");
            Game.CastScale = 0;
            for (int n = 1; n < things.Count; n++)
            {
                c.Place = c.Place with { X = all[n].X + 100, Y = all[n].Y, Z = all[n].Z };
                await walker.Until(() => c.Sees(all[n].Uid));
                await walker.Say(11, all[n].Uid);
                await walker.Until(() => Quests.Steps(s, pick) == n + 1);
            }
            Expect(s.Active.GetValueOrDefault(pick) == Quests.Ready, "Errands: all of them are done");
        }

        if (Find(g => g.Item != 0 && g.Area is not null && g.Place is not null && Origin.ToolOf(g.Item) is { Whom.Length: 0 } && g.Tids.Length == 0) is var (use, lender, spot))
        {
            tested++;
            Game.CastScale = 0;
            var place = new Place(spot.Map, spot.Place![0], spot.Place[1], spot.Place[2], 0);
            await Begin(use, place);
            await walker.Until(() => SlotOf(c, spot.Item) >= 0, patience: 500);
            await walker.Say(244, use);
            Expect(SlotOf(c, spot.Item) >= 0, $"Errands: a quest lends what it needs ({use})");
            walker.Said.Clear();
            await walker.Say(244, use);
            await walker.Until(() => walker.Said.Any(m => m is [547L, ..]));
            Expect((walker.Said.First(m => m is [547L, ..])[1] as LuaTable)?["TargetItemUse1"] is LuaTable about && Equals(about["ID"], (long)spot.Item) && about["NpcIDs"] is LuaTable && about["Description"] is LText, "Errands: the client is told which thing it is");
            c.Place = place with { X = place.X + 60_000, Y = place.Y + 60_000 };
            await walker.Say(502, c.Items!.UidAt(LentPlace, SlotOf(c, spot.Item)), LentPlace, SlotOf(c, spot.Item));
            await walker.Until(() => false, patience: 400);
            Expect(s.Active[use] == Quests.Accepted && Quests.Steps(s, use) == 0 && SlotOf(c, spot.Item) >= 0, "Errands: at another place it does nothing");
            c.Place = place;
            Expect(await Uses(walker, c, spot.Item, () => s.Active.GetValueOrDefault(use) == Quests.Ready), "Errands: at the right place it counts");
            var taker = Quests.On(lender.SubmitMap).FirstOrDefault(n => n.Tid == lender.SubmitNpc);
            if (taker is not null)
            {
                await game.GoForTest(c, By(taker) with { Map = lender.SubmitMap }, stop);
                await walker.Until(() => c.InWorld && c.Place.Map == lender.SubmitMap);
                await walker.Say(172, use, 0, 0);
                Expect(await walker.Until(() => s.Done.Contains(use)) && c.Items!.Count(spot.Item) == 0, "Errands: after the quest it is gone");
            }
        }

        if (Find(g => g is { Walk: true, Place: not null, Area.Radius: > 500 and < 3000 }) is var (walk, _, goal))
        {
            tested++;
            var (area, at) = (goal.Area!, new Place(goal.Map, goal.Place![0], goal.Place[1], goal.Place[2], 0));
            await Begin(walk, at with { X = (float)(area.X + area.Radius + 200) });
            await walker.Until(() => false, walker.Look, 400);
            Expect(s.Active[walk] == Quests.Accepted, $"Errands: outside of its borders a place is not reached ({walk})");
            c.Place = c.Place with { X = (float)(area.X + area.Radius - 50), Y = (float)area.Y, Z = at.Z };
            Expect(await walker.Until(() => s.Active.GetValueOrDefault(walk) != Quests.Accepted, walker.Look), "Errands: inside of them it is");
        }
        // Somebody who stands there for nothing but his line
        var (home, silent) = Travel.Stations.Values.Select(x => x.Place.Map).Distinct().Order().SelectMany(m => Quests.On(m).Select(n => (Map: m, Npc: n))).First(x => x.Npc.Uid == 100_000 + x.Npc.Tid && x.Npc.Text("prop_base_name") != "" && !Shops.Sells(x.Map, x.Npc.Tid)
            && Quests.All.Values.All(q => q.AcceptNpc != x.Npc.Tid && q.SubmitNpc != x.Npc.Tid && q.Goals.All(g => !g.Tids.Contains(x.Npc.Tid))) && !Crafting.IsTrainer(x.Npc.Tid) && !Crafting.IsStation(x.Npc.Tid));
        Sayings.ForTest(new() { [silent.Tid] = new("A \"Name\"]", [new("L(\"x\")", 1)]) });
        await game.GoForTest(c, By(silent) with { Map = home }, stop);
        await walker.Until(() => c.InWorld && c.Place.Map == home && c.Sees(silent.Uid));
        walker.Said.Clear();
        await walker.Say(11, silent.Uid);
        await walker.Say(11, silent.Uid);
        await walker.Until(() => walker.Said.Any(m => m is [378L, 50L, ..]));
        await walker.Until(() => false, patience: 200);
        Expect(walker.Said.Where(m => m is [378L, 50L, ..]).ToArray() is [[_, _, string from, LText { Code: "L(\"x\")" }, null]] && from == $" [link type=\"npc\" pid=\"{silent.Uid}\" text=\"A Name\"] ", $"Errands: {silent.Tid} says his line once, above his head and in the chat");
        Sayings.ForTest(null);

        // What a quest gives: money, reputation and numbers of the original, and one thing of one's own choice
        int[] goods = [.. Enumerable.Range(1, 5000).Select(n => 1 << 24 | n).Where(t => Items.Of(t) is { Stack: >= 10 }).Take(3)];
        bool Ordinary(int map) => Travel.Maps.ContainsKey(map) && !Dungeons.All.ContainsKey(map) && !Secluded.Is(map);
        var (paid, giver) = Quests.All.First(q => q.Value.SubmitNpc > 0 && s.ForMe(q.Value) && Ordinary(q.Value.SubmitMap) && Biographies.Of(q.Key) == 0 && Items.RewardsOf(q.Key, Vocation).Length == 0 && Quests.On(q.Value.SubmitMap).Any(n => n.Tid == q.Value.SubmitNpc));
        Origin.ForTest(new([], [], []) { Pays = new() { [paid] = new(777) { Goods = [new(goods[0], 3), new(goods[1], 5, Vocation + 1)], Choice = [new(goods[1], 1), new(goods[2], 2)], Renown = [new(40, 10), new(-1, 20), new(41, 30, Vocation + 1)] } } });
        try
        {
            var who = Quests.On(giver.SubmitMap).First(n => n.Tid == giver.SubmitNpc);
            await Begin(paid, By(who) with { Map = giver.SubmitMap });
            s.Active[paid] = Quests.Ready;
            walker.Said.Clear();
            await walker.Say(244, paid);
            await walker.Until(() => walker.Said.Any(m => m is [547L, ..]));
            var shown = (LuaTable)walker.Said.First(m => m is [547L, ..])[1]!;
            int own = Reputations.OwnOf(Vocation);
            Expect(Equals(shown["RewardMoney"], Config.Now.Money(777)) && Equals(shown["RewardFixedItemIDs1"], (long)goods[0]) && Equals(shown["RewardFixedItemNum1"], 3L) && shown["RewardFixedItemIDs2"] is null && Equals(shown["RewardSelectItemIDs2"], (long)goods[2])
                && Equals(shown["RewardSelectItemNum2"], 2L) && Equals(shown["RewardRepuID1"], 40L) && Equals(shown["RewardRepuXP1"], 10L) && Equals(shown["RewardRepuID2"], (long)own) && own > 0 && shown["RewardRepuID3"] is null, $"Errands: the window shows what a quest gives ({paid})");
            long money = c.Items!.Money;
            int[] before = [.. goods.Select(c.Items.Count)], points = [s.Standing.PointsOf(40), s.Standing.PointsOf(own), s.Standing.PointsOf(41)];
            await walker.Say(172, paid, 2, who.Uid);
            Expect(await walker.Until(() => s.Done.Contains(paid) && s.Standing.PointsOf(40) > points[0]) && c.Items.Money == money + Config.Now.Money(777) && goods.Select(c.Items.Count).SequenceEqual([before[0] + 3, before[1], before[2] + 2])
                && s.Standing.PointsOf(40) == points[0] + 10 && s.Standing.PointsOf(own) == points[1] + 20 && s.Standing.PointsOf(41) == points[2], "Errands: and gives it, of those to choose from only the chosen one");
            var late = new Reputations.State(Vocation);
            Expect(late.Settle(s).Contains((40, 10)) && late.Settle(s).Count == 0, "Errands: what was finished before the server knew that is paid once");
        }
        finally { Origin.AfterTest(); }

        Expect(tested is 0 or 4, $"Errands: everything there is was tried ({tested})");
        if (tested == 0) Console.WriteLine("     Ohne die Tabellen des Originals will jede Aufgabe alles nur einmal");
    }
}
