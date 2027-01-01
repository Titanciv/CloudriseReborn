using System.Text.Json;

namespace CloudriseReborn;

/// <summary>
/// Fights of two teams on the arenas of the game: 铭锋论剑 for three against three and 青锋小试 for five against five. The searches, the maps, the ranks and how they change, and what a victory gives
/// are in the client (arena_queue, pvprank, pvp5v5rank, addons/PVPEnter). Where the teams begin follows from the ground, most of these maps have a room at both ends. How many rounds a match had
/// and how long one could take is not in the client, and neither are the prices of the trader: those are our own.
/// </summary>
static class Matches
{
    public const string FileName = "arena.json";
    /// <summary>One search of the client. Size: how many make a team. Groups: how large a group may be that signs up together.</summary>
    public sealed record Search(int Id, int Size, int[] Groups, int[] Maps, int Level);
    /// <summary>
    /// A step of the ranks from this score on. Won and Lost: the most a victory or a defeat moves the score, and what whoever fights as a healer gets on top of either. Seals: for a victory, and the
    /// most of them in a week. Falls: whether a defeat costs anything at all, whether it can lead down to the step before, and down to the rank before.
    /// </summary>
    public sealed record Step(int Rank, int Score, int Won, int Lost, int WonHealing, int LostHealing, int Seals, int MostSeals, bool Falls, bool LeavesStep, bool LeavesRank);
    public sealed class Book
    {
        public Search[] Searches { get; init; } = [];
        public Step[] Small { get; init; } = [];
        public Step[] Large { get; init; } = [];
    }
    /// <summary>Read when it is first needed: the record is opened before the export has run.</summary>
    static readonly Lazy<Book> Loaded = new(() => Content.Load<Book>(FileName));
    public static Book Data => Loaded.Value;

    /// <summary>The numbers of the two searches in the client's window.</summary>
    public const int Small = 2, Large = 3, Practice = 194;
    /// <summary>The searches for the battlefields and the other fights of the same window, which are not built.</summary>
    public static readonly int[] Battlefields = [1, 38, 39, 41, 42, 43, 44, 46, 62, 92, 181];
    public static Search? SearchOf(long id) => Array.Find(Data.Searches, s => s.Id == id);
    public static Step[] StepsOf(int search) => search == Large ? Data.Large : Data.Small;

    /// <summary>Properties: the score of somebody and the one he is matched by, for both kinds, and that the window may be opened at all.</summary>
    public const int Score = 199, LargeScore = 201, MayArena = 964, MayBattle = 965;
    /// <summary>A value of the map. With it the buttons of the window work all day, otherwise only in the hours of the original.</summary>
    public const string OpenAllDay = "ForceOpenActivityMatch";

    /// <summary>璇光印, the seal of the arena, which the trader beside the one for writs takes. 斗心 and one half of a token that turns into silver together with the other half: both come with every match.</summary>
    public const int Seal = 33554601, Heart = 33554468, HalfToken = 33554492;
    public const int Hearts = 20, HalfTokens = 40;
    /// <summary>What a group of two and of three gets on top of a victory, three times a day.</summary>
    public static int ForFriends(int group) => group switch { < 2 => 0, 2 => 50, _ => 80 };
    public const int FriendsADay = 3;

    /// <summary>What the host may change. AllDay: the original was open from eleven to one o'clock, and for five against five only at the weekend. Rounds: how many a team has to win. Wait: how long the last one who signed up waits for more before a smaller match begins.</summary>
    public sealed record Settings
    {
        public bool Enabled { get; init; } = true;
        public bool AllDay { get; init; } = true;
        public int Rounds { get; init; } = 2;
        public int RoundSeconds { get; init; } = 300;
        public int CountdownSeconds { get; init; } = 10;
        public int WaitSeconds { get; init; } = 30;
        /// <summary>A factor for the seals of a victory and the most of a week.</summary>
        public double Seals { get; init; } = 1;
    }
    internal static Settings? ForTest;
    public static Settings Rules => ForTest ?? Config.Now.Arena;

