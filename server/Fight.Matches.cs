namespace CloudriseReborn;

/// <summary>Who may hit whom in a match of two teams, see <see cref="Matches"/>. It goes before the sides of the open world: inside of a match only the teams count.</summary>
sealed partial class Fight
{
    readonly Dictionary<long, (int Match, int Team)> _enrolled = [];
    readonly HashSet<int> _openMatches = []; // those whose round runs

    /// <summary>A player fights for a team from now on.</summary>
    public void Enrol(long pid, int match, int team) { lock (_lock) _enrolled[pid] = (match, team); }

    /// <summary>A player is out of its match and has its own side again.</summary>
    public void LeaveMatch(long pid)
    {
        lock (_lock)
        {
            if (!_enrolled.Remove(pid)) return;
            EndBrawl(pid);
            ShowSide(pid);
        }
    }

    /// <summary>A round begins, or it is over and nobody can hit the others any more.</summary>
    public void RunMatch(int match, bool on)
    {
        lock (_lock)
        {
            if (on) _openMatches.Add(match); else _openMatches.Remove(match);
            foreach (var (pid, _) in _enrolled.Where(e => e.Value.Match == match))
            {
                if (!on) EndBrawl(pid);
                ShowSide(pid);
            }
        }
    }

    /// <summary>The client works out who is an enemy from the side of both and from whether they fight for it, so the teams of a match look like the two sides. Lock held.</summary>
    void ShowSide(long pid)
    {
        if (where(pid) is not { } at) return;
        var own = _sides.GetValueOrDefault(pid);
        var (side, fights) = _enrolled.TryGetValue(pid, out var mine) ? (LooksLike(mine.Team), _openMatches.Contains(mine.Match)) : own;
        frameToViewers(at.Scene, pid, World.SyncUpdate, World.TakesSide(pid, side));
        frameToViewers(at.Scene, pid, World.SyncUpdate, World.FightsForSide(pid, fights));
    }

    /// <summary>-1 enemies, 0 nothing to do with each other, 1 friends, null if neither of them is in a match. Lock held.</summary>
    int? MatchBetween(long a, long b)
    {
        bool one = _enrolled.TryGetValue(a, out var x), other = _enrolled.TryGetValue(b, out var y);
        if (!one && !other) return null;
        if (!one || !other || x.Match != y.Match) return 0;
        if (x.Team == y.Team) return 1;
        long now = Environment.TickCount64;
        return _openMatches.Contains(x.Match) && now >= _spared.GetValueOrDefault(a) && now >= _spared.GetValueOrDefault(b) ? -1 : 0;
    }

    static int LooksLike(int team) => team == Matches.Red ? Sides.Red : Sides.Blue;

    bool InRunningMatch(long pid) => _enrolled.TryGetValue(pid, out var e) && _openMatches.Contains(e.Match);

    /// <summary>All of its health, its energy, and no skill rests any more: everybody begins a round alike.</summary>
    public void Refresh(long pid)
    {
        lock (_lock) if (_fallen.ContainsKey(pid)) Rise(pid);
        Restore(pid);
    }
}
