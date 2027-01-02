using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// The window with the rankings (addons/RankList of the client, in its menu). The client only has numbers for its lists, everything else comes from the server: names, columns, rows. So these are our own lists under the
/// numbers the original used for the same ones. What can be read elsewhere is read when somebody looks. Only the runs through dungeons and the weeks of the guilds are kept here, in rankings.json beside the database.
/// </summary>
static class Rankings
{
    /// <summary>From the client: which lists there are, one page of a list. To the client: that page. The first answer calls a function of the window, see <see cref="Lists"/>.</summary>
    public const int AskLists = 409, AskPage = 275, Page = 764;
    public const string Window = "RankList", Script = "scripts/common/ranklist/get_ranklist_info.lua";
    public const int PerPage = 15, Most = 150;

    /// <summary>Who stands in a list, as the client numbers it. It marks the own line and knows what a right click offers.</summary>
    public enum Who { Player = 0, Group = 1, Guild = 2 }

    /// <summary>A column behind the name. Format: how the client writes the value, null as it is. Width: its part of the line.</summary>
    public sealed record Column(string Title, string? Format, double Width);

    /// <summary>Number: of the client's own. Values: up to three. Labels: words, up to six.</summary>
    public sealed record Board(int Number, string Group, string Name, Who Who, string Subject, double Width, Column[] Values, Column[] Labels);

    /// <summary>One line. Id: of the player or the guild. Members: of a group. Icon: the class of a player.</summary>
    public sealed record Row(long Id, string Name, object[] Values, object[] Labels)
    {
        public Member[]? Members { get; init; }
        public int Icon { get; init; }
    }
    public sealed record Member(long Pid, string Name, int Vocation);

    const string Date = "DATE", Clock = "TIME_HOUR"; // both in milliseconds
    /// <summary>The window explains every list by its number, so a list only gets one whose explanation is true (the level, the week of the alliances, the small dungeons) or that has none (the others).</summary>
    public const int Levels = 101, GuildWeek = 202, GuildLevels = 212, GuildLastWeek = 213, BossRush = 601, Fastest = 602, First = 606;

    static readonly Column[] GuildLabels = [new("Leader", null, 0.25)], RunTime = [new("Time", Clock, 0.14), new("Date", Date, 0.16)];
    static Board Raids(int number, string name) => new(number, "Raids", name, Who.Group, "Group", 0.34, RunTime, [new("Raid", null, 0.24), new("Difficulty", null, 0.12)]);
    static readonly Board[] Fixed =
    [
        new(Levels, "Players", "Level", Who.Player, "Name", 0.35, [new("Level", null, 0.2)], [new("Alliance", null, 0.35)]),
        new(GuildWeek, "Alliance", "This week", Who.Guild, "Name", 0.4, [new("Activity", null, 0.25)], GuildLabels),
        new(GuildLastWeek, "Alliance", "Last week", Who.Guild, "Name", 0.4, [new("Activity", null, 0.25)], GuildLabels),
        new(GuildLevels, "Alliance", "Alliance level", Who.Guild, "Name", 0.4, [new("Level", null, 0.15), new("Members", null, 0.15)], GuildLabels),
        new(BossRush, "Small games", "Boss Rush this week", Who.Group, "Group", 0.5, [new("Bosses", null, 0.14), .. RunTime], []),
    ];

    /// <summary>The small dungeons have a list each, as in the original. All others share two: who was the fastest, and who was the first.</summary>
    static readonly Dictionary<int, int> Small = new()
    {
        [1028] = 307, [1002] = 308, [1001] = 309, [1003] = 310, [1011] = 311, [2525] = 312, [1040] = 313, [1012] = 314, [1022] = 315, [1041] = 316, [1042] = 317, [1049] = 318,
    };
    public static int NumberOf(int map) => Small.GetValueOrDefault(map);
    public static int MapOf(int number) => Small.FirstOrDefault(d => d.Value == number).Key;