    public const int Red = 0, Blue = 1;
    public static string NameOf(int team) => team == Red ? "Red" : "Blue";

    /// <summary>An arena under its two numbers, for three and for five on a side. Ends: x, y, height and the way one looks there, for both teams.</summary>
    public sealed record Ground(int Small, int Large, float[] RedEnd, float[] BlueEnd)
    {
        public Place At(int map, int team) => (team == Red ? RedEnd : BlueEnd) is var e ? new(map, e[0], e[1], e[2], e[3]) : throw new InvalidOperationException();
    }

    /// <summary>The ends come from the net of the ground, four fifths of the way from the middle to both sides.</summary>
    public static readonly Ground[] Grounds =
    [
        new(1902, 1904, [3700, -4300, 4870, 129], [-3900, 4100, 4870, 315]),
        new(1907, 1914, [-60700, -24700, 8760, 94], [-61100, -12300, 8770, 270]),
        new(1908, 1917, [2900, 500, 71580, 180], [-4300, 1300, 70660, 349]),
        new(1909, 1915, [-55900, -64700, 92100, 188], [-65500, -67100, 92700, 24]),
    ];
    public static bool IsArena(int map) => Grounds.Any(g => g.Small == map || g.Large == map);
    public static Ground? GroundOf(int map) => Grounds.FirstOrDefault(g => g.Small == map || g.Large == map);

    /// <summary>Somebody who waits for a match. Group: 0 if he came alone.</summary>
    public readonly record struct Candidate(long Pid, long Group, bool Heals);

    /// <summary>
    /// Two teams that differ by one player at most. Groups stay together as long as that works out, otherwise everybody is counted alone. Healers go to both sides in turn.
    /// </summary>
    public static (long[] Red, long[] Blue) Split(IReadOnlyCollection<Candidate> all, Random dice)
    {
        Candidate[] mixed = [.. all];
        dice.Shuffle(mixed);
        var (teams, healers) = (new[] { new List<long>(), new List<long>() }, new int[2]);
        void Put(int team, Candidate who) { teams[team].Add(who.Pid); if (who.Heals) healers[team]++; }
        int Smaller(bool heals) => heals && healers[0] != healers[1] ? healers[0] < healers[1] ? 0 : 1 : teams[0].Count != teams[1].Count ? teams[0].Count < teams[1].Count ? 0 : 1 : healers[0] <= healers[1] ? 0 : 1;
        foreach (var group in mixed.GroupBy(c => c.Group == 0 ? -c.Pid : c.Group).OrderByDescending(g => g.Count()))
        {
            int team = Smaller(group.Count() == 1 && group.First().Heals);
            foreach (var who in group) Put(team, who);
        }
        if (Math.Abs(teams[0].Count - teams[1].Count) > 1)
        {
            (teams, healers) = ([[], []], new int[2]);
            foreach (var who in mixed.OrderByDescending(c => c.Heals)) Put(who.Heals && healers[0] != healers[1] ? healers[0] < healers[1] ? 0 : 1 : teams[0].Count <= teams[1].Count ? 0 : 1, who);
            // The healers can have left one side with more
            while (Math.Abs(teams[0].Count - teams[1].Count) > 1)
            {
                int more = teams[0].Count > teams[1].Count ? 0 : 1;
                long goes = teams[more].Last(p => !mixed.First(c => c.Pid == p).Heals);
                teams[more].Remove(goes);
                teams[1 - more].Add(goes);
            }
        }
        return ([.. teams[0]], [.. teams[1]]);
    }

    // ---- the record of all players ----

    /// <summary>How often somebody has won and lost, and the score. The client says that a team begins at 1000, which is where the first rank begins as well.</summary>
    public sealed record Entry(string Name, int Won = 0, int Lost = 0, int Score = FirstScore);
    public const int FirstScore = 1000;

