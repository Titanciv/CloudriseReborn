namespace CloudriseReborn;

/// <summary>
/// On an open map with very many enemies a player only has those around him, so the client does not load hundreds at once. The original did that for everything, up to 80 m away (default_syncrange_radius in its list of
/// maps). Here only the enemies it placed are treated like that, and only where the tables of the original fill a map. Bosses, quests and events are seen from everywhere as before.
/// </summary>
sealed partial class Game
{
    const double ComesIntoSight = 10_000, GoesOutOfSight = 13_000; // apart, so nobody flickers at the edge
    const int TooMany = 120, LooksAround = 500;
    static readonly Lazy<HashSet<int>> Crowded = new(() => [.. Quests.Enemies.Where(m => !Dungeons.All.ContainsKey(m.Key) && m.Value.Length > TooMany).Select(m => m.Key)]);

    static double WayTo(Place at, Quests.Npc n) => Math.Sqrt(Math.Pow(at.X - n.X, 2) + Math.Pow(at.Y - n.Y, 2));
    /// <summary>Whether somebody at this place has this enemy from the beginning.</summary>
    internal static bool InSight(Place at, Quests.Npc n) => n.From != Origin.Here || !IsFull(at) || WayTo(at, n) < ComesIntoSight;
    /// <summary>An open map the tables of the original fill, or a small game with hundreds of enemies.</summary>
    static bool IsFull(Place at) => at.Copy is { } copy ? copy.Contest?.IsCrowded == true : Crowded.Value.Contains(at.Map);

    async Task RunSight(CancellationToken stop)
    {
        if (!Origin.IsThere) return;
        using var clock = new PeriodicTimer(TimeSpan.FromMilliseconds(LooksAround));
        try
        {
            while (await clock.WaitForNextTickAsync(stop))
                foreach (var c in SignedIn().Where(c => c.InWorld && c.Selected is not null && IsFull(c.Place)))
                    try { LookAround(c); } catch (Exception e) when (e is not OperationCanceledException) { Program.Log("Enemies nearby: " + e); }
        }
        catch (OperationCanceledException) { }
    }

    void LookAround(Connection c)
    {
        var (at, pid) = (c.Place, Pid(c.Selected!));
        var gone = new List<long>();
        foreach (var e in _fight.On(at.Scene).Where(e => e.Npc.From == Origin.Here))
        {
            double way = WayTo(at, e.Npc);
            if (way < ComesIntoSight) { if (!c.Sees(e.Npc.Uid) && SeesFigure(c, e.Npc.Tid)) Present(c, e); }
            else if (way > GoesOutOfSight && !e.Attackers.Contains(pid) && c.Hide(e.Npc.Uid)) gone.Add(e.Npc.Uid);
        }
        if (gone.Count > 0) c.Post(World.SyncLeave, World.Leave([.. gone]));
    }

    /// <summary>Somebody who fell is back. Whoever is too far away to see him now no longer has his body either.</summary>
    void Returns(Connection o, Enemy e)
    {
        if (!SeesFigure(o, e.Npc.Tid)) return;
        if (InSight(o.Place, e.Npc)) Present(o, e);
        else if (o.Hide(e.Npc.Uid)) o.Post(World.SyncLeave, World.Leave([e.Npc.Uid]));
    }
}