    public static Board[] Boards(Func<int, string> nameOf) =>
    [
        .. Fixed[..^1],
        .. Small.Where(d => Dungeons.All.ContainsKey(d.Key)).OrderBy(d => d.Value).Select(d => new Board(d.Value, "Dungeons", nameOf(d.Key), Who.Group, "Group", 0.5, RunTime, [new("Difficulty", null, 0.15)])),
        .. Dungeons.All.Count > 0 ? [Raids(Fastest, "Fastest groups"), Raids(First, "First to finish")] : Array.Empty<Board>(),
        Fixed[^1],
    ];

    // ---- for the client ----

    /// <summary>What the client would make of the table of the original (modules/ranklist), which comes packed in a way we do not know. So it gets the finished tree: groups with a name, in them lists with their columns.</summary>
    public static LuaTable Lists(IEnumerable<Board> boards) => new([.. boards.GroupBy(b => b.Group).Select(g => (object?)new LuaTable([.. g.Select(b => (object?)new LuaTable().Set("ID", b.Number).Set("name", b.Name).Set("tableHeaderList", Columns(b)))]).Set("name", g.Key))]);

    // The place in a line: 1 the rank, 2 the number of who it is, 3 the name, 4 the picture, from 5 the values, from 8 the words
    const int NameAt = 3, ValuesAt = 5, LabelsAt = 8;
    static LuaTable Columns(Board b)
    {
        int order = 0;
        LuaTable One(int index, int type, string text, double width) => new LuaTable().Set("index", index).Set("orderIndex", ++order).Set("type", type).Set("text", text).Set("weight", width);
        List<object?> all = [One(NameAt, 1, b.Subject, b.Width).Set("object_type", (int)b.Who)];
        void Add(Column c, int index, int type) { var one = One(index, type, c.Title, c.Width); if (c.Format is not null) one.Set("format", c.Format); all.Add(one); }
        foreach (var (i, c) in b.Labels.Index()) Add(c, LabelsAt + i, 3);
        foreach (var (i, c) in b.Values.Index()) Add(c, ValuesAt + i, 2);
        return new LuaTable([.. all]).Set("object_type", (int)b.Who);
    }

    public static LuaTable Line(Board b, Row r, int rank)
    {
        var line = new object?[b.Labels.Length > 0 ? LabelsAt - 1 + b.Labels.Length : ValuesAt - 1 + b.Values.Length];
        Array.Fill(line, "");
        (line[0], line[1]) = ((long)rank, r.Id);
        line[2] = r.Members is { } group ? new LuaTable().With(group.Select(m => ((object)m.Pid, (object?)new LuaTable().Set("name", m.Name).Set("vocation", m.Vocation)))) : r.Name;
        line[3] = b.Who == Who.Player ? (long)r.Icon : 0L;
        foreach (var (i, v) in r.Values.Index()) line[ValuesAt - 1 + i] = v;
        foreach (var (i, v) in r.Labels.Index()) line[LabelsAt - 1 + i] = v;
        return new(line);
    }

    static LuaTable With(this LuaTable t, IEnumerable<(object Key, object? Value)> entries) { foreach (var (key, value) in entries) t.Set(key, value); return t; }

    // ---- what is kept ----

    /// <summary>A way through a dungeon: from the first enemy that fell to the last boss, in milliseconds.</summary>
    public sealed record Run(int Map, int Mode, long Time, DateTime When, Member[] Members);
    /// <summary>What a guild had done by the end of a week, by the day it began.</summary>
    public sealed record Week(string Began, long Guild, string Name, long Activity);
    sealed record File(Run[] Runs, Run[] Firsts, Week[] Weeks);