    const string RecordName = "arena-record.json";
    static readonly JsonSerializerOptions Lines = new() { WriteIndented = true, PropertyNamingPolicy = JsonNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true };
    static readonly Lock Gate = new();
    static string? _file;
    static SortedDictionary<int, SortedDictionary<long, Entry>> _all = [];

    public static void Open(string dataDir)
    {
        lock (Gate)
        {
            (_file, _all) = (Path.Combine(dataDir, RecordName), []);
            if (!File.Exists(_file)) return;
            try
            {
                foreach (var (search, entries) in JsonSerializer.Deserialize<Dictionary<int, Dictionary<long, Entry>>>(File.ReadAllBytes(_file), Lines) ?? [])
                    _all[search] = new(entries.Where(e => e.Value is { Name: not null, Won: >= 0, Lost: >= 0 }).ToDictionary());
            }
            catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException) { Program.Log($"{RecordName} is not used: {e.Message}"); }
        }
    }

    public static Entry Of(int search, long pid, string name = "") { lock (Gate) return _all.GetValueOrDefault(search)?.GetValueOrDefault(pid) is { } e ? name == "" ? e : e with { Name = name } : new(name); }
    /// <summary>The best ones, of those who have fought at all.</summary>
    public static Entry[] Best(int search, int count) { lock (Gate) return [.. (_all.GetValueOrDefault(search) ?? []).Values.OrderByDescending(e => e.Score).ThenByDescending(e => e.Won).Take(count)]; }

    /// <summary>The step a score belongs to, null without the table of the client.</summary>
    public static Step? StepOf(int search, int score) => Array.FindLast(StepsOf(search), s => s.Score <= score);

    /// <summary>
    /// The score after a match. Chance: how likely a victory was, between 0 and 1. The client has the numbers for both directions, the formula around them is the usual one of such scores: a victory
    /// that nobody expected moves it most.
    /// </summary>
    public static int After(int search, int score, bool won, double chance, bool heals)
    {
        if (StepOf(search, score) is not { } now) return score;
        if (won) return score + Math.Max(1, (int)Math.Round(now.Won * (1 - chance))) + (heals ? now.WonHealing : 0);
        if (!now.Falls) return score;
        int floor = !now.LeavesRank ? StepsOf(search).First(s => s.Rank == now.Rank).Score : 0;
        if (!now.LeavesStep) floor = Math.Max(floor, now.Score);
        return Math.Max(floor, score - Math.Max(0, (int)Math.Round(now.Lost * chance) - (heals ? now.LostHealing : 0)));
    }

    /// <summary>Writes down how a match has ended. Winner: the team, or -1 if nobody has won.</summary>
    public static void Count(int search, IReadOnlyCollection<(long Pid, string Name, int Team, bool Heals)> players, int winner)
    {
        if (winner < 0) return;
        lock (Gate)
        {
            double Mean(int team) => players.Where(p => p.Team == team).Select(p => (double)Of(search, p.Pid).Score).DefaultIfEmpty(FirstScore).Average();
            double chance = 1 / (1 + Math.Pow(10, (Mean(1 - winner) - Mean(winner)) / 400)); // of those who have won
            if (!_all.TryGetValue(search, out var book)) book = _all[search] = [];
            foreach (var (pid, name, team, heals) in players.ToArray())
            {
                var (e, won) = (Of(search, pid, name), team == winner);
                e = e with { Score = After(search, e.Score, won, won ? chance : 1 - chance, heals) };
                book[pid] = won ? e with { Won = e.Won + 1 } : e with { Lost = e.Lost + 1 };
            }
            if (_file is null) return;
            try { SafeFile.Write(_file, JsonSerializer.SerializeToUtf8Bytes(_all, Lines)); }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Program.Log($"{RecordName} could not be saved: {e.Message}"); }
        }
    }
}
