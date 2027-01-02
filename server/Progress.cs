namespace CloudriseReborn;

/// <summary>
/// How far a group is in its copy of a dungeon. Every stop with bosses counts, and in small dungeons a part of the ordinary enemies.
/// The lines are the client's. Their weights and how much is needed are those of the original where somebody knows them (<see cref="Origin.Line"/>): there every kind has its points, a boss the most. Elsewhere they are ours,
/// see <see cref="Loot.Steps"/>, and every ordinary enemy counts one.
/// </summary>
sealed class Progress
{
    /// <summary>One line in the window of the client. Gift: the chest that comes for it, 0 for none.</summary>
    public sealed record Row(string Text, int Now, int Max, int Weight, bool Ordinary, int Gift = 0);

    public readonly int Map, Difficulty;
    public readonly Dungeons.Stop[] Stops;
    /// <summary>So many points are needed, one for each ordinary enemy if nobody knows better. 0 if there are none, then the bosses alone are 100 percent.</summary>
    public int Needed { get; private set; }
    /// <summary>When something was last defeated, in ticks.</summary>
    public long ChangedAt { get; private set; } = Environment.TickCount64;
    /// <summary>Those who have been brought to the last arena.</summary>
    public readonly HashSet<long> Gathered = [];

    readonly Lock _lock = new();
    readonly Dictionary<long, int> _ordinary; // those who still count, and for how much
    readonly Origin.Line[]? _lines; // of the original
    readonly HashSet<int> _felled = []; // bosses who have counted
    readonly HashSet<int> _done = [];
    readonly HashSet<long> _fighters = [];
    int _fallen;
    bool _began;

    /// <summary>Counted by heads.</summary>
    public Progress(int map, int difficulty, IEnumerable<long> ordinary, int crowd)
    {
        (Map, Difficulty, Stops, _ordinary) = (map, difficulty, Dungeons.StopsOf(map, difficulty), ordinary.ToDictionary(uid => uid, _ => 1));
        // The lists of the raids only have bosses.
        Needed = Dungeons.IsRaid(map) ? 0 : (int)Math.Ceiling(crowd * Loot.Now.Progress.EnemyShare / 100.0);
    }

    /// <summary>For a new copy with these enemies, by the points of the original if they are known.</summary>
    public Progress(int map, int difficulty, IReadOnlyCollection<Quests.Npc> enemies, int crowd) : this(map, difficulty, enemies.Where(n => !n.Boss).Select(n => n.Uid), crowd)
    {
        if (Needed == 0 || (_lines = Origin.LinesOf(map, difficulty, Stops)) is null || Bar is not { } bar) return;
        foreach (var n in enemies.Where(n => !n.Boss)) if (bar.Worth.GetValueOrDefault(n.Tid) is > 0 and var points) _ordinary[n.Uid] = points; else _ordinary.Remove(n.Uid);
        // Never more than there is: some of the original only came by its programs
        Needed = Math.Min(bar.Needed, _ordinary.Values.Sum() + Stops.SelectMany(s => s.Bosses).Where(b => b.Difficulties.Contains(difficulty)).Select(b => b.Tid).Distinct().Sum(tid => bar.Worth.GetValueOrDefault(tid)));
    }
    Origin.Line? Bar => _lines?.FirstOrDefault(l => l.Bar);

    /// <summary>Until when the secret encounter can be reached, server time in milliseconds. 0 without a limit, before the first fight and after it is over.</summary>
    public long EndsAt { get; private set; }
    public bool BossesDone { get { lock (_lock) return _done.Count == Stops.Length; } }
    public bool Complete { get { lock (_lock) return _done.Count == Stops.Length && _fallen >= Needed; } }
    /// <summary>So many enemies of the usual kind are missing.</summary>
    public int Missing
    {
        get { lock (_lock) return (int)Math.Ceiling(Math.Max(0, Needed - _fallen) / (_ordinary.Count == 0 ? 1.0 : _ordinary.Values.CountBy(w => w).MaxBy(w => w.Value).Key)); }
    }
    /// <summary>How much somebody counts, 0 for nothing or not any more.</summary>
    public int WorthOf(long uid) { lock (_lock) return _ordinary.GetValueOrDefault(uid); }
    /// <summary>Who has helped against at least one of the bosses.</summary>
    public long[] Fighters { get { lock (_lock) return [.. _fighters]; } }

