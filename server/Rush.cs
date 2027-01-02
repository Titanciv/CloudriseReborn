using System.Globalization;
using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// The Boss-Rush, a game that never was in the original: twenty minutes, one boss after the other, as many as a group can. All of them are those of the small dungeons on extreme. Every week has an order
/// of its own, the same for everybody, so that groups can practise and compare. Here are the bosses, the order and the record. The game itself is <see cref="BossRush"/>.
/// </summary>
static class Rush
{
    /// <summary>One fight: a dungeon, the number of its stop, and the difficulty the dungeon calls extreme.</summary>
    public sealed record Target(int Map, int Stop, int Mode)
    {
        public Dungeons.Boss[] Bosses => [.. Dungeons.All[Map].Stops[Stop].Bosses.Where(b => b.Difficulties.Contains(Mode))];
        /// <summary>The names of its bosses as the client writes them, for the texts it translates itself.</summary>
        public string[] Names => [.. Bosses.Select(b => b.Template.TryGetValue("prop_base_name", out var n) && n.GetString() is { } text ? text : "")];
    }

    static readonly Lazy<Target[]> Found = new(() => [.. Dungeons.All.Where(d => !d.Value.Raid && !Travel.Later.ContainsKey(d.Key)).OrderBy(d => d.Key)
        .SelectMany(d => d.Value.Modes.Where(m => m.Value.Name == Dungeons.Extreme).Take(1).SelectMany(m => d.Value.Stops.Index().Where(s => s.Item.Bosses.Any(b => b.Difficulties.Contains(m.Key))).Select(s => new Target(d.Key, s.Index, m.Key))))]);
    /// <summary>All there are, always in the same order. Players choose by these numbers, from 1 on.</summary>
    public static Target[] All => Found.Value;

    /// <summary>What the host may change. Level: the equipment every boss is made for at least, 0 for what each has in his dungeon. Harder: so many levels more with each boss that has fallen.</summary>
    public sealed record Settings
    {
        public int Minutes { get; init; } = 20;
        public int Level { get; init; }
        public int Harder { get; init; }
        /// <summary>Hero Tokens for every boss in the order of the week, where their shop is open. Never equipment.</summary>
        public int Tokens { get; init; } = 5;
    }
    public static Settings Rules => Modes.Rules.Rush;

    /// <summary>The number of the week, which begins on Thursday like that of the original.</summary>
    public static long Week(DateTime now) => Loot.Period(3, now);

    /// <summary>The order of a week. The same number always gives the same order, on every server.</summary>
    public static Target[] Order(long week) => [.. Shuffled(All.Length, week).Select(i => All[i])];
    internal static int[] Shuffled(int count, long week)
    {
        // Not the dice of the runtime: those may change with a new version, and every server would have an order of its own
        ulong state = unchecked((ulong)week * 0x9E3779B97F4A7C15UL + 0x1234567);
        ulong Next() { state += 0x9E3779B97F4A7C15UL; ulong z = state; z = (z ^ z >> 30) * 0xBF58476D1CE4E5B9UL; z = (z ^ z >> 27) * 0x94D049BB133111EBUL; return z ^ z >> 31; }
        int[] all = [.. Enumerable.Range(0, count)];
        for (int i = count - 1; i > 0; i--) { int k = (int)(Next() % (ulong)(i + 1)); (all[i], all[k]) = (all[k], all[i]); }
        return all;
    }

    // ---- the record ----

    /// <summary>What a group has done. Time: how long it has fought until the last boss fell, in milliseconds.</summary>
    public sealed record Entry(long Week, string[] Names, int Bosses, long Time, DateTime When);

    const string RecordName = "rush-record.json";
    const int Kept = 50; // of a week
    static readonly JsonSerializerOptions Lines = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };
    static readonly Lock Gate = new();
    static string? _file;
    static List<Entry> _all = [];

    public static void Open(string dataDir)
    {
        lock (Gate)
        {
            (_file, _all) = (Path.Combine(dataDir, RecordName), []);
            if (!File.Exists(_file)) return;
            try { _all = [.. (JsonSerializer.Deserialize<Entry[]>(File.ReadAllBytes(_file), Lines) ?? []).Where(e => e is { Names.Length: > 0, Bosses: > 0, Time: >= 0 })]; }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { Program.Log($"{RecordName} is not used: {e.Message}"); }
        }
    }

    /// <summary>The best groups of a week: whoever has more bosses, then whoever was faster. Each group stands there once.</summary>
    public static Entry[] Best(long week, int count)
    {
        lock (Gate) return [.. _all.Where(e => e.Week == week).OrderByDescending(e => e.Bosses).ThenBy(e => e.Time).DistinctBy(e => string.Join('\n', e.Names.Order(StringComparer.Ordinal))).Take(count)];
    }

    /// <summary>Writes a group down. Returns its place in this week, from 1 on.</summary>
    public static int Count(Entry entry)
    {
        lock (Gate)
        {
            _all.Add(entry);
            var keep = _all.Where(e => e.Week == entry.Week).OrderByDescending(e => e.Bosses).ThenBy(e => e.Time).Take(Kept).ToHashSet();
            _all = [.. _all.Where(e => e.Week != entry.Week || keep.Contains(e))];
            if (_file is not null)
                try { SafeFile.Write(_file, JsonSerializer.SerializeToUtf8Bytes(_all, Lines)); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Program.Log($"{RecordName} could not be saved: {e.Message}"); }
            return Best(entry.Week, int.MaxValue).TakeWhile(e => e.Bosses > entry.Bosses || e.Bosses == entry.Bosses && e.Time < entry.Time).Count() + 1;
        }
    }

    public static string Clock(double milliseconds) => TimeSpan.FromMilliseconds(Math.Max(0, milliseconds)).ToString(@"mm\:ss", CultureInfo.InvariantCulture);
}
