namespace CloudriseReborn;

/// <summary>
/// One boss after the other until the time is up, see <see cref="Rush"/>. Each stands in a copy of his own dungeon, alone, and a victory leads to the next one. The clock only runs while there is something
/// to fight: not on the way, not during the countdown. Whoever falls stands again when the fight is over, won or lost. Nobody leaves equipment here.
/// </summary>
sealed class BossRush : Play
{
    internal static Modes.Mode? Mode() => Rush.All.Length == 0 ? null
        : new("rush", 0, "Boss-Rush", [.. Rush.All.Select(t => t.Map).Distinct()], 1, 10, Levels.Last, () => new BossRush())
        {
            OnItsOwn = true, Answers = Answer,
            More = "!play rush takes the order of this week, !play rush 3 7 12 only those you choose. !play rush list has their numbers, !play rush top the best groups",
        };

    const int AfterVictory = 4000, AfterDefeat = 5000, Pause = 8;

    Rush.Target[] _order = [];
    bool _chosen;
    int _at;
    double _used;       // milliseconds of fighting, without that of this boss
    long _since, _won, _lost;
    readonly List<double> _times = [];
    double _last;

    public override string? Chosen(string[] words)
    {
        int[] numbers = [.. words.Select(w => int.TryParse(w.Trim(',', ';'), out int n) ? n : 0)];
        if (numbers.Any(n => n < 1 || n > Rush.All.Length)) return $"The bosses have the numbers 1 to {Rush.All.Length}. !play rush list shows them";
        _chosen = numbers.Length > 0;
        _order = _chosen ? [.. numbers.Distinct().Select(n => Rush.All[n - 1])] : Rush.Order(Rush.Week(DateTime.Now));
        return null;
    }

    static Modes.Line[]? Answer(string[] words) => words.FirstOrDefault()?.ToLowerInvariant() switch
    {
        "list" => [.. Rush.All.Select((t, i) => (Number: i + 1, Of: t)).GroupBy(x => x.Of.Map).Select(Listed)],
        "top" => Rush.Best(Rush.Week(DateTime.Now), 10) is { Length: > 0 } best ? [.. best.Select((e, i) => new Modes.Line($"{i + 1}. {e.Bosses} bosses in {Rush.Clock(e.Time)}: {string.Join(", ", e.Names)}"))] : [new("Nobody has tried it this week")],
        _ => null,
    };
    /// <summary>A dungeon with the numbers and names of its fights.</summary>
    static Modes.Line Listed(IGrouping<int, (int Number, Rush.Target Of)> dungeon)
    {
        var (text, names) = ("{1}:", new List<string> { Dungeons.All[dungeon.Key].Name });
        foreach (var (number, target) in dungeon)
        {
            text += $" {number}";
            foreach (string name in target.Names) { names.Add(name); text += $" {{{names.Count}}}"; }
            text += ",";
        }
        return new(text.TrimEnd(','), [.. names]);
    }

    static double Most => Rush.Rules.Minutes * 60_000.0;
    public override int Seconds => (int)Math.Ceiling((Most - _used) / 1000);
    public override int Countdown => Pause;
    public override int RisesAfter => 0; // see Tick
    public override Place Start(Game.Contestant p)
    {
        var at = Dungeons.Arrival(_order[_at].Map, _order[_at].Stop);
        int seat = Array.IndexOf(Of.Players, p);
        double aside = (seat + 1) / 2 * 120 * (seat % 2 == 0 ? 1 : -1), turn = (at.Face + 90) * Math.PI / 180;
        return at with { X = at.X + aside * Math.Cos(turn), Y = at.Y + aside * Math.Sin(turn) };
    }

    internal override Instance? Open() => Of.OpenBoss(_order[0], _at);

    public override void Prepare()
    {
        if (_at == 0 && _times.Count == 0) Of.Track(_chosen ? "Boss-Rush: your choice" : "Boss-Rush: this week", Most / 1000, ("Bosses", _order.Length));
        Of.Halt(true);
        string[] names = _order[_at].Names;
        Of.Hint(new Modes.Line($"{_times.Count + 1}. " + string.Join(", ", names.Select((_, i) => $"{{{i + 1}}}")), names));
    }

    public override void Begin()
    {
        (_since, _won, _lost) = (Environment.TickCount64, 0, 0);
        Of.Halt(false);
    }

    public override void Tick(long now)
    {
        if (_won != 0)
        {
            foreach (var p in Of.Playing) if (Of.Fight.DeathOf(p.Pid) is not null) Of.Fight.Refresh(p.Pid);
            if (now - _won < AfterVictory || _at + 1 >= _order.Length) return;
            _at++;
            if (Of.OpenBoss(_order[_at], _times.Count) is { } next) Of.MoveOn(next); else { Of.Tell("There is no room for another dungeon right now, so the run ends here"); _at = _order.Length; }
            return;
        }
        // The fight is lost when nobody stands. Who falls in a fight that goes on waits for it
        bool stands = Of.Playing.Any(p => Of.Fight.DeathOf(p.Pid) is null), fights = Of.Fight.IsBattle(Of.Scene);
        if (stands && !fights) foreach (var p in Of.Playing) if (Of.Fight.DeathOf(p.Pid) is not null) Of.Renew(p);
        if (stands) { _lost = 0; return; }
        if (_lost == 0) _lost = now;
        else if (now - _lost >= AfterDefeat) { _lost = 0; foreach (var p in Of.Playing) Of.Renew(p); }
    }

    public override void Slain(Enemy enemy, Game.Contestant? by)
    {
        if (_won != 0 || !enemy.Npc.Boss || Of.Fight.On(Of.Scene).Any(e => e.Npc.Boss && !e.Dead && e.CalledBy == 0)) return;
        _won = Environment.TickCount64;
        double took = _won - _since;
        _used += took;
        _times.Add(took);
        _last = _used;
        Of.Halt(true);
        Of.Counted(0, _times.Count);
        foreach (var p in Of.There) p.Points = _times.Count;
        Of.Tell($"Boss {_times.Count} is down after {Rush.Clock(took)}. {Rush.Clock(Most - _used)} are left");
    }

    public override bool IsDecided => _won != 0 && _at + 1 >= _order.Length && Environment.TickCount64 - _won >= AfterVictory || _at >= _order.Length || _won == 0 && Most - _used - (Environment.TickCount64 - _since) <= 0;

    public override void End()
    {
        Of.TrackOver(_times.Count > 0);
        if (_times.Count == 0) { Of.Tell("No boss has fallen this time"); return; }
        string[] names = [.. Of.There.Select(p => p.Name)];
        string done = $"{_times.Count} bosses in {Rush.Clock(_last)}";
        if (_chosen) { Of.Tell($"{done}. A run with bosses of your choice does not count for the list of the week"); return; }
        int place = Rush.Count(new(Rush.Week(DateTime.Now), names, _times.Count, (long)_last, DateTime.Now));
        Of.Tell($"{done}. That is place {place} of this week");
    }

    public override string Result(Game.Contestant p) => $"{_times.Count} bosses in {Rush.Clock(_last)}";

    /// <summary>Only in the order of the week, the same for everybody: of one's own choice they would be the easiest ones again and again.</summary>
    internal static (int Tid, int Count)[] TokensFor(bool chosen, int bosses) => chosen || bosses == 0 || Rush.Rules.Tokens == 0 || !Shops.HasHeroes ? [] : [(OtherShops.HeroToken, Rush.Rules.Tokens * bosses)];
    public override IEnumerable<(int Tid, int Count)> Prize(Game.Contestant p, int place) => TokensFor(_chosen, _times.Count);
}
