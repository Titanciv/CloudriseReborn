using System.Text;

namespace CloudriseReborn;

/// <summary>
/// What the original knew about its quests and our client does not say: the line of every goal, how many of it, the exact area one has to reach, what has to be used and what one gets for that, and how somebody works
/// on a thing. The client has the translations of all of it, because the server always sent the Chinese words.
/// </summary>
static partial class Content
{
    /// <summary>A goal of a quest in the original. Kind: as the client calls it. Area: the name of the place it leads to. Item: what has to be used. Step: its number if it had a script.</summary>
    internal sealed record Aim(string Kind, int[] Tids, int Count, string Text)
    {
        public int Map { get; init; }
        public string Area { get; init; } = "";
        public int Item { get; init; }
        public int Step { get; init; }
    }

    /// <summary>A quest of the original. Gives: what somebody gets for it on accepting it, each with its number.</summary>
    internal sealed record Errand(Aim[] Aims, int[][] Gives);

    /// <summary>The group of the things that are only there for a quest.</summary>
    internal const int QuestThing = 3;

    internal static SortedDictionary<int, Errand> ErrandContent(Original tables)
    {
        var gives = new Dictionary<int, int[][]>();
        foreach (var r in tables.Rows("quest/quest_main.tab"))
        {
            var things = r.Own("AcceptActionItemIDs").Split('#').Select(Thing).ToArray();
            var counts = r.Own("AcceptActionItemNums").Split('#');
            if (r.Int("ID") is > 0 and var id && things.Any(t => t > 0))
                gives[id] = [.. things.Select((t, i) => new[] { t, int.TryParse(counts.ElementAtOrDefault(i), out int n) && n > 0 ? n : 1 }).Where(g => g[0] > 0)];
        }
        var all = new SortedDictionary<int, Errand>();
        foreach (var r in tables.Rows("quest/quest_target.tab"))
        {
            if (r.Int("ID") is not (> 0 and var id)) continue;
            var aims = new List<Aim>();
            void Add(string kind, string about, int n, int[] tids, string where = "", int item = 0, int step = 0) => aims.Add(new(kind, tids, Math.Max(1, r.Int($"{about}Num{n}", 1)), r[$"{about}Description{n}"])
                { Map = r.Ints($"{about}TraceScene{n}").FirstOrDefault(), Area = where is "0" ? "" : where, Item = item, Step = step });
            int[] Who(string field) => [.. r.Ints(field).Where(x => x > 0)];
            for (int n = 1; n <= 3; n++) // the client numbers up to three goals of each kind
            {
                if (r.Own("TargetRegionID" + n) is not ("" or "0") and var region) Add("TargetRegion", "TargetRegion", n, [], region);
                foreach (var (field, kind, about) in new[] { ("TargetMonsterIDs", "TargetMonster", "TargetMonster"), ("TargetGearIDs", "TargetGear", "TargetGear"), ("TargetInterNpcIDs", "TargetMonster", "TargetItem"), ("TargetInterGearNpcIDs", "TargetGear", "TargetItem") })
                    if (Who(field + n) is { Length: > 0 } tids) Add(kind, about, n, tids);
                if (r.Int("TargetDialogNpc" + n) is > 0 and var who) Add("TargetDialog", "TargetDialog", n, [who]);
                if (Thing(r.Own("TargetItemUseID" + n)) is > 0 and var item) Add("TargetItemUse", "TargetItemUse", n, Who("TargetItemUseNpcIDs" + n), r.Own("TargetItemUseTraceTriggers" + n), item);
            }
            for (int n = 1; n <= Steps; n++)
                if (r[$"TargetCustomProgressesDescription{n}"] != "") Add("TargetCustom", "TargetCustomProgresses", n, Who("TargetCustomProgressesTraceNpcs" + n), r.Own("TargetCustomProgressesTraceTriggers" + n), step: n);
            if (aims.Count > 0 || gives.ContainsKey(id)) all[id] = new([.. aims], gives.GetValueOrDefault(id, []));
        }
        return all;
    }