    public Row[] Rows
    {
        get
        {
            lock (_lock)
            {
                var texts = Dungeons.All[Map].Modes[Difficulty].Targets;
                int each = Loot.Now.Progress.BossWeight;
                int[]? weights = _lines?.Where(l => !l.Bar).Select(l => l.Weight).ToArray();
                var rows = Stops.Select((s, i) => new Row(i < texts.Length ? texts[i] : s.Bosses[0].Template["prop_base_name"].GetString() ?? "", _done.Contains(i) ? 1 : 0, 1, weights?[i] ?? each, false, Dungeons.ChestAt(s.Chests, Difficulty, Map)?.Tid ?? 0)).ToList();
                if (Needed > 0) rows.Add(new(texts.Length > Stops.Length ? texts[^1] : "Enemies", Math.Min(_fallen, Needed), Needed, Bar?.Weight ?? Math.Max(10, 100 - each * Stops.Length), true, Dungeons.ChestAt(Dungeons.All[Map].Rewards, Difficulty, Map)?.Tid ?? 0));
                return [.. rows];
            }
        }
    }

    /// <summary>As the client reckons it.</summary>
    public int Percent => Rows is var rows ? (int)Math.Floor(100 * rows.Sum(r => (double)r.Now * r.Weight / r.Max) / rows.Sum(r => r.Weight)) : 0;

    /// <summary>The first fight begins, now the time runs. False if it runs already.</summary>
    public bool Begin(long now, int minutes)
    {
        lock (_lock)
        {
            if (_began) return false;
            _began = true;
            EndsAt = minutes > 0 ? now + minutes * 60_000L : 0;
            return true;
        }
    }

    /// <summary>Another end, for the self-test.</summary>
    internal void Shorten(long end) { lock (_lock) EndsAt = end; }

    /// <summary>Whether the time has just run out.</summary>
    public bool Expire(long now)
    {
        lock (_lock)
        {
            if (EndsAt == 0 || now <= EndsAt || _done.Count == Stops.Length && _fallen >= Needed) return false;
            EndsAt = 0;
            return true;
        }
    }

    public bool Counts(long uid) { lock (_lock) return _ordinary.ContainsKey(uid); }
    public void Wait() => ChangedAt = Environment.TickCount64;

    const int Lasting = 500; // milliseconds, enemies that fall together are dead at once but counted one after the other
    (int Left, long Since)? _short;

    /// <summary>Never asks for more than what is left is worth, once the shortage lasts. True if it had to give way.</summary>
    public bool Settle(int living, long now)
    {
        lock (_lock)
        {
            int left = _fallen + living;
            if (left >= Needed) { _short = null; return false; }
            if (_short is not { } known || known.Left != left) { _short = (left, now); return false; }
            if (now - known.Since < Lasting) return false;
            (Needed, _short) = (left, null);
            return true;
        }
    }

    /// <summary>One enemy less. `alive` are the numbers of the bosses who still stand, `tid` is that of a boss who has fallen. True if this has changed the progress.</summary>
    public bool Defeated(long uid, bool boss, IReadOnlySet<int> alive, IEnumerable<long> by, int tid = 0)
    {
        lock (_lock)
        {
            ChangedAt = Environment.TickCount64;
            if (!boss) return _ordinary.Remove(uid, out int worth) && Adds(worth);
            _fighters.UnionWith(by);
            bool changed = Bar?.Worth.GetValueOrDefault(tid) is > 0 and var points && _felled.Add(tid) && Adds(points);
            foreach (var (i, stop) in Stops.Index())
                if (!stop.Bosses.Any(b => b.Difficulties.Contains(Difficulty) && alive.Contains(b.Tid))) changed |= _done.Add(i);
            return changed;
        }
        bool Adds(int points) => (_fallen += points) - points < Needed;
    }
}
