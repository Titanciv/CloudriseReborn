namespace CloudriseReborn;

/// <summary>The window with the rankings: what it asks for, and what goes in there. The lists themselves are in <see cref="Rankings"/>.</summary>
sealed partial class Game
{
    const string Helped = "helped"; // somebody has used a command in this copy
    const int RankingLasts = 5000;  // for so long the same rows are shown to everybody who looks, in milliseconds

    readonly System.Collections.Concurrent.ConcurrentDictionary<int, (long At, Rankings.Row[] Rows)> _ranked = [];

    async Task<bool> RankMessage(Connection c, int msg, object?[] a, CancellationToken stop)
    {
        switch (msg)
        {
            case Rankings.AskLists:
                if (c.InWorld) await c.Send(stop, World.InvokeClient, Rankings.Window, "OnRankHeader", null, null, null, Rankings.Lists(AllRankings()));
                return true;
            case Rankings.AskPage when At(a, 0) is { } number && At(a, 1) is { } page:
                if (!c.InWorld || AllRankings().FirstOrDefault(b => b.Number == number) is not { } board) return true;
                var rows = RowsOf(board.Number);
                int pages = Math.Max(1, (rows.Length + Rankings.PerPage - 1) / Rankings.PerPage), shown = (int)Math.Clamp(page, 1, pages), before = (shown - 1) * Rankings.PerPage;
                await c.Send(stop, Rankings.Page, shown, pages, new LuaTable([.. rows.Skip(before).Take(Rankings.PerPage).Select((r, i) => (object?)Rankings.Line(board, r, before + i + 1))]), board.Number, false);
                return true;
            default:
                return false;
        }
    }

    static Rankings.Board[] AllRankings() => Rankings.Boards(TitleInRankings);
    static string TitleInRankings(int map) => Travel.TitleOf(map) is [_, { Length: > 0 } english, ..] ? english : Travel.TitleOf(map)[0];

    /// <summary>The window asks for the own place, and shows its page if the player has clicked for that.</summary>
    async Task<bool> OwnRank(Connection c, object?[] values, CancellationToken stop)
    {
        if (values is not [long number, ..]) return false;
        long pid = Pid(c.Selected!), guild = c.Selected?["prop_sys_guild"] is LuaTable badge && badge.Array.FirstOrDefault() is long id ? id : _store.GuildOf(pid);
        var board = AllRankings().FirstOrDefault(b => b.Number == number);
        int place = board is null ? -1 : Array.FindIndex(RowsOf(board.Number), r => board.Who switch { Rankings.Who.Guild => guild != 0 && r.Id == guild, Rankings.Who.Group => r.Members!.Any(m => m.Pid == pid), _ => r.Id == pid });
        await c.Send(stop, World.InvokeClient, Rankings.Window, "OnUpdateMyRankInfo", place >= 0, number, place + 1, values.ElementAtOrDefault(3) is true);
        return true;
    }

    internal void ForgetRankingsForTest() => _ranked.Clear();
    internal void SaveGuildForTest(Guild g) => _store.SaveGuild(g);

