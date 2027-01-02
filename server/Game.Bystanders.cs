namespace CloudriseReborn;

/// <summary>Shows a player the everyday people around him, see <see cref="Bystanders"/>.</summary>
sealed partial class Game
{
    const int MostAtOnce = 40;      // each time, so nobody waits long for the rest of the world after an arrival
    const double StaysInSight = 1.25; // further away than one comes into sight, so nobody flickers at the edge

    readonly Strolls _strolls = new();

    async Task RunBystanders(CancellationToken stop)
    {
        using var clock = new PeriodicTimer(TimeSpan.FromMilliseconds(LooksAround));
        try
        {
            while (await clock.WaitForNextTickAsync(stop))
            {
                long now = Environment.TickCount64;
                var there = SignedIn().Where(c => c.InWorld && c.Selected is not null).ToArray();
                try
                {
                    foreach (var map in there.Where(c => c.Place.Copy is null).GroupBy(c => c.Place.Map))
                        foreach (var (uid, from, to, speed) in _strolls.Step(map.Key, now))
                            foreach (var c in map.Where(c => c.Around.ContainsKey(uid))) c.Post(World.MoveToPosition, World.MoveTo(uid, from, to, speed, true));
                }
                catch (Exception e) when (e is not OperationCanceledException) { Program.Log("Everyday people on their way: " + e); }
                foreach (var c in there)
                    try { ShowBystanders(c, now); } catch (Exception e) when (e is not OperationCanceledException) { Program.Log("Everyday people: " + e); }
            }
        }
        catch (OperationCanceledException) { }
    }

    void ShowBystanders(Connection c, long now)
    {
        var at = c.Place;
        double sight = Bystanders.SightOn(at.Map);
        var gone = new List<long>();
        foreach (var (uid, (map, n)) in c.Around.ToArray())
        {
            bool sees = c.Sees(uid); // after a journey the client has nobody any more
            if (sees && map == at.Map && at.Copy is null && Config.Now.Bystanders && WayTo(at, n, now) < sight * StaysInSight) continue;
            c.Around.TryRemove(uid, out _);
            if (sees && c.Hide(uid)) gone.Add(uid);
        }
        if (gone.Count > 0) c.Post(World.SyncLeave, World.Leave([.. gone]));
        var walking = at.Copy is null ? Bystanders.Walking(at.Map).Where(n => !c.Around.ContainsKey(n.Uid) && WayTo(at, n, now) < sight) : [];
        foreach (var n in walking.Concat(Bystanders.Near(at, sight).Where(n => !c.Around.ContainsKey(n.Uid))).Take(MostAtOnce).ToArray())
        {
            var way = n.Stroll is null ? null : _strolls.Of(at.Map, n.Uid, now);
            var who = way is { } there ? n with { X = (float)there.At.X, Y = (float)there.At.Y, Z = (float)there.At.Z, Face = (float)there.At.Face } : n;
            c.Around[n.Uid] = (at.Map, n);
            c.Show(n.Uid);
            c.Post(World.SyncEnter, World.EnterNpc(who));
            c.Post(World.SyncEnterFinish, World.EnterFinish(n.Uid));
            if (World.Posed(n) is { } pose) c.Post(World.SyncUpdate, pose);
            if (way is { To: { } to } going) c.Post(World.MoveToPosition, World.MoveTo(n.Uid, going.At, to, going.Speed, true));
        }
    }

    /// <summary>A click on a portal. It takes as long as in the original, whoever walks away stays.</summary>
    async Task<bool> GoesThrough(Connection c, long uid, CancellationToken stop)
    {
        if (c.Around.GetValueOrDefault(uid).Who is not { Leads: { } goal } gate || WayTo(c.Place, gate) > SpeaksWithin) return false;
        var bar = Origin.BarOf(gate.Tid);
        await Cast(c, bar?.Time ?? 4000, bar?.Words ?? "Travelling", () =>
        {
            _ = With(c, CancellationToken.None, () => GoTo(c, goal, CancellationToken.None)); // once the bar is over
            return Task.FromResult(true);
        }, stop, move: bar?.Move ?? 0);
        return true;
    }

    /// <summary>How far one of them is away, also if he is on his round.</summary>
    double WayTo(Place at, Quests.Npc n, long now) => n.Stroll is { Way: > 0 } && _strolls.Of(at.Map, n.Uid, now) is { } way ? Math.Sqrt(Math.Pow(at.X - way.At.X, 2) + Math.Pow(at.Y - way.At.Y, 2)) : WayTo(at, n);
}
