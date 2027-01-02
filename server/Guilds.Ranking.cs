namespace CloudriseReborn;

/// <summary>What the rankings want to know about the guilds, see <see cref="Rankings"/>.</summary>
sealed partial class Guilds
{
    /// <summary>All guilds as they are this week. Whoever had not been looked at since the last one ends it here, so that its work is kept.</summary>
    public (GuildEntry Entry, long Activity)[] Standings()
    {
        lock (_lock) return [.. store.GuildEntries().Select(g => (g, store.Guild(g.Id) is { } whole ? Fresh(whole).Activity : 0))];
    }

    /// <summary>The day the week before this one began, as the guilds write it down.</summary>
    public static string LastWeek => Text(Morning.AddDays(-7 - ((int)Morning.DayOfWeek - (int)DayOfWeek.Thursday + 7) % 7));
}