    /// <summary>An event of the open world in the original: the name of its area on the map, and whom it wants how often.</summary>
    internal sealed record Gathering(string Area, Aim[] Aims);

    internal static SortedDictionary<int, Gathering> GatheringContent(Original tables)
    {
        var aims = new Dictionary<int, Aim[]>();
        foreach (var r in tables.Rows("quest/areaquest_target.tab"))
            if (r.Int("ID") is > 0 and var id)
                aims[id] = [.. from n in Enumerable.Range(1, 3) from kind in new[] { "TargetMonster", "TargetGear" } let tids = r.Ints($"{kind}IDs{n}").Where(x => x > 0).ToArray() where tids.Length > 0
                    select new Aim(kind, tids, Math.Max(1, r.Int($"{kind}Num{n}", 1)), r[$"{kind}Description{n}"])];
        return new(tables.Rows("quest/areaquest_main.tab").Where(r => r.Int("ID") > 0 && r.Own("TriggerID") != "").GroupBy(r => r.Int("ID")).ToDictionary(g => g.Key, g => new Gathering(g.First().Own("TriggerID"), aims.GetValueOrDefault(g.Key, []))));
    }

    /// <summary>What the original says at a thing one works on: how long, what stands on the bar, and how the figure moves. Only things the installed client knows.</summary>
    /// <param name="known">Whether the client has a translation.</param>
    /// <param name="moves">Whether the client knows a movement.</param>
    internal static SortedDictionary<int, Origin.Bar> BarContent(Original tables, Func<int, bool> npc, Func<string, bool> known, Func<int, bool> moves)
    {
        var all = new SortedDictionary<int, Origin.Bar>();
        foreach (var r in tables.Rows("npc/npc_list.tab"))
            if (r.Int("ID") is > 0 and var tid && r.Int("prop_npc_sing_time") is > 0 and var time && npc(tid)) all[tid] = BarOf(time, r["prop_npc_sing_text"], r.Int("prop_npc_sing_action"), known, moves);
        return all;
    }

    /// <summary>The things of quests that are used from the bag. Where: "17|name" is an area of map 17, "17|*" the whole map. Whom: somebody has to be near.</summary>
    internal static SortedDictionary<int, Origin.Tool> ToolContent(Original tables, Func<int, bool> item, Func<string, bool> known, Func<int, bool> moves)
    {
        var all = new SortedDictionary<int, Origin.Tool>();
        foreach (var r in tables.Rows("item/itempart/itemtask.tab"))
        {
            int tid = QuestThing << 24 | r.Int("ID");
            if (r.Int("ID") <= 0 || r.Int("usable") == 0 || !item(tid)) continue;
            var where = r.Own("trigger_restriction").Split('|');
            all[tid] = new(BarOf(r.Int("chant_time"), r["chant_text"], r.Int("chant_action_id"), known, moves), Math.Max(0, r.Int("consume_count")))
                { Map = int.TryParse(where[0], out int map) ? map : 0, Area = where.ElementAtOrDefault(1) is { } area and not "*" ? area : "", Whom = [.. r.Ints("target_id_restriction").Where(x => x > 0)] };
        }
        return all;
    }

    static Origin.Bar BarOf(int time, string text, int move, Func<string, bool> known, Func<int, bool> moves) => new(time, known(text) ? Wrapped(text) : "", moves(move) ? move : 0);