    Rankings.Row[] RowsOf(int number)
    {
        if (_ranked.TryGetValue(number, out var known) && Environment.TickCount64 - known.At < RankingLasts) return known.Rows;
        Rankings.Row[] rows = [.. Read().Take(Rankings.Most)];
        _ranked[number] = (Environment.TickCount64, rows);
        return rows;

        IEnumerable<Rankings.Row> Read()
        {
            static object[] Led(GuildEntry g) => [g.Leader];
            static LText Difficulty(Rankings.Run r) => new($"L(\"{Dungeons.Mode.Names[Dungeons.All[r.Map].Modes[r.Mode].Name]}\")");
            static IEnumerable<Rankings.Row> Lines(Rankings.Run[] runs, bool named) => runs.Select((r, i) => new Rankings.Row(i + 1, "", [r.Time, Millis(r.When)], named ? [TitleInRankings(r.Map), Difficulty(r)] : [Difficulty(r)]) { Members = r.Members });
            switch (number)
            {
                case Rankings.Levels:
                    return _store.Highest(Rankings.Most).Select(p => new Rankings.Row(p.Pid, p.Name, [p.Level - Levels.First + 1], [_store.GuildOf(p.Pid) is not 0 and var g && _store.Guild(g) is { } guild ? guild.Name : ""]) { Icon = (int)p.Vocation });
                case Rankings.GuildWeek:
                    return _guilds.Standings().Where(g => g.Activity > 0).OrderByDescending(g => g.Activity).ThenBy(g => g.Entry.Id).Select(g => new Rankings.Row(g.Entry.Id, g.Entry.Name, [g.Activity], Led(g.Entry)));
                case Rankings.GuildLastWeek:
                    var leaders = _guilds.Standings().ToDictionary(g => g.Entry.Id, g => g.Entry.Leader); // first, so that everybody has ended it
                    return Rankings.WeekOf(Guilds.LastWeek).Select(w => new Rankings.Row(w.Guild, w.Name, [w.Activity], [leaders.GetValueOrDefault(w.Guild, "")]));
                case Rankings.GuildLevels:
                    return _store.GuildEntries().OrderByDescending(g => g.Level).ThenByDescending(g => g.Members).ThenBy(g => g.Id).Select(g => new Rankings.Row(g.Id, g.Name, [g.Level, g.Members], Led(g)));
                case Rankings.BossRush: // it only keeps names. Who is there now gets his number, by which the client marks the own line
                    var here = SignedIn().Where(o => o.Selected is not null).DistinctBy(NameOf).ToDictionary(NameOf);
                    return Rush.Best(Rush.Week(DateTime.Now), Rankings.Most).Select((e, i) => new Rankings.Row(i + 1, "", [(long)e.Bosses, e.Time, Millis(e.When)], [])
                    {
                        Members = [.. e.Names.Select((n, k) => here.GetValueOrDefault(n) is { } o ? new Rankings.Member(Pid(o.Selected!), n, o.Items?.Vocation ?? 0) : new(-k - 1, n, 0))]
                    });
                case Rankings.Fastest: return Lines(Rankings.FastestRuns(), named: true);
                case Rankings.First: return Lines(Rankings.FirstRuns(), named: true);
                default: return Lines(Rankings.Runs(Rankings.MapOf(number)), named: false);
            }
        }
        static long Millis(DateTime when) => new DateTimeOffset(when).ToUnixTimeMilliseconds();
    }

    /// <summary>The last boss of a dungeon has fallen. Not a run of the story mode, which one plays alone, and none with the help of commands.</summary>
    void RankRun(Instance copy)
    {
        if (!Dungeons.All.TryGetValue(copy.Book, out var dungeon) || Travel.Later.ContainsKey(copy.Book) || copy.Begun == 0 || dungeon.Modes[copy.Difficulty].Grade == 0 || !copy.See("ranked") || copy.HasSeen(Helped)) return;
        var there = Inside(copy);
        if (there.Length == 0 || there.Any(o => _fight.KeptOf(Pid(o.Selected!)) is not null)) return;
        var (place, first) = Rankings.Count(new(copy.Book, copy.Difficulty, Math.Max(1, Environment.TickCount64 - copy.Begun), DateTime.Now, [.. there.Select(o => new Rankings.Member(Pid(o.Selected!), NameOf(o), o.Items?.Vocation ?? 0))]));
        foreach (int number in new[] { Rankings.NumberOf(copy.Book), Rankings.Fastest, Rankings.First }) _ranked.TryRemove(number, out _);
        TellCopy(copy, $"This run took {TimeSpan.FromMilliseconds(Environment.TickCount64 - copy.Begun):m\\:ss}{(first ? ". Nobody on this server has done it before you" : $", place {place} in the rankings")}");
    }
}