    const string FileName = "rankings.json";
    const int RunsKept = 50, WeeksKept = 60; // of each difficulty of a dungeon, and about a year
    static readonly JsonSerializerOptions Lines = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };
    static readonly Lock Gate = new();
    static string? _file;
    static List<Run> _runs = [], _firsts = [];
    static List<Week> _weeks = [];

    public static void Open(string dataDir)
    {
        lock (Gate)
        {
            (_file, _runs, _firsts, _weeks) = (Path.Combine(dataDir, FileName), [], [], []);
            if (!System.IO.File.Exists(_file)) return;
            try
            {
                var kept = JsonSerializer.Deserialize<File>(System.IO.File.ReadAllBytes(_file), Lines);
                static List<Run> Whole(Run[]? runs) => [.. (runs ?? []).Where(r => r is { Time: > 0, Members.Length: > 0 })];
                (_runs, _firsts) = (Whole(kept?.Runs), Whole(kept?.Firsts));
                _weeks = [.. (kept?.Weeks ?? []).Where(w => w is { Guild: > 0, Activity: > 0, Began.Length: > 0 })];
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { Program.Log($"{FileName} is not used: {e.Message}"); }
        }
    }

    static void Save()
    {
        if (_file is null) return;
        try { SafeFile.Write(_file, JsonSerializer.SerializeToUtf8Bytes(new File([.. _runs], [.. _firsts], [.. _weeks]), Lines)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Program.Log($"{FileName} could not be saved: {e.Message}"); }
    }

    static string Group(Run r) => string.Join(',', r.Members.Select(m => m.Pid).Order());

    /// <summary>Writes a run down. Returns the place of the group at this difficulty, from 1 on, and whether nobody had done it before. The same group stands there once, with its best time.</summary>
    public static (int Place, bool First) Count(Run run)
    {
        lock (Gate)
        {
            bool Same(Run r) => r.Map == run.Map && r.Mode == run.Mode;
            bool first = !_firsts.Exists(Same);
            if (first) _firsts.Add(run);
            _runs.Add(run);
            var best = _runs.Where(Same).OrderBy(r => r.Time).DistinctBy(Group).Take(RunsKept).ToHashSet();
            _runs = [.. _runs.Where(r => !Same(r) || best.Contains(r))];
            Save();
            return (_runs.Where(Same).Count(r => r.Time < run.Time && Group(r) != Group(run)) + 1, first);
        }
    }

    /// <summary>The runs through a dungeon, the hardest first, then the fastest.</summary>
    public static Run[] Runs(int map) { lock (Gate) return [.. _runs.Where(r => r.Map == map).OrderByDescending(r => GradeOf(map, r.Mode)).ThenBy(r => r.Time)]; }
    /// <summary>Of everything without a list of its own the fastest group at every difficulty, what is worth most first.</summary>
    public static Run[] FastestRuns() { lock (Gate) return [.. Shared(_runs).GroupBy(r => (r.Map, r.Mode)).Select(g => g.MinBy(r => r.Time)!).OrderByDescending(r => WorthOf(r.Map)).ThenByDescending(r => GradeOf(r.Map, r.Mode)).ThenBy(r => r.Map)]; }
    /// <summary>Who had done it before all others, in the order it happened.</summary>
    public static Run[] FirstRuns() { lock (Gate) return [.. Shared(_firsts).OrderBy(r => r.When)]; }
    static IEnumerable<Run> Shared(List<Run> runs) => runs.Where(r => NumberOf(r.Map) == 0 && Dungeons.All.GetValueOrDefault(r.Map)?.Modes.ContainsKey(r.Mode) == true);
    /// <summary>The best equipment of a raid. Some raids are two maps of the same name, one of which gives none.</summary>
    static int WorthOf(int map) => Dungeons.All.Where(d => Travel.TitleOf(d.Key)[0] == Travel.TitleOf(map)[0]).SelectMany(d => d.Value.Modes.Values).Select(m => m.Gear).DefaultIfEmpty().Max();
    public static int GradeOf(int map, int mode) => Dungeons.All.GetValueOrDefault(map)?.Modes.GetValueOrDefault(mode)?.Grade ?? 0;

    /// <summary>A guild begins a new week. What it had done in the old one stays. Can come more than once for the same.</summary>
    public static void EndWeek(string began, long guild, string name, long activity)
    {
        if (began == "" || activity <= 0) return;
        lock (Gate)
        {
            if (_weeks.Exists(w => w.Guild == guild && w.Began == began)) return;
            _weeks.Add(new(began, guild, name, activity));
            var keep = _weeks.Select(w => w.Began).Distinct().OrderDescending(StringComparer.Ordinal).Take(WeeksKept).ToHashSet();
            _weeks.RemoveAll(w => !keep.Contains(w.Began));
            Save();
        }
    }

    public static Week[] WeekOf(string began) { lock (Gate) return [.. _weeks.Where(w => w.Began == began).OrderByDescending(w => w.Activity).ThenBy(w => w.Guild)]; }
}
