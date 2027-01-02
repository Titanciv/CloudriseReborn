namespace CloudriseReborn;

/// <summary>Who tells the guilds what a group has done, see Guilds.Together, and what the members get for all of their tasks.</summary>
sealed partial class Game
{
    /// <summary>A small dungeon is over. Everybody in it hears of that, the guild only once.</summary>
    void GuildRun(Instance copy)
    {
        if (!Dungeons.IsRaid(copy.Book) && Dungeons.All[copy.Book].Modes[copy.Difficulty].Name != Dungeons.Story && copy.See("guild/run")) GroupDid(Guilds.SmallDungeon, copy);
    }

    /// <summary>Somebody has fallen in a raid. If that was the last of those who fight together, a boss is defeated.</summary>
    void GuildBoss(Instance copy, int tid)
    {
        int stop = Dungeons.IsRaid(copy.Book) ? Array.FindIndex(Dungeons.All[copy.Book].Stops, s => s.Bosses.Any(b => b.Tid == tid)) : -1;
        if (stop >= 0 && IsOver(copy, stop) && copy.See($"guild/{stop}")) GroupDid(Guilds.RaidBoss, copy);
    }

    void GroupDid(int task, Instance copy)
    {
        long[] players = [.. Inside(copy).Select(o => Pid(o.Selected!))];
        _guilds.Together(task, players, players.Length + (_companies.GetValueOrDefault(copy.Uid)?.Kinds.Length ?? 0));
    }

    void GuildMatch(ArenaMatch m, int winner)
    {
        foreach (var team in m.Practice ? [] : m.Players.GroupBy(p => p.Team)) _guilds.Together(Guilds.ArenaMatch, [.. team.Select(p => p.Pid)], team.Count(), team.Key == winner);
    }

    readonly System.Collections.Concurrent.ConcurrentDictionary<(int Tid, long Leader), long> _hunted = [];
    /// <summary>The boss of the week has fallen, and everybody who has helped comes by here. The first of a team counts for all of it.</summary>
    void GuildHunt(Connection c, int tid)
    {
        if (c.Place.Copy is not null || !Guilds.IsWanted(c.Place.Map, tid)) return;
        long now = Environment.TickCount64;
        long[] team = [.. _teams!.Mates(Pid(c.Selected!)).Where(o => o.Place.Scene == c.Place.Scene).Select(o => Pid(o.Selected!)).Order()];
        if (team.Length == 0 || _hunted.TryGetValue((tid, team[0]), out long at) && now - at < 60_000) return;
        _hunted[(tid, team[0])] = now;
        _guilds.Together(Guilds.WeeklyBoss, team, team.Length);
    }

    /// <summary>Contributions to spend at the guild manager, and reputation with the guild.</summary>
    async Task TakeShares(Connection c, CancellationToken stop)
    {
        int coins = 0, points = 0;
        while (c.Guild.Earned.TryDequeue(out var share)) { coins += share.Coins; points += share.Reputation; }
        if (coins == 0 && points == 0 || c.Items is not { } bag) return;
        using (_store.Together())
        {
            if (coins > 0 && Items.Of(OtherShops.Contribution) is not null && Fitting(bag, OtherShops.Contribution, coins) is > 0 and var fits) { bag.Give(OtherShops.Contribution, fits); Store(c, ItemKey, bag.Save()); }
            if (points > 0) await GainReputation(c, Reputations.Guild, points, 0, stop);
        }
        await ItemNews(c, stop);
    }
}
