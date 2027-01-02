using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace CloudriseReborn;

/// <summary>
/// What only the original server knew: who stands where at which difficulty, on which way he walks, the area of a fight, and what somebody does in it. The western client lists a few of these tables, the Chinese
/// one has them in the open (data/tables). Whoever has it on the same PC gets them as a second source while the content is made. The server keeps its own copy of these tables in data/original.zip, so the second
/// client is needed once, and a server elsewhere not at all. Nothing of it belongs to this project, and files the maker has encrypted stay closed here too.
/// </summary>
sealed class Original : IDisposable
{
    public const string File = "original.zip";
    const string Root = "data/tables/", Mark = Root + "maps/14/actors.tab", Note = "index.txt";
    const int Form = 1; // of our copy, a higher number makes it anew
    /// <summary>What the server does not use: the texts in other languages, they are most of it.</summary>
    static bool Wanted(string name) => name.StartsWith(Root, StringComparison.Ordinal) && !name.StartsWith(Root + "locale/", StringComparison.Ordinal);

    readonly ZipArchive _zip;
    readonly Dictionary<string, ZipArchiveEntry> _entries;
    Original(ZipArchive zip)
    {
        _zip = zip;
        _entries = zip.Entries.GroupBy(e => e.FullName, StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);
    }
    public void Dispose() => _zip.Dispose();

    const string Remembered = "second-client.txt";

    /// <summary>The folder of the second client: the one server.json names, the one chosen in the launcher, or where WeGame puts it. Null without one.</summary>
    public static string? Find(string wanted, string dataDir)
    {
        if (wanted is "off") return null;
        try
        {
            if (wanted != "") return Within(wanted);
            var file = Path.Combine(dataDir, Remembered);
            string noted = System.IO.File.Exists(file) ? System.IO.File.ReadAllText(file).Trim() : "";
            if (noted is "off") return null;
            if (Within(noted) is { } chosen) return chosen;
            return Installed().FirstOrDefault(ClientFolder.IsClient);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException) { return null; }
    }

