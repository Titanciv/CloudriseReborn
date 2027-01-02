namespace CloudriseReborn;

/// <summary>
/// What a group does together for the tasks of the week, by the texts of the client's guild window: a small dungeon above the story mode and a boss of a raid count for a group of at least five of whom more than half belong to the
/// guild, a match of the arena for a whole team of one guild, and the boss of the week for ten members together. Each counts once and not once for every member, and every member gets his share.
/// </summary>
sealed partial class Guilds
{
    public const int ArenaMatch = 4, SmallDungeon = 5, RaidBoss = 7, WeeklyBoss = 8;
    const int WeeklyBossNews = 756, SmallestTeam = 3;

    /// <param name="players">Everybody who was there.</param>
    /// <param name="size">How many there were with the companions of the server, who belong to no guild.</param>
    /// <param name="won">After a defeat in the arena there is only one of each for the members.</param>
    /// <returns>Whether it has counted for a guild.</returns>
    public bool Together(int task, IReadOnlyCollection<long> players, int size, bool won = true)
    {
        var rule = Config.Now.Guild;
        lock (_lock)
        {
            if (players.Distinct().Select(p => (Pid: p, Guild: GuildOf(p))).Where(p => p.Guild is not null).GroupBy(p => p.Guild!.Id).MaxBy(g => g.Count()) is not { } most) return false;
            int ours = most.Count();
            if (!(task switch { ArenaMatch => ours >= SmallestTeam && ours == players.Count, WeeklyBoss => ours >= rule.LargeGroup, _ => size >= rule.SmallGroup && ours * 2 > players.Count })) return false;
            Count(most.First().Guild!, [.. most.Select(p => p.Pid)], task, won);
            return true;
        }
    }

    /// <summary>One of the bounties for whole teams that the guilds hunt this week. The original chose one and told the clients, which write its name into the task. By what it chose is not known.</summary>
    internal static WorldBosses.Bounty? WantedIn(string week) =>
        WorldBosses.Bounties.Where(b => b.Kind == 2 && Travel.Maps.GetValueOrDefault(b.Map) is { Station: not 0 }).OrderBy(b => b.Map).ThenBy(b => b.Tid).ToArray() is { Length: > 0 } all
        && DateTime.TryParse(week, System.Globalization.CultureInfo.InvariantCulture, out var day) ? all[(day - new DateTime(2018, 1, 4)).Days / 7 % all.Length] : null;

    /// <summary>Whether this is the boss of the week: the bounty, or the world boss that the map marks. The client names both.</summary>
    public static bool IsWanted(int map, int tid) => WantedIn(ThisWeek) is { } b && b.Map == map && b.Tid == tid || WorldBosses.OfTheWeek(DateTime.Now) is { } boss && boss.Map == map && boss.Tid == tid;

    void TellWanted(Connection c) { if (WantedIn(ThisWeek) is { } b) Tell(c, WeeklyBossNews, (long)b.Map, (long)b.Tid, null, null); }
}
