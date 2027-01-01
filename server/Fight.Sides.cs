namespace CloudriseReborn;

/// <summary>Fights between the two sides in the open world, see <see cref="Sides"/>. What a duel means for two players counts here for as many as there are, only that whoever loses really falls.</summary>
sealed partial class Fight
{
    const int BrawlLasts = 10_000; // that long after the last blow somebody still counts as fighting against players, an estimate
    readonly Dictionary<long, (int Side, bool Fights)> _sides = []; // only those who have chosen one. It stays over a logout, because the button for it rests until the morning as well
    readonly Dictionary<long, long> _brawls = []; // until when somebody fights against players
    readonly Dictionary<long, HashSet<long>> _strikers = []; // who has hit somebody since that began

    /// <summary>Whether two players are in one group. They leave each other alone, whatever their sides are.</summary>
    public Func<long, long, bool> AreMates { get; set; } = (_, _) => false;

    /// <summary>The side a player has chosen. With a new one the fight is off, on another map it stays as it was.</summary>
    public void TakeSide(long pid, int side)
    {
        lock (_lock)
        {
            if (_sides.GetValueOrDefault(pid) is var was && was.Side == side) return;
            SetFights(pid, false);
            if (side == Sides.None) _sides.Remove(pid); else _sides[pid] = (side, false);
        }
    }

    public (int Side, bool Fights) SideOf(long pid) { lock (_lock) return _sides.GetValueOrDefault(pid); }

    /// <summary>Switches the fight for the own side on or off. False if there is no side to fight for.</summary>
    public bool SetFights(long pid, bool on)
    {
        lock (_lock)
        {
            if (!_sides.TryGetValue(pid, out var s)) return false;
            if (s.Fights == on) return true;
            _sides[pid] = (s.Side, on);
            if (!on) EndBrawl(pid);
            if (where(pid) is { } at) frameToViewers(at.Scene, pid, World.SyncUpdate, World.FightsForSide(pid, on));
            return true;
        }
    }

    /// <summary>-1 enemies, 0 nothing to do with each other, 1 friends. As the client works it out, so both always mean the same.</summary>
    int SideBetween(long a, long b)
    {
        if (a == b) return 1;
        if (_enrolled.Count > 0 && MatchBetween(a, b) is { } match) return match;
        if (_sides.Count == 0) return 1;
        var (mine, theirs) = (_sides.GetValueOrDefault(a), _sides.GetValueOrDefault(b));
        if (!mine.Fights && !theirs.Fights || where(a) is not { } p || where(b) is not { } q || p.Scene != q.Scene || !Sides.IsOpen(p) || AreMates(a, b)) return 1;
        // Whoever has just arrived or got up again is left alone for a moment, and leaves the others alone. The client does not know that, it only shows no damage.
        long now = Environment.TickCount64;
        if (now < _spared.GetValueOrDefault(a) || now < _spared.GetValueOrDefault(b)) return 0;
        return Sides.Relation(mine.Side, mine.Fights, theirs.Side, theirs.Fights);
    }

    /// <summary>Everybody a player could hit: the other one in a duel, otherwise those of the other side who fight for it.</summary>
    long[] FoesOf(long pid) => FoeOf(pid) is { } foe ? [foe]
        : (_sides.GetValueOrDefault(pid).Fights || InRunningMatch(pid)) && where(pid) is { } at ? [.. playersOn(at.Scene).Where(o => !_fallen.ContainsKey(o) && Foes(pid, o))] : [];

    /// <summary>A player of the other side was hit. For both the skills count as they do against players from now on.</summary>
    void Brawl(long who, long by)
    {
        (_strikers.TryGetValue(who, out var strikers) ? strikers : _strikers[who] = []).Add(by);
        foreach (long pid in new[] { who, by })
        {
            bool news = !_brawls.ContainsKey(pid);
            _brawls[pid] = Environment.TickCount64 + BrawlLasts;
            Fighting(pid, Environment.TickCount64);
            if (news) _stage?.Changes(pid, 24, 0L, 1L);
        }
    }

    void EndBrawl(long pid)
    {
        _strikers.Remove(pid);
        if (_brawls.Remove(pid)) _stage?.Changes(pid, 24, 1L, 0L);
    }
    void EndBrawls(long now) { foreach (var (pid, until) in _brawls.ToArray()) if (now > until || _fallen.ContainsKey(pid)) EndBrawl(pid); }

    /// <summary>What the program of the switch asks for: a button of the General page rests that long, and a line in the middle of the screen.</summary>
    public Action<long, int, int>? RestButton { get; set; }
    public Action<long, string>? Hinted { get; set; }
    public bool HasProgram(int skill) { lock (_lock) return _stage is { ForPlayers: true } stage && stage.Knows(skill); }

    /// <summary>Somebody has been defeated by a player of the other side: who, by whom, and everybody who has helped.</summary>
    public Action<long, long, long[]>? Beaten { get; set; }
}
