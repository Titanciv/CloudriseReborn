using System.Buffers.Binary;
using System.Collections.Concurrent;
using System.Text.Json;

namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

static partial class SelfTest
{
    /// <summary>As long as it lives nobody knows anything of the original server. For tests of what is measured and guessed in that case.</summary>
    sealed class Guessing : IDisposable
    {
        public Guessing() => Origin.ForTest(null);
        public void Dispose() => Origin.AfterTest();
    }

    /// <summary>The tables of the original server: how they are read, and how somebody fights by them. All lines here are made up.</summary>
    static async Task Originals()
    {
        // ---- the tables ----
        var rows = Original.Read("\uFEFFID\tname\tx\tkinds\r\n*number\t*[L]\t\t\r\n\tnobody\t7\t\r\n1\tone\t\t2#3\r\n\t\t\t\r\n2\t\t-5.5\t\r\n");
        Expect(rows.Length == 2 && rows[0]["name"] == "one" && rows[0].Num("x") == 7 && rows[0].Own("x") == "" && rows[0].Ints("kinds") is [2, 3] && rows[1]["name"] == "nobody" && rows[1].Num("x") == -5.5 && rows[1]["none"] == "",
            "Original: the line without a number holds what the others leave out, explanations are skipped");
        rows = Original.Read("ID\tfX\tfY\n路点编号\t路点坐标\t路点坐标\n0\t0\t0\n1\t10\t20\n");
        Expect(rows.Length == 1 && rows[0].Int("ID") == 1, "Original: explanations without a star are no lines either");

        string folder = Directory.CreateTempSubdirectory("original").FullName;
        try
        {
            string zip = Path.Combine(folder, Original.File);
            using (var z = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            {
                void Put(string name, string text) { using var w = new StreamWriter(z.CreateEntry(name == "index.txt" ? name : "data/tables/" + name).Open()); w.Write(text); }
                Put("index.txt", "1 test");
                Put("npc/npc_list.tab", "ID\tprop_base_scale_range\n\t1\n70\t0.95#1.05\n71\t\n73\t1.8\n99\t2\n");
                Put("quest/pubquest_target.tab", "ID\tTargetMonsterIDs1\tTargetMonsterNum1\tTargetMonsterIsBar1\tTargetMonsterWeight1\tTargetMonsterRewardNpcPos1\tTargetMonsterIDs2\tTargetMonsterNum2\tTargetMonsterIsBar2\n\t0\t0\t0\t1\t\t0\t0\t0\n"
                    + "52\t73\t1\t\t\t1#2#3#-90\t73=50#70=5#71=20\t90\t1\n521\t74\t1\t\t20\t\t\t\t\n");
                Put("maps/transport_config.tab", "SceneID_To\tTransName\tType\tfX\tfY\tfZ\tRotationAngle\tfYaw\n0\t0\twild\t0\t0\t0\t0\t344\n5\t0\tdungeon\t100\t200\t30\t145\t\n5\tother\tdungeon\t1\t1\t1\t0\t\n");
                Put("maps/5/actors.tab", "uuid\ttempl_id\tdifficult\tx\ty\tz\tyaw\tplanes\tpath\trandom_move_range\n\t\t\t\t\t\t\t\t\t\na\t70\t1#2\t10\t20\t30\t-90\t0\t\t500\nb\t70\t3\t11\t20\t30\t0\t0\t4\t\nc\t70\t1\t12\t20\t30\t0\ttrial\t\t\n"
                    + "d\t71\t1\t13\t20\t30\t0\t0\t\t\ne\t72\t1\t14\t20\t30\t0\t0\t\t\nf\t73\t1\t15\t20\t30\t0\t0\t\t\ng\t99\t1\t16\t20\t30\t0\t0\t\t\n");
                Put("maps/5/path_list.tab", "ID\tszPathName\tszPathType\n\t\tback\n4\tround\tloop\n");
                Put("maps/5/path/round.tab", "ID\tfX\tfY\tfZ\tdwWaitMS\n0\t0\t0\t0\t0\n1\t0\t0\t5\t\n2\t100\t0\t5\t2000\n");
                Put("maps/5/triggers.tab", "name\tgeom\tx\ty\tz\targs\n\t\t\t\t\t\nring\tcylinder\t1000\t0\t50\t0 0 -10 300 800\nhall\tvprism\t0\t0\t0\t-1 -1 -50 1 1 50 1 -50 100 0,0 600,0 600,600 0,600\nturned\tbox\t0\t0\t0\t0 0 0 200 100 50 90 0 0\n");
                Put("npc/ai/ai_data.tab", "ID\tdifficulty\tflow_id\talert_range\talert_angle\tbattle_range\treturn_range\ttrigger\tcommon_skill_id\tcommon_skill_range_max\tskill_id_1\tskill_target_1\tskill_range_max_1\tskill_cd_start_1\tskill_cd_gap_1\tskill_chance_1\tskill_hp_range_1\tskill_buff_self_1\tskill_chain_index_1\tskill_id_2\n"
                    + "0\t0\t1\t1000\t60\t700\t7000\t\t0\t500\t0\tnow\t0\t0\t0\t100\t0#100\t\t\t0\n70\t\t\t\t\t\t-1\t\t9001\t300\t9002\trandom_tank\t400\t5000\t16000\t80\t0#50\t12#-13\t2;1000;60\t9003\n70\t2\t\t\t\t\t\t\t9001\t\t\t\t\t\t\t\t\t\t\t\n72\t\t5\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\t\n73\t\t\t\t\t\t\thall#trail_x\t9009\t\t\t\t\t\t\t\t\t\t\t\n");
            }
            using var tables = Original.Open(zip)!;
            Table Npc(string name, long org = 15, string kind = "普通") => new() { ["prop_base_name"] = $"L(\"{name}\")", ["prop_npc_org"] = org, ["prop_npc_intensity"] = kind, ["prop_base_model_id"] = "x" };
            var npcs = new Dictionary<int, Table> { [70] = Npc("weasel"), [71] = Npc("friend", 12), [72] = Npc("mushroom"), [73] = Npc("boss", 15, "BOSS") };
            var file = Content.OriginalContent(tables, [5, 6], npcs.GetValueOrDefault, skill => skill is 9001 or 9002 or 9003);
            var plan = file.Maps[5];
            Expect(!file.Maps.ContainsKey(6) && plan.Crew is [{ Tid: 70, Modes: [1, 2], Wander: 500, Way: 0, At: [10, 20, 30, 270] }, { Tid: 70, Modes: [3], Way: 4 }] && plan is { Arrive: [100, 200, 30, 145] } && plan.Bosses.Keys.SequenceEqual([73]) && plan.Bosses[73] is [15, 20, 30, 0] && file.Looks.Keys.Single() == 70,
                $"Original: enemies stand where they stood. Left out are friends, things, bosses, other layers and whoever this version does not know ({plan.Crew.Length})");
            Expect(plan.Ways is { Count: 1 } && plan.Ways[4] is { Circle: true, Points: [[0, 0, 5], [100, 0, 5]], Waits: [0, 2000] }, "Original: the way of a patrol, without the line that explains it");
            Expect(plan.Fights is { Count: 1 } && plan.PlaceOf(73) is { Corners.Length: 4 } hall && hall.Holds(300, 300, 0) && !hall.Holds(700, 300, 0) && !hall.Holds(300, 300, 500) && plan.Areas["ring"] is var ring && ring.Holds(1700, 0, 100) && !ring.Holds(1900, 0, 100)
                && plan.Areas["turned"] is var turned && turned.Holds(0, 90, 0) && !turned.Holds(90, 0, 0), "Original: the place of a fight, a polygon, a circle and a turned box");
            Expect(plan.Lines.Keys.SequenceEqual([2, 21]) && plan.Lines[2] is [{ Needed: 1, Weight: 1, Bar: false, Chest: [1, 2, 3, 270] } first, { Needed: 90, Bar: true, Chest: null } bar] && first.Worth[73] == 1 && bar.Worth[70] == 5 && bar.Worth[73] == 50
                && plan.Lines[21] is [{ Weight: 20, Chest: null }], "Original: what a dungeon counts, and its secret encounter");
            Origin.ForTest(file);
            Expect(file.Sizes.Keys.SequenceEqual([70, 73]) && new Quests.Npc(73, 1, 0, 0, 0, 0, []).Scale == 1.8 && new Quests.Npc(70, 7, 0, 0, 0, 0, []).Scale is > 0.95 and < 1.05 && new Quests.Npc(71, 1, 0, 0, 0, 0, []).Scale == 1
                && new Quests.Npc(73, 1, 0, 0, 0, 0, []) { Stretch = [2.5, 2.5] }.Scale == 2.5, "Original: everybody is as large as he was, and some are larger in one place");
            Expect(Origin.HabitOf(70, 0) is { Basic: 9001, Near: 300, Far: -1, Sight: 1000, Angle: 60, Around: 700, Skills: [{ Skill: 9002, Whom: "random_tank", To: 400, First: 5000, Rest: 16000, Chance: 80, Below: 50, Own: [12, -13], Then: [[2, 1000, 60]], Place: 1 }, { Skill: 9003, Place: 2 }] }
                && Origin.HabitOf(70, 1) is { Near: 300 } && Origin.HabitOf(70, 3) is { Near: 500, Skills.Length: 0 } && Origin.HabitOf(72, 0) is { Idle: true, Basic: 0 } && Origin.HabitOf(73, 0)?.Basic == Origin.Renewed && Origin.HabitOf(74, 0) is null,
                "Original: how somebody fights, and a difficulty without a line has that of the one before it");
            Expect(Origin.CrewOf(5, 3)?.Length == 1 && Origin.CrewOf(5, 1)?.Length == 1 && Origin.CrewOf(7, 1) is null, "Original: each difficulty has its own enemies");
            CountedByPoints();
            MeasureRules(folder);
            await ByTheTable();
        }
        finally { Origin.AfterTest(); Directory.Delete(folder, true); }
    }

    /// <summary>Somebody fights as the table says: first his usual attack, then a skill when its time has come, the one that follows it at once, and one only with little health.</summary>
    static async Task ByTheTable()
    {
        const int Tid = 70;
        // Of what the content says nothing he would not use: four short ones it knows
        int[] some = [.. Quests.Enemies.Values.SelectMany(all => all).SelectMany(n => Combat.AttacksOf(n.Tid)).Select(a => a.Skill).Distinct().Where(s => Combat.TimeOf(s) is (0, < 1500)).Order().Take(4)];
        var (Usual, Early, Follows, Late) = (some[0], some[1], some[2], some[3]);
        var habit = new Origin.Habit(Usual, 300,
        [
            new(Early, "now", 0, 400, 1000, 60000, 100) { Place = 1, Then = [[2, 300, 100]] }, new(Follows, "now", 0, 400, 0, 0, 0) { Place = 2 }, new(Late, "now", 0, 400, 0, 60000, 100) { Place = 3, Below = 50 },
        ]) { Sight = 1000, Angle = 60, Around = 300, Far = -1 };
        Origin.ForTest(new([], [], new() { [Tid] = habit }));
        using var halt = new CancellationTokenSource(TimeSpan.FromSeconds(60));
        var place = new Place(1, 200, 0, 0, 0);
        var casts = new ConcurrentQueue<int>();
        var fight = new Fight((_, _, type, frame) => { if (type == World.MoveCombat) casts.Enqueue(BinaryPrimitives.ReadInt32LittleEndian(frame.AsSpan(31))); },
            (_, _, _) => { }, (_, _) => { }, pid => pid == 1 ? place : null, (_, _, _) => { }, _ => new Stats(1, Levels.First, []), _ => null, (_, _, _) => { }, (_, _, _) => { }, _ => [1]);
        fight.OtherRules = new();
        var e = fight.Add(new(Tid, 896_001, 0, 0, 0, 0, []) { Size = 1000, Power = 0.0001 }, 1);
        using var end = CancellationTokenSource.CreateLinkedTokenSource(halt.Token);
        var running = fight.Run(end.Token);
        async Task<bool> Until(Func<bool> so, int ms = 20000)
        {
            for (int i = 0; !so(); await Task.Delay(20, halt.Token)) { fight.LifeForTest(1, 1); if (i++ > ms / 20) return false; }
            return true;
        }
        Expect(await Until(() => e.Attackers.Contains(1)), "Original: he sees somebody two metres away");
        Expect(await Until(() => casts.Contains(Follows)) && casts.TakeWhile(c => c != Early).All(c => c == Usual) && casts.SkipWhile(c => c != Early).ElementAtOrDefault(1) == Follows && !casts.Contains(Late),
            $"Original: his skill comes after its time, and the one in its chain right behind it ({string.Join(" ", casts.Take(8))})");
        e.Hp = e.MaxHp * 0.4;
        Expect(await Until(() => casts.Contains(Late)) && casts.Count(c => c == Early) == 1, "Original: another one only with little health, and none before its rest is over");
        end.Cancel();
        await running.WaitAsync(TimeSpan.FromSeconds(5), CancellationToken.None).ContinueWith(_ => { }, CancellationToken.None);

        static Enemy At(float face) => new(new(Tid, 1, 0, 0, 0, face, []), 1, 1);
        Expect(Fight.NoticesForTest(At(0), habit, 800, 0) && !Fight.NoticesForTest(At(0), habit, 0, 800) && Fight.NoticesForTest(At(90), habit, 0, 800) && Fight.NoticesForTest(At(0), habit, -200, 0) && !Fight.NoticesForTest(At(0), habit, 1100, 0),
            "Original: he looks far ahead, and close by to every side");
    }

    /// <summary>Frostbitten Path with four weak and one strong enemy, counted as the original did: 9250 points, a boss 2101, the strong one 169, a weak one 43.</summary>
    static void CountedByPoints()
    {
        const int Cave = 1001, Weasel = 9000, Strong = 9006;
        if (Dungeons.StopsOf(Cave, 1) is not [var first, var second, var third]) return;
        int[] bosses = [first.Bosses[0].Tid, second.Bosses[0].Tid, third.Bosses[0].Tid];
        Origin.Line Boss(int i) => new(1, 1, false) { Worth = new() { [bosses[i]] = 1 }, Chest = [10 * i, 0, 0, 0] };
        Origin.Line bar = new(6550, 1, true) { Worth = new() { [bosses[0]] = 2101, [bosses[1]] = 2101, [bosses[2]] = 2101, [Strong] = 169, [Weasel] = 43 }, Chest = [7, 7, 7, 7] };
        Origin.Plan With(params Origin.Line[] lines) => new([new(Weasel, [0, 0, 0, 0])], null) { Lines = new() { [1] = lines } };
        Origin.ForTest(new(new() { [Cave] = With(Boss(0), Boss(1), Boss(2), bar) }, [], []));
        Quests.Npc One(int tid, long uid) => new(tid, uid, 0, 0, 0, 0, [], 1);
        Quests.Npc[] all = [.. Enumerable.Range(1, 4).Select(i => One(Weasel, i)), One(Strong, 5), One(8, 6)];
        var none = new HashSet<int>();
        var still = bosses.ToHashSet();
        var p = new Progress(Cave, 1, all, 6);
        int[] Now() => [.. p.Rows.Select(r => r.Now)];
        Expect(p.Needed == 6550 && !p.Counts(6) && p.WorthOf(5) == 169 && p.Rows is [.., { Ordinary: true, Max: 6550 }] && p.Rows.All(r => r.Weight == 1), "Original: the points of a dungeon");
        Expect(p.Defeated(5, false, still, []) && Now() is [0, 0, 0, 169], "Original: a strong enemy counts four times as much");
        Expect(still.Remove(bosses[0]) && p.Defeated(0, true, still, [1], bosses[0]) && Now() is [1, 0, 0, 2270] && p.Percent == 33, $"Original: a boss counts in both lines ({p.Percent})");
        still.Clear();
        p.Defeated(0, true, still, [1], bosses[1]);
        p.Defeated(0, true, still, [1], bosses[2]);
        Expect(Now() is [1, 1, 1, 6472] && p.BossesDone && !p.Complete && p.Missing == 2 && !p.Settle(4 * 43, 0), "Original: two weak ones are missing");
        Expect(p.Defeated(1, false, none, []) && !p.Complete && p.Defeated(2, false, none, []) && p.Complete && p.Percent == 100 && !p.Defeated(3, false, none, []), "Original: then it is complete");
        Expect(Game.ChestPlace(Cave, second) is [10, 0, 0, 0] && Origin.LastChestOf(Cave, 1) is [7, 7, 7, 7] && Origin.LastChestOf(Cave, 2) is null, "Original: the chests stand where they stood");
        // Fewer than it asks for, and lines that belong to other bosses
        Expect(new Progress(Cave, 1, [One(Weasel, 1)], 1).Needed == 6303 + 43, "Original: never more points than there are");
        Origin.ForTest(new(new() { [Cave] = With(Boss(1), Boss(0), Boss(2), bar) }, [], []));
        Expect(new Progress(Cave, 1, all, 6) is { Needed: 5 } heads && heads.WorthOf(5) == 1, "Original: lines of other bosses are not used");
    }
}