    static IEnumerable<string> Installed() => !OperatingSystem.IsWindows() ? [] : DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed && d.IsReady)
        .SelectMany(d => new[] { @"WeGameApps\rail_apps", @"Program Files (x86)\WeGameApps\rail_apps", @"Program Files\WeGameApps\rail_apps" }.Select(p => Path.Combine(d.Name, p))).Where(Directory.Exists).SelectMany(Directory.GetDirectories);

    /// <summary>The game in this folder, or in one right below it: WeGame keeps each game in a folder of its own, and that is the one people look for.</summary>
    static string? Within(string dir) => ClientFolder.IsClient(dir) ? dir : string.IsNullOrWhiteSpace(dir) || !Directory.Exists(dir) ? null : Directory.GetDirectories(dir).FirstOrDefault(ClientFolder.IsClient);

    public const int NoGame = 5, WrongGame = 6;
    /// <summary>The server looks here from now on, with "off" nowhere. Returns 0, or why it does not: there is no game, or one without these tables, such as the western version.</summary>
    public static int Remember(string dir, string dataDir)
    {
        try
        {
            string note = dir.Trim().Trim('"');
            if (note is not "off")
            {
                if (Within(note) is not { } found) return NoGame;
                using (var archive = new ClientArchive(found)) if (!archive.Has(Mark)) return WrongGame;
                note = Path.TrimEndingDirectorySeparator(Path.GetFullPath(found));
            }
            Directory.CreateDirectory(dataDir);
            System.IO.File.WriteAllText(Path.Combine(dataDir, Remembered), note);
            return 0;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or InvalidDataException) { return NoGame; }
    }

    /// <summary>Brings the copy of the tables up to date with the second client, if there is one.</summary>
    /// <returns>The copy, null if there is none and nothing to make it from.</returns>
    public static string? Prepare(string? client, string dataDir)
    {
        string copy = Path.Combine(dataDir, File);
        bool there = System.IO.File.Exists(copy);
        if (client is null) return there ? copy : null;
        string index = $"{Form} {Content.IndexOf(client)}";
        if (there && NoteOf(copy) == index) return copy;
        try
        {
            using var archive = new ClientArchive(client);
            if (!archive.Has(Mark)) { Program.Log($"{client} has no tables of the original server in the open"); return there ? copy : null; }
            Program.Log("Reading the tables of the original server from the second client. This takes a minute and is not repeated on the next start …");
            // Made in memory: on some PCs a program that guards the folders lets nobody rename or delete a file there
            using var fresh = new MemoryStream();
            int count = 0;
            using (var zip = new ZipArchive(fresh, ZipArchiveMode.Create, true))
            {
                foreach (var name in archive.Files.Where(n => Wanted(n) && archive.Has(n)).Order(StringComparer.Ordinal))
                {
                    byte[] raw;
                    try { raw = archive.Read(name); }
                    catch (Exception e) when (e is InvalidDataException or ArgumentException or OverflowException or IndexOutOfRangeException) { continue; } // in a form of its own
                    using var to = zip.CreateEntry(name, CompressionLevel.Fastest).Open();
                    to.Write(raw);
                    count++;
                }
                using var note = new StreamWriter(zip.CreateEntry(Note).Open());
                note.Write(index);
            }
            using (var to = new FileStream(copy, FileMode.Create, FileAccess.Write)) fresh.WriteTo(to);
            Program.Log($"{count} tables of the original server are in {copy}, {fresh.Length / 1_000_000} MB");
            return copy;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException) { Program.Log("The second client cannot be read, the server goes on without it: " + e.Message); return there ? copy : null; }
    }

    static string? NoteOf(string copy)
    {
        try { using var zip = ZipFile.OpenRead(copy); using var note = new StreamReader(zip.GetEntry(Note)?.Open() ?? Stream.Null); return note.ReadToEnd(); }
        catch (Exception e) when (e is InvalidDataException or IOException) { return null; }
    }

    /// <summary>What the stamp of the content says about it: it is made again when this changes.</summary>
    public static string StampOf(string? copy) => copy is null ? "" : " + " + NoteOf(copy);

    public static Original? Open(string? copy)
    {
        if (copy is null || !System.IO.File.Exists(copy)) return null;
        try { return new(ZipFile.OpenRead(copy)); }
        catch (Exception e) when (e is InvalidDataException or IOException) { Program.Log($"{copy} cannot be read: {e.Message}"); return null; }
    }

    // ---- the tables ----

    /// <summary>One line of a table. What it leaves empty is as in the line without a number, which most tables have at the top.</summary>
    public readonly struct Row(Dictionary<string, int> columns, string[] own, string[]? usual)
    {
        /// <summary>What the line itself says.</summary>
        public string Own(string column) => columns.TryGetValue(column, out int i) && i < own.Length ? own[i] : "";
        public string this[string column] => columns.TryGetValue(column, out int i) ? i < own.Length && own[i].Length > 0 ? own[i] : usual is not null && i < usual.Length ? usual[i] : "" : "";
        public double Num(string column, double otherwise = 0) => double.TryParse(this[column], NumberStyles.Float, CultureInfo.InvariantCulture, out double n) ? n : otherwise;
        public int Int(string column, int otherwise = 0) => (int)Num(column, otherwise);
        public bool Has(string column) => double.TryParse(Own(column), NumberStyles.Float, CultureInfo.InvariantCulture, out _);
        public int[] Ints(string column) => [.. this[column].Split('#', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(s => int.TryParse(s, out int n) ? n : -1).Where(n => n >= 0)];
    }

    public bool Has(string table) => _entries.ContainsKey(Root + table);

    /// <summary>The lines of a table: the first names the columns, those with a star explain them. Empty if it is not there.</summary>
    public Row[] Rows(string table)
    {
        if (!_entries.TryGetValue(Root + table, out var entry)) return [];
        using var reader = new StreamReader(entry.Open(), Encoding.UTF8, true);
        return Read(reader.ReadToEnd());
    }

    public static Row[] Read(string text)
    {
        var lines = text.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        if (lines.Length == 0) return [];
        var names = lines[0].TrimStart('\uFEFF').Split('\t');
        var columns = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < names.Length; i++) if (names[i].Length > 0) columns.TryAdd(names[i], i);
        string[]? usual = null;
        bool first = true;
        var all = new List<Row>();
        foreach (var l in lines.Skip(1))
        {
            var cells = l.Split('\t');
            // Explanations: with a star, or a line of Chinese sentences
            if (l.StartsWith('*') || first && cells.Count(c => c.Any(ch => ch is >= '\u4e00' and <= '\u9fff')) > 2) continue;
            if (first) { first = false; if (cells[0] is "" or "0") { usual = cells; continue; } } // what is usual comes right after them
            if (cells.All(c => c.Length == 0)) continue;
            all.Add(new(columns, cells, usual));
        }
        return [.. all];
    }

    // ---- who stands where ----

    /// <summary>Somebody on a map. Modes: the difficulties he is there on, empty for all. Way: the number of a way of this map he walks, 0 if he stays. Wander: how far he strolls around his place.</summary>
    public sealed record Actor(int Tid, float[] At, int[] Modes)
    {
        public string Name { get; init; } = "";
        public int Way { get; init; }
        public int Wander { get; init; }
        /// <summary>Which layer of the map he is on: "" and "0" is the usual one, others belong to a quest or a trial.</summary>
        public string Layer { get; init; } = "";
        public string Seed { get; init; } = "";
        public string Script { get; init; } = "";
        public int Quest { get; init; }
        /// <summary>The name of whom he follows on patrol, and his place in which formation.</summary>
        public string Leader { get; init; } = "";
        public int Formation { get; init; }
        public int Position { get; init; }
        public double[]? Size { get; init; }
        /// <summary>The floor or wall of the heights that belongs to him, 0 if none does.</summary>
        public int Number { get; init; }
        /// <summary>How he stands there: a row of monster_action, 0 for his own. Idle and Habit: single movements of his instead.</summary>
        public int Pose { get; init; }
        public string Idle { get; init; } = "";
        public string Habit { get; init; } = "";
        /// <summary>He is only there from one moment to another, mostly those of a festival, such as "chinesenewyear_start-06:00:00".</summary>
        public string Since { get; init; } = "";
        public string Until { get; init; } = "";
        public bool Usual => Layer.Split('#').Any(l => l is "" or "0" or "-1");
        public bool On(int mode) => Modes.Length == 0 || Modes.Contains(mode);
    }

    public Actor[] ActorsOf(int map) =>
    [
        .. from r in Rows($"maps/{map}/actors.tab") where r.Int("templ_id") > 0 && HasPlace(r)
           select new Actor(r.Int("templ_id"), Spot(r), r.Ints("difficult")) { Name = r.Own("uuid"), Way = r.Int("path"), Wander = r.Int("random_move_range"), Layer = r["planes"], Seed = r.Own("seed_tid"), Script = r.Own("scripts"),
               Leader = r.Own("patrol_array_leader_nickName"), Formation = r.Int("patrol_array_id"), Position = r.Int("patrol_array_pos_id"), Size = SizeOf(r.Own("scale_range")), Number = r.Int("relate_hmap_mask"),
               Pose = r.Int("normal_action"), Idle = r.Own("overwrite_action_idle"), Habit = r.Own("overwrite_action_habit"), Since = TimeOf(r).Since, Until = TimeOf(r).Until },
        .. from r in Rows($"maps/{map}/actors_quest.tab") where r.Int("templ_id") > 0 && HasPlace(r)
           select new Actor(r.Int("templ_id"), Spot(r), []) { Name = r.Own("uuid"), Way = r.Int("path"), Wander = r.Int("rand_move_range"), Quest = r.Int("quest_id") },
    ];
    /// <summary>Whoever went with version 3 is there all the time in this one, whoever came with it never is. The last one keeps his date, which never comes.</summary>
    static (string Since, string Until) TimeOf(Row r)
    {
        var (since, until) = (r.Own("starttime"), r.Own("endtime"));
        return (since == "" || since.StartsWith("very_start", StringComparison.Ordinal)) && (until == "" || until.StartsWith(Later, StringComparison.Ordinal)) ? ("", "") : (since, until);
    }
    const string Later = "patch30_start";

    /// <summary>Some stand at 0 0 0, where nothing is: whoever wrote the table had no place for them yet.</summary>
    static bool HasPlace(Row r) => r.Has("x") && (r.Num("x") != 0 || r.Num("y") != 0 || r.Num("z") != 0);
    static float[] Spot(Row r) => [(float)r.Num("x"), (float)r.Num("y"), (float)r.Num("z"), (float)((r.Num("yaw") % 360 + 360) % 360)];

    /// <summary>"1.5" or "0.95#1.05". Null for the usual size.</summary>
    static double[]? SizeOf(string cell) => cell.Split('#').Select(n => double.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? d : 0).ToArray() is { } n && n.All(x => x is >= 0.05 and <= 50) && n.Any(x => x != 1) ? [n[0], n[^1]] : null;

    /// <summary>How large everybody is, for those who are not as large as their model. Our client has the column but leaves it empty.</summary>
    public SortedDictionary<int, double[]> SizesOf(Func<int, bool> known)
    {
        var all = new SortedDictionary<int, double[]>();
        foreach (var r in Rows("npc/npc_list.tab")) if (r.Int("ID") is > 0 and var tid && known(tid) && SizeOf(r["prop_base_scale_range"]) is { } size) all[tid] = size;
        return all;
    }

    /// <summary>The ways of a map by number, as patrols walk them.</summary>
    public SortedDictionary<int, Dungeons.Round> WaysOf(int map)
    {
        var all = new SortedDictionary<int, Dungeons.Round>();
        foreach (var w in Rows($"maps/{map}/path_list.tab"))
        {
            var points = Rows($"maps/{map}/path/{w["szPathName"]}.tab").Where(p => p.Has("fX") && p.Has("fY")).ToArray();
            if (w.Int("ID") > 0 && points.Length > 1)
                all[w.Int("ID")] = new(w["szPathType"] == "loop", [.. points.Select(p => new[] { (float)p.Num("fX"), (float)p.Num("fY"), (float)p.Num("fZ") })], [.. points.Select(p => Math.Clamp(p.Int("dwWaitMS"), 0, 60000))]);
        }
        return all;
    }

    /// <summary>Where somebody walks in a formation: how far ahead of its leader and how far to the left.</summary>
    public int[] AsideOf(int formation, int position) => (_formations ??= Rows("npc/ai/patrol/patrol_array.tab").Where(r => r.Int("ID") > 0).GroupBy(r => r.Int("ID")).ToDictionary(g => g.Key, g => g.First())).TryGetValue(formation, out var r)
        && r[$"AI_patrol_array_pos_{position}"].Split('#') is [var x, var y, ..] && int.TryParse(x, out int ahead) && int.TryParse(y, out int left) ? [ahead, left] : [0, 0];
    Dictionary<int, Row>? _formations;

    /// <summary>An area of a map by name: a circle, or the corners of a polygon. Low and High are heights.</summary>
    public sealed record Area(string Name, double X, double Y, double Radius, float[][] Corners, double Low, double High);

    public Area[] AreasOf(int map) => [.. Rows($"maps/{map}/triggers.tab").Select(AreaOf).OfType<Area>()];

    static Area? AreaOf(Row r)
    {
        double x = r.Num("x"), y = r.Num("y"), z = r.Num("z");
        var args = r["args"].Split(' ', StringSplitOptions.RemoveEmptyEntries);
        double A(int i) => i < args.Length && double.TryParse(args[i], NumberStyles.Float, CultureInfo.InvariantCulture, out double n) ? n : 0;
        float[][] Box(double left, double down, double right, double up, double turned = 0)
        {
            double a = turned * Math.PI / 180;
            return [.. new[] { (left, down), (right, down), (right, up), (left, up) }.Select(p => new[] { (float)(x + p.Item1 * Math.Cos(a) - p.Item2 * Math.Sin(a)), (float)(y + p.Item1 * Math.Sin(a) + p.Item2 * Math.Cos(a)) })];
        }
        switch (r["geom"])
        {
            case "cylinder" when args.Length >= 5: return new(r["name"], x + A(0), y + A(1), A(4), [], z + A(2), z + A(2) + A(3));
            case "sphere" when args.Length >= 4: return new(r["name"], x + A(0), y + A(1), A(3), [], z + A(2) - A(3), z + A(2) + A(3));
            case "bbox" when args.Length >= 6: return new(r["name"], x, y, 0, Box(A(0), A(1), A(3), A(4)), z + A(2), z + A(5));
            case "box" when args.Length >= 7: return new(r["name"], x, y, 0, Box(A(0) - A(3) / 2, A(1) - A(4) / 2, A(0) + A(3) / 2, A(1) + A(4) / 2, A(6)), z + A(2) - A(5) / 2, z + A(2) + A(5) / 2);
            case "vprism" when args.Length > 11:
                // two corners around it, 1, the lowest point, the height, then the corners themselves
                var corners = args[9..].Select(c => c.Split(',')).Where(c => c.Length == 2)
                    .Select(c => new[] { (float)(x + double.Parse(c[0], NumberStyles.Float, CultureInfo.InvariantCulture)), (float)(y + double.Parse(c[1], NumberStyles.Float, CultureInfo.InvariantCulture)) }).ToArray();
                return corners.Length < 3 ? null : new(r["name"], x, y, 0, corners, z + A(7), z + A(7) + A(8));
            default: return null;
        }
    }

    /// <summary>
    /// What the windows of a dungeon count, by difficulty: the number of a list is that of the map with the difficulty behind it, and for a secret encounter a 1. "9007=2101#9000=43" are the points for each of a kind, one
    /// number alone is a single enemy.
    /// </summary>
    public SortedDictionary<int, Origin.Line[]> LinesOf(int map)
    {
        const int Most = 12; // columns TargetMonsterIDs1 to TargetMonsterIDsN
        var all = new SortedDictionary<int, Origin.Line[]>();
        foreach (int mode in Enumerable.Range(1, 9).SelectMany(m => new[] { m, 10 * m + 1 }))
        {
            if (!(_lists ??= Rows("quest/pubquest_target.tab").Where(r => r.Int("ID") > 0).GroupBy(r => r.Own("ID")).ToDictionary(g => g.Key, g => g.First())).TryGetValue($"{map}{mode}", out var r)) continue;
            var lines = new List<Origin.Line>();
            for (int i = 1; i <= Most; i++)
            {
                var worth = new SortedDictionary<int, int>();
                foreach (var one in r[$"TargetMonsterIDs{i}"].Split('#'))
                    if (one.Split('=') is var parts && int.TryParse(parts[0], out int tid) && tid > 0) worth[tid] = parts.Length > 1 && int.TryParse(parts[1], out int points) ? points : 1;
                if (worth.Count == 0) continue;
                var at = r[$"TargetMonsterRewardNpcPos{i}"].Split('#').Select(n => float.TryParse(n, NumberStyles.Float, CultureInfo.InvariantCulture, out float f) ? f : float.NaN).ToArray();
                lines.Add(new(Math.Max(1, r.Int($"TargetMonsterNum{i}")), Math.Max(1, r.Int($"TargetMonsterWeight{i}", 1)), r.Int($"TargetMonsterIsBar{i}") != 0)
                {
                    Worth = worth, Chest = at.Length == 4 && !at.Any(float.IsNaN) ? [at[0], at[1], at[2], (at[3] % 360 + 360) % 360] : null,
                });
            }
            if (lines.Count > 0) all[mode] = [.. lines];
        }
        return all;
    }
    Dictionary<string, Row>? _lists;

    /// <summary>Where one arrives in a dungeon.</summary>
    public float[]? ArrivalOf(int map) => Arrivals.GetValueOrDefault(map);
    /// <summary>Where one arrives on a map of the open world who comes from that one. Null if the original does not say it.</summary>
    public float[]? ArrivalFrom(int map, int from)
    {
        var all = (_ways ??= Rows("maps/transport_config.tab").Where(r => r["Type"] != "dungeon" && r.Own("TransName") is "" or "0" && r.Int("SceneID_To") > 0 && r.Has("fX")).ToLookup(r => r.Int("SceneID_To")))[map];
        return all.Where(r => r.Int("SceneID_From") is var origin && (origin == from || origin == 0)).OrderByDescending(r => r.Int("SceneID_From") == from).Select(Arrival).FirstOrDefault();
    }
    ILookup<int, Row>? _ways;
    static float[] Arrival(Row r) => [(float)r.Num("fX"), (float)r.Num("fY"), (float)r.Num("fZ"), (float)((r.Num(r.Own("fYaw") != "" ? "fYaw" : "RotationAngle") % 360 + 360) % 360)];
    Dictionary<int, float[]> Arrivals => _arrivals ??= Rows("maps/transport_config.tab").Where(r => r["Type"] == "dungeon" && r.Own("TransName") is "" or "0" && r.Int("SceneID_To") > 0 && r.Has("fX")).GroupBy(r => r.Int("SceneID_To"))
        .ToDictionary(g => g.Key, g => Arrival(g.First()));
    Dictionary<int, float[]>? _arrivals;
}
