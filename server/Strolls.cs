namespace CloudriseReborn;

/// <summary>
/// The everyday people who do not stand still: guards on their round, alone or as a group in step, along the ways of the original, and animals that go a few steps around their place. Where somebody is follows from the time,
/// so nobody has to be moved while no player is on the map.
/// </summary>
sealed class Strolls
{
    const double Speed = 150, Slow = 80; // units per second, a round and a stroll
    const int ShortestRest = 4000, LongestRest = 14_000; // of those who stroll, in milliseconds. An estimate, the original only has the distance
    const double Steep = 150;

    /// <summary>A group with a way, or a single one who strolls: then Round is null.</summary>
    sealed class Party(Dungeons.Round? round, Quests.Npc[] all)
    {
        public Dungeons.Round? Round => round;
        public Quests.Npc[] All => all;
        public readonly Place[] From = [.. all.Select(Home)], To = [.. all.Select(Home)];
        public long Began, Ends, Leaves; // the steps to the next point, and when they go on from there
        public int Point;
        public bool Back;
    }

    readonly Lock _lock = new();
    readonly Dictionary<int, Party[]> _maps = [];
    readonly Dictionary<long, (Party Party, int Place)> _who = [];

    static Place Home(Quests.Npc n) => new(0, n.X, n.Y, n.Z, n.Face);

    Party[] On(int map, long now)
    {
        if (_maps.TryGetValue(map, out var known)) return known;
        var rounds = Origin.Of(map)?.Ways;
        List<Party> all = [];
        foreach (var group in Bystanders.On(map).Where(n => n.Stroll is { Way: > 0 }).GroupBy(n => (n.Stroll!.Way, n.Stroll.Band == 0 ? n.Uid : n.Stroll.Band)))
            if (rounds?.GetValueOrDefault(group.Key.Way) is { Points.Length: > 1 } round) all.Add(new(round, [.. group]) { Point = round.Points.Index().MinBy(p => Math.Pow(p.Item[0] - group.First().X, 2) + Math.Pow(p.Item[1] - group.First().Y, 2)).Index });
        foreach (var n in Bystanders.On(map).Where(n => n.Stroll is { Way: 0, Wander: > 0 })) all.Add(new(null, [n]) { Leaves = now + Random.Shared.Next(LongestRest) });
        foreach (var p in all) for (int i = 0; i < p.All.Length; i++) _who[p.All[i].Uid] = (p, i);
        return _maps[map] = [.. all];
    }

    /// <summary>Lets everybody on a map whose time has come set out for the next point.</summary>
    public (long Uid, Place From, Place To, double Speed)[] Step(int map, long now)
    {
        lock (_lock)
        {
            List<(long, Place, Place, double)> moved = [];
            foreach (var p in On(map, now).Where(p => now >= p.Leaves))
            {
                if (!(p.Round is { } round ? Next(p, round, map) : Somewhere(p, map))) { p.Leaves = now + ShortestRest; continue; }
                // All in step: the one with the longest way needs his usual time for it, the others take just as long
                double longest = Enumerable.Range(0, p.All.Length).Max(i => Far(p.From[i], p.To[i])), time = Math.Max(0.1, longest / (p.Round is null ? Slow : Speed));
                (p.Began, p.Ends) = (now, now + (long)(time * 1000));
                p.Leaves = p.Ends + (p.Round is { } way ? way.Waits.ElementAtOrDefault(p.Point) : Random.Shared.Next(ShortestRest, LongestRest));
                for (int i = 0; i < p.All.Length; i++) moved.Add((p.All[i].Uid, p.From[i], p.To[i], Math.Max(1, Far(p.From[i], p.To[i]) / time)));
            }
            return [.. moved];
        }
    }

    /// <summary>Where somebody is now, and where he is going, null if he stands.</summary>
    public (Place At, Place? To, double Speed)? Of(int map, long uid, long now)
    {
        lock (_lock)
        {
            On(map, now);
            if (!_who.TryGetValue(uid, out var who)) return null;
            var (from, to, p) = (who.Party.From[who.Place], who.Party.To[who.Place], who.Party);
            if (now >= p.Ends || p.Ends == p.Began) return (to, null, 0);
            double part = Math.Clamp((now - p.Began) / (double)(p.Ends - p.Began), 0, 1);
            return (to with { X = from.X + (to.X - from.X) * part, Y = from.Y + (to.Y - from.Y) * part, Z = from.Z + (to.Z - from.Z) * part }, to, Math.Max(1, Far(from, to) * 1000 / (p.Ends - p.Began)));
        }
    }

    static double Far(Place a, Place b) => Math.Sqrt(Math.Pow(a.X - b.X, 2) + Math.Pow(a.Y - b.Y, 2));
    static double Towards(Place a, Place b) => Far(a, b) < 1 ? a.Face : (Math.Atan2(b.Y - a.Y, b.X - a.X) * 180 / Math.PI + 360) % 360;

    static bool Next(Party p, Dungeons.Round round, int map)
    {
        int last = round.Points.Length - 1;
        if (round.Circle) p.Point = p.Point == last ? 0 : p.Point + 1;
        else
        {
            if (p.Point == last) p.Back = true; else if (p.Point == 0) p.Back = false;
            p.Point += p.Back ? -1 : 1;
        }
        var goal = round.Points[p.Point];
        for (int i = 0; i < p.All.Length; i++)
        {
            p.From[i] = p.To[i];
            double turn = Towards(p.From[0], new(0, goal[0], goal[1], goal[2], 0)) * Math.PI / 180;
            var (ahead, left) = p.All[i].Stroll!.Aside is [var a, var l] ? (a, l) : (0, 0);
            var to = new Place(0, goal[0] + ahead * Math.Cos(turn) - left * Math.Sin(turn), goal[1] + ahead * Math.Sin(turn) + left * Math.Cos(turn), goal[2], 0);
            p.To[i] = to with { Face = Towards(p.From[i], to) };
        }
        return true;
    }

    static bool Somewhere(Party p, int map)
    {
        var home = p.All[0];
        for (int i = 0; i < 6; i++)
        {
            double turn = Random.Shared.NextDouble() * 2 * Math.PI, far = Math.Sqrt(Random.Shared.NextDouble()) * home.Stroll!.Wander;
            var to = new Place(0, home.X + Math.Cos(turn) * far, home.Y + Math.Sin(turn) * far, 0, 0);
            to = to with { Z = Floor.At(map, to.X, to.Y, home.Z) };
            if (Math.Abs(to.Z - home.Z) > Steep || Far(p.To[0], to) < 50) continue;
            p.From[0] = p.To[0];
            p.To[0] = to with { Face = Towards(p.From[0], to) };
            return true;
        }
        return false;
    }
}
