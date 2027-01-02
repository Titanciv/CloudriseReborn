using System.Text;
using System.Text.Json;

namespace CloudriseReborn;

using Table = Dictionary<object, object?>;

/// <summary>Takes from the tables of the original server what fits to the installed client, see <see cref="Original"/>.</summary>
static partial class Content
{
    /// <summary>The copy of the tables, null without one. Set before <see cref="Prepare"/>.</summary>
    public static string? OriginalCopy;

    static void WriteOriginal(Source from)
    {
        using var tables = Original.Open(OriginalCopy);
        if (tables is null) { try { File.Delete(Path.Combine(_dir, Origin.FileName)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { } return; }
        Optional<object?>("The tables of the original server", null, () =>
        {
            from.Original = OriginalContent(tables, from.Tables["scene"].Keys.OfType<long>().Select(id => (int)id), tid => Sub(from.Tables["new_npcs"], (long)tid), skill => Sub(from.Tables["skill"], (long)skill) is not null,
                map => Int(Sub(from.Tables["scene"], (long)map), "type") == 1, map => IsLater(from, map),
                map => Sub(from.Tables["scene"], (long)map) is { } scene && Int(scene, "type") == 0);
            from.Original = from.Original with { Offers = Optional<SortedDictionary<int, Origin.Offer[]>>("What the shops of the original asked", [], () => OfferContent(tables, HasOffers, tid => Sub(from.Tables["items"], (long)tid) is not null, CoinNamed(from.Tables["items"]))) };
            from.Known = Optional<HashSet<string>>("The translations of the client", [], () => Translated(Encoding.UTF8.GetString(from.Archive.Read("data/tables/locale/en.tab"))));
            var moves = Optional<HashSet<long>>("The movements of the client", [], () => [.. from.Raw!.Rows("sing_actions")["sing_actions"].Keys]);
            from.Original = Optional("How one works on the things of the original", from.Original, () => from.Original with
            {
                Bars = BarContent(tables, tid => Sub(from.Tables["new_npcs"], (long)tid) is not null, from.Known.Contains, move => moves.Contains(move)),
                Tools = ToolContent(tables, tid => Sub(from.Tables["items"], (long)tid) is not null, from.Known.Contains, move => moves.Contains(move)),
            });
            from.Original = Optional("What the quests of the original give", from.Original, () => from.Original with
            {
                Pays = PayContent(tables, from.Tables["quest_name"].Values.OfType<Table>().Select(q => Int(q, "ID")).ToHashSet().Contains, tid => Sub(from.Tables["items"], (long)tid) is not null),
                Runs = RunContent(tables),
            });
            from.Original = from.Original with { Calendar = Optional<SortedDictionary<string, string[][]>>("The calendar of the original", [], () => CalendarContent(tables)) };
            from.Original = Optional("The portals of the original", from.Original, () =>
            {
                var names = from.Tables["scene"].Where(s => s.Value is Table t && Int(t, "type") == 0 && from.HasMap(t)).ToDictionary(s => (int)(long)s.Key, s => Unwrapped(Str((Table)s.Value!, "name")));
                var gates = GateContent(tables, names, tid => Sub(from.Tables["new_npcs"], (long)tid), from.StationOf);
                foreach (int tid in gates.Values.SelectMany(g => g).Select(g => g.Tid).Distinct()) from.Original.Looks.TryAdd(tid, LookOf(Sub(from.Tables["new_npcs"], (long)tid)!, called: true).ToDictionary(f => f.Key, f => JsonSerializer.SerializeToElement(f.Value)));
                Program.Log($"The original server: {gates.Values.Sum(g => g.Length)} portals between the maps");
                return from.Original with { Gates = gates };
            });
            from.Errands = Optional<SortedDictionary<int, Errand>>("The quests of the original", [], () => ErrandContent(tables));
            from.Gatherings = Optional<SortedDictionary<int, Gathering>>("The events of the original", [], () => GatheringContent(tables));
            from.Sayings = Optional<SortedDictionary<int, Sayings.Line[]>>("What people say", [], () => SayingContent(tables, from.Known.Contains));
            Write(Origin.FileName, from.Original, true);
            return null;
        });
    }

    /// <summary>What the enemies of its maps use in a fight, and everybody else who can fight. The export of the fights has to know these skills.</summary>
    static IEnumerable<int> SkillsOfCrews(Origin.File? original, IEnumerable<int> others)
    {
        if (original is null) return [];
        var all = original.Maps.Values.SelectMany(p => p.Crew).Select(f => f.Tid).Concat(others).ToHashSet();
        return original.Habits.Where(h => all.Contains((int)(h.Key & uint.MaxValue))).SelectMany(h => h.Value.Skills.Select(s => s.Skill).Append(h.Value.Basic)).Where(s => s > 0).Distinct();
    }

    /// <summary>A map the western game only knows by name, and that has been added.</summary>
    static bool IsLater(Source from, int map) => Str(Sub(from.Tables["scene"], (long)map), "map") is { Length: > 0 } name && from.Archive.IsAdded(ClientCopy.HeightsOf(name));

    /// <summary>
    /// The things of a map that are figures. On a map of a later version everything made of a building that nobody fights, on any other one only what a floor or wall belongs to, such as the tiles a boss tears away. Gates stay away, only
    /// a script would open them and here nobody does, except for those that lead to a boss by their name: they open when the one before has fallen.
    /// </summary>
    static Origin.Piece[] PiecesOf(Original.Actor[] actors, Func<int, Table?> npc, SortedDictionary<int, Dictionary<string, JsonElement>> looks, bool later)
    {
        List<Origin.Piece> all = [];
        foreach (var a in actors.Where(a => a.Usual && a.Quest == 0 && (!a.Name.StartsWith("door", StringComparison.Ordinal) || !later && Footing.IsSwitched(a.Number) && Footing.DoorTo(a.Name) > 0)))
        {
            if (npc(a.Tid) is not { } row || IsFought(row)) continue;
            bool numbered = Footing.IsSwitched(a.Number);
            if (!numbered && (!later || !Str(row, "prop_base_model_id").Contains("_building_", StringComparison.Ordinal))) continue;
            looks.TryAdd(a.Tid, LookOf(row).ToDictionary(f => f.Key, f => JsonSerializer.SerializeToElement(f.Value)));
            all.Add(new(a.Tid, a.At, a.Name) { Modes = a.Modes, Number = numbered ? a.Number : 0 });
        }
        return [.. all];
    }

    static bool IsFought(Table row) => Int(row, "prop_npc_org") is 15 or 16;

    /// <summary>The hands of a giant: only firm while a program says so.</summary>
    static SortedDictionary<string, int> NumbersOf(Original.Actor[] actors, Func<int, Table?> npc) => new(actors
        .Where(a => a.Usual && a.Quest == 0 && a.Name != "" && Footing.IsSwitched(a.Number) && npc(a.Tid) is { } row && IsFought(row))
        .GroupBy(a => a.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Number), StringComparer.Ordinal);

    /// <summary>"boss3" and the like. Most others only have a number, and where one comes back to life is no person.</summary>
    static SortedDictionary<string, int> NamesOf(Original.Actor[] actors, Func<int, Table?> npc) => new(actors
        .Where(a => a.Name.Length > 1 && a.Name.All(c => char.IsAsciiLetterOrDigit(c) || c == '_') && !a.Name.StartsWith("scene_", StringComparison.Ordinal) && !a.Name.StartsWith("systemrevive", StringComparison.Ordinal) && npc(a.Tid) is not null)
        .GroupBy(a => a.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Tid), StringComparer.Ordinal);

    /// <param name="npc">The row of somebody in the installed client. Whoever it does not know is left out: it could not show him.</param>
    /// <param name="knows">Whether the installed client knows a skill.</param>
    /// <param name="copies">Whether a map is a dungeon.</param>
    /// <param name="later">Whether the installed client only has a map because somebody has added it, see ClientCopy.</param>
    /// <param name="open">Whether a map is part of the open world. Only there its everyday people are kept.</param>
    internal static Origin.File OriginalContent(Original tables, IEnumerable<int> maps, Func<int, Table?> npc, Func<int, bool> knows, Func<int, bool>? copies = null, Func<int, bool>? later = null, Func<int, bool>? open = null)
    {
        Dictionary<int, bool> kinds = open is null ? [] : EverydayKinds(tables);
        var habits = HabitContent(tables, npc, knows);
        var trails = tables.Rows("npc/ai/ai_data.tab").Where(r => r.Own("trigger") != "").GroupBy(r => r.Int("ID")).ToDictionary(g => g.Key, g => g.Select(r => r.Own("trigger")).First());
        var all = new SortedDictionary<int, Origin.Plan>();
        var looks = new SortedDictionary<int, Dictionary<string, JsonElement>>();
        int strange = 0;
        var wanted = maps.Distinct().Order().ToArray();
        // Some bosses come later and are not in the list of their map. Their place names it if no other map has one of that name
        var only = wanted.SelectMany(m => tables.AreasOf(m).Select(a => a.Name).Distinct()).CountBy(n => n).Where(n => n.Value == 1).Select(n => n.Key).ToHashSet();
        foreach (int map in wanted)
        {
            var actors = tables.ActorsOf(map);
            if (actors.Length == 0)
            {
                if (later?.Invoke(map) == true && tables.ArrivalOf(map) is { } start) all[map] = new([], start); // whoever stands there only came with a script
                continue;
            }
            strange += actors.Count(a => npc(a.Tid) is null);
            var crew = new List<Origin.Fellow>();
            var ways = tables.WaysOf(map);
            // Whoever follows somebody has his way, mostly that of an invisible leader
            var leaders = actors.Where(a => a.Way != 0 && a.Name != "").GroupBy(a => a.Name, StringComparer.Ordinal).ToDictionary(g => g.Key, g => g.First().Way, StringComparer.Ordinal);
            var bands = actors.Where(a => a.Leader != "").Select(a => a.Leader).Distinct().Order(StringComparer.Ordinal).Index().ToDictionary(l => l.Item, l => l.Index + 1, StringComparer.Ordinal);
            var folk = actors.Where(a => npc(a.Tid) is { } who && Int(who, "prop_npc_org") != Hostile)
                .Select(a => Walks(a, new Origin.Someone(a.Tid, a.At)
                {
                    Modes = a.Modes, Name = a.Name.StartsWith("scene_", StringComparison.Ordinal) ? "" : a.Name, Apart = !a.Usual || a.Quest != 0, Size = a.Size,
                    Pose = a.Pose, Idle = a.Idle is "" ? null : a.Idle, Habit = a.Habit is "" ? null : a.Habit, Time = a.Since == "" && a.Until == "" ? null : [a.Since, a.Until],
                    Everyday = open?.Invoke(map) == true && IsEveryday(a, npc(a.Tid)!, kinds), Plain = open?.Invoke(map) == true && IsEveryday(a, npc(a.Tid)!, kinds) && kinds[a.Tid],
                })).ToArray();
            Origin.Someone Walks(Original.Actor a, Origin.Someone who)
            {
                if (!who.Everyday) return who;
                bool follows = leaders.TryGetValue(a.Leader, out int way) && ways.ContainsKey(way), leads = !follows && ways.ContainsKey(a.Way);
                return who with { Way = follows ? way : leads ? a.Way : 0, Band = bands.GetValueOrDefault(follows ? a.Leader : leads ? a.Name : ""), Aside = follows ? tables.AsideOf(a.Formation, a.Position) : null, Wander = follows || leads ? 0 : a.Wander };
            }
            foreach (int tid in folk.Where(f => f.Everyday).Select(f => f.Tid).Distinct()) looks.TryAdd(tid, LookOf(npc(tid)!, called: true).ToDictionary(f => f.Key, f => JsonSerializer.SerializeToElement(f.Value)));
            foreach (var a in actors.Where(a => a.Usual && a.Quest == 0 && a.Since == "" && a.Until == ""))
            {
                if (npc(a.Tid) is not { } row || !IsFought(row) || Str(row, "prop_npc_intensity") == "BOSS") continue; // 16 only fights back
                // Without a mind he is a thing: a mushroom, a pillar. What it is for only the scripts of the original knew
                if (habits.GetValueOrDefault(a.Tid) is not { Idle: false }) continue;
                bool follows = leaders.TryGetValue(a.Leader, out int way) && ways.ContainsKey(way), leads = !follows && ways.ContainsKey(a.Way) && bands.ContainsKey(a.Name);
                crew.Add(new(a.Tid, a.At) { Modes = a.Modes, Way = follows ? way : ways.ContainsKey(a.Way) ? a.Way : 0, Wander = a.Wander, Band = bands.GetValueOrDefault(follows ? a.Leader : leads ? a.Name : ""), Aside = follows ? tables.AsideOf(a.Formation, a.Position) : leads ? [0, 0] : [], Size = a.Size });
                if (!looks.ContainsKey(a.Tid))
                {
                    var look = LookOf(row).ToDictionary(f => f.Key, f => JsonSerializer.SerializeToElement(f.Value));
                    look["tid"] = JsonSerializer.SerializeToElement(a.Tid);
                    look["rank"] = JsonSerializer.SerializeToElement(RankOf(row)); // what the client calls him, and his rank for the loot lists
                    look["kind"] = JsonSerializer.SerializeToElement(Int(row, "prop_npc_rank"));
                    looks[a.Tid] = look;
                }
            }
            // "前往王庭#trail_block": the first one that the map has is the place of the fight
            var areas = new SortedDictionary<string, Origin.Place>(StringComparer.Ordinal);
            foreach (var a in tables.AreasOf(map)) areas.TryAdd(a.Name, new(a.X, a.Y, a.Radius, a.Corners, a.Low, a.High));
            var fights = new SortedDictionary<int, string>();
            foreach (var (tid, named) in trails)
                if (npc(tid) is { } boss && Str(boss, "prop_npc_intensity") == "BOSS" && named.Split('#').FirstOrDefault(n => !n.StartsWith("trail", StringComparison.Ordinal) && areas.ContainsKey(n)) is { } area
                    && (actors.Any(a => a.Tid == tid) || only.Contains(area)))
                    fights[tid] = area;
            var walked = crew.Select(c => c.Way).Concat(folk.Select(f => f.Way)).ToHashSet();
            // A boss who only comes later waits on a layer of his own, often twice: there the one with the name of a place is for those who walk through (trail)
            var bosses = new SortedDictionary<int, float[]>();
            foreach (var a in actors.Where(a => a.Quest == 0 && !a.Name.StartsWith("trail", StringComparison.Ordinal) && npc(a.Tid) is { } who && Str(who, "prop_npc_intensity") == "BOSS").OrderBy(a => !a.Usual)) bosses.TryAdd(a.Tid, a.At);
            all[map] = new([.. crew], tables.ArrivalOf(map)) { Bosses = bosses, Lines = tables.LinesOf(map), Folk = folk, Ways = new(ways.Where(w => walked.Contains(w.Key)).ToDictionary()), Areas = areas, Fights = fights, Names = copies?.Invoke(map) == true ? NamesOf(actors, npc) : [],
                Numbers = copies?.Invoke(map) == true ? NumbersOf(actors, npc) : [], Pieces = copies?.Invoke(map) == true || later?.Invoke(map) == true ? PiecesOf(actors, npc, looks, later?.Invoke(map) == true) : [] };
        }
        Program.Log($"The original server: {all.Values.Sum(p => p.Crew.Length)} enemies on {all.Count} maps, {all.Values.Sum(p => p.Ways.Count)} ways, {all.Values.Sum(p => p.Fights.Count)} places of fights, {habits.Count} ways of fighting, {all.Values.Sum(p => p.Folk.Count(f => f.Everyday))} everyday people. {strange} are unknown to this version");
        var (measures, crowds) = Optional("How long each boss fight was planned", ([], []), () => MeasureContent(tables, tid => npc(tid) is { } who && Str(who, "prop_npc_intensity") == "BOSS"));
        return new(all, looks, habits) { Sizes = tables.SizesOf(tid => npc(tid) is not null), Measures = measures, Crowds = crowds };
    }

    /// <summary>The table ai_data: what somebody does in a fight, by number, for some another line for a difficulty of a dungeon.</summary>
    static SortedDictionary<long, Origin.Habit> HabitContent(Original tables, Func<int, Table?> npc, Func<int, bool> knows)
    {
        const int Most = 40; // columns skill_id_1 to skill_id_N
        var all = new SortedDictionary<long, Origin.Habit>();
        foreach (var r in tables.Rows("npc/ai/ai_data.tab"))
        {
            int tid = r.Int("ID");
            if (tid <= 0 || npc(tid) is null) continue;
            var skills = new List<Origin.Use>();
            for (int i = 1; i <= Most; i++)
            {
                int skill = r.Int($"skill_id_{i}");
                if (skill <= 0 || !knows(skill)) continue;
                var health = r[$"skill_hp_range_{i}"].Trim('[', ']').Split('#');
                skills.Add(new(skill, r[$"skill_target_{i}"].Trim('[', ']', ' ').ToLowerInvariant(), r.Int($"skill_range_min_{i}"), r.Int($"skill_range_max_{i}"), r.Int($"skill_cd_start_{i}"), r.Int($"skill_cd_gap_{i}"),
                    r.Int($"skill_chance_{i}", 100))
                {
                    Place = i, Over = health.Length == 2 && int.TryParse(health[0], out int over) ? over : 0, Below = health.Length == 2 && int.TryParse(health[1], out int below) ? below : 100,
                    Own = Signed(r.Own($"skill_buff_self_{i}")), Theirs = Signed(r.Own($"skill_buff_target_{i}")), Asks = r.Int($"skill_need_script_check_{i}") != 0, Then = Chain(r.Own($"skill_chain_index_{i}")),
                });
            }
            int basic = r.Int("common_skill_id");
            // Flow 5 is the one for posts to practise on: whoever has it does nothing by himself
            all[((long)r.Int("difficulty") << 32) + tid] = new(basic <= 0 ? 0 : knows(basic) ? basic : Origin.Renewed, r.Int("common_skill_range_max", 300), [.. skills]) 
                { Idle = r.Int("flow_id") == 5, Sight = r.Int("alert_range"), Angle = r.Int("alert_angle"), Around = r.Int("battle_range"), Far = r.Int("return_range") };
        }
        return all;
        // "3#4;1000#1200;50#100": the one in place 3 after a second at 50 percent, the one in place 4 after 1.2 seconds
        static int[][] Chain(string cell) => cell.Split(';') is [var to, var after, var chance] && (Signed(to), Signed(after), Signed(chance)) is var (a, b, c) && a.Length > 0 && b.Length > 0
            ? [.. a.Select((place, i) => new[] { place, b[Math.Min(i, b.Length - 1)], c.Length == 0 ? 100 : c[Math.Min(i, c.Length - 1)] })] : [];
        static int[] Signed(string cell) => [.. cell.Split('#', StringSplitOptions.RemoveEmptyEntries).Select(s => int.TryParse(s, out int n) ? n : 0).Where(n => n != 0)];
    }
}