    /// <summary>The Chinese words as the client wants to have them, so that it looks up their translation.</summary>
    static string Wrapped(string text) => $"L(\"{text.Replace("\\", "\\\\").Replace("\"", "\\\"")}\")";

    /// <summary>The Chinese texts a language file of the client can translate.</summary>
    internal static HashSet<string> Translated(string locale)
    {
        var all = new HashSet<string>(StringComparer.Ordinal);
        foreach (var line in locale.Split('\n'))
            if (line.Split('\t') is [_, { Length: > 0 } origin, var translation, ..] && translation.Trim().Length > 0) all.Add(origin);
        return all;
    }

    /// <summary>The middle of an area on the ground, and its borders. Null if the original has none of that name there.</summary>
    static (float[] Middle, Origin.Place Borders)? AreaNamed(Origin.File? original, Func<int, Ground?> groundOf, int map, string name)
    {
        if (name == "" || original?.Maps.GetValueOrDefault(map)?.Areas.GetValueOrDefault(name) is not { } area) return null;
        float x = area.Corners.Length == 0 ? (float)area.X : area.Corners.Average(c => c[0]), y = area.Corners.Length == 0 ? (float)area.Y : area.Corners.Average(c => c[1]), z = (float)(area.Low + area.High) / 2;
        var floor = groundOf(map) is not { } ground ? null : ground.Near([x, y, z], 0, 0) is { } below && area.Holds(below[0], below[1], below[2]) ? below : ground.At(x, y);
        return ([.. floor is not null && area.Holds(floor[0], floor[1], floor[2]) ? floor.Take(3) : [x, y, z], 0], area);
    }

    /// <summary>
    /// Tells every quest what the original says about its goals. A goal is the same one if it is after the same people or things, places are compared in their order. Where the later version has changed a quest, ours stays
    /// as it was. Something to use comes behind all others, so that the saved progress still fits.
    /// </summary>
    internal static void Fulfil(SortedDictionary<int, Quests.Quest> quests, IReadOnlyDictionary<int, Errand> errands, IReadOnlyDictionary<int, Origin.Tool> tools, Func<string, bool> known,
        Func<int, string, (float[] Middle, Origin.Place Borders)?> area, Func<int, bool> item)
    {
        int lines = 0, places = 0, several = 0, uses = 0;
        foreach (var (id, q) in quests.ToArray())
        {
            if (!errands.TryGetValue(id, out var own)) continue;
            // The first chain has been played in the real game with the places it has. Its map changes its shape with the story, where the original had some things there is water outside of the vision.
            bool tried = StartQuests.Contains(id) || q.Goals.Any(g => InMausoleum.Keys.Any(k => k.Map == g.Map));
            string? Line(Aim a) { if (!known(a.Text)) return null; lines++; return Wrapped(a.Text); }
            var left = own.Aims.Where(a => a.Kind != "TargetRegion" && a.Item == 0).ToList();
            var walks = new Queue<Aim>(own.Aims.Where(a => a.Kind == "TargetRegion"));
            if (walks.Count != q.Goals.Count(g => g.Kind == "TargetRegion")) walks.Clear();
            var goals = q.Goals.Select(g =>
            {
                var a = g.Kind == "TargetRegion" ? walks.TryDequeue(out var walk) ? walk : null : left.Find(a => a.Step == g.Step && a.Tids.ToHashSet().SetEquals(g.Tids));
                if (a is null) return g;
                left.Remove(a);
                var there = tried || g.Tids.Length > 0 ? null : area(g.Map, a.Area);
                if (there is not null) places++;
                bool more = !tried && g.Tids.Length > 0 && g.Step == 0 && a.Count > 1;
                if (more) several++;
                return g with { Text = Line(a), Times = more ? a.Count : 0, Place = there?.Middle ?? g.Place, Area = there?.Borders };
            }).ToList();
            foreach (var a in own.Aims.Where(a => a.Item >> 24 == QuestThing && item(a.Item) && tools.ContainsKey(a.Item)))
            {
                var tool = tools[a.Item];
                int map = tool.Map != 0 ? tool.Map : a.Map != 0 ? a.Map : q.Map;
                var there = area(map, tool.Area != "" ? tool.Area : a.Area);
                goals.Add(new("TargetItemUse", a.Tids, map, there?.Middle) { Item = a.Item, Times = a.Count > 1 ? a.Count : 0, Text = Line(a), Area = there?.Borders });
                uses++;
            }
            int[][] gives = [.. own.Gives.Where(g => g[0] >> 24 == QuestThing && item(g[0]))];
            quests[id] = q with { Goals = [.. goals], Gives = gives.Length > 0 ? gives : null };
        }
        Program.Log($"The original server: the lines of {lines} goals, {places} exact places, {several} goals that want several, {uses} things to use");
    }
}
